using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MiPurifierNext
{
    // 小米米家 mijia 云端请求的最小协议原语；参考 Mijia Desktop（MIT）协议实现并以离线向量校验。
    public static class XiaomiCloudProtocol
    {
        private const int Rc4DropBytes = 1024;

        public static string NewDeviceId()
        {
            byte[] bytes = RandomBytes(16);
            StringBuilder sb = new StringBuilder(32);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public static string CreateNonce(DateTime utcNow)
        {
            byte[] randomPrefix = RandomBytes(8);
            return CreateNonce(ToUnixSeconds(utcNow), randomPrefix);
        }

        public static string CreateNonce(long unixSeconds, byte[] randomPrefix)
        {
            if (unixSeconds < 0) throw new ArgumentOutOfRangeException("unixSeconds");
            if (randomPrefix == null || randomPrefix.Length != 8) throw new ArgumentException("nonce 随机前缀必须是 8 字节", "randomPrefix");
            byte[] bytes = new byte[12];
            Array.Copy(randomPrefix, 0, bytes, 0, 8);
            uint minute = unchecked((uint)(unixSeconds / 60));
            bytes[8] = (byte)(minute >> 24);
            bytes[9] = (byte)(minute >> 16);
            bytes[10] = (byte)(minute >> 8);
            bytes[11] = (byte)minute;
            return Convert.ToBase64String(bytes);
        }

        public static string StsClientSign(string nonce, string security)
        {
            if (string.IsNullOrEmpty(nonce)) throw new ArgumentException("nonce 为空", "nonce");
            string material = "nonce=" + nonce + "&" + (security ?? "");
            return Convert.ToBase64String(Sha1(Encoding.UTF8.GetBytes(material)));
        }

        public static byte[] SignedNonce(string security, string nonce)
        {
            byte[] securityBytes = DecodeBase64(security, "security");
            byte[] nonceBytes = DecodeBase64(nonce, "nonce");
            byte[] combined = new byte[securityBytes.Length + nonceBytes.Length];
            try
            {
                Array.Copy(securityBytes, 0, combined, 0, securityBytes.Length);
                Array.Copy(nonceBytes, 0, combined, securityBytes.Length, nonceBytes.Length);
                return Sha256(combined);
            }
            finally
            {
                Clear(securityBytes);
                Clear(nonceBytes);
                Clear(combined);
            }
        }

        public static string Signature(string method, string path, byte[] key, IDictionary<string, string> fields)
        {
            if (method != "GET" && method != "POST") throw new ArgumentException("只支持 GET/POST 签名", "method");
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("签名路径为空", "path");
            if (key == null || key.Length == 0 || key.Length > 256) throw new ArgumentException("RC4 密钥长度无效", "key");
            string encodedPath = path;
            int cut = path.IndexOfAny(new char[] { '?', '#' });
            if (cut >= 0) encodedPath = path.Substring(0, cut);
            List<string> names = new List<string>();
            if (fields != null) names.AddRange(fields.Keys);
            names.Sort(StringComparer.Ordinal);
            StringBuilder sb = new StringBuilder();
            sb.Append(method).Append('&').Append(encodedPath);
            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i];
                string value = fields[name] ?? "";
                sb.Append('&').Append(name).Append('=').Append(value);
            }
            sb.Append('&').Append(Convert.ToBase64String(key));
            byte[] material = Encoding.UTF8.GetBytes(sb.ToString());
            try { return Convert.ToBase64String(Sha1(material)); }
            finally { Clear(material); }
        }

        public static byte[] Rc4Drop1024(byte[] key, byte[] data)
        {
            if (data == null) throw new ArgumentNullException("data");
            using (Rc4Stream stream = new Rc4Stream(key))
            {
                return stream.Transform(data);
            }
        }

        public static Dictionary<string, string> BuildRequestFields(
            string method,
            string path,
            string dataJson,
            string security,
            string nonce,
            bool continuous,
            out byte[] key)
        {
            key = SignedNonce(security, nonce);
            try
            {
                SortedDictionary<string, string> fields = new SortedDictionary<string, string>(StringComparer.Ordinal);
                if (!string.IsNullOrEmpty(dataJson)) fields["data"] = dataJson;
                fields["rc4_hash__"] = Signature(method, path, key, fields);
                List<string> names = new List<string>(fields.Keys);
                if (continuous)
                {
                    using (Rc4Stream stream = new Rc4Stream(key))
                    {
                        for (int i = 0; i < names.Count; i++)
                        {
                            string name = names[i];
                            byte[] plain = Encoding.UTF8.GetBytes(fields[name]);
                            try { fields[name] = Convert.ToBase64String(stream.Transform(plain)); }
                            finally { Clear(plain); }
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < names.Count; i++)
                    {
                        string name = names[i];
                        byte[] plain = Encoding.UTF8.GetBytes(fields[name]);
                        try { fields[name] = Convert.ToBase64String(Rc4Drop1024(key, plain)); }
                        finally { Clear(plain); }
                    }
                }
                fields["signature"] = Signature(method, path, key, fields);
                Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, string> pair in fields) result[pair.Key] = pair.Value;
                result["ssecurity"] = security;
                result["_nonce"] = nonce;
                return result;
            }
            catch
            {
                Clear(key);
                key = null;
                throw;
            }
        }

        public static string DecodeResponse(byte[] key, string text)
        {
            if (text == null || text.Trim().Length == 0) throw new ArgumentException("响应内容为空", "text");
            byte[] cipher = DecodeBase64(text, "text");
            try
            {
                byte[] plain = Rc4Drop1024(key, cipher);
                try { return Encoding.UTF8.GetString(plain); }
                finally { Clear(plain); }
            }
            finally { Clear(cipher); }
        }

        public static string BuildUserAgent(string deviceId)
        {
            byte[] input = Encoding.UTF8.GetBytes("purifier-control-open/instance/v1\0" + (deviceId ?? ""));
            byte[] digest = Sha256(input);
            StringBuilder sb = new StringBuilder(24);
            for (int i = 0; i < 12; i++) sb.Append(digest[i].ToString("x2", CultureInfo.InvariantCulture));
            return "PurifierControlOpen/" + Program.Version + " (windows; instance/" + sb.ToString() + ")";
        }
        private static long ToUnixSeconds(DateTime utcNow)
        {
            DateTime utc = utcNow.Kind == DateTimeKind.Utc ? utcNow : utcNow.ToUniversalTime();
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return (long)(utc - epoch).TotalSeconds;
        }

        private static byte[] RandomBytes(int count)
        {
            byte[] bytes = new byte[count];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes;
        }

        private static byte[] DecodeBase64(string value, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Base64 内容为空", paramName);
            try
            {
                byte[] bytes = Convert.FromBase64String(value.Trim());
                if (bytes.Length == 0) throw new ArgumentException("Base64 内容为空", paramName);
                return bytes;
            }
            catch (FormatException ex)
            {
                throw new ArgumentException("Base64 内容无效", paramName, ex);
            }
        }

        private static byte[] Sha1(byte[] data)
        {
            using (SHA1 sha = SHA1.Create()) return sha.ComputeHash(data);
        }

        private static byte[] Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create()) return sha.ComputeHash(data);
        }

        private static void Clear(byte[] data)
        {
            if (data != null) Array.Clear(data, 0, data.Length);
        }

        private sealed class Rc4Stream : IDisposable
        {
            private readonly byte[] _state = new byte[256];
            private int _i;
            private int _j;

            public Rc4Stream(byte[] key)
            {
                if (key == null || key.Length == 0 || key.Length > 256) throw new ArgumentException("RC4 密钥长度无效", "key");
                for (int i = 0; i < 256; i++) _state[i] = (byte)i;
                int j = 0;
                for (int i = 0; i < 256; i++)
                {
                    j = (j + _state[i] + key[i % key.Length]) & 255;
                    byte tmp = _state[i]; _state[i] = _state[j]; _state[j] = tmp;
                }
                for (int i = 0; i < Rc4DropBytes; i++) NextByte();
            }

            public byte[] Transform(byte[] data)
            {
                if (data == null) throw new ArgumentNullException("data");
                byte[] output = new byte[data.Length];
                for (int i = 0; i < data.Length; i++) output[i] = (byte)(data[i] ^ NextByte());
                return output;
            }

            private byte NextByte()
            {
                _i = (_i + 1) & 255;
                _j = (_j + _state[_i]) & 255;
                byte tmp = _state[_i]; _state[_i] = _state[_j]; _state[_j] = tmp;
                return _state[(_state[_i] + _state[_j]) & 255];
            }

            public void Dispose()
            {
                Clear(_state);
            }
        }
    }
}