param(
    [string]$Version = "",
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$program = Get-Content -Raw -LiteralPath (Join-Path $root 'src\Program.cs')
if ([string]::IsNullOrWhiteSpace($Version)) {
    $match = [regex]::Match($program, 'public\s+const\s+string\s+Version\s*=\s*"([^"]+)"')
    if (-not $match.Success) { throw "无法从 src\Program.cs 读取版本号。" }
    $Version = $match.Groups[1].Value
}
if ($Version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+([-.][0-9A-Za-z.-]+)?$') { throw "版本号格式无效：$Version" }

$exe = Join-Path $root '净控.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "缺少 净控.exe，请先运行 build.ps1。" }
$fileVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if (-not $fileVersion.ProductVersion.StartsWith($Version, [StringComparison]::OrdinalIgnoreCase)) {
    throw "exe 版本 $($fileVersion.ProductVersion) 与打包版本 $Version 不一致。"
}

if ([string]::IsNullOrWhiteSpace($OutputDir)) { $OutputDir = Join-Path $root 'dist' }
$outFull = [IO.Path]::GetFullPath($OutputDir).TrimEnd('\')
New-Item -ItemType Directory -Path $outFull -Force | Out-Null
$zipPath = Join-Path $outFull ("purifier-control-open-$Version-win.zip")
$stage = Join-Path $env:TEMP ('PurifierControlOpenPackage-' + [Guid]::NewGuid().ToString('N'))

try {
    New-Item -ItemType Directory -Path (Join-Path $stage 'icons') -Force | Out-Null
    Copy-Item -LiteralPath $exe -Destination (Join-Path $stage '净控.exe') -Force
    Copy-Item -LiteralPath (Join-Path $root 'icons\purifier-control-open.ico') -Destination (Join-Path $stage 'icons\purifier-control-open.ico') -Force
    foreach ($name in @('install.ps1', 'install.cmd', 'uninstall.ps1', 'uninstall.cmd', 'README.md', 'LICENSE', 'config.example.json', 'CONTRIBUTING.md', 'SECURITY.md', 'CODE_OF_CONDUCT.md')) {
        Copy-Item -LiteralPath (Join-Path $root $name) -Destination (Join-Path $stage $name) -Force
    }
    New-Item -ItemType Directory -Path (Join-Path $stage 'docs\images') -Force | Out-Null
    foreach ($doc in @('quick-start.md', 'supported-devices.md', 'troubleshooting.md', 'getting-token.md', 'connection-guide.md', 'privacy.md', 'THIRD_PARTY_NOTICES.md')) {
        Copy-Item -LiteralPath (Join-Path $root ('docs\' + $doc)) -Destination (Join-Path $stage ('docs\' + $doc)) -Force
    }
    Copy-Item -Path (Join-Path $root 'docs\images\*.png') -Destination (Join-Path $stage 'docs\images') -Force

    $required = @(
        '净控.exe', 'icons\purifier-control-open.ico', 'install.ps1', 'install.cmd', 'uninstall.ps1',
        'uninstall.cmd', 'README.md', 'LICENSE', 'config.example.json',
        'docs\quick-start.md', 'docs\supported-devices.md', 'docs\troubleshooting.md', 'docs\getting-token.md', 'docs\connection-guide.md', 'docs\privacy.md', 'docs\THIRD_PARTY_NOTICES.md',
        'docs\images\main-window.png', 'docs\images\connection-wizard.png', 'docs\images\connection-wizard-error.png',
        'docs\images\connection-guide.png', 'docs\images\manual-connection.png', 'docs\images\settings-connection.png', 'docs\images\settings-advanced.png'
    )
    foreach ($relative in $required) {
        if (-not (Test-Path -LiteralPath (Join-Path $stage $relative))) { throw "发布包缺少文件：$relative" }
    }
    $forbidden = Get-ChildItem -LiteralPath $stage -Recurse -File | Where-Object {
        $_.Name -in @('config.json', 'credentials.dat', 'credentials.dat.tmp') -or $_.Name -like '*.log' -or
        $_.FullName -match '\\\.scratch\\|\\logs\\|\\回退备份\\'
    }
    if ($forbidden) { throw ("发布暂存区发现不应发布的文件：" + (($forbidden | ForEach-Object { $_.Name }) -join ', ')) }
    $forbiddenExe = Get-ChildItem -LiteralPath $stage -Recurse -File -Filter '*.exe' | Where-Object { $_.Name -ne '净控.exe' }
    if ($forbiddenExe) { throw ("发布暂存区发现额外 exe：" + (($forbiddenExe | ForEach-Object { $_.Name }) -join ', ')) }

    if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipPath -CompressionLevel Optimal -Force
    Write-Host ("已生成发布包：{0}（{1:N0} 字节）" -f $zipPath, (Get-Item -LiteralPath $zipPath).Length)
} finally {
    $tempRoot = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\') + '\'
    $stageFull = [IO.Path]::GetFullPath($stage)
    if ($stageFull.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $stageFull).StartsWith('PurifierControlOpenPackage-')) {
        try { [IO.Directory]::Delete($stageFull, $true) } catch { }
    }
}
