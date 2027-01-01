using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace MiPurifierNext
{
    internal sealed class HttpWebRequestTransport : IXiaomiHttpTransport
    {
        private readonly object _activeLock = new object();
        private readonly List<HttpWebRequest> _active = new List<HttpWebRequest>();
        private CookieContainer _cookies;
        private readonly bool _useCookieJar;
        private bool _disposed;

        public HttpWebRequestTransport(bool useCookieJar)
        {
            _useCookieJar = useCookieJar;
            _cookies = useCookieJar ? new CookieContainer() : null;
            EnforceTls12();
        }

        public void SetCookie(string host, string name, string value)
        {
            if (!_useCookieJar || _cookies == null) return;
            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(name)) return;
            Cookie cookie = new Cookie(name, value ?? "", "/", host);
            cookie.Secure = true;
            _cookies.Add(cookie);
        }

        public XiaomiHttpResponse Send(XiaomiHttpRequest request, CancellationToken cancellationToken)
        {
            if (_disposed) throw new ObjectDisposedException("HttpWebRequestTransport");
            if (request == null) throw new ArgumentNullException("request");
            Uri uri = XiaomiCloudUrlPolicy.RequireAllowed(request.Url);
            if (request.Method != "GET" && request.Method != "POST") throw new ArgumentException("只支持 GET/POST", "request");
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
            EnforceTls12();

            HttpWebRequest web = (HttpWebRequest)WebRequest.Create(uri);
            web.Method = request.Method;
            web.UserAgent = request.UserAgent ?? "";
            web.Timeout = request.TimeoutMs > 0 ? request.TimeoutMs : 35000;
            web.ReadWriteTimeout = request.TimeoutMs > 0 ? request.TimeoutMs : 35000;
            web.AllowAutoRedirect = false;
            web.AutomaticDecompression = DecompressionMethods.None;
            web.KeepAlive = true;
            if (_useCookieJar) web.CookieContainer = _cookies;
            foreach (KeyValuePair<string, string> pair in request.Headers)
            {
                if (string.Equals(pair.Key, "Cookie", StringComparison.OrdinalIgnoreCase) && _useCookieJar) continue;
                web.Headers[pair.Key] = pair.Value ?? "";
            }

            lock (_activeLock)
            {
                if (_disposed) throw new ObjectDisposedException("HttpWebRequestTransport");
                _active.Add(web);
            }
            try
            {
                using (cancellationToken.Register(delegate { try { web.Abort(); } catch { } }))
                {
                    try
                    {
                        if (request.Method == "POST")
                        {
                            byte[] body = Encoding.UTF8.GetBytes(request.Body ?? "");
                            try
                            {
                                web.ContentType = string.IsNullOrEmpty(request.ContentType) ? "application/x-www-form-urlencoded" : request.ContentType;
                                web.ContentLength = body.Length;
                                using (Stream stream = web.GetRequestStream()) stream.Write(body, 0, body.Length);
                            }
                            finally { Array.Clear(body, 0, body.Length); }
                        }
                        using (HttpWebResponse response = (HttpWebResponse)web.GetResponse())
                            return ReadResponse(response, request.MaxResponseBytes);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (XiaomiCloudException) { throw; }
                    catch (WebException ex)
                    {
                        if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                        HttpWebResponse errorResponse = ex.Response as HttpWebResponse;
                        if (errorResponse != null)
                        {
                            using (errorResponse) return ReadResponse(errorResponse, request.MaxResponseBytes);
                        }
                        if (ex.Status == WebExceptionStatus.Timeout)
                            throw new XiaomiCloudException(XiaomiCloudErrorKind.Timeout, "连接小米服务超时，请检查网络后重试。", ex);
                        throw new XiaomiCloudException(XiaomiCloudErrorKind.Network, "无法连接小米服务，请检查网络后重试。", ex);
                    }
                    catch (Exception ex)
                    {
                        if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                        throw new XiaomiCloudException(XiaomiCloudErrorKind.Network, "无法连接小米服务，请检查网络后重试。", ex);
                    }
                }
            }
            finally
            {
                lock (_activeLock) { _active.Remove(web); }
            }
        }

        private static void EnforceTls12()
        {
            try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; }
            catch { }
        }

        private static XiaomiHttpResponse ReadResponse(HttpWebResponse response, int maxResponseBytes)
        {
            int limit = maxResponseBytes > 0 ? maxResponseBytes : 1024 * 1024;
            XiaomiHttpResponse result = new XiaomiHttpResponse();
            result.StatusCode = (int)response.StatusCode;
            result.ContentType = response.ContentType ?? "";
            foreach (string key in response.Headers.AllKeys)
            {
                if (!string.IsNullOrEmpty(key)) result.Headers[key] = response.Headers[key] ?? "";
            }
            foreach (Cookie cookie in response.Cookies)
            {
                if (cookie != null) result.Cookies.Add(new KeyValuePair<string, string>(cookie.Name ?? "", cookie.Value ?? ""));
            }
            if (response.ContentLength > limit)
                throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务返回内容过大。");

            using (Stream stream = response.GetResponseStream())
            {
                if (stream == null) return result;
                using (MemoryStream buffer = new MemoryStream())
                {
                    byte[] chunk = new byte[8192];
                    int total = 0;
                    while (true)
                    {
                        int read = stream.Read(chunk, 0, chunk.Length);
                        if (read <= 0) break;
                        total += read;
                        if (total > limit)
                            throw new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "小米服务返回内容过大。");
                        buffer.Write(chunk, 0, read);
                    }
                    result.Body = buffer.ToArray();
                }
            }
            return result;
        }

        public void Dispose()
        {
            List<HttpWebRequest> active = null;
            lock (_activeLock)
            {
                if (_disposed) return;
                _disposed = true;
                active = new List<HttpWebRequest>(_active);
                _active.Clear();
            }
            for (int i = 0; i < active.Count; i++)
            {
                try { active[i].Abort(); } catch { }
            }
            _cookies = null;
        }
    }
}