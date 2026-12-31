$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$src = Join-Path $root 'src'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$out = Join-Path $env:TEMP ('PurifierControlOpenTests-' + [Guid]::NewGuid().ToString('N') + '.exe')
$files = @(Get-ChildItem -LiteralPath $src -Filter '*.cs' -File | ForEach-Object { $_.FullName } | Sort-Object)
$files += Join-Path $PSScriptRoot 'RegressionTests.cs'
$cscArgs = @('/nologo','/target:exe',('/out:' + $out),'/main:MiPurifierNext.Tests.RegressionTests',
    '/r:System.dll','/r:System.Core.dll','/r:System.Security.dll','/r:System.Windows.Forms.dll',
    '/r:System.Drawing.dll','/r:System.Web.Extensions.dll') + $files
try {
    & $csc @cscArgs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $out
    $testExit = $LASTEXITCODE
} finally {
    Remove-Item -LiteralPath $out -Force -ErrorAction SilentlyContinue
}
& (Join-Path $PSScriptRoot 'check-icon.ps1')
$iconExit = $LASTEXITCODE
& (Join-Path $PSScriptRoot 'test-docs.ps1')
$docsExit = $LASTEXITCODE
& (Join-Path $PSScriptRoot 'test-security-scan.ps1')
$scanExit = $LASTEXITCODE
& (Join-Path $PSScriptRoot 'test-package.ps1')
$packageExit = $LASTEXITCODE
& (Join-Path $PSScriptRoot 'test-install.ps1')
$installExit = $LASTEXITCODE
if ($testExit -ne 0) { exit $testExit }
if ($iconExit -ne 0) { exit $iconExit }
if ($docsExit -ne 0) { exit $docsExit }
if ($scanExit -ne 0) { exit $scanExit }
if ($packageExit -ne 0) { exit $packageExit }
exit $installExit
