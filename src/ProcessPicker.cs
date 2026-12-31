using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace MiPurifierNext.Ui
{
    public sealed class UiProcessEntry
    {
        public string Name;
        public long WorkingSet64;

        public string ExeName
        {
            get { return (Name ?? "") + ".exe"; }
        }
    }

    public static class UiProcessPicker
    {
        // 一次性快照运行中的进程；读取失败的单个进程跳过。
        public static List<UiProcessEntry> Snapshot()
        {
            List<UiProcessEntry> raw = new List<UiProcessEntry>();
            try
            {
                Process[] procs = Process.GetProcesses();
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        string name = procs[i].ProcessName;
                        if (string.IsNullOrEmpty(name)) continue;
                        long workingSet = procs[i].WorkingSet64;
                        raw.Add(new UiProcessEntry { Name = name, WorkingSet64 = workingSet });
                    }
                    catch { }
                    finally
                    {
                        try { procs[i].Dispose(); } catch { }
                    }
                }
            }
            catch { }
            return raw;
        }

        // 按进程名忽略大小写合并求和内存；排除名单中已有进程；内存降序、同值按名称升序。
        public static List<UiProcessEntry> Build(IList<UiProcessEntry> raw, IList<string> existingNames)
        {
            Dictionary<string, UiProcessEntry> map = new Dictionary<string, UiProcessEntry>(StringComparer.OrdinalIgnoreCase);
            if (raw != null)
            {
                for (int i = 0; i < raw.Count; i++)
                {
                    UiProcessEntry item = raw[i];
                    if (item == null) continue;
                    string name = (item.Name ?? "").Trim();
                    if (name.Length == 0) continue;
                    if (GameRuleCodec.GetProcessValidationError(name, null) != null) continue;
                    UiProcessEntry existing;
                    if (map.TryGetValue(name, out existing)) existing.WorkingSet64 += item.WorkingSet64;
                    else map[name] = new UiProcessEntry { Name = name, WorkingSet64 = item.WorkingSet64 };
                }
            }
            HashSet<string> excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (existingNames != null)
            {
                for (int i = 0; i < existingNames.Count; i++)
                {
                    if (!string.IsNullOrEmpty(existingNames[i])) excluded.Add(GameRuleCodec.ProcessIdentity(existingNames[i]));
                }
            }
            List<UiProcessEntry> list = new List<UiProcessEntry>();
            foreach (UiProcessEntry entry in map.Values)
            {
                if (excluded.Contains(GameRuleCodec.ProcessIdentity(entry.Name))) continue;
                list.Add(entry);
            }
            list.Sort(delegate(UiProcessEntry a, UiProcessEntry b)
            {
                int byMemory = b.WorkingSet64.CompareTo(a.WorkingSet64);
                if (byMemory != 0) return byMemory;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        public static List<UiProcessEntry> Filter(IList<UiProcessEntry> entries, string query)
        {
            List<UiProcessEntry> result = new List<UiProcessEntry>();
            if (entries == null) return result;
            string q = (query ?? "").Trim();
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] == null) continue;
                if (q.Length == 0 ||
                    entries[i].Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    entries[i].ExeName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) result.Add(entries[i]);
            }
            return result;
        }

        public static string FormatMemory(long bytes)
        {
            if (bytes < 0) bytes = 0;
            const long Gib = 1024L * 1024L * 1024L;
            const long Mib = 1024L * 1024L;
            if (bytes >= Gib) return (bytes / (double)Gib).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
            if (bytes >= Mib) return (bytes / (double)Mib).ToString("0", CultureInfo.InvariantCulture) + " MB";
            return (bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
        }
    }
}