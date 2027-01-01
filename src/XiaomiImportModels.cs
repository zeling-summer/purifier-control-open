using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace MiPurifierNext
{
    public enum XiaomiCloudErrorKind
    {
        Network = 1,
        Timeout = 2,
        Protocol = 3,
        LoginRejected = 4,
        VerificationRequired = 5,
        SessionExchange = 6,
        PermissionDenied = 7,
        CloudUnavailable = 8
    }

    public sealed class XiaomiCloudException : Exception
    {
        public XiaomiCloudErrorKind Kind { get; private set; }

        public XiaomiCloudException(XiaomiCloudErrorKind kind, string message)
            : base(message)
        {
            Kind = kind;
        }

        public XiaomiCloudException(XiaomiCloudErrorKind kind, string message, Exception inner)
            : base(message, inner)
        {
            Kind = kind;
        }
    }

    public sealed class XiaomiCloudSession : IDisposable
    {
        public string UserId { get; private set; }
        public string CUserId { get; private set; }
        public string Security { get; private set; }
        public string ServiceToken { get; private set; }
        public string DeviceId { get; private set; }

        public XiaomiCloudSession(string userId, string security, string serviceToken, string cUserId, string deviceId)
        {
            UserId = userId ?? "";
            Security = security ?? "";
            ServiceToken = serviceToken ?? "";
            CUserId = cUserId ?? "";
            DeviceId = deviceId ?? "";
        }

        public bool IsValid
        {
            get
            {
                return UserId.Length > 0 && CUserId.Length > 0 && Security.Length > 0 &&
                    ServiceToken.Length > 0 && DeviceId.Length > 0;
            }
        }

        public void Clear()
        {
            UserId = "";
            CUserId = "";
            Security = "";
            ServiceToken = "";
            DeviceId = "";
        }

        public void Dispose()
        {
            Clear();
        }

        public override string ToString()
        {
            return "XiaomiCloudSession(redacted)";
        }
    }

    public sealed class XiaomiQrChallenge
    {
        public string DeviceId { get; private set; }
        public byte[] QrImageBytes { get; private set; }
        public string QrContentType { get; private set; }
        public long ExpiresAtUnix { get; private set; }
        internal string PollingUrl { get; private set; }

        internal XiaomiQrChallenge(string deviceId, byte[] qrImageBytes, string qrContentType, long expiresAtUnix, string pollingUrl)
        {
            DeviceId = deviceId ?? "";
            QrImageBytes = qrImageBytes ?? new byte[0];
            QrContentType = qrContentType ?? "";
            ExpiresAtUnix = expiresAtUnix;
            PollingUrl = pollingUrl ?? "";
        }
    }

    public enum XiaomiQrPollState
    {
        Pending = 0,
        Success = 1,
        Expired = 2
    }

    public sealed class XiaomiQrPollResult
    {
        public XiaomiQrPollState State { get; private set; }
        public XiaomiCloudSession Session { get; private set; }

        private XiaomiQrPollResult(XiaomiQrPollState state, XiaomiCloudSession session)
        {
            State = state;
            Session = session;
        }

        public static XiaomiQrPollResult Pending() { return new XiaomiQrPollResult(XiaomiQrPollState.Pending, null); }
        public static XiaomiQrPollResult Expired() { return new XiaomiQrPollResult(XiaomiQrPollState.Expired, null); }
        public static XiaomiQrPollResult Success(XiaomiCloudSession session) { return new XiaomiQrPollResult(XiaomiQrPollState.Success, session); }
    }

    public sealed class XiaomiImportDevice
    {
        public string Name { get; private set; }
        public string Model { get; private set; }
        public string Address { get; private set; }
        public string Token { get; private set; }
        public bool IsOnline { get; private set; }
        public string HomeName { get; private set; }

        internal XiaomiImportDevice(string name, string model, string address, string token, bool isOnline, string homeName)
        {
            Name = name ?? "";
            Model = model ?? "";
            Address = address ?? "";
            Token = token ?? "";
            IsOnline = isOnline;
            HomeName = homeName ?? "";
        }

        public bool HasValidConnectionInfo
        {
            get { return DeviceConnection.IsValidIPv4(Address) && DeviceConnection.IsValidToken(Token); }
        }

        public override string ToString()
        {
            return Name + " · " + Model;
        }
    }

    internal static class XiaomiImportValidation
    {
        public static bool IsCookieValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c < 33 || c > 126 || c == '"' || c == ',' || c == ';' || c == '\\') return false;
            }
            return true;
        }
    }

    internal static class XiaomiCloudUrlPolicy
    {
        public static bool IsAllowed(Uri uri)
        {
            if (uri == null || !uri.IsAbsoluteUri) return false;
            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
            if (uri.Port != 443) return false;
            if (!string.IsNullOrEmpty(uri.UserInfo)) return false;
            string host = uri.Host ?? "";
            if (host.Length == 0 || host.EndsWith(".", StringComparison.Ordinal)) return false;
            return IsHostOrSubdomain(host, "xiaomi.com") ||
                IsHostOrSubdomain(host, "mi.com") ||
                IsHostOrSubdomain(host, "mijia.tech");
        }

        public static Uri RequireAllowed(string raw)
        {
            Uri uri;
            if (string.IsNullOrWhiteSpace(raw) || !Uri.TryCreate(raw.Trim(), UriKind.Absolute, out uri) || !IsAllowed(uri))
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务登录地址无效。");
            return uri;
        }

        private static bool IsHostOrSubdomain(string host, string suffix)
        {
            return string.Equals(host, suffix, StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase);
        }
    }

    internal sealed class XiaomiHttpRequest
    {
        public string Method { get; set; }
        public string Url { get; set; }
        public string Body { get; set; }
        public string ContentType { get; set; }
        public string UserAgent { get; set; }
        public int TimeoutMs { get; set; }
        public int MaxResponseBytes { get; set; }
        public Dictionary<string, string> Headers { get; private set; }

        public XiaomiHttpRequest()
        {
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    internal sealed class XiaomiHttpResponse
    {
        public int StatusCode { get; set; }
        public string ContentType { get; set; }
        public byte[] Body { get; set; }
        public Dictionary<string, string> Headers { get; private set; }
        public List<KeyValuePair<string, string>> Cookies { get; private set; }

        public XiaomiHttpResponse()
        {
            Body = new byte[0];
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Cookies = new List<KeyValuePair<string, string>>();
        }

        public string Text
        {
            get { return Body == null ? "" : Encoding.UTF8.GetString(Body); }
        }
    }

    internal interface IXiaomiHttpTransport : IDisposable
    {
        XiaomiHttpResponse Send(XiaomiHttpRequest request, CancellationToken cancellationToken);
        void SetCookie(string host, string name, string value);
    }

    internal static class XiaomiJson
    {
        public static Dictionary<string, object> ParseObject(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务响应为空。");
            string raw = text.Trim();
            if (raw.StartsWith("&&&START&&&", StringComparison.Ordinal)) raw = raw.Substring("&&&START&&&".Length).Trim();
            try
            {
                Dictionary<string, object> data = new JavaScriptSerializer().DeserializeObject(raw) as Dictionary<string, object>;
                if (data == null) throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务响应格式无法识别。");
                return data;
            }
            catch (XiaomiCloudException) { throw; }
            catch (Exception ex) { throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务响应格式无法识别。", ex); }
        }

        public static string String(Dictionary<string, object> data, string key)
        {
            object value;
            if (data == null || !data.TryGetValue(key, out value) || value == null) return "";
            string text = value as string;
            if (text != null) return text;
            if (value is int || value is long || value is decimal || value is double) return Convert.ToString(value, CultureInfo.InvariantCulture);
            if (value is bool) return ((bool)value) ? "true" : "false";
            return "";
        }

        public static bool TryLong(Dictionary<string, object> data, string key, out long parsed)
        {
            parsed = 0;
            object value;
            if (data == null || !data.TryGetValue(key, out value) || value == null) return false;
            if (value is long) { parsed = (long)value; return true; }
            if (value is int) { parsed = (int)value; return true; }
            if (value is decimal)
            {
                decimal number = (decimal)value;
                if (decimal.Truncate(number) != number || number < long.MinValue || number > long.MaxValue) return false;
                parsed = (long)number;
                return true;
            }
            if (value is double)
            {
                double number = (double)value;
                if (double.IsNaN(number) || double.IsInfinity(number) || Math.Truncate(number) != number ||
                    number < long.MinValue || number > long.MaxValue) return false;
                parsed = (long)number;
                return true;
            }
            string text = value as string;
            return text != null && long.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed);
        }

        public static long Long(Dictionary<string, object> data, string key, long fallback)
        {
            long parsed;
            return TryLong(data, key, out parsed) ? parsed : fallback;
        }

        public static bool Bool(Dictionary<string, object> data, string key, bool fallback)
        {
            object value;
            if (data == null || !data.TryGetValue(key, out value) || value == null) return fallback;
            if (value is bool) return (bool)value;
            if (value is int) return (int)value != 0;
            if (value is long) return (long)value != 0;
            string text = value as string;
            if (text != null)
            {
                if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) || text == "1") return true;
                if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) || text == "0") return false;
            }
            return fallback;
        }

        public static object[] Array(Dictionary<string, object> data, string key)
        {
            object value;
            if (data == null || !data.TryGetValue(key, out value) || value == null) return new object[0];
            object[] array = value as object[];
            if (array == null) throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务响应列表格式无法识别。");
            return array;
        }

        public static string Id(object value)
        {
            if (value == null) return "";
            string text = value as string;
            if (text != null) return text.Trim();
            if (value is int || value is long || value is decimal) return Convert.ToString(value, CultureInfo.InvariantCulture);
            return "";
        }
    }
}