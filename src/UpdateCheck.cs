using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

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
        // GitHub 的 releases/latest 会 302 到 /releases/tag/<tag>；只读 Location 头，不下载页面，也不占用 API 额度。
        public const string ReleasesLatestUrl = "https://github.com/zeling-summer/purifier-control-open/releases/latest";
        public const string ReleasesTagPrefix = "https://github.com/zeling-summer/purifier-control-open/releases/tag/";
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
                // 必须在 WebRequest.Create 之前设置：Create 时就会按当时的协议创建 ServicePoint。
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(ReleasesLatestUrl);
                request.Method = "GET";
                request.UserAgent = "PurifierControlOpen/" + (currentVersion ?? "");
                request.AllowAutoRedirect = false;
                request.ReadWriteTimeout = TimeoutMs;
                request.KeepAlive = false;
                IAsyncResult asyncResult = request.BeginGetResponse(delegate(IAsyncResult ar)
                {
                    UpdateInfo info;
                    try
                    {
                        using (HttpWebResponse response = (HttpWebResponse)request.EndGetResponse(ar))
                        {
                            info = ParseLatestRelease(response.Headers["Location"], currentVersion);
                        }
                    }
                    catch (WebException ex)
                    {
                        HttpWebResponse redirect = ex.Response as HttpWebResponse;
                        if (redirect != null && (redirect.StatusCode == HttpStatusCode.Found || redirect.StatusCode == HttpStatusCode.MovedPermanently))
                            info = ParseLatestRelease(redirect.Headers["Location"], currentVersion);
                        else
                            info = UpdateInfo.Fail(ex.Status.ToString());
                    }
                    catch (Exception ex)
                    {
                        info = UpdateInfo.Fail(ex.Message);
                    }
                    Deliver(done, info);
                }, null);
                // BeginGetResponse 不看 HttpWebRequest.Timeout：用线程池等待注册做 8 秒硬超时，到时未完成就中断请求。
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
                try { done(info); }
                catch (Exception ex) { AppLog.WarnThrottled("update-deliver", "更新检查回调异常：" + ex.Message, 300); }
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

        // 输入是 releases/latest 的 Location 头：必须是本仓库 /releases/tag/<版本> 地址。
        public static UpdateInfo ParseLatestRelease(string location, string currentVersion)
        {
            if (string.IsNullOrEmpty(location)) return UpdateInfo.Fail("missing release location");
            if (!location.StartsWith(ReleasesTagPrefix, StringComparison.OrdinalIgnoreCase)) return UpdateInfo.Fail("unexpected release location");
            string tag = location.Substring(ReleasesTagPrefix.Length).TrimEnd('/');
            int cut = tag.IndexOfAny(new char[] { '?', '#' });
            if (cut >= 0) tag = tag.Substring(0, cut);
            if (ParseVersion(tag) == null) return UpdateInfo.Fail("invalid release tag");
            return new UpdateInfo
            {
                Ok = true,
                UpdateAvailable = IsNewerVersion(tag, currentVersion),
                LatestVersion = NormalizeVersion(tag),
                ReleaseUrl = location,
                Error = ""
            };
        }
    }
}
