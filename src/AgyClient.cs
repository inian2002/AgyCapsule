using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace AgyCapsule
{
    public class AgyFetchResult
    {
        public bool Success { get; set; }
        public UsageSnapshot Snapshot { get; set; }
        public string RawJson { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class AgyClient
    {
        private int _isFetching = 0;

        public bool IsFetching
        {
            get { return Interlocked.CompareExchange(ref _isFetching, 0, 0) == 1; }
        }

        public static string ResolveAgyPath(string configuredPath)
        {
            // 1. User-configured AgyPath in config.json
            if (!string.IsNullOrEmpty(configuredPath) && File.Exists(configuredPath))
            {
                return configuredPath;
            }

            // 2. Search system/user PATH
            string envPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            string[] parts = envPath.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string dir = parts[i].Trim().Trim('"');
                if (string.IsNullOrEmpty(dir)) continue;
                try
                {
                    string candidate = Path.Combine(dir, "agy.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                catch
                {
                }
            }

            // 3. Official Windows install.ps1 default location (%LOCALAPPDATA%\agy\bin\agy.exe)
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localAppData))
                {
                    string officialDefault = Path.Combine(Path.Combine(Path.Combine(localAppData, "agy"), "bin"), "agy.exe");
                    if (File.Exists(officialDefault)) return officialDefault;
                }
            }
            catch
            {
            }

            // 4. Common custom Program Files location
            string customDefault = @"D:\Program Files\agy\agy.exe";
            if (File.Exists(customDefault))
            {
                return customDefault;
            }

            return configuredPath;
        }

        public bool FetchAsync(string configuredPath, Action<AgyFetchResult> onComplete)
        {
            if (Interlocked.CompareExchange(ref _isFetching, 1, 0) != 0)
            {
                return false; // Already fetching
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                AgyFetchResult result = new AgyFetchResult();
                try
                {
                    string exePath = ResolveAgyPath(configuredPath);
                    if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                    {
                        result.Success = false;
                        result.ErrorMessage = "未找到 agy.exe，请检查 config.json 中的 AgyPath";
                    }
                    else
                    {
                        ProcessStartInfo psi = new ProcessStartInfo();
                        psi.FileName = exePath;
                        psi.Arguments = "usage --json";
                        psi.UseShellExecute = false;
                        psi.CreateNoWindow = true;
                        psi.RedirectStandardOutput = true;
                        psi.RedirectStandardError = true;
                        psi.StandardOutputEncoding = Encoding.UTF8;
                        psi.StandardErrorEncoding = Encoding.UTF8;

                        using (Process proc = new Process())
                        {
                            proc.StartInfo = psi;
                            StringBuilder stdout = new StringBuilder();
                            StringBuilder stderr = new StringBuilder();

                            proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                            {
                                if (e.Data != null) stdout.AppendLine(e.Data);
                            };
                            proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                            {
                                if (e.Data != null) stderr.AppendLine(e.Data);
                            };

                            proc.Start();
                            proc.BeginOutputReadLine();
                            proc.BeginErrorReadLine();

                            bool exited = proc.WaitForExit(45000);
                            if (!exited)
                            {
                                try { proc.Kill(); } catch { }
                                result.Success = false;
                                result.ErrorMessage = "agy usage 请求超时 (45s)";
                            }
                            else
                            {
                                // Ensure async stream buffers flush
                                proc.WaitForExit();
                                string outText = stdout.ToString().Trim();
                                string errText = stderr.ToString().Trim();

                                UsageSnapshot snap = StorageHelper.ParseAgyJson(outText, DateTime.UtcNow);
                                if (snap != null && snap.Groups.Count > 0)
                                {
                                    result.Success = true;
                                    result.Snapshot = snap;
                                    result.RawJson = outText;
                                }
                                else
                                {
                                    result.Success = false;
                                    if (!string.IsNullOrEmpty(errText))
                                    {
                                        result.ErrorMessage = errText.Length > 120 ? errText.Substring(0, 120) + "..." : errText;
                                    }
                                    else
                                    {
                                        result.ErrorMessage = "无法解析 agy usage 返回数据";
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.ErrorMessage = "调用异常: " + ex.Message;
                }
                finally
                {
                    Interlocked.Exchange(ref _isFetching, 0);
                }

                if (onComplete != null)
                {
                    onComplete(result);
                }
            });

            return true;
        }
    }
}
