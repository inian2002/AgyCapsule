using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;

namespace AgyCapsule
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                RunSelfTest();
                return;
            }

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\AgyCapsule_SingleInstance_Mutex_V1", out createdNew);
            if (!createdNew)
            {
                return;
            }

            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                LogError("UnhandledException: " + Convert.ToString(e.ExceptionObject));
            };

            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    LogError("DispatcherUnhandledException: " + e.Exception.ToString());
                    e.Handled = true;
                };
                CapsuleWindow mainWindow = new CapsuleWindow();
                app.MainWindow = mainWindow;
                app.Run(mainWindow);
            }
            catch (Exception ex)
            {
                LogError("StartupException: " + ex.ToString());
            }
            finally
            {
                if (_singleInstanceMutex != null)
                {
                    try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                    _singleInstanceMutex.Dispose();
                }
            }
        }

        private static void RunSelfTest()
        {
            AppConfig cfg = StorageHelper.LoadConfig();
            AgyClient client = new AgyClient();
            ManualResetEvent done = new ManualResetEvent(false);
            AgyFetchResult result = null;
            client.FetchAsync(cfg.AgyPath, delegate(AgyFetchResult r)
            {
                result = r;
                done.Set();
            });
            done.WaitOne(50000);

            string reportPath = Path.Combine(StorageHelper.DataDir, "selftest.txt");
            StringBuilder sb = new StringBuilder();
            if (result != null && result.Success && result.Snapshot != null)
            {
                StorageHelper.SaveLatestRaw(result.RawJson);
                StorageHelper.AppendHistory(result.Snapshot);
                sb.AppendLine("SUCCESS");
                for (int i = 0; i < result.Snapshot.Groups.Count; i++)
                {
                    QuotaGroup g = result.Snapshot.Groups[i];
                    sb.AppendLine("Group: " + g.Name + " (" + g.ShortTag + ")");
                    for (int j = 0; j < g.Buckets.Count; j++)
                    {
                        QuotaBucket b = g.Buckets[j];
                        sb.AppendLine(string.Format("  - {0} [{1}]: {2:F2}% | {3}",
                            b.Id, b.Window, b.RemainingPercent,
                            StorageHelper.FormatCountdownFull(b.GetRemainingTime(DateTime.UtcNow), b.ResetTimeUtc)));
                    }
                }
            }
            else
            {
                sb.AppendLine("FAILED: " + (result != null ? result.ErrorMessage : "null result"));
            }
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
        }

        private static void LogError(string text)
        {
            try
            {
                string path = Path.Combine(StorageHelper.DataDir, "error.log");
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
            }
        }
    }
}
