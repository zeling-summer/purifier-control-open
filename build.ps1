# =====================================================================
#  净控开源版构建：csc 直编译为单文件 exe（零第三方运行时依赖）
#  用法：powershell -ExecutionPolicy Bypass -File build.ps1
#  先编译到临时文件，成功后再替换，避免失败时损坏已有可用 exe
# =====================================================================
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$srcDir = Join-Path $root 'src'
$out = Join-Path $root '净控开源版.exe'
$tmp = Join-Path $root '净控开源版.tmp.exe'

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw '找不到 .NET Framework csc.exe' }

# 确保所有 .cs 带 UTF-8 BOM
Get-ChildItem -LiteralPath $srcDir -Filter '*.cs' | ForEach-Object {
    $b = [IO.File]::ReadAllBytes($_.FullName)
    if ($b.Length -lt 3 -or $b[0] -ne 0xEF -or $b[1] -ne 0xBB -or $b[2] -ne 0xBF) {
        [IO.File]::WriteAllText($_.FullName, [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8), (New-Object System.Text.UTF8Encoding($true)))
        Write-Host ("已补 BOM: " + $_.Name)
    }
}

$files = @(Get-ChildItem -LiteralPath $srcDir -Filter '*.cs' | ForEach-Object { $_.FullName } | Sort-Object)
$icon = Join-Path $root 'icons\purifier-control-open.ico'
if (-not (Test-Path -LiteralPath $icon)) { throw '缺少统一图标 icons\purifier-control-open.ico' }

if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force }
$argLine = '/nologo /optimize+ /target:winexe "/out:' + $tmp + '" /r:System.dll /r:System.Core.dll /r:System.Security.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll'
$argLine += ' "/win32icon:' + $icon + '"'
foreach ($f in $files) { $argLine += ' "' + $f + '"' }
$proc = Start-Process -FilePath $csc -ArgumentList $argLine -Wait -NoNewWindow -PassThru
if ($proc.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $tmp)) {
    if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force }
    throw '编译失败，现有 exe 未被改动'
}

Move-Item -LiteralPath $tmp -Destination $out -Force
Write-Host ("构建成功：{0}（{1:N0} 字节）" -f $out, (Get-Item -LiteralPath $out).Length) -ForegroundColor Green
