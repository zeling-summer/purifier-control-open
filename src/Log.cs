using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace MiPurifierNext
{
    public static class AppLog
    {
        private static readonly object Gate = new object();
        private static string _dir;
        private static string _date;
        private static int _minRank = 20;
        private static int _keepDays = 14;
        private static bool _console;
        private static readonly Regex UserPathPattern = new Regex(@"(?i)[A-Z]:\\Users\\[^\\\s\r\n]+", RegexOptions.Compiled);
        private static readonly Regex TokenPattern = new Regex(@"\b[0-9a-fA-F]{32}\b", RegexOptions.Compiled);
        private static readonly Regex Ipv4Pattern = new Regex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b", RegexOptions.Compiled);
        private static readonly string UserProfilePath = SafeUserProfile();
        private static readonly string UserNameValue = SafeUserName();
        private static string _dataRoot;

        private static string SafeUserProfile()
        {
            try { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) ?? ""; } catch { return ""; }
        }

        private static string SafeUserName()
        {
            try { return Environment.UserName ?? ""; } catch { return ""; }
        }

        private static string ReplaceIgnoreCase(string text, string find, string replacement)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(find)) return text;
            return Regex.Replace(text, Regex.Escape(find), replacement, RegexOptions.IgnoreCase);
        }

        private static int Rank(string level)
        {
            switch ((level ?? "info").ToLowerInvariant())
            {
                case "debug": return 10;
                case "info": return 20;
                case "warn": return 30;
                case "error": return 40;
                default: return 20;
            }
        }

        public static void Init(string dir, string minLevel, int keepDays, bool console)
        {
            lock (Gate)
            {
                _dir = dir;
                try
                {
                    string trimmed = (dir ?? "").TrimEnd('\\', '/');
                    _dataRoot = trimmed.Length > 0 ? Path.GetDirectoryName(trimmed) : null;
                }
                catch { _dataRoot = null; }
                _minRank = Rank(minLevel);
                _keepDays = keepDays < 1 ? 14 : keepDays;
                _console = console;
                if (!Directory.Exists(_dir)) Directory.CreateDirectory(_dir);
                _date = DateTime.Now.ToString("yyyyMMdd");
                CleanupExpiredLocked();
            }
        }

        public static void SetMinLevel(string minLevel)
        {
            lock (Gate) { _minRank = Rank(minLevel); }
        }

        public static void SetKeepDays(int keepDays)
        {
            lock (Gate) { _keepDays = keepDays < 1 ? 14 : keepDays; }
        }

        internal static string Redact(string text)
        {
            if (string.IsNullOrEmpty(text)) return text ?? "";
            string redacted = UserPathPattern.Replace(text, "%USERPROFILE%");
            redacted = ReplaceIgnoreCase(redacted, UserProfilePath, "%USERPROFILE%");
            redacted = ReplaceIgnoreCase(redacted, _dataRoot, "%LOCALAPPDATA%\\PurifierControlOpen");
            if (!string.IsNullOrEmpty(UserNameValue))
                redacted = Regex.Replace(redacted,
                    @"(?i)(?<![A-Za-z0-9_])" + Regex.Escape(UserNameValue) + @"(?![A-Za-z0-9_])",
                    "[redacted-user]");
            redacted = TokenPattern.Replace(redacted, "[redacted-token]");
            redacted = Ipv4Pattern.Replace(redacted, "[redacted-ip]");
            return redacted;
        }

        public static void Write(string message, string level)
        {
            string lv = (level ?? "info").ToLowerInvariant();
            lock (Gate)
            {
                if (Rank(lv) < _minRank) return;
                if (_dir == null) return;
                string today = DateTime.Now.ToString("yyyyMMdd");
                if (today != _date)
                {
                    _date = today;
                    CleanupExpiredLocked();
                }
                string line = string.Format(CultureInfo.InvariantCulture,
                    "{0} [{1,-5}] {2}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    lv.ToUpperInvariant(), Redact(message));
                try
                {
                    File.AppendAllText(Path.Combine(_dir, "purifier-" + today + ".log"),
                        line + "\r\n", new UTF8Encoding(false));
                }
                catch { }
                if (_console)
                {
                    try { Console.WriteLine(line); } catch { }
                }
            }
        }

        public static void Info(string message) { Write(message, "info"); }
        public static void Warn(string message) { Write(message, "warn"); }
        public static void Error(string message) { Write(message, "error"); }
        public static void Debug(string message) { Write(message, "debug"); }

        private static readonly Dictionary<string, double> ThrottleLast = new Dictionary<string, double>(StringComparer.Ordinal);

        // 同一 key 在 windowSec 内只写一条，避免 1 秒级路径（界面刷新、传感器探测）出错时把日志刷爆。
        public static void WarnThrottled(string key, string message, int windowSec)
        {
            if (ThrottleAllowed(key, windowSec)) Write(message, "warn");
        }

        public static void ErrorThrottled(string key, string message, int windowSec)
        {
            if (ThrottleAllowed(key, windowSec)) Write(message, "error");
        }

        public static void DebugThrottled(string key, string message, int windowSec)
        {
            if (ThrottleAllowed(key, windowSec)) Write(message, "debug");
        }

        private static bool ThrottleAllowed(string key, int windowSec)
        {
            string k = key ?? "";
            double now = PolicyEngine.MonotonicSec();
            lock (Gate)
            {
                double last;
                if (ThrottleLast.TryGetValue(k, out last) && (now - last) < Math.Max(0, windowSec)) return false;
                ThrottleLast[k] = now;
                return true;
            }
        }

        public static string CurrentPath
        {
            get
            {
                lock (Gate)
                {
                    if (_dir == null) return null;
                    return Path.Combine(_dir, "purifier-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                }
            }
        }

        public static string[] ListFiles()
        {
            lock (Gate)
            {
                if (_dir == null || !Directory.Exists(_dir)) return new string[0];
                List<string> list = new List<string>();
                string[] files = Directory.GetFiles(_dir);
                for (int i = 0; i < files.Length; i++)
                {
                    string ext = Path.GetExtension(files[i]).ToLowerInvariant();
                    if (ext == ".log" || ext == ".txt") list.Add(files[i]);
                }
                return list.ToArray();
            }
        }

        public static int ClearAll()
        {
            lock (Gate)
            {
                string[] files = ListFiles();
                int removed = 0;
                for (int i = 0; i < files.Length; i++)
                {
                    try { File.Delete(files[i]); removed++; } catch { }
                }
                return removed;
            }
        }

        private static void CleanupExpiredLocked()
        {
            try
            {
                DateTime limit = DateTime.Now.AddDays(-1 * _keepDays);
                string[] files = Directory.GetFiles(_dir, "*.log");
                for (int i = 0; i < files.Length; i++)
                {
                    if (File.GetLastWriteTime(files[i]) < limit) File.Delete(files[i]);
                }
            }
            catch { }
        }
    }
}
