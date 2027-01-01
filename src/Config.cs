using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace MiPurifierNext
{
    public sealed class AppConfig
    {
        private Dictionary<string, object> _root;
        private readonly Dictionary<string, string[]> _segCache = new Dictionary<string, string[]>(StringComparer.Ordinal);
        private readonly object _gate = new object();
        private DateTime _fileStampUtc = DateTime.MinValue;
        private DateTime _failedStampUtc = DateTime.MinValue;
        private bool _primaryValid = true;
        private bool _primaryUnreadable;
        public string FilePath { get; private set; }
        public string LoadWarning { get; private set; }

        public AppConfig(string path)
        {
            FilePath = path;
            string warning;
            _root = LoadInitial(out warning);
            LoadWarning = warning;
            _fileStampUtc = _primaryUnreadable ? DateTime.MinValue : GetFileStamp(path);
        }

        private static Dictionary<string, object> ParseRoot(string json)
        {
            object obj;
            try { obj = new JavaScriptSerializer().DeserializeObject(json); }
            catch { throw new FormatException("配置文件不是有效的 JSON。"); }
            Dictionary<string, object> root = obj as Dictionary<string, object>;
            if (root == null) throw new FormatException("配置根节点必须是 JSON 对象");
            return root;
        }

        private static string DescribeLoadError(Exception ex)
        {
            // 不透传解析器原文：错误信息可能带上 JSON 片段，写进日志/提示会泄露配置内容。
            if (ex is FormatException) return ex.Message;
            if (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
                return "文件暂时无法读取";
            return "配置文件不是有效的 JSON。";
        }

        private static DateTime GetFileStamp(string path)
        {
            try { return File.GetLastWriteTimeUtc(path); }
            catch { return DateTime.MinValue; }
        }

        private static bool IsTransientIoError(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException;
        }

        private Dictionary<string, object> LoadInitial(out string warning)
        {
            warning = null;
            Exception primaryError = null;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try { return ParseRoot(File.ReadAllText(FilePath, Encoding.UTF8)); }
                catch (Exception ex)
                {
                    primaryError = ex;
                    if (!IsTransientIoError(ex)) break;
                    if (attempt < 2) { try { System.Threading.Thread.Sleep(50); } catch { } }
                }
            }
            // IO/占用类失败不等于配置损坏：先标记「主文件未确认可用」，Save 拒绝覆盖，等 ReloadIfChanged 重读成功
            if (IsTransientIoError(primaryError) && !(primaryError is FileNotFoundException) && !(primaryError is DirectoryNotFoundException))
            {
                _primaryUnreadable = true;
                warning = "配置文件暂时无法读取（稍后自动重试）：" + DescribeLoadError(primaryError);
                return new Dictionary<string, object>();
            }
            _primaryValid = false;

            StringBuilder note = new StringBuilder("配置文件读取失败：" + DescribeLoadError(primaryError));
            string invalid = FilePath + ".invalid";
            if (File.Exists(FilePath))
            {
                try
                {
                    File.Copy(FilePath, invalid, true);
                    note.Append("；已备份为 " + Path.GetFileName(invalid));
                }
                catch { }
            }

            string backup = FilePath + ".bak";
            if (File.Exists(backup))
            {
                try
                {
                    Dictionary<string, object> restored = ParseRoot(File.ReadAllText(backup, Encoding.UTF8));
                    note.Append("；已使用备份 " + Path.GetFileName(backup));
                    warning = note.ToString();
                    return restored;
                }
                catch { note.Append("；备份也不可用"); }
            }
            else note.Append("；未找到备份，使用默认配置");

            if (!File.Exists(FilePath))
            {
                try
                {
                    File.WriteAllText(FilePath, "{}", new UTF8Encoding(true));
                    note.Append("；已创建空配置文件");
                }
                catch { }
            }
            warning = note.ToString();
            return new Dictionary<string, object>();
        }

        public bool ReloadIfChanged(out string error)
        {
            error = null;
            DateTime stamp = GetFileStamp(FilePath);
            lock (_gate)
            {
                if (stamp == _fileStampUtc) return false;
            }
            try
            {
                Dictionary<string, object> next = ParseRoot(File.ReadAllText(FilePath, Encoding.UTF8));
                lock (_gate)
                {
                    _root = next;
                    _primaryValid = true;
                    _primaryUnreadable = false;
                    _fileStampUtc = stamp;
                    _failedStampUtc = DateTime.MinValue;
                }
                return true;
            }
            catch (Exception ex)
            {
                bool firstTime;
                lock (_gate)
                {
                    firstTime = _failedStampUtc != stamp;
                    _failedStampUtc = stamp;
                }
                if (firstTime) error = "配置重新加载失败，继续使用当前配置：" + DescribeLoadError(ex);
                return false;
            }
        }

        private string[] GetSegments(string dottedPath)
        {
            lock (_gate)
            {
                string[] parts;
                if (_segCache.TryGetValue(dottedPath, out parts)) return parts;
                parts = dottedPath.Split('.');
                _segCache[dottedPath] = parts;
                return parts;
            }
        }

        public object Get(string dottedPath, object defaultValue)
        {
            lock (_gate)
            {
                string[] parts = GetSegments(dottedPath);
                object cur = _root;
                for (int i = 0; i < parts.Length; i++)
                {
                    Dictionary<string, object> dict = cur as Dictionary<string, object>;
                    object next;
                    if (dict == null || !dict.TryGetValue(parts[i], out next)) return defaultValue;
                    cur = next;
                }
                return cur == null ? defaultValue : cur;
            }
        }

        public string GetStr(string path, string def)
        {
            object v = Get(path, def);
            return v == null ? def : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public double GetNum(string path, double def)
        {
            object v = Get(path, def);
            if (v == null) return def;
            double d;
            if (!double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture),
                NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return def;
            if (double.IsNaN(d) || double.IsInfinity(d)) return def;
            return d;
        }

        public int GetInt(string path, int def)
        {
            double d = Math.Round(GetNum(path, def));
            if (double.IsNaN(d) || double.IsInfinity(d)) return def;
            if (d > int.MaxValue || d < int.MinValue) return def;
            return (int)d;
        }

        public bool GetBool(string path, bool def)
        {
            object v = Get(path, def);
            if (v is bool) return (bool)v;
            if (v == null) return def;
            string s = Convert.ToString(v, CultureInfo.InvariantCulture).Trim().ToLowerInvariant();
            if (s == "true" || s == "1" || s == "yes") return true;
            if (s == "false" || s == "0" || s == "no") return false;
            return def;
        }

        public string[] GetStrArray(string path)
        {
            object v = Get(path, null);
            if (v == null) return new string[0];
            string one = v as string;
            if (one != null) return new string[] { one };
            object[] arr = v as object[];
            if (arr == null) return new string[0];
            List<string> list = new List<string>();
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == null) continue;
                string s = Convert.ToString(arr[i], CultureInfo.InvariantCulture).Trim();
                if (s.Length > 0) list.Add(s);
            }
            return list.ToArray();
        }

        public void Set(string dottedPath, object value)
        {
            lock (_gate)
            {
                string[] parts = GetSegments(dottedPath);
                Dictionary<string, object> cur = _root;
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    object next;
                    if (!cur.TryGetValue(parts[i], out next) || !(next is Dictionary<string, object>))
                    {
                        next = new Dictionary<string, object>();
                        cur[parts[i]] = next;
                    }
                    cur = (Dictionary<string, object>)next;
                }
                cur[parts[parts.Length - 1]] = value;
            }
        }

        // 事务式提交：在配置副本上执行全部 Set，保存成功后替换内存配置；任何失败都保持原内存配置不变。
        public bool TryCommit(Action<AppConfig> apply, out string error)
        {
            error = null;
            if (apply == null) return true;
            lock (_gate)
            {
                if (_primaryUnreadable)
                {
                    error = "配置文件尚未成功读取，已拒绝覆盖。";
                    return false;
                }
                Dictionary<string, object> backup = _root;
                Dictionary<string, object> working;
                try
                {
                    working = ParseRoot(new JavaScriptSerializer().Serialize(_root));
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }
                _root = working;
                try
                {
                    apply(this);
                    Save();
                    return true;
                }
                catch (Exception ex)
                {
                    _root = backup;
                    error = ex.Message;
                    return false;
                }
            }
        }

        public void Save()
        {
            lock (_gate)
            {
                if (_primaryUnreadable)
                    throw new InvalidOperationException("配置文件尚未成功读取，已拒绝覆盖。");
                string json = new JavaScriptSerializer().Serialize(_root);
                string tmp = FilePath + ".tmp";
                try
                {
                    File.WriteAllText(tmp, json, new UTF8Encoding(true));
                    if (File.Exists(FilePath))
                    {
                        if (_primaryValid)
                        {
                            try { File.Replace(tmp, FilePath, FilePath + ".bak"); }
                            catch
                            {
                                if (!File.Exists(tmp)) throw;
                                File.Replace(tmp, FilePath, null);
                            }
                        }
                        else File.Replace(tmp, FilePath, null);
                    }
                    else File.Move(tmp, FilePath);
                    _primaryValid = true;
                    _fileStampUtc = GetFileStamp(FilePath);
                    _failedStampUtc = DateTime.MinValue;
                }
                finally
                {
                    try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                }
            }
        }

        public static string MaskToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return "(未填写)";
            if (token.Length < 8) return "(过短)";
            if (token.Length <= 32) return token.Substring(0, 4) + new string('*', 20) + token.Substring(token.Length - 4);
            return token.Substring(0, 4) + new string('*', 24) + token.Substring(token.Length - 4);
        }
    }
}
