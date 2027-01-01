using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace MiPurifierNext
{
    public sealed class XiaomiCloudDirectory : IDisposable
    {
        private const string ApiBase = "https://core.api.mijia.tech/app";
        private const int RequestTimeoutMs = 35000;
        private const int ResponseLimit = 4 * 1024 * 1024;
        private const int DevicePageLimit = 200;
        private const int MaxDevicePages = 20;
        private const int MaxNameLength = 80;
        private const int MaxHomeNameLength = 60;

        private readonly IXiaomiHttpTransport _transport;
        private readonly bool _ownsTransport;
        private bool _disposed;

        public XiaomiCloudDirectory()
            : this(new HttpWebRequestTransport(false), true)
        {
        }

        internal XiaomiCloudDirectory(IXiaomiHttpTransport transport)
            : this(transport, false)
        {
        }

        private XiaomiCloudDirectory(IXiaomiHttpTransport transport, bool ownsTransport)
        {
            if (transport == null) throw new ArgumentNullException("transport");
            _transport = transport;
            _ownsTransport = ownsTransport;
        }

        public static bool IsPurifierModel(string model)
        {
            if (string.IsNullOrWhiteSpace(model)) return false;
            string lower = model.Trim().ToLowerInvariant();
            if (lower.IndexOf("waterpuri", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("waterpurifier", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("carairpuri", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("f_washer", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("fruit_vegetable", StringComparison.Ordinal) >= 0)
                return false;
            if (lower.IndexOf("airpurifier", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("air_purifier", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("air-purifier", StringComparison.Ordinal) >= 0)
                return true;
            return lower.StartsWith("airp.", StringComparison.Ordinal) ||
                lower.EndsWith(".airp", StringComparison.Ordinal) ||
                lower.IndexOf(".airp.", StringComparison.Ordinal) >= 0;
        }

        public List<XiaomiImportDevice> LoadPurifiers(XiaomiCloudSession session)
        {
            return LoadPurifiers(session, CancellationToken.None);
        }

        public List<XiaomiImportDevice> LoadPurifiers(XiaomiCloudSession session, CancellationToken cancellationToken)
        {
            EnsureUsable();
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            ValidateSession(session);
            List<HomeRef> homes = LoadOwnHomes(session, cancellationToken);
            List<XiaomiImportDevice> devices = new List<XiaomiImportDevice>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int homeIndex = 0; homeIndex < homes.Count; homeIndex++)
            {
                HomeRef home = homes[homeIndex];
                string cursor = "";
                HashSet<string> seenCursors = new HashSet<string>(StringComparer.Ordinal);
                for (int page = 0; page < MaxDevicePages; page++)
                {
                    if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["home_owner"] = home.OwnerId;
                    payload["home_id"] = home.Id;
                    payload["limit"] = DevicePageLimit;
                    payload["get_split_device"] = true;
                    payload["support_smart_home"] = true;
                    payload["get_cariot_device"] = true;
                    payload["get_third_device"] = true;
                    if (cursor.Length > 0) payload["start_did"] = cursor;

                    Dictionary<string, object> result = RequireObject(SendSigned(session, "/v2/home/home_device_list", payload, cancellationToken));
                    object[] rows = XiaomiJson.Array(result, "device_info");
                    bool more = XiaomiJson.Bool(result, "has_more", false);
                    if (rows.Length > DevicePageLimit || (more && rows.Length == 0))
                        throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "设备列表分页响应异常，请重新扫码。");

                    for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
                    {
                        Dictionary<string, object> row = rows[rowIndex] as Dictionary<string, object>;
                        if (row == null) continue;
                        string model = CleanText(XiaomiJson.String(row, "model"), MaxNameLength);
                        if (!IsPurifierModel(model)) continue;
                        string name = CleanText(XiaomiJson.String(row, "name"), MaxNameLength);
                        if (name.Length == 0) name = "未命名净化器";
                        string did = XiaomiJson.Id(row.ContainsKey("did") ? row["did"] : null);
                        string address = CleanText(XiaomiJson.String(row, "localip"), 64);
                        string token = CleanToken(XiaomiJson.String(row, "token"));
                        bool online = XiaomiJson.Bool(row, "isOnline", false);
                        string key = did.Length > 0 ? did : home.IdText + "|" + name + "|" + model + "|" + address;
                        if (!seen.Add(key)) continue;
                        devices.Add(new XiaomiImportDevice(name, model, address, token, online, home.Name));
                    }

                    if (!more) break;
                    string next = XiaomiJson.Id(result.ContainsKey("max_did") ? result["max_did"] : null);
                    if (next.Length == 0 || next.Length > 256 || !seenCursors.Add(next))
                        throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "设备列表分页未继续，请重新扫码。");
                    cursor = next;
                    if (page == MaxDevicePages - 1)
                        throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "设备列表超过分页上限，请稍后重试。");
                }
            }

            devices.Sort(delegate(XiaomiImportDevice a, XiaomiImportDevice b)
            {
                if (a.IsOnline != b.IsOnline) return a.IsOnline ? -1 : 1;
                int cmp = string.Compare(a.HomeName, b.HomeName, StringComparison.CurrentCultureIgnoreCase);
                if (cmp != 0) return cmp;
                cmp = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                if (cmp != 0) return cmp;
                return string.Compare(a.Model, b.Model, StringComparison.OrdinalIgnoreCase);
            });
            return devices;
        }

        private List<HomeRef> LoadOwnHomes(XiaomiCloudSession session, CancellationToken cancellationToken)
        {
            Dictionary<string, object> mergedPayload = new Dictionary<string, object>();
            mergedPayload["fg"] = true;
            mergedPayload["fetch_share"] = false;
            mergedPayload["fetch_share_dev"] = false;
            mergedPayload["limit"] = 300;
            mergedPayload["app_ver"] = 12;
            mergedPayload["fetch_cariot"] = true;
            mergedPayload["plat_form"] = 0;
            Dictionary<string, object> result;
            try
            {
                result = RequireObject(SendSigned(session, "/v2/homeroom/gethome_merged", mergedPayload, cancellationToken));
            }
            catch (XiaomiCloudException ex)
            {
                if (ex.Kind != XiaomiCloudErrorKind.CloudUnavailable && ex.Kind != XiaomiCloudErrorKind.Protocol) throw;
                Dictionary<string, object> legacyPayload = new Dictionary<string, object>();
                legacyPayload["fg"] = true;
                legacyPayload["fetch_share"] = false;
                legacyPayload["fetch_share_dev"] = false;
                legacyPayload["limit"] = 300;
                legacyPayload["app_ver"] = 7;
                result = RequireObject(SendSigned(session, "/v2/homeroom/gethome", legacyPayload, cancellationToken));
            }

            object[] homelist = XiaomiJson.Array(result, "homelist");
            List<HomeRef> homes = new List<HomeRef>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < homelist.Length; i++)
            {
                Dictionary<string, object> raw = homelist[i] as Dictionary<string, object>;
                if (raw == null) continue;
                string idText = XiaomiJson.Id(raw.ContainsKey("id") ? raw["id"] : null);
                string ownerText = XiaomiJson.Id(raw.ContainsKey("uid") ? raw["uid"] : null);
                long homeId;
                long ownerId;
                if (!long.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out homeId) || homeId <= 0 ||
                    !long.TryParse(ownerText, NumberStyles.Integer, CultureInfo.InvariantCulture, out ownerId) || ownerId <= 0)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "家庭列表信息不完整，请重新扫码。");
                if (!string.Equals(ownerText, session.UserId, StringComparison.Ordinal)) continue;
                if (!seen.Add(idText)) continue;
                string homeName = CleanText(XiaomiJson.String(raw, "name"), MaxHomeNameLength);
                if (homeName.Length == 0) homeName = "未命名家庭";
                homes.Add(new HomeRef(homeId, idText, ownerId, homeName));
            }
            return homes;
        }

        private object SendSigned(XiaomiCloudSession session, string path, Dictionary<string, object> payload, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            string json = new JavaScriptSerializer().Serialize(payload);
            string nonce = XiaomiCloudProtocol.CreateNonce(DateTime.UtcNow);
            byte[] key = null;
            try
            {
                Dictionary<string, string> fields = XiaomiCloudProtocol.BuildRequestFields("POST", path, json, session.Security, nonce, true, out key);
                string form = EncodeForm(fields);
                XiaomiHttpRequest request = new XiaomiHttpRequest();
                request.Method = "POST";
                request.Url = ApiBase + path;
                request.Body = form;
                request.ContentType = "application/x-www-form-urlencoded";
                request.UserAgent = XiaomiCloudProtocol.BuildUserAgent(session.DeviceId);
                request.TimeoutMs = RequestTimeoutMs;
                request.MaxResponseBytes = ResponseLimit;
                request.Headers["Cookie"] = BuildCookieHeader(session);
                request.Headers["MIOT-ENCRYPT-ALGORITHM"] = "ENCRYPT-RC4";
                request.Headers["x-xiaomi-protocal-flag-cli"] = "PROTOCAL-HTTP2";

                XiaomiHttpResponse response = _transport.Send(request, cancellationToken);
                if (response.StatusCode == 401)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话已失效，请重新扫码。");
                if (response.StatusCode == 403)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.PermissionDenied, "小米服务拒绝访问，请检查账号权限后重试。");
                if (response.StatusCode == 426)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话已失效，请重新扫码。");
                if (response.StatusCode != 200)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.CloudUnavailable,
                        "小米服务暂时不可用（HTTP " + response.StatusCode.ToString(CultureInfo.InvariantCulture) + "）。");

                string responseText = response.Text.Trim();
                if (responseText.Length == 0)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务返回内容为空，请重试。");
                string jsonText = responseText.StartsWith("{", StringComparison.Ordinal)
                    ? responseText
                    : XiaomiCloudProtocol.DecodeResponse(key, responseText);
                Dictionary<string, object> envelope = XiaomiJson.ParseObject(jsonText);
                if (!envelope.ContainsKey("code"))
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务响应格式无法识别。");
                long code = XiaomiJson.Long(envelope, "code", -1);
                if (code == 3)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话已失效，请重新扫码。");
                if (code != 0)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.CloudUnavailable,
                        "小米服务拒绝了请求（代码 " + code.ToString(CultureInfo.InvariantCulture) + "）。");
                object result;
                if (!envelope.TryGetValue("result", out result))
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务响应缺少结果，请重试。");
                return result;
            }
            catch (XiaomiCloudException) { throw; }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米设备列表响应无法识别，请重试。", ex);
            }
            finally
            {
                if (key != null) Array.Clear(key, 0, key.Length);
            }
        }

        private static string EncodeForm(Dictionary<string, string> fields)
        {
            SortedDictionary<string, string> sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in fields) sorted[pair.Key] = pair.Value;
            StringBuilder sb = new StringBuilder();
            bool first = true;
            foreach (KeyValuePair<string, string> pair in sorted)
            {
                if (!first) sb.Append('&');
                first = false;
                sb.Append(WebUtility.UrlEncode(pair.Key)).Append('=').Append(WebUtility.UrlEncode(pair.Value ?? ""));
            }
            return sb.ToString();
        }

        private static string BuildCookieHeader(XiaomiCloudSession session)
        {
            return "userId=" + session.UserId +
                "; cUserId=" + session.CUserId +
                "; serviceToken=" + session.ServiceToken +
                "; yetAnotherServiceToken=" + session.ServiceToken +
                "; locale=zh_CN; timezone=GMT%2B08%3A00; is_daylight=0; dst_offset=0; channel=MI_APP_STORE; deviceId=" + session.DeviceId +
                "; PassportDeviceId=" + session.DeviceId;
        }

        private static Dictionary<string, object> RequireObject(object result)
        {
            Dictionary<string, object> data = result as Dictionary<string, object>;
            if (data == null) throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务响应格式无法识别。");
            return data;
        }

        private static string CleanToken(string value)
        {
            string text = (value ?? "").Trim().ToLowerInvariant();
            return text.Length <= 128 ? text : "";
        }

        private static string CleanText(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return "";
            StringBuilder sb = new StringBuilder(Math.Min(value.Length, maxLength));
            bool lastSpace = false;
            for (int i = 0; i < value.Length && sb.Length < maxLength; i++)
            {
                char c = value[i];
                if (char.IsControl(c) || char.IsWhiteSpace(c))
                {
                    if (!lastSpace && sb.Length > 0) sb.Append(' ');
                    lastSpace = true;
                }
                else
                {
                    sb.Append(c);
                    lastSpace = false;
                }
            }
            return sb.ToString().Trim();
        }

        private static void ValidateSession(XiaomiCloudSession session)
        {
            if (session == null || !session.IsValid)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话不完整，请重新扫码。");
            bool digits = session.UserId.Length > 0;
            for (int i = 0; i < session.UserId.Length; i++)
                if (session.UserId[i] < '0' || session.UserId[i] > '9') digits = false;
            if (!digits || !XiaomiImportValidation.IsCookieValue(session.CUserId) || !XiaomiImportValidation.IsCookieValue(session.ServiceToken) ||
                !XiaomiImportValidation.IsCookieValue(session.DeviceId) || session.DeviceId.Length != 32)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话数据无效，请重新扫码。");
            try { if (Convert.FromBase64String(session.Security).Length == 0) throw new FormatException(); }
            catch (FormatException) { throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话数据无效，请重新扫码。"); }
        }

        private void EnsureUsable()
        {
            if (_disposed) throw new ObjectDisposedException("XiaomiCloudDirectory");
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_ownsTransport) _transport.Dispose();
        }

        private sealed class HomeRef
        {
            public long Id { get; private set; }
            public string IdText { get; private set; }
            public long OwnerId { get; private set; }
            public string Name { get; private set; }

            public HomeRef(long id, string idText, long ownerId, string name)
            {
                Id = id; IdText = idText; OwnerId = ownerId; Name = name;
            }
        }
    }
}