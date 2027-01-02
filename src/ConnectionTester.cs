using System;
using System.Collections.Generic;

namespace MiPurifierNext
{
    public enum ConnectionTestFailureKind
    {
        None = 0,
        Address = 1,
        Token = 2,
        Device = 3,
        TokenRejected = 4,
        Timeout = 5,
        UnsupportedModel = 6
    }

    public sealed class ConnectionTestResult
    {
        public bool Success { get; private set; }
        public DeviceConnection Connection { get; private set; }
        public ConnectionTestFailureKind FailureKind { get; private set; }
        public string Message { get; private set; }

        public static ConnectionTestResult Ok(DeviceConnection connection)
        {
            return new ConnectionTestResult { Success = true, Connection = connection, FailureKind = ConnectionTestFailureKind.None, Message = "" };
        }

        public static ConnectionTestResult Fail(ConnectionTestFailureKind kind, string message)
        {
            return new ConnectionTestResult { Success = false, Connection = null, FailureKind = kind, Message = message ?? "" };
        }
    }

    public sealed class ConnectionTester
    {
        private readonly Func<string, string, int, MiIoClient> _clientFactory;

        public ConnectionTester()
            : this(delegate(string address, string token, int timeoutMs) { return new MiIoClient(address, token, timeoutMs); })
        {
        }

        internal ConnectionTester(Func<string, string, int, MiIoClient> clientFactory)
        {
            if (clientFactory == null) throw new ArgumentNullException("clientFactory");
            _clientFactory = clientFactory;
        }

        public ConnectionTestResult Test(string address, string token, int timeoutMs)
        {
            if (!DeviceConnection.IsValidIPv4(address))
                return ConnectionTestResult.Fail(ConnectionTestFailureKind.Address, "请输入有效的 IPv4 地址，例如 192.168.1.20。");
            if (!DeviceConnection.IsValidToken(token))
                return ConnectionTestResult.Fail(ConnectionTestFailureKind.Token, "设备令牌必须是 32 个十六进制字符。");

            string normalizedAddress = address.Trim();
            string normalizedToken = token.Trim().ToLowerInvariant();
            MiIoClient client = null;
            try
            {
                client = _clientFactory(normalizedAddress, normalizedToken, timeoutMs > 0 ? timeoutMs : 1200);
                if (!client.Connect())
                {
                    return ConnectionTestResult.Fail(ConnectionTestFailureKind.Device,
                        "设备无响应或无法连接。请检查地址、同一局域网、设备电源和 Windows 防火墙 UDP 54321。");
                }

                string model = "";
                try
                {
                    Dictionary<string, object> info = client.Invoke("miIO.info", "[]");
                    object rawResult;
                    if (info != null && info.TryGetValue("result", out rawResult))
                    {
                        Dictionary<string, object> map = rawResult as Dictionary<string, object>;
                        object rawModel;
                        if (map != null && map.TryGetValue("model", out rawModel) && rawModel != null)
                            model = Convert.ToString(rawModel);
                    }
                }
                catch { }

                MiotPurifierProfile profile = MiotPurifierCatalog.Resolve(model);
                if (profile != null)
                {
                    if (!profile.Supported)
                        return ConnectionTestResult.Fail(ConnectionTestFailureKind.UnsupportedModel,
                            "该型号（" + model + "）暂不支持档位控制。");
                    client.EnableMiot(model);
                }

                try
                {
                    Dictionary<string, object> status = client.GetProp(new string[] { "power" });
                    object power;
                    if (status == null || !status.TryGetValue("power", out power) || power == null)
                    {
                        ConnectionTestResult unknown = UnknownMiotResult(client, model, profile);
                        if (unknown != null) return unknown;
                        return ConnectionTestResult.Fail(ConnectionTestFailureKind.Device,
                            "设备已响应，但无法读取状态。请检查设备协议是否兼容。");
                    }
                }
                catch (System.IO.IOException ex)
                {
                    string detail = ex.Message ?? "";
                    if (detail.IndexOf("响应超时", StringComparison.Ordinal) >= 0)
                    {
                        return ConnectionTestResult.Fail(ConnectionTestFailureKind.Timeout,
                            "设备已握手，但读取状态超时。请重试，或检查网络和设备负载。");
                    }
                    if (detail.IndexOf("校验失败", StringComparison.Ordinal) >= 0 ||
                        detail.IndexOf("解密失败", StringComparison.Ordinal) >= 0)
                    {
                        return ConnectionTestResult.Fail(ConnectionTestFailureKind.TokenRejected,
                            "设备拒绝了该令牌，或设备协议不兼容。请确认令牌后重试。");
                    }
                    ConnectionTestResult unknown = UnknownMiotResult(client, model, profile);
                    if (unknown != null) return unknown;
                    if (detail.IndexOf("设备返回错误", StringComparison.Ordinal) >= 0)
                    {
                        return ConnectionTestResult.Fail(ConnectionTestFailureKind.TokenRejected,
                            "设备拒绝了该令牌，或设备协议不兼容。请确认令牌后重试。");
                    }
                    return ConnectionTestResult.Fail(ConnectionTestFailureKind.Device,
                        "设备已响应，但无法读取状态。请检查设备协议是否兼容。");
                }
                catch
                {
                    return ConnectionTestResult.Fail(ConnectionTestFailureKind.Device,
                        "设备已响应，但无法读取状态。请检查设备协议是否兼容。");
                }

                return ConnectionTestResult.Ok(new DeviceConnection(normalizedAddress, normalizedToken, client.DeviceId, model));
            }
            catch
            {
                return ConnectionTestResult.Fail(ConnectionTestFailureKind.Device,
                    "连接测试失败。请检查设备电源、同一局域网和地址是否正确。");
            }
            finally
            {
                if (client != null) client.Close();
            }
        }

        private static ConnectionTestResult UnknownMiotResult(MiIoClient client, string model, MiotPurifierProfile profile)
        {
            if (profile != null || !client.ProbeMiotDeviceInformation()) return null;
            return ConnectionTestResult.Fail(ConnectionTestFailureKind.UnsupportedModel, UnsupportedModelMessage(model));
        }

        private static string UnsupportedModelMessage(string model)
        {
            string text = (model ?? "").Trim();
            return text.Length == 0 ? "该设备的型号暂未适配。" : "该型号（" + text + "）暂未适配。";
        }
    }
}