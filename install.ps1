param(
    [string]$InstallRoot = "",
    [string]$StartMenuRoot = "",
    [string]$DesktopRoot = "",
    [string]$StartupRoot = "",
    [switch]$DesktopShortcut,
    [switch]$Autostart,
    [switch]$NoPrompt
)

$ErrorActionPreference = "Stop"
$appName = "净控"
$exeName = "净控.exe"
$appId = "PurifierControlOpen.Desktop.1"
$sourceDir = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
$localAppData = [Environment]::GetFolderPath('LocalApplicationData')
if ([string]::IsNullOrWhiteSpace($localAppData)) { throw "无法确定当前用户的本地应用数据目录。" }

if ([string]::IsNullOrWhiteSpace($InstallRoot)) {
    $InstallRoot = Join-Path $localAppData 'Programs\PurifierControlOpen'
}
$installFull = [IO.Path]::GetFullPath($InstallRoot).TrimEnd('\')
$driveRoot = [IO.Path]::GetPathRoot($installFull).TrimEnd('\')
if ([string]::IsNullOrWhiteSpace($installFull) -or $installFull -ieq $driveRoot -or $installFull -ieq $env:USERPROFILE.TrimEnd('\')) {
    throw "拒绝使用不安全的安装目录。"
}
if ($sourceDir -ieq $installFull) {
    throw "请在解压后的发布目录运行安装脚本，而不是在已安装目录中运行。"
}

if ([string]::IsNullOrWhiteSpace($StartMenuRoot)) { $StartMenuRoot = [Environment]::GetFolderPath('Programs') }
if ([string]::IsNullOrWhiteSpace($DesktopRoot)) {
    $DesktopRoot = [Environment]::GetFolderPath('DesktopDirectory')
    if ([string]::IsNullOrWhiteSpace($DesktopRoot)) { $DesktopRoot = [Environment]::GetFolderPath('Desktop') }
}
if ([string]::IsNullOrWhiteSpace($StartupRoot)) { $StartupRoot = [Environment]::GetFolderPath('Startup') }
$startMenuFull = [IO.Path]::GetFullPath($StartMenuRoot).TrimEnd('\')
$desktopFull = [IO.Path]::GetFullPath($DesktopRoot).TrimEnd('\')
$startupFull = [IO.Path]::GetFullPath($StartupRoot).TrimEnd('\')

if (-not $NoPrompt) {
    if (-not $PSBoundParameters.ContainsKey('DesktopShortcut')) {
        $answer = Read-Host "创建桌面快捷方式？[y/N]"
        $DesktopShortcut = ($answer -match '^(y|yes)$')
    }
    if (-not $PSBoundParameters.ContainsKey('Autostart')) {
        $answer = Read-Host "开机自动启动？[y/N]"
        $Autostart = ($answer -match '^(y|yes)$')
    }
}

$sourceExe = Join-Path $sourceDir $exeName
$sourceIcon = Join-Path $sourceDir 'icons\purifier-control-open.ico'
if (-not (Test-Path -LiteralPath $sourceExe -PathType Leaf)) { throw "安装包缺少 $exeName。" }
if (-not (Test-Path -LiteralPath $sourceIcon -PathType Leaf)) { throw "安装包缺少 icons\purifier-control-open.ico。" }

$targetExe = Join-Path $installFull $exeName
if (Test-Path -LiteralPath $targetExe -PathType Leaf) {
    $stopped = $false
    foreach ($process in @(Get-Process -ErrorAction SilentlyContinue)) {
        try {
            if ($process.Path -and [string]::Equals($process.Path, $targetExe, [StringComparison]::OrdinalIgnoreCase)) {
                Stop-Process -Id $process.Id -Force -ErrorAction Stop
                $stopped = $true
            }
        } catch { }
    }
    if ($stopped) { Start-Sleep -Milliseconds 500 }
}

New-Item -ItemType Directory -Path (Join-Path $installFull 'icons') -Force | Out-Null
Copy-Item -LiteralPath $sourceExe -Destination $targetExe -Force
Copy-Item -LiteralPath $sourceIcon -Destination (Join-Path $installFull 'icons\purifier-control-open.ico') -Force
foreach ($name in @('uninstall.ps1', 'uninstall.cmd', 'README.md', 'LICENSE', 'config.example.json')) {
    $source = Join-Path $sourceDir $name
    if (Test-Path -LiteralPath $source -PathType Leaf) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $installFull $name) -Force
    }
}

# 连接帮助页引用 docs\getting-token.md / docs\connection-guide.md：安装后也要能读到这些说明。
$sourceDocs = Join-Path $sourceDir 'docs'
if (Test-Path -LiteralPath $sourceDocs -PathType Container) {
    $targetDocs = Join-Path $installFull 'docs'
    New-Item -ItemType Directory -Path $targetDocs -Force | Out-Null
    foreach ($doc in @('connection-guide.md', 'getting-token.md', 'privacy.md', 'quick-start.md', 'supported-devices.md', 'troubleshooting.md', 'THIRD_PARTY_NOTICES.md')) {
        $source = Join-Path $sourceDocs $doc
        if (Test-Path -LiteralPath $source -PathType Leaf) {
            Copy-Item -LiteralPath $source -Destination (Join-Path $targetDocs $doc) -Force
        }
    }
    $sourceImages = Join-Path $sourceDocs 'images'
    if (Test-Path -LiteralPath $sourceImages -PathType Container) {
        $targetImages = Join-Path $targetDocs 'images'
        New-Item -ItemType Directory -Path $targetImages -Force | Out-Null
        foreach ($image in @('main-window.png', 'connection-wizard.png', 'connection-wizard-error.png', 'connection-guide.png', 'xiaomi-import-qr.png', 'xiaomi-import-devices.png', 'manual-connection.png', 'settings-connection.png', 'settings-advanced.png')) {
            $source = Join-Path $sourceImages $image
            if (Test-Path -LiteralPath $source -PathType Leaf) {
                Copy-Item -LiteralPath $source -Destination (Join-Path $targetImages $image) -Force
            }
        }
    }
}

if (-not ('PurifierControlOpen.ShortcutNative' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PurifierControlOpen
{
    public static class ShortcutNative
    {
        [ComImport]
        [Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport, Guid("0000010B-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPersistFile
        {
            void GetClassID(out Guid pClassID);
            [PreserveSig] int IsDirty();
            void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
            void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
            void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
            void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            void GetCount(out uint count);
            void GetAt(uint index, out PROPERTYKEY key);
            void GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
            void SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
            void Commit();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY { public Guid fmtid; public uint pid; }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        private struct PROPVARIANT
        {
            [FieldOffset(0)] public ushort vt;
            [FieldOffset(8)] public IntPtr ptr;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHGetPropertyStoreFromParsingName(
            string path, IntPtr bindContext, uint flags, ref Guid iid,
            [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT value);

        private static void SetString(IPropertyStore store, uint pid, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            PROPERTYKEY key = new PROPERTYKEY();
            key.fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
            key.pid = pid;
            PROPVARIANT pv = new PROPVARIANT();
            pv.vt = 31;
            pv.ptr = Marshal.StringToCoTaskMemUni(value);
            try { store.SetValue(ref key, ref pv); }
            finally { PropVariantClear(ref pv); }
        }

        private static bool SetShortcutIdentity(string shortcutPath, string appId, string iconSpec)
        {
            IPropertyStore store = null;
            try
            {
                Guid iid = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
                SHGetPropertyStoreFromParsingName(shortcutPath, IntPtr.Zero, 2u, ref iid, out store);
                SetString(store, 5u, appId);
                SetString(store, 3u, iconSpec);
                store.Commit();
                return true;
            }
            catch { return false; }
            finally { if (store != null) { try { Marshal.ReleaseComObject(store); } catch { } } }
        }

        public static string GetAppUserModelId(string shortcutPath)
        {
            IPropertyStore store = null;
            try
            {
                Guid iid = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
                SHGetPropertyStoreFromParsingName(shortcutPath, IntPtr.Zero, 2u, ref iid, out store);
                PROPERTYKEY key = new PROPERTYKEY();
                key.fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
                key.pid = 5u;
                PROPVARIANT pv;
                store.GetValue(ref key, out pv);
                try
                {
                    if (pv.vt == 31 && pv.ptr != IntPtr.Zero) return Marshal.PtrToStringUni(pv.ptr) ?? "";
                    return "";
                }
                finally { PropVariantClear(ref pv); }
            }
            catch { return null; }
            finally { if (store != null) { try { Marshal.ReleaseComObject(store); } catch { } } }
        }

        public static void CreateShortcut(
            string shortcutPath,
            string targetPath,
            string arguments,
            string workingDirectory,
            string description,
            string iconPath,
            int iconIndex,
            string appId)
        {
            if (string.IsNullOrWhiteSpace(shortcutPath)) throw new ArgumentException("快捷方式路径不能为空。");
            if (string.IsNullOrWhiteSpace(targetPath)) throw new ArgumentException("快捷方式目标不能为空。");
            string fullShortcut = Path.GetFullPath(shortcutPath);
            string parent = Path.GetDirectoryName(fullShortcut);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            string tempPath = fullShortcut + "." + Guid.NewGuid().ToString("N") + ".tmp.lnk";
            string backupPath = fullShortcut + "." + Guid.NewGuid().ToString("N") + ".bak";
            bool hadOriginal = File.Exists(fullShortcut);
            bool installed = false;
            bool succeeded = false;
            IShellLinkW link = null;
            IPersistFile persist = null;
            try
            {
                try
                {
                    link = (IShellLinkW)new ShellLink();
                    persist = (IPersistFile)link;
                    link.SetPath(targetPath);
                    link.SetArguments(arguments ?? "");
                    link.SetWorkingDirectory(workingDirectory ?? "");
                    link.SetDescription(description ?? "");
                    if (!string.IsNullOrEmpty(iconPath)) link.SetIconLocation(iconPath, iconIndex);
                    persist.Save(tempPath, true);
                }
                finally
                {
                    if (persist != null) { try { Marshal.ReleaseComObject(persist); } catch { } }
                    if (link != null) { try { Marshal.ReleaseComObject(link); } catch { } }
                }
                if (hadOriginal) File.Replace(tempPath, fullShortcut, backupPath, true);
                else File.Move(tempPath, fullShortcut);
                installed = true;
                string iconSpec = string.IsNullOrEmpty(iconPath) ? "" : iconPath + "," + iconIndex;
                if (!SetShortcutIdentity(fullShortcut, appId, iconSpec))
                    throw new InvalidOperationException("无法写入快捷方式身份。");
                succeeded = true;
            }
            catch
            {
                if (installed)
                {
                    try { if (File.Exists(fullShortcut)) File.Delete(fullShortcut); } catch { }
                    if (hadOriginal && File.Exists(backupPath)) { try { File.Move(backupPath, fullShortcut); } catch { } }
                }
                throw;
            }
            finally
            {
                if (File.Exists(tempPath)) { try { File.Delete(tempPath); } catch { } }
                if (succeeded && File.Exists(backupPath)) { try { File.Delete(backupPath); } catch { } }
            }
        }
    }
}
'@
}
$iconTarget = Join-Path $installFull 'icons\purifier-control-open.ico'
$iconSpec = $iconTarget + ',0'

function Test-OtherAppShortcut([string]$linkPath) {
    if (-not (Test-Path -LiteralPath $linkPath -PathType Leaf)) { return $false }
    $existingId = $null
    try { $existingId = [PurifierControlOpen.ShortcutNative]::GetAppUserModelId($linkPath) } catch { $existingId = $null }
    # 同名的 净控.lnk 可能属于别的程序（例如作者私有的旧版净控）：读不到身份也按别人的处理，绝不覆盖。
    return -not [string]::Equals([string]$existingId, $appId, [StringComparison]::Ordinal)
}

function New-ShortcutLink([string]$linkPath, [string]$arguments, [string]$description) {
    if (Test-OtherAppShortcut $linkPath) {
        Write-Host ("同名快捷方式属于其他程序，未覆盖：{0}" -f $linkPath)
        return $false
    }
    [PurifierControlOpen.ShortcutNative]::CreateShortcut(
        $linkPath,
        $targetExe,
        $arguments,
        $installFull,
        $description,
        $iconTarget,
        0,
        $appId)
    return $true
}
$startMenuCreated = New-ShortcutLink (Join-Path $startMenuFull ($appName + '.lnk')) '' $appName
if ($DesktopShortcut) { New-ShortcutLink (Join-Path $desktopFull ($appName + '.lnk')) '' $appName | Out-Null }
if ($Autostart) { New-ShortcutLink (Join-Path $startupFull ($appName + '.lnk')) '-Hidden' ($appName + ' 开机自启') | Out-Null }

Write-Host ("已安装 {0} 到 {1}" -f $appName, $installFull)
if ($startMenuCreated) { Write-Host "开始菜单快捷方式已创建。用户数据目录未被修改。" }
else { Write-Host "已保留不属于本程序的同名开始菜单快捷方式。用户数据目录未被修改。" }

