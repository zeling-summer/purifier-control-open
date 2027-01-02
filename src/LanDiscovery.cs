using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace MiPurifierNext
{
    public sealed class DiscoveryCandidate
    {
        public string Address { get; private set; }
        public long DeviceId { get; private set; }

        public DiscoveryCandidate(string address, long deviceId)
        {
            Address = address;
            DeviceId = deviceId;
        }

        public override string ToString()
        {
            return Address;
        }
    }

    public static class LanDiscovery
    {
        private const int Port = 54321;

        public static List<DiscoveryCandidate> Discover(int timeoutMs)
        {
            List<DiscoveryCandidate> found = new List<DiscoveryCandidate>();
            try
            {
                using (UdpClient udp = new UdpClient())
                {
                    found = DiscoverCore(udp, BuildBroadcastTargets(), timeoutMs > 0 ? timeoutMs : 1500, 4, 0);
                }
            }
            catch (Exception ex) { AppLog.DebugThrottled("lan-discover", "局域网发现异常：" + ex.Message, 300); }
            return found;
        }

        public static string FindByDeviceId(long expectedDeviceId, int timeoutMs)
        {
            if (expectedDeviceId <= 0) return null;
            try
            {
                using (UdpClient udp = new UdpClient())
                {
                    List<DiscoveryCandidate> found = DiscoverCore(udp, BuildBroadcastTargets(),
                        timeoutMs > 0 ? timeoutMs : 1200, 4, expectedDeviceId);
                    return found.Count > 0 ? found[0].Address : null;
                }
            }
            catch { return null; }
        }

        private static void ConfigureUdp(UdpClient udp)
        {
            try { udp.EnableBroadcast = true; } catch { }
            try { udp.Client.IOControl(unchecked((int)0x9800000C), new byte[] { 0, 0, 0, 0 }, null); } catch { }
        }

        internal static List<IPEndPoint> BuildBroadcastTargets()
        {
            List<IPEndPoint> targets = new List<IPEndPoint>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddBroadcastTarget(targets, seen, IPAddress.Broadcast);
            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < interfaces.Length; i++)
                {
                    NetworkInterface ni = interfaces[i];
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties properties = ni.GetIPProperties();
                    foreach (UnicastIPAddressInformation unicast in properties.UnicastAddresses)
                    {
                        if (unicast.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        IPAddress broadcast = GetBroadcastAddress(unicast.Address, unicast.IPv4Mask);
                        if (broadcast != null) AddBroadcastTarget(targets, seen, broadcast);
                    }
                }
            }
            catch (Exception ex) { AppLog.DebugThrottled("lan-targets", "枚举广播地址失败：" + ex.Message, 300); }
            return targets;
        }

        internal static IPAddress GetBroadcastAddress(IPAddress address, IPAddress mask)
        {
            if (address == null || mask == null) return null;
            if (address.AddressFamily != AddressFamily.InterNetwork || mask.AddressFamily != AddressFamily.InterNetwork) return null;
            byte[] a = address.GetAddressBytes();
            byte[] m = mask.GetAddressBytes();
            if (a.Length != 4 || m.Length != 4) return null;
            if (m[0] == 255 && m[1] == 255 && m[2] == 255 && m[3] == 255) return null;
            if (a[0] == 127) return null;
            byte[] b = new byte[4];
            for (int i = 0; i < 4; i++) b[i] = (byte)(a[i] | (byte)(~m[i]));
            return new IPAddress(b);
        }

        private static void AddBroadcastTarget(List<IPEndPoint> targets, HashSet<string> seen, IPAddress address)
        {
            if (address == null) return;
            string key = address.ToString();
            if (seen.Add(key)) targets.Add(new IPEndPoint(address, Port));
        }

        internal static List<DiscoveryCandidate> DiscoverCore(UdpClient udp, IPEndPoint target, int timeoutMs,
            int sendCount, long requiredDeviceId)
        {
            List<DiscoveryCandidate> found = new List<DiscoveryCandidate>();
            if (udp == null || target == null) return found;
            IPEndPoint[] targets = new IPEndPoint[] { target };
            return DiscoverCore(udp, targets, timeoutMs, sendCount, requiredDeviceId);
        }

        internal static List<DiscoveryCandidate> DiscoverCore(UdpClient udp, IList<IPEndPoint> targets, int timeoutMs,
            int sendCount, long requiredDeviceId)
        {
            List<DiscoveryCandidate> found = new List<DiscoveryCandidate>();
            if (udp == null || targets == null || targets.Count == 0) return found;
            ConfigureUdp(udp);
            int attempts = Math.Max(1, sendCount);
            int waitMs = Math.Max(1, timeoutMs);
            int intervalMs = Math.Max(80, waitMs / attempts);
            byte[] hello = new byte[32];
            hello[0] = 0x21; hello[1] = 0x31; hello[2] = 0x00; hello[3] = 0x20;
            for (int i = 4; i < 32; i++) hello[i] = 0xFF;
            Dictionary<string, DiscoveryCandidate> unique = new Dictionary<string, DiscoveryCandidate>(StringComparer.OrdinalIgnoreCase);
            double deadline = PolicyEngine.MonotonicSec() + waitMs / 1000.0;
            int sent = 0;
            double nextSend = PolicyEngine.MonotonicSec();
            while (true)
            {
                double now = PolicyEngine.MonotonicSec();
                int remain = (int)Math.Ceiling((deadline - now) * 1000.0);
                if (remain <= 0) break;
                if (sent < attempts && now >= nextSend)
                {
                    for (int i = 0; i < targets.Count; i++)
                    {
                        IPEndPoint target = targets[i];
                        if (target == null) continue;
                        try { udp.Send(hello, hello.Length, target); }
                        catch (Exception ex) { AppLog.DebugThrottled("lan-send", "发送发现包失败：" + ex.Message, 300); }
                    }
                    sent++;
                    nextSend = PolicyEngine.MonotonicSec() + intervalMs / 1000.0;
                }

                int pollMs = Math.Min(100, remain);
                if (sent < attempts)
                {
                    int untilSend = (int)Math.Ceiling((nextSend - PolicyEngine.MonotonicSec()) * 1000.0);
                    if (untilSend > 0) pollMs = Math.Min(pollMs, Math.Max(1, untilSend));
                }
                bool ready;
                try { ready = udp.Client.Poll(Math.Max(1, pollMs) * 1000, SelectMode.SelectRead); }
                catch (ObjectDisposedException) { break; }
                catch (SocketException)
                {
                    if ((deadline - PolicyEngine.MonotonicSec()) * 1000.0 <= 0) break;
                    Thread.Sleep(5);
                    continue;
                }
                if (!ready) continue;
                while (true)
                {
                    try
                    {
                        if (udp.Available <= 0) break;
                        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                        byte[] reply = udp.Receive(ref remote);
                        DiscoveryCandidate candidate;
                        if (!TryParseReply(reply, remote.Address, out candidate)) continue;
                        if (requiredDeviceId > 0 && candidate.DeviceId != requiredDeviceId) continue;
                        if (!unique.ContainsKey(candidate.Address)) unique.Add(candidate.Address, candidate);
                        if (requiredDeviceId > 0)
                        {
                            found.Add(candidate);
                            return found;
                        }
                    }
                    catch (SocketException) { break; }
                    catch (ObjectDisposedException) { return found; }
                    catch { break; }
                }
            }

            found.AddRange(unique.Values);
            found.Sort(delegate(DiscoveryCandidate a, DiscoveryCandidate b)
            {
                return string.CompareOrdinal(a.Address, b.Address);
            });
            return found;
        }
        internal static bool TryParseReply(byte[] reply, IPAddress remoteAddress, out DiscoveryCandidate candidate)
        {
            candidate = null;
            if (reply == null || reply.Length < 32 || remoteAddress == null) return false;
            if (remoteAddress.AddressFamily != AddressFamily.InterNetwork) return false;
            if (reply[0] != 0x21 || reply[1] != 0x31) return false;
            int declared = (reply[2] << 8) | reply[3];
            if (declared != reply.Length) return false;
            long deviceId = ((long)reply[8] << 24) | ((long)reply[9] << 16) | ((long)reply[10] << 8) | reply[11];
            if (deviceId == 0 || deviceId == 0xFFFFFFFFL) return false;
            candidate = new DiscoveryCandidate(remoteAddress.ToString(), deviceId);
            return true;
        }
    }
}
