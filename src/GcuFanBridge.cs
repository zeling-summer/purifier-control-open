using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace MiPurifierNext
{
    /// <summary>
    /// 本机 GCUBridge MQTT 客户端（127.0.0.1:13688，MQTT 3.1.1）。
    /// 读取 System/FanInfo，并在连接期间向 System/Control 发布 system_on/system_off；
    /// 不启动控制台界面，也不修改 GCU 服务安装或配置。
    /// </summary>
    public sealed class GcuFanBridge
    {
        private const string Host = "127.0.0.1";
        private const int Port = 13688;
        private const string ClientId = "OcScanner";
        private const string User = "OcScannerUser";
        private const string Pwd = "OcScannerPwd123";
        private const string TopicFan = "System/FanInfo";
        private const string TopicControl = "System/Control";

        private readonly object _gate = new object();
        private TcpClient _client;
        private NetworkStream _stream;
        private Thread _thread;
        private volatile bool _running;
        private volatile int _duty = -1;
        private volatile int _rpm = -1;
        private DateTime _lastFrame = DateTime.MinValue;
        private int _connState;
        private byte[] _rx = new byte[0];

        public int CpuDuty { get { return _duty; } }
        public int CpuRpm { get { return _rpm; } }
        public string Describe()
        {
            lock (_gate)
                return "conn=" + _connState + " duty=" + _duty + " rpm=" + _rpm +
                       " age=" + (IsFresh(1) ? Math.Round((DateTime.Now - _lastFrame).TotalSeconds, 1).ToString() : "stale");
        }

        public bool IsFresh(double maxAgeSec)
        {
            lock (_gate)
            {
                if (_duty < 0) return false;
                return (DateTime.Now - _lastFrame).TotalSeconds <= maxAgeSec;
            }
        }

        public void Start()
        {
            lock (_gate)
            {
                if (_running) return;
                if (_thread != null && _thread.IsAlive) return;
                _running = true;
                _thread = new Thread(Run);
                _thread.IsBackground = true;
                _thread.Name = "GcuFanBridge";
                _thread.Start();
            }
        }

        public void Stop()
        {
            Thread oldThread;
            lock (_gate)
            {
                if (!_running) return;
                _running = false;
                try { Publish("{\"Action\":\"system_off\"}"); } catch { }
                CloseSocket();
                oldThread = _thread;
            }
            JoinThread(oldThread);
        }

        public void StopSilent()
        {
            Thread oldThread;
            lock (_gate)
            {
                _running = false;
                CloseSocket();
                oldThread = _thread;
            }
            JoinThread(oldThread);
        }

        private void JoinThread(Thread thread)
        {
            if (thread == null || thread == Thread.CurrentThread) return;
            try { thread.Join(5000); } catch { }
            lock (_gate)
            {
                if (ReferenceEquals(_thread, thread) && !thread.IsAlive) _thread = null;
            }
        }

        private void CloseSocket()
        {
            try { if (_stream != null) _stream.Close(); } catch { }
            try { if (_client != null) _client.Close(); } catch { }
            _stream = null;
            _client = null;
            _connState = 0;
            _rx = new byte[0];
        }

        private void Run()
        {
            while (_running)
            {
                try
                {
                    if (ConnectAndSubscribe())
                    {
                        DateTime lastOn = DateTime.Now;
                        DateTime lastPing = DateTime.Now;
                        Publish("{\"Action\":\"system_on\"}");
                        byte[] buf = new byte[4096];
                        while (_running)
                        {
                            if ((DateTime.Now - lastOn).TotalSeconds >= 15)
                            {
                                Publish("{\"Action\":\"system_on\"}");
                                lastOn = DateTime.Now;
                            }
                            if ((DateTime.Now - lastPing).TotalSeconds >= 25)
                            {
                                WritePing();
                                lastPing = DateTime.Now;
                            }
                            int n = _stream.Read(buf, 0, buf.Length);
                            if (n <= 0) break;
                            AppendAndProcess(buf, n);
                        }
                    }
                }
                catch (Exception ex)
                {
                    AppLog.Debug("GCU MQTT 断开：" + ex.GetType().Name + " " + ex.Message);
                }
                CloseSocket();
                for (int i = 0; i < 30 && _running; i++) Thread.Sleep(100);
            }
        }

        private bool ConnectAndSubscribe()
        {
            _client = new TcpClient();
            _client.ReceiveTimeout = 6000;
            _client.SendTimeout = 1000;
            _client.Connect(Host, Port);
            _stream = _client.GetStream();
            _stream.ReadTimeout = 6000;
            byte[] connect = BuildConnect();
            _stream.Write(connect, 0, connect.Length);
            byte[] first = ReadExact(1);
            if (first == null || (first[0] & 0xF0) != 0x20) return false;
            int rem = ReadPacketLength();
            if (rem < 2 || ReadExact(rem) == null) return false;
            byte[] sub = BuildSubscribe();
            _stream.Write(sub, 0, sub.Length);
            first = ReadExact(1);
            if (first == null) return false;
            rem = ReadPacketLength();
            if (rem < 3 || ReadExact(rem) == null) return false;
            _connState = 1;
            AppLog.Debug("GCU MQTT 已连接并订阅 System/FanInfo");
            return true;
        }

        private int ReadPacketLength()
        {
            int multiplier = 1, value = 0, encoded = 0;
            do
            {
                int b = _stream.ReadByte();
                if (b < 0) return -1;
                encoded = b;
                value += (encoded & 0x7F) * multiplier;
                multiplier *= 128;
            } while ((encoded & 0x80) != 0 && multiplier <= 128 * 128 * 128);
            return value;
        }

        private byte[] ReadExact(int count)
        {
            if (count < 0 || count > 65536) return null;
            byte[] b = new byte[count];
            int got = 0;
            while (got < count)
            {
                int n = _stream.Read(b, got, count - got);
                if (n <= 0) return null;
                got += n;
            }
            return b;
        }

        private void AppendAndProcess(byte[] data, int count)
        {
            if (count <= 0) return;
            int have = _rx.Length;
            byte[] combined = new byte[have + count];
            Array.Copy(_rx, 0, combined, 0, have);
            Array.Copy(data, 0, combined, have, count);
            int offset = 0;
            while (offset < combined.Length)
            {
                int consumed = ParsePacket(combined, offset, combined.Length - offset);
                if (consumed == 0) break; // 半包，等下一次 Read 补齐
                if (consumed < 0) { _rx = new byte[0]; return; } // 非法帧：丢弃缓冲，避免永久滞留
                offset += consumed;
            }
            int remain = combined.Length - offset;
            byte[] rest = new byte[remain];
            if (remain > 0) Array.Copy(combined, offset, rest, 0, remain);
            _rx = rest;
        }

        private int ParsePacket(byte[] buf, int offset, int available)
        {
            if (available < 2) return 0;
            byte type = buf[offset];
            int value = 0, multiplier = 1, pos = offset + 1, digits = 0, encoded;
            do
            {
                if (pos >= offset + available) return 0;
                encoded = buf[pos];
                value += (encoded & 0x7F) * multiplier;
                multiplier *= 128;
                pos++;
                digits++;
                if (digits > 4) return -1;
            } while ((encoded & 0x80) != 0);
            int total = (pos - offset) + value;
            if (available < total) return 0;
            if ((type & 0xF0) == 0x30 && value > 2)
            {
                int p = pos;
                int topicLen = (buf[p] << 8) | buf[p + 1];
                p += 2;
                if (topicLen >= 0 && p + topicLen <= offset + total)
                {
                    string topic = Encoding.UTF8.GetString(buf, p, topicLen);
                    p += topicLen;
                    if (topic == TopicFan && p < offset + total)
                    {
                        string payload = Encoding.UTF8.GetString(buf, p, offset + total - p);
                        HandleFrame(payload);
                    }
                }
            }
            return total;
        }

        private void HandleFrame(string json)
        {
            try
            {
                Dictionary<string, object> obj = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
                if (obj == null) return;
                int duty = ToInt(obj, "CpuFanDuty");
                int rpm = ToInt(obj, "CpuFanRpm");
                if (duty < 0 || duty > 100) return;
                lock (_gate)
                {
                    _duty = duty;
                    _rpm = rpm;
                    _lastFrame = DateTime.Now;
                }
                AppLog.Debug("GCU 帧 duty=" + duty + " rpm=" + rpm);
            }
            catch { }
        }

        private static int ToInt(Dictionary<string, object> obj, string key)
        {
            object v;
            if (!obj.TryGetValue(key, out v) || v == null) return -1;
            int n;
            return int.TryParse(Convert.ToString(v), out n) ? n : -1;
        }

        private void Publish(string json)
        {
            byte[] payload = Encoding.UTF8.GetBytes(json);
            byte[] topic = Encoding.UTF8.GetBytes(TopicControl);
            using (MemoryStream ms = new MemoryStream())
            {
                ms.WriteByte(0x30);
                WriteVarLen(ms, 2 + topic.Length + payload.Length);
                ms.WriteByte((byte)(topic.Length >> 8));
                ms.WriteByte((byte)(topic.Length & 0xFF));
                ms.Write(topic, 0, topic.Length);
                ms.Write(payload, 0, payload.Length);
                byte[] packet = ms.ToArray();
                _stream.Write(packet, 0, packet.Length);
            }
        }

        private void WritePing()
        {
            _stream.WriteByte(0xC0);
            _stream.WriteByte(0x00);
        }

        private static byte[] BuildConnect()
        {
            using (MemoryStream body = new MemoryStream())
            {
                WriteStr(body, "MQTT");
                body.WriteByte(4);      // MQTT 3.1.1
                body.WriteByte(0xC2);   // clean session + username + password
                body.WriteByte(0x00); body.WriteByte(60); // keepalive 60
                WriteStr(body, ClientId);
                WriteStr(body, User);
                WriteStr(body, Pwd);
                byte[] b = body.ToArray();
                using (MemoryStream ms = new MemoryStream())
                {
                    ms.WriteByte(0x10);
                    WriteVarLen(ms, b.Length);
                    ms.Write(b, 0, b.Length);
                    return ms.ToArray();
                }
            }
        }

        private static byte[] BuildSubscribe()
        {
            byte[] topic = Encoding.UTF8.GetBytes(TopicFan);
            using (MemoryStream ms = new MemoryStream())
            {
                ms.WriteByte(0x82);
                WriteVarLen(ms, 2 + 2 + topic.Length + 1);
                ms.WriteByte(0x00); ms.WriteByte(0x01); // packet id
                ms.WriteByte((byte)(topic.Length >> 8));
                ms.WriteByte((byte)(topic.Length & 0xFF));
                ms.Write(topic, 0, topic.Length);
                ms.WriteByte(0x00); // QoS 0
                return ms.ToArray();
            }
        }

        private static void WriteStr(Stream s, string text)
        {
            byte[] b = Encoding.UTF8.GetBytes(text);
            s.WriteByte((byte)(b.Length >> 8));
            s.WriteByte((byte)(b.Length & 0xFF));
            s.Write(b, 0, b.Length);
        }

        private static void WriteVarLen(Stream s, int length)
        {
            do
            {
                byte digit = (byte)(length % 128);
                length /= 128;
                if (length > 0) digit |= 0x80;
                s.WriteByte(digit);
            } while (length > 0);
        }
    }
}
