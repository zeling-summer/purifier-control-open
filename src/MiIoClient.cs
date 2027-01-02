using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace MiPurifierNext
{
    public sealed class MiIoClient
    {
        private const int Port = 54321;

        // 设备写入闸门：在线控制写入与关机 off 互斥，保证关机 off 总是最后一次写入。
        internal static readonly object DeviceWriteGate = new object();
        private readonly string _ip;
        private readonly int _port;
        private readonly byte[] _token;
        private readonly byte[] _key;
        private readonly byte[] _iv;
        private readonly int _timeoutMs;
        private UdpClient _udp;
        private long _did;
        private long _stamp;
        private double _stampUpdatedMono = double.NegativeInfinity;
        private int _messageId = CreateInitialMessageId();
        private MiotPurifierProfile _miot;

        public long DeviceId { get { return _did; } }
        public long DeviceTimestamp { get { return _stamp; } }
        public string Ip { get { return _ip; } }
        public bool IsMiot { get { return _miot != null; } }
        public int MaxFavoriteLevel { get { return _miot != null ? _miot.MaxFavoriteLevel : MiotPurifierCatalog.LegacyMaxFavoriteLevel; } }

        public bool EnableMiot(string model)
        {
            MiotPurifierProfile profile = MiotPurifierCatalog.Resolve(model);
            if (profile == null || !profile.Supported) return false;
            _miot = profile;
            return true;
        }

        public MiIoClient(string ip, string tokenHex, int timeoutMs)
            : this(ip, tokenHex, timeoutMs, Port)
        {
        }

        internal MiIoClient(string ip, string tokenHex, int timeoutMs, int port)
        {
            _ip = ip;
            _timeoutMs = timeoutMs > 0 ? timeoutMs : 800;
            if (port < 1 || port > 65535) throw new ArgumentOutOfRangeException("port");
            _port = port;
            _token = HexToBytes(tokenHex);
            if (_token.Length != 16) throw new ArgumentException("token 必须是 32 位十六进制字符串");
            _key = Md5(_token);
            byte[] combined = new byte[32];
            Array.Copy(_key, 0, combined, 0, 16);
            Array.Copy(_token, 0, combined, 16, 16);
            _iv = Md5(combined);
        }

        public void Close()
        {
            if (_udp != null)
            {
                try { _udp.Close(); } catch { }
                _udp = null;
            }
        }

        public bool Connect()
        {
            Close();
            _udp = new UdpClient();
            _udp.Client.ReceiveTimeout = _timeoutMs;
            _udp.Client.SendTimeout = _timeoutMs;
            _udp.Connect(_ip, _port);
            if (Handshake()) return true;
            Close();
            return false;
        }

        private bool Handshake()
        {
            try
            {
                byte[] hello = new byte[32];
                hello[0] = 0x21; hello[1] = 0x31; hello[2] = 0x00; hello[3] = 0x20;
                for (int i = 4; i < 32; i++) hello[i] = 0xFF;
                _udp.Send(hello, hello.Length);
                _udp.Client.ReceiveTimeout = _timeoutMs;
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                byte[] resp = _udp.Receive(ref ep);
                if (resp == null || resp.Length < 32) return false;
                if (resp[0] != 0x21 || resp[1] != 0x31) return false;
                long did = Be32(resp, 8);
                long ts = Be32(resp, 12);
                if (did == 0 || did == 0xFFFFFFFF) return false;
                _did = did;
                if (ts > _stamp) _stamp = ts;
                _stampUpdatedMono = PolicyEngine.MonotonicSec();
                return true;
            }
            catch { return false; }
        }

        /// <summary>发包前确保设备时间戳新鲜，避免被设备按旧 ts 静默丢弃。</summary>
        public bool EnsureFreshStamp(int maxAgeSec)
        {
            if (_udp == null || _did == 0) return false;
            if ((PolicyEngine.MonotonicSec() - _stampUpdatedMono) < maxAgeSec) return true;
            return Handshake();
        }

        public Dictionary<string, object> GetProp(string[] names)
        {
            if (_miot != null) return GetMiotProp(names);
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < names.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(names[i]).Append('"');
            }
            sb.Append(']');
            Dictionary<string, object> resp = Invoke("get_prop", sb.ToString());
            object[] result = GetResultArray(resp);
            if (result == null)
            {
                // get_prop 必须带回 result 数组；空 ACK/无 result 响应不能冒充成功状态。
                Close();
                throw new IOException("miIO get_prop 响应缺少 result");
            }
            Dictionary<string, object> map = new Dictionary<string, object>();
            for (int i = 0; i < names.Length; i++)
                map[names[i]] = i < result.Length ? result[i] : null;
            return map;
        }

        public void SetPower(bool on)
        {
            if (_miot != null) { SetMiotProperty("power", on); return; }
            Invoke("set_power", "[\"" + (on ? "on" : "off") + "\"]");
        }
        public void SetMode(string mode)
        {
            if (_miot != null) { SetMiotProperty("mode", MiotPurifierCatalog.ToModeCode(mode)); return; }
            Invoke("set_mode", "[\"" + mode + "\"]");
        }
        public void SetLevel(int level)
        {
            if (level < 0) level = 0;
            if (level > 17) level = 17;
            if (_miot != null)
            {
                if (level > _miot.MaxFavoriteLevel) level = _miot.MaxFavoriteLevel;
                SetMiotProperty("favorite_level", level);
                return;
            }
            Invoke("set_level_favorite", "[" + level.ToString(CultureInfo.InvariantCulture) + "]");
        }

        private Dictionary<string, object> GetMiotProp(string[] names)
        {
            MiotPurifierProfile profile = _miot;
            List<string> readNames = new List<string>();
            List<MiotProperty> readRefs = new List<MiotProperty>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                if (name == "temp_dec") AddMiotRead(profile, "temperature", readNames, readRefs, seen);
                else if (name == "motor1_speed") AddMiotRead(profile, "motor_speed", readNames, readRefs, seen);
                else if (name == "filter1_life") AddMiotRead(profile, "filter_life_remaining", readNames, readRefs, seen);
                else if (name == "f1_hour")
                {
                    AddMiotRead(profile, "filter_life_remaining", readNames, readRefs, seen);
                    AddMiotRead(profile, "filter_hours_used", readNames, readRefs, seen);
                    AddMiotRead(profile, "filter_left_time", readNames, readRefs, seen);
                }
                else AddMiotRead(profile, name, readNames, readRefs, seen);
            }

            Dictionary<string, object> raw = ReadMiotProperties(readNames, readRefs);
            Dictionary<string, object> map = new Dictionary<string, object>();
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                object value = null;
                switch (name)
                {
                    case "power": value = MiotPurifierCatalog.ToLegacyPower(MiotRaw(raw, "power")); break;
                    case "mode": value = MiotPurifierCatalog.ToLegacyMode(MiotRaw(raw, "mode")); break;
                    case "favorite_level": value = MiotPurifierCatalog.ToLegacyInt(MiotRaw(raw, "favorite_level")); break;
                    case "temp_dec": value = MiotPurifierCatalog.ToLegacyTempDec(MiotRaw(raw, "temperature")); break;
                    case "humidity": value = MiotPurifierCatalog.ToLegacyInt(MiotRaw(raw, "humidity")); break;
                    case "aqi": value = MiotPurifierCatalog.ToLegacyInt(MiotRaw(raw, "aqi")); break;
                    case "motor1_speed": value = MiotPurifierCatalog.ToLegacyInt(MiotRaw(raw, "motor_speed")); break;
                    case "filter1_life": value = MiotPurifierCatalog.ToLegacyInt(MiotRaw(raw, "filter_life_remaining")); break;
                    case "f1_hour":
                        value = MiotPurifierCatalog.ToLegacyFilterHours(MiotRaw(raw, "filter_life_remaining"), MiotRaw(raw, "filter_hours_used"), MiotRaw(raw, "filter_left_time"));
                        break;
                }
                map[name] = value;
            }
            return map;
        }

        private static void AddMiotRead(MiotPurifierProfile profile, string name, List<string> names, List<MiotProperty> refs, HashSet<string> seen)
        {
            if (seen.Contains(name)) return;
            MiotProperty property = profile.GetProperty(name);
            if (property == null) return;
            seen.Add(name);
            names.Add(name);
            refs.Add(property);
        }

        private static object MiotRaw(Dictionary<string, object> raw, string name)
        {
            object value;
            return raw != null && raw.TryGetValue(name, out value) ? value : null;
        }

        private Dictionary<string, object> ReadMiotProperties(List<string> names, List<MiotProperty> refs)
        {
            Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);
            if (names.Count == 0) return values;
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < names.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("{\"did\":\"").Append(names[i]).Append("\",\"siid\":")
                    .Append(refs[i].Siid.ToString(CultureInfo.InvariantCulture))
                    .Append(",\"piid\":")
                    .Append(refs[i].Piid.ToString(CultureInfo.InvariantCulture))
                    .Append('}');
            }
            sb.Append(']');
            Dictionary<string, object> resp = Invoke("get_properties", sb.ToString());
            object[] result = GetResultArray(resp);
            if (result == null)
            {
                Close();
                throw new IOException("MIoT get_properties 响应缺少 result");
            }
            for (int i = 0; i < result.Length; i++)
            {
                Dictionary<string, object> entry = result[i] as Dictionary<string, object>;
                if (entry == null) continue;
                string key = MiotResultKey(entry, names, refs);
                if (key == null) continue;
                object rawCode;
                int code = 0;
                if (entry.TryGetValue("code", out rawCode) && rawCode != null &&
                    !int.TryParse(Convert.ToString(rawCode, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out code))
                    continue;
                object value = null;
                if (code == 0)
                {
                    object rawValue;
                    if (entry.TryGetValue("value", out rawValue)) value = rawValue;
                }
                if (!values.ContainsKey(key)) values[key] = value;
            }
            return values;
        }

        private static string MiotResultKey(Dictionary<string, object> entry, List<string> names, List<MiotProperty> refs)
        {
            string did = GetString(entry, "did");
            if (!string.IsNullOrEmpty(did))
            {
                for (int i = 0; i < names.Count; i++)
                    if (string.Equals(names[i], did, StringComparison.Ordinal)) return names[i];
            }
            int siid = GetInt(entry, "siid", -1);
            int piid = GetInt(entry, "piid", -1);
            if (siid > 0 && piid > 0)
            {
                for (int i = 0; i < refs.Count; i++)
                    if (refs[i].Siid == siid && refs[i].Piid == piid) return names[i];
            }
            return null;
        }

        private void SetMiotProperty(string name, object value)
        {
            MiotProperty property = _miot.GetProperty(name);
            if (property == null) throw new IOException("MIoT 型号不支持属性：" + name);
            string paramsJson = "[{\"did\":\"" + name + "\",\"siid\":" +
                property.Siid.ToString(CultureInfo.InvariantCulture) + ",\"piid\":" +
                property.Piid.ToString(CultureInfo.InvariantCulture) + ",\"value\":" + MiotJsonValue(value) + "}]";
            Dictionary<string, object> resp = Invoke("set_properties", paramsJson);
            object[] result = GetResultArray(resp);
            if (result == null)
            {
                Close();
                throw new IOException("MIoT set_properties 响应缺少 result");
            }
            if (result.Length == 0) throw new IOException("设备返回错误：MIoT 写响应为空");
            for (int i = 0; i < result.Length; i++)
            {
                Dictionary<string, object> entry = result[i] as Dictionary<string, object>;
                if (entry == null) throw new IOException("设备返回错误：MIoT 写响应格式无效");
                object rawCode;
                int code;
                if (!entry.TryGetValue("code", out rawCode) || rawCode == null ||
                    !int.TryParse(Convert.ToString(rawCode, CultureInfo.InvariantCulture), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out code))
                    throw new IOException("设备返回错误：MIoT 写响应格式无效");
                if (code != 0) throw new IOException("设备返回错误：MIoT 代码 " + code.ToString(CultureInfo.InvariantCulture));
            }
        }

        private static string MiotJsonValue(object value)
        {
            if (value is bool) return (bool)value ? "true" : "false";
            if (value is int) return ((int)value).ToString(CultureInfo.InvariantCulture);
            if (value is long) return ((long)value).ToString(CultureInfo.InvariantCulture);
            string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            return "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        public bool ProbeMiotDeviceInformation()
        {
            try
            {
                Dictionary<string, object> resp = Invoke("get_properties", "[{\"did\":\"model\",\"siid\":1,\"piid\":2}]");
                object[] result = GetResultArray(resp);
                if (result == null) return false;
                for (int i = 0; i < result.Length; i++)
                    if (result[i] as Dictionary<string, object> != null) return true;
                return false;
            }
            catch { return false; }
        }


        public Dictionary<string, object> Invoke(string method, string paramsJson)
        {
            if (!EnsureFreshStamp(45))
            {
                if (!Connect()) throw new IOException("设备不可达（UDP 54321）");
            }
            int messageId = ++_messageId;
            string json = "{\"id\":" + messageId.ToString(CultureInfo.InvariantCulture) +
                          ",\"method\":\"" + method + "\",\"params\":" + paramsJson + "}";
            long sentStamp = _stamp + 1;
            byte[] packet = BuildPacket(json, _token, _key, _iv, _did, sentStamp);
            _udp.Send(packet, packet.Length);
            try
            {
                return ReceiveResponse(messageId, sentStamp);
            }
            catch (DeviceResponseException ex)
            {
                // 设备已用同一事务 ID 明确拒绝；连接本身仍然有效，交给正常限频重试。
                throw new IOException("设备返回错误：" + ex.Message);
            }
            catch (Exception ex)
            {
                // 超时、校验失败或事务无法确认都意味着会话中可能残留迟到报文。
                // 丢弃整个 UDP 会话，下一次调用重新握手，绝不把旧响应当作新请求成功。
                Close();
                throw new IOException("miIO 响应失败：" + ex.Message, ex);
            }
        }

        private sealed class DeviceResponseException : Exception
        {
            public DeviceResponseException(string message) : base(message) { }
        }

        private Dictionary<string, object> ReceiveResponse(int expectedId, long sentStamp)
        {
            double deadline = PolicyEngine.MonotonicSec() + Math.Max(50, _timeoutMs) / 1000.0;
            while (true)
            {
                int remain = (int)Math.Ceiling((deadline - PolicyEngine.MonotonicSec()) * 1000.0);
                if (remain <= 0) throw new IOException("响应超时");
                _udp.Client.ReceiveTimeout = Math.Max(1, remain);
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                byte[] resp;
                try { resp = _udp.Receive(ref ep); }
                catch (SocketException ex) { throw new IOException("响应超时", ex); }

                Dictionary<string, object> obj = DecodeResponse(resp, sentStamp);
                if (obj == null) continue; // 合法但已过期的空 ACK，继续等待本事务响应。
                if (obj.Count == 0)
                {
                    long emptyTs = Be32(resp, 12);
                    if (emptyTs > _stamp) _stamp = emptyTs;
                    _stampUpdatedMono = PolicyEngine.MonotonicSec();
                    return obj;
                }

                object rawId;
                int responseId;
                if (!obj.TryGetValue("id", out rawId) || rawId == null ||
                    !int.TryParse(Convert.ToString(rawId, CultureInfo.InvariantCulture), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out responseId))
                    continue;
                if (responseId != expectedId) continue;

                long ts = Be32(resp, 12);
                if (ts > _stamp) _stamp = ts;
                _stampUpdatedMono = PolicyEngine.MonotonicSec();

                object error;
                if (obj.TryGetValue("error", out error) && error != null)
                    throw new DeviceResponseException(Convert.ToString(error, CultureInfo.InvariantCulture));
                return obj;
            }
        }

        private Dictionary<string, object> DecodeResponse(byte[] resp, long sentStamp)
        {
            if (resp == null || resp.Length <= 32) throw new IOException("miIO 响应长度异常");
            if (resp[0] != 0x21 || resp[1] != 0x31) throw new IOException("miIO 响应头无效");
            int declared = (resp[2] << 8) | resp[3];
            if (declared != resp.Length) throw new IOException("miIO 响应长度不一致");
            if (_did == 0 || Be32(resp, 8) != _did) throw new IOException("miIO 响应设备 ID 不匹配");

            byte[] header = new byte[16];
            Array.Copy(resp, 0, header, 0, 16);
            byte[] cipher = new byte[resp.Length - 32];
            Array.Copy(resp, 32, cipher, 0, cipher.Length);
            byte[] chkInput = new byte[32 + cipher.Length];
            Array.Copy(header, 0, chkInput, 0, 16);
            Array.Copy(_token, 0, chkInput, 16, 16);
            Array.Copy(cipher, 0, chkInput, 32, cipher.Length);
            byte[] expect = Md5(chkInput);
            for (int i = 0; i < 16; i++)
                if (resp[16 + i] != expect[i]) throw new IOException("miIO 响应校验失败");

            string text;
            try
            {
                byte[] plain = AesCbc(cipher, _key, _iv, false);
                text = Encoding.UTF8.GetString(plain).Replace("\0", "").Trim();
            }
            catch (Exception ex) { throw new IOException("miIO 响应解密失败", ex); }

            // set_* 回包可能解密去填充后为空；过期空 ACK 忽略并继续等本事务响应。
            if (string.IsNullOrEmpty(text))
                return Be32(resp, 12) < sentStamp - 1 ? null : new Dictionary<string, object>();
            // 非空响应的时间戳不得早于本请求（设备实际回 sentStamp - 1，放行差 1），防止旧响应重放。
            if (Be32(resp, 12) < sentStamp - 1) throw new IOException("miIO 响应时间戳过期");

            Dictionary<string, object> obj;
            try { obj = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>; }
            catch { throw new IOException("miIO 响应 JSON 无效"); }
            if (obj == null) throw new IOException("miIO 响应 JSON 无效");
            return obj;
        }

        public static string GetString(Dictionary<string, object> obj, string key)
        {
            if (obj == null) return null;
            object v;
            if (!obj.TryGetValue(key, out v) || v == null) return null;
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static int GetInt(Dictionary<string, object> obj, string key, int def)
        {
            string s = GetString(obj, key);
            int n;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : def;
        }

        public static object[] GetResultArray(Dictionary<string, object> obj)
        {
            if (obj == null) return null;
            object v;
            if (!obj.TryGetValue("result", out v)) return null;
            return v as object[];
        }

        public static byte[] BuildPacket(string json, byte[] token, byte[] key, byte[] iv, long did, long stamp)
        {
            byte[] jb = Encoding.UTF8.GetBytes(json);
            int plainLen = jb.Length + 1;
            int padLen = 16 - (plainLen % 16);
            byte[] plain = new byte[plainLen + padLen];
            Array.Copy(jb, 0, plain, 0, jb.Length);
            for (int i = 0; i < padLen; i++) plain[plainLen + i] = (byte)padLen;
            byte[] cipher = AesCbc(plain, key, iv, true);
            int total = 32 + cipher.Length;
            byte[] header = new byte[16];
            header[0] = 0x21; header[1] = 0x31;
            header[2] = (byte)((total >> 8) & 0xFF);
            header[3] = (byte)(total & 0xFF);
            WriteBe32(header, 8, did);
            WriteBe32(header, 12, stamp);
            byte[] chkInput = new byte[32 + cipher.Length];
            Array.Copy(header, 0, chkInput, 0, 16);
            Array.Copy(token, 0, chkInput, 16, 16);
            Array.Copy(cipher, 0, chkInput, 32, cipher.Length);
            byte[] checksum = Md5(chkInput);
            byte[] packet = new byte[total];
            Array.Copy(header, 0, packet, 0, 16);
            Array.Copy(checksum, 0, packet, 16, 16);
            Array.Copy(cipher, 0, packet, 32, cipher.Length);
            return packet;
        }

        private static byte[] AesCbc(byte[] data, byte[] key, byte[] iv, bool encrypt)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Mode = CipherMode.CBC;
                aes.Padding = encrypt ? PaddingMode.None : PaddingMode.PKCS7;
                aes.Key = key;
                aes.IV = iv;
                using (ICryptoTransform t = encrypt ? aes.CreateEncryptor() : aes.CreateDecryptor())
                    return t.TransformFinalBlock(data, 0, data.Length);
            }
        }

        private static byte[] Md5(byte[] data)
        {
            using (MD5 md5 = MD5.Create()) return md5.ComputeHash(data);
        }

        private static int CreateInitialMessageId()
        {
            try
            {
                byte[] b = new byte[4];
                using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) { rng.GetBytes(b); }
                return (int)(BitConverter.ToUInt32(b, 0) & 0x3FFFFFFF) + 1;
            }
            catch { return new Random().Next(1, 0x3FFFFFFF); }
        }

        private static byte[] HexToBytes(string hex)
        {
            string h = (hex ?? "").Replace(":", "").Replace("-", "").Replace(" ", "").Trim();
            if (h.Length != 32) throw new ArgumentException("token 长度不是 32 位十六进制");
            byte[] b = new byte[16];
            for (int i = 0; i < 16; i++) b[i] = Convert.ToByte(h.Substring(i * 2, 2), 16);
            return b;
        }

        private static long Be32(byte[] b, int o)
        {
            return ((long)b[o] << 24) | ((long)b[o + 1] << 16) | ((long)b[o + 2] << 8) | (long)b[o + 3];
        }

        private static void WriteBe32(byte[] b, int o, long v)
        {
            b[o] = (byte)((v >> 24) & 0xFF);
            b[o + 1] = (byte)((v >> 16) & 0xFF);
            b[o + 2] = (byte)((v >> 8) & 0xFF);
            b[o + 3] = (byte)(v & 0xFF);
        }

        /// <summary>关机专用：先握手刷新 ts，再发关机包，不等待长回话。</summary>
        public static void SendPowerOffFast(string ip, string tokenHex, bool enabled, string logPath, long expectedDeviceId = 0, string model = null)
        {
            SendPowerOffFast(ip, tokenHex, enabled, logPath, Port, expectedDeviceId, model);
        }

        internal static void SendPowerOffFast(string ip, string tokenHex, bool enabled, string logPath, int port, long expectedDeviceId = 0, string model = null)
        {
            if (!enabled) return;
            lock (DeviceWriteGate)
            {
                string tag = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                byte[] token = HexToBytes(tokenHex);
                byte[] key = Md5(token);
                byte[] combined = new byte[32];
                Array.Copy(key, 0, combined, 0, 16);
                Array.Copy(token, 0, combined, 16, 16);
                byte[] iv = Md5(combined);
                MiotPurifierProfile profile = MiotPurifierCatalog.Resolve(model);
                if (profile != null && !profile.Supported)
                {
                    AppendLog(logPath, tag + "  power-off skipped: unsupported MIoT model");
                    return;
                }
                MiotProperty powerProperty = profile != null ? profile.GetProperty("power") : null;
                Exception lastErr = null;
                // 关机阶段网络可能已开始降功耗，最多尝试 2 轮（每轮握手+下发限时 ~0.6s），收到 ACK 立即结束
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    try
                    {
                        using (UdpClient udp = new UdpClient())
                        {
                            udp.Client.ReceiveTimeout = 220;
                            udp.Client.SendTimeout = 220;
                            udp.Connect(ip, port);
                            byte[] hello = new byte[32];
                            hello[0] = 0x21; hello[1] = 0x31; hello[2] = 0x00; hello[3] = 0x20;
                            for (int i = 4; i < 32; i++) hello[i] = 0xFF;
                            udp.Send(hello, hello.Length);
                            IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                            byte[] resp = udp.Receive(ref ep);
                            if (resp == null || resp.Length < 32) throw new IOException("握手无响应");
                            long did = Be32(resp, 8);
                            long ts = Be32(resp, 12);
                            if (did == 0 || did == 0xFFFFFFFF) throw new IOException("设备 ID 无效");
                            if (expectedDeviceId > 0 && did != expectedDeviceId) throw new IOException("设备 ID 不匹配");
                            string json = powerProperty != null
                                ? "{\"id\":9001,\"method\":\"set_properties\",\"params\":[{\"did\":\"power\",\"siid\":" + powerProperty.Siid.ToString(CultureInfo.InvariantCulture) + ",\"piid\":" + powerProperty.Piid.ToString(CultureInfo.InvariantCulture) + ",\"value\":false}]}"
                                : "{\"id\":9001,\"method\":\"set_power\",\"params\":[\"off\"]}";
                            byte[] packet = BuildPacket(json, token, key, iv, did, ts + 1);
                            udp.Send(packet, packet.Length);
                            byte[] probe = null;
                            try { probe = udp.Receive(ref ep); } catch { }
                            if (IsPowerOffAck(probe, token, key, iv, 9001, ts + 1, expectedDeviceId, powerProperty != null))
                            {
                                AppendLog(logPath, tag + "  power-off ok attempt=" + attempt + " probe=" + probe.Length + "B");
                                return;
                            }
                            lastErr = new IOException(probe == null ? "关机回包超时" : ("关机回包无效（" + probe.Length + "B）"));
                            AppendLog(logPath, tag + "  power-off attempt " + attempt + " no valid ack");
                        }
                    }
                    catch (Exception ex)
                    {
                        lastErr = ex;
                        AppendLog(logPath, tag + "  power-off attempt " + attempt + " failed: " + ex.Message);
                    }
                }
                if (lastErr != null)
                    AppendLog(logPath, tag + "  power-off failed: " + lastErr.Message);
            }
        }

        private static bool IsPowerOffAck(byte[] resp, byte[] token, byte[] key, byte[] iv, int expectedId, long sentStamp, long expectedDid, bool miot)
        {
            if (resp == null || resp.Length <= 32) return false;
            if (resp[0] != 0x21 || resp[1] != 0x31) return false;
            int declared = (resp[2] << 8) | resp[3];
            if (declared != resp.Length) return false;
            if (expectedDid > 0 && Be32(resp, 8) != expectedDid) return false;
            if (Be32(resp, 12) < sentStamp - 1) return false; // 旧回包不算本次 ACK（设备可能回 sentStamp-1）
            byte[] header = new byte[16];
            Array.Copy(resp, 0, header, 0, 16);
            int cipherLen = resp.Length - 32;
            byte[] cipher = new byte[cipherLen];
            Array.Copy(resp, 32, cipher, 0, cipherLen);
            byte[] chkInput = new byte[32 + cipherLen];
            Array.Copy(header, 0, chkInput, 0, 16);
            Array.Copy(token, 0, chkInput, 16, 16);
            Array.Copy(cipher, 0, chkInput, 32, cipherLen);
            byte[] expect = Md5(chkInput);
            for (int i = 0; i < 16; i++)
                if (resp[16 + i] != expect[i]) return false;
            string text;
            try { text = Encoding.UTF8.GetString(AesCbc(cipher, key, iv, false)).Replace("\0", "").Trim(); }
            catch { return false; }
            if (string.IsNullOrEmpty(text)) return !miot; // 老 set_* 的空 ACK 合法；MIoT 写响应必须是 result 数组
            try
            {
                Dictionary<string, object> obj = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>;
                if (obj == null) return false;
                object rawId;
                object err;
                if (obj.TryGetValue("error", out err) && err != null) return false;
                if (!obj.TryGetValue("id", out rawId) || rawId == null) return false;
                int id;
                if (!int.TryParse(Convert.ToString(rawId, CultureInfo.InvariantCulture), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out id)) return false;
                if (id != expectedId) return false;
                if (!miot) return true;
                object rawResult;
                if (!obj.TryGetValue("result", out rawResult)) return false;
                object[] items = rawResult as object[];
                if (items == null || items.Length == 0) return false;
                for (int i = 0; i < items.Length; i++)
                {
                    Dictionary<string, object> item = items[i] as Dictionary<string, object>;
                    if (item == null) return false;
                    object rawCode;
                    int code;
                    if (!item.TryGetValue("code", out rawCode) || rawCode == null ||
                        !int.TryParse(Convert.ToString(rawCode, CultureInfo.InvariantCulture), NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out code) || code != 0) return false;
                }
                return true;
            }
            catch { return false; }
        }

        private static void AppendLog(string path, string line)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { File.AppendAllText(path, AppLog.Redact(line) + "\r\n", new UTF8Encoding(false)); } catch { }
        }

        public static string FindOnLan(long expectedDid, int timeoutMs)
        {
            return LanDiscovery.FindByDeviceId(expectedDid, timeoutMs);
        }
    }
}
