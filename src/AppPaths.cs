using System;
using System.IO;

namespace MiPurifierNext
{
    internal static class AppPaths
    {
        public const string DataDirectoryName = "PurifierControlOpen";

        public static string ResolveRoot(string localApplicationData)
        {
            if (string.IsNullOrWhiteSpace(localApplicationData))
                throw new InvalidOperationException("无法定位当前用户的本地应用数据目录。");
            return Path.Combine(localApplicationData.Trim(), DataDirectoryName);
        }

        public static string ResolveRoot()
        {
            return ResolveRoot(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        }

        public static void EnsureRoot(string root)
        {
            if (string.IsNullOrWhiteSpace(root))
                throw new InvalidOperationException("用户数据目录为空。");
            Directory.CreateDirectory(root);
            Directory.CreateDirectory(LogDirectory(root));
            string probe = Path.Combine(root, ".write-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllText(probe, "ok");
            }
            finally
            {
                try { if (File.Exists(probe)) File.Delete(probe); } catch { }
            }
        }

        public static string ConfigPath(string root)
        {
            return Path.Combine(root, "config.json");
        }

        public static string CredentialsPath(string root)
        {
            return Path.Combine(root, "credentials.dat");
        }
        public static string LogDirectory(string root)
        {
            return Path.Combine(root, "logs");
        }
    }
}
