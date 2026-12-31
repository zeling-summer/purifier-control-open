using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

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
                    udp.EnableBroadcast = true;
                    found = DiscoverCore(udp, new IPEndPoint(IPAddress.Broadcast, Port),
                        timeoutMs > 0 ? timeoutMs : 1200, 3, 0);
                }
            }
            catch { }
            return found;
        }

        public static string FindByDeviceId(long expectedDeviceId, int timeoutMs)
        {
            if (expectedDeviceId <= 0) return null;
            try
            {
                using (UdpClient udp = new UdpClient())
                {
                    udp.EnableBroadcast = true;
                    List<DiscoveryCandidate> found = DiscoverCore(udp, new IPEndPoint(IPAddress.Broadcast, Port),
                        timeoutMs > 0 ? timeoutMs : 900, 3, expectedDeviceId);
                    return found.Count > 0 ? found[0].Address : null;
                }
            }
            catch { return null; }
        }

        internal static List<DiscoveryCandidate> DiscoverCore(UdpClient udp, IPEndPoint target, int timeoutMs,
            int sendCount, long requiredDeviceId)
        {
            List<DiscoveryCandidate> found = new List<DiscoveryCandidate>();
            if (udp == null || target == null) return found;
            int attempts = Math.Max(1, sendCount);
            byte[] hello = new byte[32];
            hello[0] = 0x21; hello[1] = 0x31; hello[2] = 0x00; hello[3] = 0x20;
            for (int i = 4; i < 32; i++) hello[i] = 0xFF;
            try
            {
                for (int i = 0; i < attempts; i++) udp.Send(hello, hello.Length, target);
            }
            catch { return found; }

            Dictionary<string, DiscoveryCandidate> unique = new Dictionary<string, DiscoveryCandidate>(StringComparer.OrdinalIgnoreCase);
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(Math.Max(1, timeoutMs));
            while (true)
            {
                int remain = (int)Math.Ceiling((deadline - DateTime.UtcNow).TotalMilliseconds);
                if (remain <= 0) break;
                try { udp.Client.ReceiveTimeout = Math.Max(1, remain); }
                catch { break; }
                try
                {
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
                catch (ObjectDisposedException) { break; }
                catch { }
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
