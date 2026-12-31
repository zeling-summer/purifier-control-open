using System;
using System.Collections.Generic;
using System.Globalization;

namespace MiPurifierNext
{
    public sealed class GameRule
    {
        public string ProcessName;
        public string DisplayName;
        public bool Enabled = true;
        public int Level = GameRuleCodec.DefaultLevel;

        public GameRule Clone()
        {
            return new GameRule
            {
                ProcessName = ProcessName,
                DisplayName = DisplayName,
                Enabled = Enabled,
                Level = Level
            };
        }

        public string EffectiveDisplayName
        {
            get
            {
                string value = GameRuleCodec.NormalizeDisplayName(DisplayName);
                return value.Length > 0 ? value : GameRuleCodec.DefaultDisplayName(ProcessName);
            }
        }
    }

    public static class GameRuleCodec
    {
        public const int MinLevel = 0;
        public const int MaxLevel = 17;
        public const int DefaultLevel = 4;
        public const int MaxProcessLength = 64;
        public const int MaxDisplayNameLength = 40;
        private static readonly char[] InvalidProcessChars = new char[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

        public static string NormalizeProcessName(string value)
        {
            return (value ?? "").Trim();
        }

        public static string NormalizeDisplayName(string value)
        {
            return (value ?? "").Trim();
        }

        public static string StripExe(string process)
        {
            string value = NormalizeProcessName(process);
            if (value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(0, value.Length - 4);
            return value;
        }

        public static string ProcessIdentity(string process)
        {
            return StripExe(process).ToLowerInvariant();
        }

        public static string DefaultDisplayName(string process)
        {
            string value = StripExe(process);
            return value.Length > 0 ? value : NormalizeProcessName(process);
        }

        public static string GetProcessValidationError(string value, IList<string> existing)
        {
            string v = NormalizeProcessName(value);
            if (v.Length == 0 || StripExe(v).Length == 0) return "请输入进程名";
            if (v.Length > MaxProcessLength) return "进程名不能超过 64 个字符";
            if (v.IndexOfAny(InvalidProcessChars) >= 0) return "进程名不能包含 \\ / : * ? \" < > |";
            for (int i = 0; i < v.Length; i++)
                if (char.IsControl(v[i])) return "进程名不能包含控制字符";
            if (existing != null)
            {
                string key = ProcessIdentity(v);
                for (int i = 0; i < existing.Count; i++)
                {
                    if (ProcessIdentity(existing[i]) == key) return "该进程已在名单中";
                }
            }
            return null;
        }

        public static string GetDisplayNameValidationError(string value)
        {
            string v = NormalizeDisplayName(value);
            if (v.Length == 0) return null;
            if (v.Length > MaxDisplayNameLength) return "显示名称不能超过 40 个字符";
            for (int i = 0; i < v.Length; i++)
                if (char.IsControl(v[i])) return "显示名称不能包含控制字符";
            return null;
        }

        public static int ClampLevel(int level)
        {
            if (level < MinLevel) return MinLevel;
            if (level > MaxLevel) return MaxLevel;
            return level;
        }

        public static GameRule CreateRule(string process, string displayName, bool enabled, int level)
        {
            string processName = NormalizeProcessName(process);
            string display = NormalizeDisplayName(displayName);
            if (display.Length == 0 || GetDisplayNameValidationError(display) != null)
                display = DefaultDisplayName(processName);
            return new GameRule
            {
                ProcessName = processName,
                DisplayName = display,
                Enabled = enabled,
                Level = ClampLevel(level)
            };
        }

        public static bool NoFocusWhileGameRunning(AppConfig cfg)
        {
            return cfg == null ? true : cfg.GetBool("games.noFocusWhileGameRunning", true);
        }

        public static int ResolveHotLevel(GameRule activeRule, bool inCooldown, int lastGameLevel, int fallbackLevel)
        {
            if (activeRule != null) return ClampLevel(activeRule.Level);
            if (inCooldown && lastGameLevel >= MinLevel && lastGameLevel <= MaxLevel) return lastGameLevel;
            return fallbackLevel;
        }

        public static List<GameRule> Load(AppConfig cfg)
        {
            List<GameRule> rules = new List<GameRule>();
            if (cfg == null) return rules;
            object raw = cfg.Get("games.rules", null);
            object[] array = raw as object[];
            if (array != null)
            {
                Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < array.Length; i++)
                {
                    Dictionary<string, object> item = array[i] as Dictionary<string, object>;
                    if (item == null) continue;
                    string process = NormalizeProcessName(ReadString(item, "process", null));
                    if (GetProcessValidationError(process, null) != null) continue;
                    string key = ProcessIdentity(process);
                    if (key.Length == 0 || seen.ContainsKey(key)) continue;
                    string display = NormalizeDisplayName(ReadString(item, "displayName", ""));
                    if (display.Length == 0 || GetDisplayNameValidationError(display) != null)
                        display = DefaultDisplayName(process);
                    bool enabled = ReadBool(item, "enabled", true);
                    int level = ClampLevel(ReadInt(item, "level", DefaultLevel));
                    seen[key] = true;
                    rules.Add(new GameRule { ProcessName = process, DisplayName = display, Enabled = enabled, Level = level });
                }
                return rules;
            }

            string[] legacy = cfg.GetStrArray("games.processes");
            Dictionary<string, bool> legacySeen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < legacy.Length; i++)
            {
                string process = NormalizeProcessName(legacy[i]);
                if (GetProcessValidationError(process, null) != null) continue;
                string key = ProcessIdentity(process);
                if (key.Length == 0 || legacySeen.ContainsKey(key)) continue;
                legacySeen[key] = true;
                rules.Add(new GameRule
                {
                    ProcessName = process,
                    DisplayName = DefaultDisplayName(process),
                    Enabled = true,
                    Level = DefaultLevel
                });
            }
            return rules;
        }

        public static bool SaveTransactional(AppConfig cfg, IList<GameRule> rules, out string error)
        {
            return SaveTransactionalInternal(cfg, rules, null, out error);
        }

        public static bool SaveTransactional(AppConfig cfg, IList<GameRule> rules, bool noFocus, out string error)
        {
            return SaveTransactionalInternal(cfg, rules, (bool?)noFocus, out error);
        }

        private static bool SaveTransactionalInternal(AppConfig cfg, IList<GameRule> rules, bool? noFocus, out string error)
        {
            if (cfg == null)
            {
                error = "配置不可用";
                return false;
            }
            object oldRules = cfg.Get("games.rules", null);
            object oldProcesses = cfg.Get("games.processes", null);
            object oldNoFocus = noFocus.HasValue ? cfg.Get("games.noFocusWhileGameRunning", null) : null;
            try
            {
                WriteRules(cfg, rules);
                if (noFocus.HasValue) cfg.Set("games.noFocusWhileGameRunning", noFocus.Value);
                cfg.Save();
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                cfg.Set("games.rules", oldRules);
                cfg.Set("games.processes", oldProcesses);
                if (noFocus.HasValue) cfg.Set("games.noFocusWhileGameRunning", oldNoFocus);
                error = ex.Message;
                return false;
            }
        }

        private static void WriteRules(AppConfig cfg, IList<GameRule> rules)
        {
            List<object> serialized = new List<object>();
            List<string> enabledProcesses = new List<string>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            if (rules != null)
            {
                for (int i = 0; i < rules.Count; i++)
                {
                    GameRule rule = rules[i];
                    if (rule == null) continue;
                    string process = NormalizeProcessName(rule.ProcessName);
                    if (GetProcessValidationError(process, null) != null) continue;
                    string key = ProcessIdentity(process);
                    if (key.Length == 0 || seen.ContainsKey(key)) continue;
                    seen[key] = true;
                    string display = NormalizeDisplayName(rule.DisplayName);
                    if (display.Length == 0 || GetDisplayNameValidationError(display) != null)
                        display = DefaultDisplayName(process);
                    Dictionary<string, object> item = new Dictionary<string, object>();
                    item["process"] = process;
                    item["displayName"] = display;
                    item["enabled"] = rule.Enabled;
                    item["level"] = ClampLevel(rule.Level);
                    serialized.Add(item);
                    if (rule.Enabled) enabledProcesses.Add(process);
                }
            }
            cfg.Set("games.rules", serialized.ToArray());
            cfg.Set("games.processes", enabledProcesses.ToArray());
        }

        private static string ReadString(Dictionary<string, object> item, string key, string defaultValue)
        {
            object value;
            if (item == null || !item.TryGetValue(key, out value) || value == null) return defaultValue;
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static bool ReadBool(Dictionary<string, object> item, string key, bool defaultValue)
        {
            object value;
            if (item == null || !item.TryGetValue(key, out value) || value == null) return defaultValue;
            if (value is bool) return (bool)value;
            string text = Convert.ToString(value, CultureInfo.InvariantCulture).Trim().ToLowerInvariant();
            if (text == "true" || text == "1" || text == "yes") return true;
            if (text == "false" || text == "0" || text == "no") return false;
            try { return Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0; }
            catch { return defaultValue; }
        }

        private static int ReadInt(Dictionary<string, object> item, string key, int defaultValue)
        {
            object value;
            if (item == null || !item.TryGetValue(key, out value) || value == null) return defaultValue;
            try { return Convert.ToInt32(value, CultureInfo.InvariantCulture); }
            catch { return defaultValue; }
        }
    }
}