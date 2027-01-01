param(
    [string]$InstallRoot = "",
    [string]$UserDataRoot = "",
    [string]$StartMenuRoot = "",
    [string]$DesktopRoot = "",
    [string]$StartupRoot = "",
    [string]$SandboxRoot = "",
    [switch]$RemoveUserData,
    [switch]$ConfirmRemoveUserData,
    [switch]$NoPrompt
)

$ErrorActionPreference = "Stop"
$appName = "净控"
$exeName = "净控.exe"
$appId = "PurifierControlOpen.Desktop.1"
$localAppData = [Environment]::GetFolderPath('LocalApplicationData')
if ([string]::IsNullOrWhiteSpace($localAppData)) { throw "无法确定当前用户的本地应用数据目录。" }

$customPathsRequested = -not [string]::IsNullOrWhiteSpace($InstallRoot) -or
    -not [string]::IsNullOrWhiteSpace($UserDataRoot) -or
    -not [string]::IsNullOrWhiteSpace($StartMenuRoot) -or
    -not [string]::IsNullOrWhiteSpace($DesktopRoot) -or
    -not [string]::IsNullOrWhiteSpace($StartupRoot)

if ([string]::IsNullOrWhiteSpace($InstallRoot)) { $InstallRoot = Join-Path $localAppData 'Programs\PurifierControlOpen' }
if ([string]::IsNullOrWhiteSpace($UserDataRoot)) { $UserDataRoot = Join-Path $localAppData 'PurifierControlOpen' }
if ([string]::IsNullOrWhiteSpace($StartMenuRoot)) { $StartMenuRoot = [Environment]::GetFolderPath('Programs') }
if ([string]::IsNullOrWhiteSpace($DesktopRoot)) {
    $DesktopRoot = [Environment]::GetFolderPath('DesktopDirectory')
    if ([string]::IsNullOrWhiteSpace($DesktopRoot)) { $DesktopRoot = [Environment]::GetFolderPath('Desktop') }
}
if ([string]::IsNullOrWhiteSpace($StartupRoot)) { $StartupRoot = [Environment]::GetFolderPath('Startup') }

if ($customPathsRequested) {
    if ([string]::IsNullOrWhiteSpace($SandboxRoot)) { throw "自定义路径只允许用于自动化测试，必须同时提供 -SandboxRoot。" }
    $sandboxFull = [IO.Path]::GetFullPath($SandboxRoot).TrimEnd('\')
    $sandboxDrive = [IO.Path]::GetPathRoot($sandboxFull).TrimEnd('\')
    if ([string]::IsNullOrWhiteSpace($sandboxFull) -or $sandboxFull -ieq $sandboxDrive) { throw "拒绝不安全的沙箱路径。" }
    foreach ($candidate in @($InstallRoot, $UserDataRoot, $StartMenuRoot, $DesktopRoot, $StartupRoot)) {
        $candidateFull = [IO.Path]::GetFullPath($candidate).TrimEnd('\')
        if (-not $candidateFull.StartsWith($sandboxFull + '\', [StringComparison]::OrdinalIgnoreCase)) {
            throw "自定义路径必须位于 SandboxRoot 内：$candidate"
        }
    }
}

function Get-SafeDeleteRoot([string]$Path, [string]$ExpectedLeaf) {
    if ([string]::IsNullOrWhiteSpace($Path)) { throw "删除目标为空。" }
    $full = [IO.Path]::GetFullPath($Path).TrimEnd('\')
    $driveRoot = [IO.Path]::GetPathRoot($full).TrimEnd('\')
    $leaf = Split-Path -Leaf $full
    if ([string]::IsNullOrWhiteSpace($full) -or $full -ieq $driveRoot -or
        $full -ieq $env:USERPROFILE.TrimEnd('\') -or $full -ieq $localAppData.TrimEnd('\')) {
        throw "拒绝删除不安全路径：$Path"
    }
    if (-not [string]::Equals($leaf, $ExpectedLeaf, [StringComparison]::OrdinalIgnoreCase)) {
        throw "拒绝对非预期目录执行递归删除：$Path"
    }
    if ($Path -match '(^|[\\/])\.\.([\\/]|$)') { throw "拒绝包含父级跳转的删除路径。" }
    return $full
}

$installFull = Get-SafeDeleteRoot $InstallRoot 'PurifierControlOpen'
$userDataFull = Get-SafeDeleteRoot $UserDataRoot 'PurifierControlOpen'
$startMenuFull = [IO.Path]::GetFullPath($StartMenuRoot).TrimEnd('\')
$desktopFull = [IO.Path]::GetFullPath($DesktopRoot).TrimEnd('\')
$startupFull = [IO.Path]::GetFullPath($StartupRoot).TrimEnd('\')

if ($RemoveUserData) {
    if (-not $NoPrompt) {
        $answer = Read-Host "将永久删除本机保存的连接和设置数据（$userDataFull）。输入 DELETE 确认"
        $RemoveUserData = ($answer.Trim().ToUpperInvariant() -eq 'DELETE')
        if (-not $RemoveUserData) { Write-Host "已取消删除用户数据，稍后仍会卸载程序。" }
    } elseif (-not $ConfirmRemoveUserData) {
        throw "非交互卸载要删除用户数据时，必须同时传入 -ConfirmRemoveUserData。"
    }
}

$targetExe = Join-Path $installFull $exeName
if (Test-Path -LiteralPath $targetExe -PathType Leaf) {
    foreach ($process in @(Get-Process -ErrorAction SilentlyContinue)) {
        try {
            if ($process.Path -and [string]::Equals($process.Path, $targetExe, [StringComparison]::OrdinalIgnoreCase)) {
                Stop-Process -Id $process.Id -Force -ErrorAction Stop
            }
        } catch { }
    }
    Start-Sleep -Milliseconds 300
}

function Get-ShortcutAppUserModelId([string]$path) {
    $shell = $null; $folder = $null; $item = $null
    try {
        $shell = New-Object -ComObject Shell.Application
        $folder = $shell.Namespace((Split-Path -Parent $path))
        if ($null -eq $folder) { return $null }
        $item = $folder.ParseName((Split-Path -Leaf $path))
        if ($null -eq $item) { return $null }
        return [string]$item.ExtendedProperty('System.AppUserModel.ID')
    } catch { return $null }
    finally {
        foreach ($obj in @($item, $folder, $shell)) { if ($null -ne $obj) { try { [Runtime.InteropServices.Marshal]::ReleaseComObject($obj) | Out-Null } catch { } } }
    }
}

$shortcutFiles = @(
    (Join-Path $startMenuFull ($appName + '.lnk')),
    (Join-Path $desktopFull ($appName + '.lnk')),
    (Join-Path $startupFull ($appName + '.lnk'))
)
foreach ($shortcut in $shortcutFiles) {
    if (Test-Path -LiteralPath $shortcut -PathType Leaf) {
        $existingId = Get-ShortcutAppUserModelId $shortcut
        if ([string]::Equals([string]$existingId, $appId, [StringComparison]::Ordinal)) {
            Remove-Item -LiteralPath $shortcut -Force
        } else {
            Write-Host ("保留同名但不属于本程序的快捷方式：{0}" -f $shortcut)
        }
    }
}

$keptUserData = $false
if (Test-Path -LiteralPath $installFull -PathType Container) {
    Set-Location -LiteralPath ([IO.Path]::GetTempPath())
    [IO.Directory]::Delete($installFull, $true)
}

if ($RemoveUserData) {
    if (Test-Path -LiteralPath $userDataFull -PathType Container) {
        Set-Location -LiteralPath ([IO.Path]::GetTempPath())
        [IO.Directory]::Delete($userDataFull, $true)
    }
    Write-Host "已卸载 $appName，并删除本机用户数据。米家 App 中的设备未受影响。"
} else {
    $keptUserData = Test-Path -LiteralPath $userDataFull
    Write-Host "已卸载 $appName，快捷方式和程序目录已清理。米家 App 中的设备未受影响。"
    if ($keptUserData) { Write-Host "用户数据已保留：$userDataFull" }
}

