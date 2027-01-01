using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace MiPurifierNext
{
    public sealed class XiaomiQrLogin : IDisposable
    {
        private const string LoginUrl = "https://account.xiaomi.com/longPolling/loginUrl?sid=mijia";
        private const int AuthResponseLimit = 1000000;
        private const int QrImageLimit = 2000000;
        private const int DefaultTimeoutSeconds = 180;
        private const int MaxTimeoutSeconds = 600;
        private const int PollSliceMs = 12000;
        private const int MaxRedirects = 8;

        private readonly IXiaomiHttpTransport _transport;
        private readonly bool _ownsTransport;
        private readonly Func<long> _nowSeconds;
        private XiaomiQrChallenge _challenge;
        private bool _disposed;

        public XiaomiQrLogin()
            : this(new HttpWebRequestTransport(true), delegate { return UnixSecondsNow(); }, true)
        {
        }

        internal XiaomiQrLogin(IXiaomiHttpTransport transport, Func<long> nowSeconds)
            : this(transport, nowSeconds, false)
        {
        }

        private XiaomiQrLogin(IXiaomiHttpTransport transport, Func<long> nowSeconds, bool ownsTransport)
        {
            if (transport == null) throw new ArgumentNullException("transport");
            _transport = transport;
            _nowSeconds = nowSeconds ?? delegate { return UnixSecondsNow(); };
            _ownsTransport = ownsTransport;
        }

        public XiaomiQrChallenge Start()
        {
            return Start(CancellationToken.None);
        }

        public XiaomiQrChallenge Start(CancellationToken cancellationToken)
        {
            EnsureUsable();
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            if (_challenge != null) throw new InvalidOperationException("请为每次扫码创建新的登录会话。");
            long now = _nowSeconds();
            string deviceId = XiaomiCloudProtocol.NewDeviceId();
            string userAgent = XiaomiCloudProtocol.BuildUserAgent(deviceId);
            _transport.SetCookie("account.xiaomi.com", "deviceId", deviceId);

            XiaomiHttpResponse response = GetFollowingRedirects(LoginUrl, userAgent, 35000, AuthResponseLimit, cancellationToken);
            if (response.StatusCode != 200)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Network, "无法获取扫码登录入口，请稍后重试。");
            Dictionary<string, object> data = XiaomiJson.ParseObject(response.Text);
            EnsureLoginAllowed(data);

            string qrRaw = XiaomiJson.String(data, "qr");
            string pollingRaw = XiaomiJson.String(data, "lp");
            if (qrRaw.Length == 0 || pollingRaw.Length == 0)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "登录入口响应不完整，请稍后重试。");
            Uri qrUri = XiaomiCloudUrlPolicy.RequireAllowed(qrRaw);
            Uri pollingUri = XiaomiCloudUrlPolicy.RequireAllowed(pollingRaw);

            XiaomiHttpResponse image = GetFollowingRedirects(qrUri.AbsoluteUri, userAgent, 35000, QrImageLimit, cancellationToken);
            if (image.StatusCode != 200 || image.Body == null || image.Body.Length == 0)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Network, "二维码加载失败，请检查网络后重试。");
            string mime = (image.ContentType ?? "").Split(';')[0].Trim().ToLowerInvariant();
            if (mime != "image/png" && mime != "image/jpeg" && mime != "image/gif" && mime != "image/webp")
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "二维码图片格式无法识别。");

            long serverTimeout = XiaomiJson.Long(data, "timeout", DefaultTimeoutSeconds);
            if (serverTimeout <= 0) serverTimeout = DefaultTimeoutSeconds;
            if (serverTimeout > MaxTimeoutSeconds) serverTimeout = MaxTimeoutSeconds;
            long expiresAt = now + serverTimeout;
            if (now >= expiresAt)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Timeout, "二维码已过期，请刷新后重试。");
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);

            _challenge = new XiaomiQrChallenge(deviceId, image.Body, image.ContentType, expiresAt, pollingUri.AbsoluteUri);
            return _challenge;
        }

        public XiaomiQrPollResult PollOnce(XiaomiQrChallenge challenge, CancellationToken cancellationToken)
        {
            EnsureUsable();
            if (challenge == null || !ReferenceEquals(challenge, _challenge))
                throw new ArgumentException("扫码登录会话不匹配", "challenge");
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            long now = _nowSeconds();
            if (now >= challenge.ExpiresAtUnix) return XiaomiQrPollResult.Expired();

            long remainingMs = (challenge.ExpiresAtUnix - now) * 1000L;
            int timeoutMs = (int)Math.Min(PollSliceMs, Math.Max(1000L, remainingMs));
            string userAgent = XiaomiCloudProtocol.BuildUserAgent(challenge.DeviceId);
            XiaomiHttpResponse response;
            try
            {
                response = GetFollowingRedirects(challenge.PollingUrl, userAgent, timeoutMs, AuthResponseLimit, cancellationToken);
            }
            catch (XiaomiCloudException ex)
            {
                if (ex.Kind == XiaomiCloudErrorKind.Timeout)
                    return _nowSeconds() >= challenge.ExpiresAtUnix ? XiaomiQrPollResult.Expired() : XiaomiQrPollResult.Pending();
                throw;
            }
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            now = _nowSeconds();
            if (now >= challenge.ExpiresAtUnix) return XiaomiQrPollResult.Expired();
            if (response.StatusCode != 200)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Network,
                    "扫码确认请求失败（HTTP " + response.StatusCode.ToString(CultureInfo.InvariantCulture) + "），请检查网络后重试。");

            Dictionary<string, object> data = XiaomiJson.ParseObject(response.Text);
            EnsureLoginAllowed(data);
            string locationRaw = XiaomiJson.String(data, "location");
            if (locationRaw.Length == 0) return XiaomiQrPollResult.Pending();

            string security = XiaomiJson.String(data, "ssecurity");
            string userId = XiaomiJson.String(data, "userId");
            string cUserId = XiaomiJson.String(data, "cUserId");
            string nonceText = XiaomiJson.String(data, "nonce");
            long nonceValue;
            if (security.Length == 0 || userId.Length == 0 || cUserId.Length == 0 ||
                nonceText.Length == 0 || !long.TryParse(nonceText, NumberStyles.Integer, CultureInfo.InvariantCulture, out nonceValue))
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "登录响应不完整，请重新扫码。");
            if (!IsDigitsOnly(userId) || !XiaomiImportValidation.IsCookieValue(cUserId) || !IsBase64Value(security))
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "登录响应内容无效，请重新扫码。");

            Uri location = XiaomiCloudUrlPolicy.RequireAllowed(locationRaw);
            location = AppendQuery(location, "clientSign", XiaomiCloudProtocol.StsClientSign(nonceText, security));
            location = AppendQuery(location, "_userIdNeedEncrypt", "true");

            XiaomiHttpRequest stsRequest = NewGetRequest(location.AbsoluteUri, userAgent, 30000, AuthResponseLimit);
            XiaomiHttpResponse stsResponse = _transport.Send(stsRequest, cancellationToken);
            if (stsResponse.StatusCode != 200 && stsResponse.StatusCode != 302)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange,
                    "登录会话交换失败（HTTP " + stsResponse.StatusCode.ToString(CultureInfo.InvariantCulture) + "），请检查网络后重试。");

            string primary = null;
            string fallback = null;
            for (int i = 0; i < stsResponse.Cookies.Count; i++)
            {
                KeyValuePair<string, string> cookie = stsResponse.Cookies[i];
                if (string.IsNullOrEmpty(cookie.Value)) continue;
                if (cookie.Key == "mijia_serviceToken") primary = cookie.Value;
                if (cookie.Key == "serviceToken") fallback = cookie.Value;
            }
            string serviceToken = primary ?? fallback;
            if (serviceToken == null || !XiaomiImportValidation.IsCookieValue(serviceToken))
            {
                ThrowStsEnvelopeError(stsResponse);
                throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录服务未返回有效会话，请重新扫码。");
            }

            XiaomiCloudSession session = new XiaomiCloudSession(userId, security, serviceToken, cUserId, challenge.DeviceId);
            if (!session.IsValid)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.SessionExchange, "登录会话不完整，请重新扫码。");
            return XiaomiQrPollResult.Success(session);
        }

        private static void ThrowStsEnvelopeError(XiaomiHttpResponse response)
        {
            if (response.StatusCode != 200 || response.Body == null || response.Body.Length == 0) return;
            string body = response.Text.Trim();
            if (!body.StartsWith("{", StringComparison.Ordinal) && !body.StartsWith("&&&START&&&", StringComparison.Ordinal)) return;
            try
            {
                Dictionary<string, object> data = XiaomiJson.ParseObject(body);
                long code = XiaomiJson.Long(data, "code", 0);
                if (code != 0)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.LoginRejected, "登录会话交换被拒绝，请稍后重试。");
            }
            catch (XiaomiCloudException) { throw; }
            catch { }
        }

        private XiaomiHttpResponse GetFollowingRedirects(string initialUrl, string userAgent, int timeoutMs, int maxBytes, CancellationToken cancellationToken)
        {
            Uri current = XiaomiCloudUrlPolicy.RequireAllowed(initialUrl);
            for (int redirect = 0; redirect <= MaxRedirects; redirect++)
            {
                XiaomiHttpRequest request = NewGetRequest(current.AbsoluteUri, userAgent, timeoutMs, maxBytes);
                XiaomiHttpResponse response = _transport.Send(request, cancellationToken);
                string locationValue;
                if (IsRedirect(response.StatusCode) && response.Headers.TryGetValue("Location", out locationValue) && !string.IsNullOrWhiteSpace(locationValue))
                {
                    if (redirect == MaxRedirects)
                        throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务重定向次数过多。");
                    Uri next = new Uri(current, locationValue.Trim());
                    if (!XiaomiCloudUrlPolicy.IsAllowed(next))
                        throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务重定向地址无效。");
                    current = next;
                    continue;
                }
                return response;
            }
            throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务重定向次数过多。");
        }

        private static XiaomiHttpRequest NewGetRequest(string url, string userAgent, int timeoutMs, int maxBytes)
        {
            XiaomiHttpRequest request = new XiaomiHttpRequest();
            request.Method = "GET";
            request.Url = url;
            request.UserAgent = userAgent;
            request.TimeoutMs = timeoutMs;
            request.MaxResponseBytes = maxBytes;
            return request;
        }

        private static void EnsureLoginAllowed(Dictionary<string, object> data)
        {
            if (data.ContainsKey("securityStatus"))
            {
                long securityStatus;
                if (!XiaomiJson.TryLong(data, "securityStatus", out securityStatus))
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "登录响应格式无法识别。");
                if (securityStatus != 0)
                    throw new XiaomiCloudException(XiaomiCloudErrorKind.VerificationRequired, "小米账号要求额外验证，请在手机上完成后重新扫码。");
            }
            long code;
            if (!data.ContainsKey("code") || !XiaomiJson.TryLong(data, "code", out code))
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "登录响应格式无法识别。");
            if (code != 0)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.LoginRejected, "小米账号暂未接受登录请求，请稍后重试。");
        }

        private static Uri AppendQuery(Uri uri, string name, string value)
        {
            UriBuilder builder = new UriBuilder(uri);
            string query = builder.Query ?? "";
            if (query.StartsWith("?", StringComparison.Ordinal)) query = query.Substring(1);
            string pair = Uri.EscapeDataString(name) + "=" + Uri.EscapeDataString(value ?? "");
            builder.Query = query.Length == 0 ? pair : query + "&" + pair;
            return builder.Uri;
        }

        private static bool IsRedirect(int status)
        {
            return status == 301 || status == 302 || status == 303 || status == 307 || status == 308;
        }

        private static bool IsDigitsOnly(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
                if (text[i] < '0' || text[i] > '9') return false;
            return true;
        }

        private static bool IsBase64Value(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            try { return Convert.FromBase64String(value.Trim()).Length > 0; }
            catch (FormatException) { return false; }
        }

        private static long UnixSecondsNow()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        private void EnsureUsable()
        {
            if (_disposed) throw new ObjectDisposedException("XiaomiQrLogin");
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_challenge != null && _challenge.QrImageBytes != null)
                Array.Clear(_challenge.QrImageBytes, 0, _challenge.QrImageBytes.Length);
            _challenge = null;
            if (_ownsTransport) _transport.Dispose();
        }
    }
}