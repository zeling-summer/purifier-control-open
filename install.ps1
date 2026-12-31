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
$appName = "净控开源版"
$exeName = "净控开源版.exe"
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
foreach ($name in @('uninstall.ps1', 'uninstall.cmd', 'README.md', 'README.en.md', 'LICENSE', 'config.example.json')) {
    $source = Join-Path $sourceDir $name
    if (Test-Path -LiteralPath $source -PathType Leaf) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $installFull $name) -Force
    }
}

if (-not ('PurifierControlOpen.ShortcutNative' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

namespace PurifierControlOpen
{
    public static class ShortcutNative
    {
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

        public static bool SetShortcutIdentity(string shortcutPath, string appId, string iconSpec)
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
    }
}
'@
}

$iconTarget = Join-Path $installFull 'icons\purifier-control-open.ico'
$iconSpec = $iconTarget + ',0'

function New-ShortcutLink([string]$linkPath, [string]$arguments, [string]$description) {
    $parent = Split-Path -Parent $linkPath
    if (-not [string]::IsNullOrWhiteSpace($parent) -and -not (Test-Path -LiteralPath $parent)) {
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
    }
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($linkPath)
    $link.TargetPath = $targetExe
    $link.Arguments = $arguments
    $link.WorkingDirectory = $installFull
    $link.Description = $description
    $link.IconLocation = $iconSpec
    $link.Save()
    if (-not [PurifierControlOpen.ShortcutNative]::SetShortcutIdentity($linkPath, $appId, $iconSpec)) {
        throw "无法写入快捷方式身份：$linkPath"
    }
}

New-ShortcutLink (Join-Path $startMenuFull ($appName + '.lnk')) '' $appName
if ($DesktopShortcut) { New-ShortcutLink (Join-Path $desktopFull ($appName + '.lnk')) '' $appName }
if ($Autostart) { New-ShortcutLink (Join-Path $startupFull ($appName + '.lnk')) '-Hidden' ($appName + ' 开机自启') }

Write-Host ("已安装 {0} 到 {1}" -f $appName, $installFull)
Write-Host "开始菜单快捷方式已创建。用户数据目录未被修改。"

