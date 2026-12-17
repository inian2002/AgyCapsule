using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace AgyCapsule
{
    public class QuotaBucket
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Window { get; set; } // "5h" or "weekly"
        public double RemainingFraction { get; set; }
        public DateTime? ResetTimeUtc { get; set; }

        public double RemainingPercent
        {
            get
            {
                double v = RemainingFraction * 100.0;
                if (v < 0) v = 0;
                if (v > 100) v = 100;
                return v;
            }
        }

        public bool HasActiveReset
        {
            get
            {
                return ResetTimeUtc.HasValue && ResetTimeUtc.Value.Year > 1971;
            }
        }

        public TimeSpan? GetRemainingTime(DateTime utcNow)
        {
            if (!HasActiveReset) return null;
            TimeSpan diff = ResetTimeUtc.Value - utcNow;
            if (diff.TotalSeconds < 0) return TimeSpan.Zero;
            return diff;
        }
    }

    public class QuotaGroup
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public List<QuotaBucket> Buckets { get; set; }

        public QuotaGroup()
        {
            Buckets = new List<QuotaBucket>();
        }

        public string ShortTag
        {
            get
            {
                if (string.IsNullOrEmpty(Name)) return "MOD";
                string lower = Name.ToLowerInvariant();
                if (lower.Contains("gemini")) return "GEM";
                if (lower.Contains("claude") || lower.Contains("gpt")) return "CLD";
                string trimmed = Name.Trim();
                return trimmed.Length <= 3 ? trimmed.ToUpperInvariant() : trimmed.Substring(0, 3).ToUpperInvariant();
            }
        }

        public QuotaBucket GetBucket(string window)
        {
            for (int i = 0; i < Buckets.Count; i++)
            {
                if (string.Equals(Buckets[i].Window, window, StringComparison.OrdinalIgnoreCase))
                {
                    return Buckets[i];
                }
            }
            return null;
        }
    }

    public class UsageSnapshot
    {
        public DateTime FetchedAtUtc { get; set; }
        public string OverallDescription { get; set; }
        public List<QuotaGroup> Groups { get; set; }

        public UsageSnapshot()
        {
            Groups = new List<QuotaGroup>();
        }

        public QuotaGroup FindPrimaryGroup(string preferredKey)
        {
            if (Groups.Count == 0) return null;
            if (!string.IsNullOrEmpty(preferredKey))
            {
                for (int i = 0; i < Groups.Count; i++)
                {
                    if (Groups[i].Name != null &&
                        Groups[i].Name.IndexOf(preferredKey, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return Groups[i];
                    }
                }
            }
            return Groups[0];
        }
    }

    public class HistoryPoint
    {
        public string TimestampUtc { get; set; }
        public Dictionary<string, double> Fractions { get; set; }

        public HistoryPoint()
        {
            Fractions = new Dictionary<string, double>();
        }
    }

    public class AppConfig
    {
        public string AgyPath { get; set; }
        public int PollIntervalMinutes { get; set; }
        public string Theme { get; set; } // "dark" or "light"
        public double Opacity { get; set; }
        public bool MiniMode { get; set; }
        public string DisplayMode { get; set; } // "single_dual", "double_line", "mini"
        public string PrimaryGroup { get; set; }
        public bool EdgeAutoHide { get; set; }
        public bool PetEnabled { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool NotificationsEnabled { get; set; }
        public int LowQuotaThresholdPercent { get; set; }
        public double WindowLeft { get; set; }
        public double WindowTop { get; set; }
        public string DockedEdge { get; set; } // "", "Left", "Right", "Top"

        public AppConfig()
        {
            AgyPath = @"D:\Program Files\agy\agy.exe";
            PollIntervalMinutes = 5;
            Theme = "dark";
            Opacity = 0.96;
            MiniMode = false;
            DisplayMode = "double_line";
            PrimaryGroup = "Gemini";
            EdgeAutoHide = true;
            PetEnabled = true;
            AlwaysOnTop = true;
            NotificationsEnabled = true;
            LowQuotaThresholdPercent = 20;
            WindowLeft = -1;
            WindowTop = -1;
            DockedEdge = "";
        }
    }

    public static class StorageHelper
    {
        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();

        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(BaseDir, "data");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(BaseDir, "config.json"); }
        }

        public static string CachePath
        {
            get { return Path.Combine(DataDir, "latest.json"); }
        }

        public static string HistoryPath
        {
            get { return Path.Combine(DataDir, "history.json"); }
        }

        public static AppConfig LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                    AppConfig cfg = Serializer.Deserialize<AppConfig>(json);
                    if (cfg != null)
                    {
                        if (string.IsNullOrEmpty(cfg.AgyPath)) cfg.AgyPath = @"D:\Program Files\agy\agy.exe";
                        if (cfg.PollIntervalMinutes < 1) cfg.PollIntervalMinutes = 5;
                        if (cfg.Opacity < 0.2 || cfg.Opacity > 1.0) cfg.Opacity = 0.96;
                        if (string.IsNullOrEmpty(cfg.Theme)) cfg.Theme = "dark";
                        if (string.IsNullOrEmpty(cfg.DisplayMode))
                        {
                            cfg.DisplayMode = cfg.MiniMode ? "mini" : "double_line";
                        }
                        cfg.MiniMode = string.Equals(cfg.DisplayMode, "mini", StringComparison.OrdinalIgnoreCase);
                        if (string.IsNullOrEmpty(cfg.PrimaryGroup)) cfg.PrimaryGroup = "Gemini";
                        if (cfg.LowQuotaThresholdPercent < 5 || cfg.LowQuotaThresholdPercent > 80) cfg.LowQuotaThresholdPercent = 20;
                        return cfg;
                    }
                }
            }
            catch
            {
                // Fall back to defaults
            }
            AppConfig def = new AppConfig();
            SaveConfig(def);
            return def;
        }

        public static void SaveConfig(AppConfig cfg)
        {
            try
            {
                string json = PrettyJson(Serializer.Serialize(cfg));
                File.WriteAllText(ConfigPath, json, Encoding.UTF8);
            }
            catch
            {
                // Ignore IO error
            }
        }

        public static void SaveLatestRaw(string rawJson)
        {
            try
            {
                Dictionary<string, object> wrapper = new Dictionary<string, object>();
                wrapper["fetched_at_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                wrapper["raw"] = rawJson;
                File.WriteAllText(CachePath, Serializer.Serialize(wrapper), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static UsageSnapshot LoadCachedSnapshot()
        {
            try
            {
                if (!File.Exists(CachePath)) return null;
                string text = File.ReadAllText(CachePath, Encoding.UTF8);
                Dictionary<string, object> wrapper = Serializer.Deserialize<Dictionary<string, object>>(text);
                if (wrapper == null || !wrapper.ContainsKey("raw")) return null;
                string raw = Convert.ToString(wrapper["raw"]);
                DateTime fetchedUtc = DateTime.UtcNow;
                if (wrapper.ContainsKey("fetched_at_utc"))
                {
                    DateTime parsed;
                    if (DateTime.TryParse(Convert.ToString(wrapper["fetched_at_utc"]), CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
                    {
                        fetchedUtc = parsed;
                    }
                }
                UsageSnapshot snap = ParseAgyJson(raw, fetchedUtc);
                return snap;
            }
            catch
            {
                return null;
            }
        }

        public static List<HistoryPoint> LoadHistory()
        {
            try
            {
                if (!File.Exists(HistoryPath)) return new List<HistoryPoint>();
                string json = File.ReadAllText(HistoryPath, Encoding.UTF8);
                List<HistoryPoint> list = Serializer.Deserialize<List<HistoryPoint>>(json);
                return list ?? new List<HistoryPoint>();
            }
            catch
            {
                return new List<HistoryPoint>();
            }
        }

        public static List<HistoryPoint> AppendHistory(UsageSnapshot snapshot)
        {
            List<HistoryPoint> list = LoadHistory();
            if (snapshot == null) return list;

            HistoryPoint pt = new HistoryPoint();
            pt.TimestampUtc = snapshot.FetchedAtUtc.ToString("o", CultureInfo.InvariantCulture);
            for (int i = 0; i < snapshot.Groups.Count; i++)
            {
                QuotaGroup g = snapshot.Groups[i];
                for (int j = 0; j < g.Buckets.Count; j++)
                {
                    QuotaBucket b = g.Buckets[j];
                    if (!string.IsNullOrEmpty(b.Id))
                    {
                        pt.Fractions[b.Id] = b.RemainingFraction;
                    }
                }
            }
            list.Add(pt);

            // Keep last 48 hours or max 300 points
            DateTime cutoff = DateTime.UtcNow.AddHours(-48);
            List<HistoryPoint> trimmed = new List<HistoryPoint>();
            for (int i = 0; i < list.Count; i++)
            {
                DateTime ts;
                if (DateTime.TryParse(list[i].TimestampUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out ts))
                {
                    if (ts >= cutoff) trimmed.Add(list[i]);
                }
            }
            while (trimmed.Count > 300)
            {
                trimmed.RemoveAt(0);
            }

            try
            {
                File.WriteAllText(HistoryPath, Serializer.Serialize(trimmed), Encoding.UTF8);
            }
            catch
            {
            }
            return trimmed;
        }

        public static string ComputeBurnRateHint(List<HistoryPoint> history, string bucketId, double currentFraction)
        {
            if (history == null || history.Count < 2 || string.IsNullOrEmpty(bucketId)) return "";
            DateTime nowUtc = DateTime.UtcNow;
            DateTime windowStart = nowUtc.AddHours(-3);

            // Walk backward to find the earliest continuous point (before any reset jump) within 3h
            HistoryPoint anchor = null;
            DateTime anchorTime = nowUtc;
            double prevVal = currentFraction;

            for (int i = history.Count - 2; i >= 0; i--)
            {
                HistoryPoint p = history[i];
                if (p.Fractions == null || !p.Fractions.ContainsKey(bucketId)) continue;
                DateTime ts;
                if (!DateTime.TryParse(p.TimestampUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out ts)) continue;
                if (ts < windowStart) break;

                double val = p.Fractions[bucketId];
                // If quota jumped up significantly, a reset happened; stop looking further back
                if (val + 0.05 < prevVal) break;

                anchor = p;
                anchorTime = ts;
                prevVal = val;
            }

            if (anchor == null) return "";
            double hours = (nowUtc - anchorTime).TotalHours;
            if (hours < 0.05) return ""; // < 3 min

            double consumedPct = (anchor.Fractions[bucketId] - currentFraction) * 100.0;
            if (consumedPct <= 0.15)
            {
                return "近期平稳 · 几乎无消耗";
            }

            double ratePerHour = consumedPct / hours;
            double remainingPct = currentFraction * 100.0;
            if (ratePerHour > 0.1)
            {
                double estHours = remainingPct / ratePerHour;
                if (estHours > 24)
                {
                    return string.Format("速率 ~{0:F1}%/h · 余量充裕", ratePerHour);
                }
                int eh = (int)estHours;
                int em = (int)((estHours - eh) * 60);
                if (eh > 0)
                {
                    return string.Format("速率 ~{0:F1}%/h · 预计可用 {1}h{2:D2}m", ratePerHour, eh, em);
                }
                return string.Format("速率 ~{0:F1}%/h · 预计可用 {1}m", ratePerHour, Math.Max(1, em));
            }
            return "";
        }

        public static List<double> GetRecentSeries(List<HistoryPoint> history, string bucketId, int maxPoints)
        {
            List<double> result = new List<double>();
            if (history == null || string.IsNullOrEmpty(bucketId)) return result;
            for (int i = Math.Max(0, history.Count - maxPoints); i < history.Count; i++)
            {
                HistoryPoint p = history[i];
                if (p.Fractions != null && p.Fractions.ContainsKey(bucketId))
                {
                    result.Add(p.Fractions[bucketId]);
                }
            }
            return result;
        }

        public static UsageSnapshot ParseAgyJson(string rawOutput, DateTime fetchedAtUtc)
        {
            if (string.IsNullOrEmpty(rawOutput)) return null;

            // Find JSON object start in case any log lines precede it
            int start = rawOutput.IndexOf('{');
            int end = rawOutput.LastIndexOf('}');
            if (start < 0 || end <= start) return null;
            string json = rawOutput.Substring(start, end - start + 1);

            Dictionary<string, object> root = Serializer.Deserialize<Dictionary<string, object>>(json);
            if (root == null) return null;

            Dictionary<string, object> cmd = GetDict(root, "command");
            Dictionary<string, object> data = GetDict(cmd, "data");
            if (data == null) return null;

            UsageSnapshot snap = new UsageSnapshot();
            snap.FetchedAtUtc = fetchedAtUtc;
            snap.OverallDescription = GetString(data, "description");

            object groupsObj;
            if (data.TryGetValue("groups", out groupsObj))
            {
                System.Collections.IList groupArr = groupsObj as System.Collections.IList;
                if (groupArr != null)
                {
                    for (int i = 0; i < groupArr.Count; i++)
                    {
                        Dictionary<string, object> gd = groupArr[i] as Dictionary<string, object>;
                        if (gd == null) continue;
                        QuotaGroup grp = new QuotaGroup();
                        grp.Name = GetString(gd, "name");
                        grp.Description = GetString(gd, "description");

                        object bucketsObj;
                        if (gd.TryGetValue("buckets", out bucketsObj))
                        {
                            System.Collections.IList bucketArr = bucketsObj as System.Collections.IList;
                            if (bucketArr != null)
                            {
                                for (int j = 0; j < bucketArr.Count; j++)
                                {
                                    Dictionary<string, object> bd = bucketArr[j] as Dictionary<string, object>;
                                    if (bd == null) continue;
                                    QuotaBucket b = new QuotaBucket();
                                    b.Id = GetString(bd, "id");
                                    b.Name = GetString(bd, "name");
                                    b.Description = GetString(bd, "description");
                                    b.Window = GetString(bd, "window");
                                    b.RemainingFraction = GetDouble(bd, "remaining_fraction", 0.0);

                                    string resetStr = GetString(bd, "reset_time");
                                    DateTime dt;
                                    if (!string.IsNullOrEmpty(resetStr) &&
                                        DateTime.TryParse(resetStr, CultureInfo.InvariantCulture,
                                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dt))
                                    {
                                        b.ResetTimeUtc = dt;
                                    }
                                    grp.Buckets.Add(b);
                                }
                            }
                        }
                        snap.Groups.Add(grp);
                    }
                }
            }
            return snap;
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return null;
            object val;
            if (dict.TryGetValue(key, out val))
            {
                return val as Dictionary<string, object>;
            }
            return null;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return "";
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                return Convert.ToString(val, CultureInfo.InvariantCulture);
            }
            return "";
        }

        private static double GetDouble(Dictionary<string, object> dict, string key, double fallback)
        {
            if (dict == null) return fallback;
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                double d;
                if (double.TryParse(Convert.ToString(val, CultureInfo.InvariantCulture),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                {
                    return d;
                }
            }
            return fallback;
        }

        public static string FormatCountdownShort(TimeSpan? ts)
        {
            if (!ts.HasValue) return "满血";
            TimeSpan t = ts.Value;
            if (t.TotalSeconds <= 1) return "重置中";
            if (t.TotalDays >= 1)
            {
                return string.Format("{0}d {1:D2}h", (int)t.TotalDays, t.Hours);
            }
            if (t.TotalHours >= 1)
            {
                return string.Format("{0}h {1:D2}m", (int)t.TotalHours, t.Minutes);
            }
            return string.Format("{0}m {1:D2}s", t.Minutes, t.Seconds);
        }

        public static string FormatCountdownFull(TimeSpan? ts, DateTime? resetUtc)
        {
            if (!ts.HasValue) return "未消耗 · 满血待命";
            TimeSpan t = ts.Value;
            if (t.TotalSeconds <= 1) return "即将刷新...";
            if (t.TotalDays >= 1)
            {
                string localStr = resetUtc.HasValue
                    ? resetUtc.Value.ToLocalTime().ToString("MM/dd HH:mm")
                    : "";
                return string.Format("{0}天 {1}小时 后重置 ({2})", (int)t.TotalDays, t.Hours, localStr);
            }
            return string.Format("{0:D2}:{1:D2}:{2:D2} 后满血", (int)t.TotalHours, t.Minutes, t.Seconds);
        }

        public static string FormatRelativeAge(DateTime utcTime)
        {
            TimeSpan age = DateTime.UtcNow - utcTime;
            if (age.TotalSeconds < 20) return "刚刚更新";
            if (age.TotalMinutes < 1) return string.Format("{0} 秒前", (int)age.TotalSeconds);
            if (age.TotalHours < 1) return string.Format("{0} 分钟前", (int)age.TotalMinutes);
            if (age.TotalDays < 1) return string.Format("{0} 小时前", (int)age.TotalHours);
            return utcTime.ToLocalTime().ToString("MM/dd HH:mm");
        }

        private static string PrettyJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return json;
            StringBuilder sb = new StringBuilder();
            bool inString = false;
            bool escaped = false;
            int indent = 0;
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                    continue;
                }
                if (ch == '\\' && inString)
                {
                    sb.Append(ch);
                    escaped = true;
                    continue;
                }
                if (ch == '"')
                {
                    inString = !inString;
                    sb.Append(ch);
                    continue;
                }
                if (!inString)
                {
                    if (ch == '{' || ch == '[')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == '}' || ch == ']')
                    {
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                    }
                    else if (ch == ',')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == ':')
                    {
                        sb.Append(": ");
                    }
                    else if (!char.IsWhiteSpace(ch))
                    {
                        sb.Append(ch);
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }
    }
}
