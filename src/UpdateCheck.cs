using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace MiPurifierNext
{
    internal sealed class UpdateInfo
    {
        public bool Ok;
        public bool UpdateAvailable;
        public string LatestVersion;
        public string ReleaseUrl;
        public string Error;

        public static UpdateInfo Fail(string error)
        {
            return new UpdateInfo { Ok = false, Error = error ?? "" };
        }
    }

    internal static class UpdateCheck
    {
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/zeling-summer/purifier-control-open/releases/latest";
        public const int TimeoutMs = 8000;

        // 仅供测试替换；为 null 时走真实请求。
        internal static Action<string, Action<UpdateInfo>> AsyncCheckHook { get; set; }

        // 一次性的异步 GET：BeginGetResponse 走 I/O 完成回调，不占线程、不阻塞 UI。
        public static void CheckAsync(string currentVersion, Action<UpdateInfo> done)
        {
            Action<string, Action<UpdateInfo>> hook = AsyncCheckHook;
            if (hook != null)
            {
                hook(currentVersion, done);
                return;
            }
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
                request.Method = "GET";
                request.UserAgent = "PurifierControlOpen/" + (currentVersion ?? "");
                request.Accept = "application/vnd.github+json";
                request.ReadWriteTimeout = TimeoutMs;
                request.KeepAlive = false;
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
                IAsyncResult asyncResult = request.BeginGetResponse(delegate(IAsyncResult ar)
                {
                    UpdateInfo info;
                    try
                    {
                        using (WebResponse response = request.EndGetResponse(ar))
                        using (Stream stream = response.GetResponseStream())
                        using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            info = ParseLatestRelease(reader.ReadToEnd(), currentVersion);
                        }
                    }
                    catch (WebException ex)
                    {
                        info = UpdateInfo.Fail(ex.Status.ToString());
                    }
                    catch (Exception ex)
                    {
                        info = UpdateInfo.Fail(ex.Message);
                    }
                    Deliver(done, info);
                }, null);
                // BeginGetResponse 不看 HttpWebRequest.Timeout：用线程池等待注册做 8 秒硬超时，超时即 Abort。
                ThreadPool.RegisterWaitForSingleObject(asyncResult.AsyncWaitHandle, delegate
                {
                    if (!asyncResult.IsCompleted) { try { request.Abort(); } catch { } }
                }, null, TimeoutMs, true);
            }
            catch (Exception ex)
            {
                Deliver(done, UpdateInfo.Fail(ex.Message));
            }
        }

        private static void Deliver(Action<UpdateInfo> done, UpdateInfo info)
        {
            if (done != null)
            {
                try { done(info); } catch { }
            }
        }

        // 版本号解析：去前导 v，取 major.minor.patch（缺省补 0，忽略 -/+ 后缀）；无效返回 null。
        public static Version ParseVersion(string text)
        {
            if (text == null) return null;
            string s = text.Trim();
            if (s.Length > 0 && (s[0] == 'v' || s[0] == 'V')) s = s.Substring(1);
            int cut = s.IndexOfAny(new char[] { '-', '+' });
            if (cut >= 0) s = s.Substring(0, cut);
            if (s.Length == 0) return null;
            string[] parts = s.Split('.');
            if (parts.Length == 0 || parts.Length > 3) return null;
            int[] values = new int[] { 0, 0, 0 };
            for (int i = 0; i < parts.Length; i++)
            {
                int value;
                if (parts[i].Length == 0 || !int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out value)) return null;
                values[i] = value;
            }
            return new Version(values[0], values[1], values[2]);
        }

        public static string NormalizeVersion(string text)
        {
            Version value = ParseVersion(text);
            if (value == null) return text ?? "";
            return value.Major.ToString(CultureInfo.InvariantCulture) + "." +
                   value.Minor.ToString(CultureInfo.InvariantCulture) + "." +
                   value.Build.ToString(CultureInfo.InvariantCulture);
        }

        public static bool IsNewerVersion(string latestTag, string currentVersion)
        {
            Version latest = ParseVersion(latestTag);
            Version current = ParseVersion(currentVersion);
            if (latest == null || current == null) return false;
            return latest.CompareTo(current) > 0;
        }

        public static UpdateInfo ParseLatestRelease(string json, string currentVersion)
        {
            try
            {
                Dictionary<string, object> map = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
                if (map == null) return UpdateInfo.Fail("response is not a JSON object");
                object tagValue;
                if (!map.TryGetValue("tag_name", out tagValue)) return UpdateInfo.Fail("missing tag_name");
                string tag = Convert.ToString(tagValue, CultureInfo.InvariantCulture) ?? "";
                if (ParseVersion(tag) == null) return UpdateInfo.Fail("invalid tag_name");
                object urlValue;
                if (!map.TryGetValue("html_url", out urlValue)) return UpdateInfo.Fail("missing html_url");
                string url = Convert.ToString(urlValue, CultureInfo.InvariantCulture) ?? "";
                if (!url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)) return UpdateInfo.Fail("invalid html_url");
                return new UpdateInfo
                {
                    Ok = true,
                    UpdateAvailable = IsNewerVersion(tag, currentVersion),
                    LatestVersion = NormalizeVersion(tag),
                    ReleaseUrl = url,
                    Error = ""
                };
            }
            catch (Exception ex)
            {
                return UpdateInfo.Fail(ex.Message);
            }
        }
    }
}
