using System;
using System.Net;
using System.Net.Sockets;

namespace MiPurifierNext
{
    public sealed class DeviceConnection
    {
        public string Address { get; private set; }
        public string Token { get; private set; }
        public long DeviceId { get; private set; }
        public string Model { get; private set; }

        public DeviceConnection(string address, string token, long deviceId, string model)
        {
            if (!IsValidIPv4(address)) throw new ArgumentException("设备地址必须是有效的 IPv4 地址", "address");
            if (!IsValidToken(token)) throw new ArgumentException("设备令牌必须是 32 个十六进制字符", "token");
            Address = address.Trim();
            Token = token.Trim().ToLowerInvariant();
            DeviceId = deviceId;
            Model = string.IsNullOrWhiteSpace(model) ? "" : model.Trim();
        }

        public DeviceConnection WithAddress(string address)
        {
            return new DeviceConnection(address, Token, DeviceId, Model);
        }

        public DeviceConnection WithDeviceIdentity(long deviceId, string model)
        {
            return new DeviceConnection(Address, Token, deviceId, string.IsNullOrWhiteSpace(model) ? Model : model);
        }

        public static bool IsValidIPv4(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string text = value.Trim();
            if (text.Split('.').Length != 4) return false;
            IPAddress address;
            return IPAddress.TryParse(text, out address) && address.AddressFamily == AddressFamily.InterNetwork;
        }

        public static bool IsValidToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string text = value.Trim();
            if (text.Length != 32) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        public override string ToString()
        {
            return "DeviceConnection(" + Address + ", token hidden)";
        }
    }
}
