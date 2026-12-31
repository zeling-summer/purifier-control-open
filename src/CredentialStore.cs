using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace MiPurifierNext
{
    public sealed class CredentialStore
    {
        private readonly string _path;

        public CredentialStore(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("凭据文件路径为空", "path");
            _path = path;
        }

        public string FilePath { get { return _path; } }

        public DeviceConnection Load()
        {
            if (!File.Exists(_path)) return null;
            try
            {
                byte[] cipher = File.ReadAllBytes(_path);
                byte[] plain = ProtectedData.Unprotect(cipher, null, DataProtectionScope.CurrentUser);
                try
                {
                    string json = Encoding.UTF8.GetString(plain);
                    Dictionary<string, object> data = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
                    if (data == null) throw new InvalidDataException("凭据内容不是有效的连接记录。");
                    string address = ReadString(data, "address");
                    string token = ReadString(data, "token");
                    long deviceId = ReadLong(data, "deviceId");
                    string model = ReadOptionalString(data, "model");
                    return new DeviceConnection(address, token, deviceId, model);
                }
                finally
                {
                    Array.Clear(plain, 0, plain.Length);
                }
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException("保存的设备连接记录无效。", ex);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidDataException("保存的设备连接信息无法由当前 Windows 用户解密。", ex);
            }
            catch (Exception ex)
            {
                if (ex is IOException || ex is UnauthorizedAccessException) throw;
                throw new InvalidDataException("读取设备连接信息失败。", ex);
            }
        }

        public void Save(DeviceConnection connection)
        {
            if (connection == null) throw new ArgumentNullException("connection");
            string directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            Dictionary<string, object> data = new Dictionary<string, object>();
            data["address"] = connection.Address;
            data["token"] = connection.Token;
            data["deviceId"] = connection.DeviceId;
            data["model"] = connection.Model ?? "";
            string json = new JavaScriptSerializer().Serialize(data);
            byte[] plain = Encoding.UTF8.GetBytes(json);
            byte[] cipher;
            try { cipher = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser); }
            finally { Array.Clear(plain, 0, plain.Length); }

            string temp = _path + ".tmp";
            try
            {
                File.WriteAllBytes(temp, cipher);
                if (File.Exists(_path)) File.Replace(temp, _path, null);
                else File.Move(temp, _path);
            }
            finally
            {
                if (File.Exists(temp)) { try { File.Delete(temp); } catch { } }
            }
        }

        public void Delete()
        {
            if (File.Exists(_path)) File.Delete(_path);
            string temp = _path + ".tmp";
            if (File.Exists(temp)) File.Delete(temp);
        }

        private static string ReadString(Dictionary<string, object> data, string key)
        {
            object value;
            if (!data.TryGetValue(key, out value) || value == null) throw new InvalidDataException("连接记录缺少字段：" + key);
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static string ReadOptionalString(Dictionary<string, object> data, string key)
        {
            object value;
            if (!data.TryGetValue(key, out value) || value == null) return "";
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static long ReadLong(Dictionary<string, object> data, string key)
        {
            object value;
            if (!data.TryGetValue(key, out value) || value == null) return 0;
            long parsed;
            if (long.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out parsed)) return parsed;
            throw new InvalidDataException("连接记录字段无效：" + key);
        }
    }
}
