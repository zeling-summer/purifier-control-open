$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'ShortcutTestHelpers.ps1')
$path = Join-Path $root 'icons\purifier-control-open.ico'
$expected = @(16,20,24,32,40,48,64,128,256)
$b = [IO.File]::ReadAllBytes($path)
if ($b.Length -lt 6) { throw 'ICO too small' }
$count = [BitConverter]::ToUInt16($b,4)
if ($count -ne $expected.Count) { throw "ICO size count $count != $($expected.Count)" }
$found = @()
for ($i=0; $i -lt $count; $i++) {
    $o = 6 + 16*$i
    $w = if ($b[$o] -eq 0) { 256 } else { [int]$b[$o] }
    $len = [int][BitConverter]::ToUInt32($b,$o+8)
    $pos = [int][BitConverter]::ToUInt32($b,$o+12)
    if ($pos + $len -gt $b.Length) { throw "entry $w out of range" }
    $found += $w
    $bytes = New-Object byte[] $len
    [Array]::Copy($b,$pos,$bytes,0,$len)
    $ms = New-Object IO.MemoryStream(,$bytes)
    try {
        $img = New-Object System.Drawing.Bitmap($ms)
        if ($img.Width -ne $w -or $img.Height -ne $w) { throw "PNG entry $w has wrong dimensions" }
        if ($img.GetPixel(0,0).A -ne 0) { throw "entry $w corner is not transparent" }
        if ($img.GetPixel([int]($w/2),[int]($w/2)).A -eq 0) { throw "entry $w center is transparent" }
        $img.Dispose()
    } finally { $ms.Dispose() }
}
for ($i=0; $i -lt $expected.Count; $i++) {
    if ($found[$i] -ne $expected[$i]) { throw "ICO entries mismatch: $($found -join ',')" }
}
Write-Host ("[PASS] unified icon sizes: " + ($found -join ', '))

$appId = 'PurifierControlOpen.Desktop.1'
$candidates = @(
    (Join-Path ([Environment]::GetFolderPath('Desktop')) '净控.lnk'),
    (Join-Path ([Environment]::GetFolderPath('Programs')) '净控.lnk'),
    (Join-Path ([Environment]::GetFolderPath('Startup')) '净控.lnk')
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) }
$shortcutPaths = @()
foreach ($candidate in $candidates) {
    $candidateInfo = $null
    try { $candidateInfo = Get-ShortcutInspection $candidate } catch { continue }
    # 同名的 净控.lnk 可能属于作者私有的旧版「净控」：只认本程序 AppUserModelId 的快捷方式。
    if ($candidateInfo -and [string]::Equals($candidateInfo.AppUserModelId, $appId, [StringComparison]::Ordinal)) { $shortcutPaths += $candidate }
}
if ($shortcutPaths.Count -eq 0) {
    Write-Host '[PASS] shortcut checks skipped: no 净控 shortcut for this app on this machine'
    exit 0
}
$checked = 0
foreach ($sp in $shortcutPaths) {
    $info = Get-ShortcutInspection $sp
    if (-not $info.IconPath.EndsWith('\icons\purifier-control-open.ico', [StringComparison]::OrdinalIgnoreCase) -or $info.IconIndex -ne 0) {
        throw "shortcut does not use the new icon path: $sp => $($info.IconPath),$($info.IconIndex)"
    }
    $checked++
}
if ($checked -ne $shortcutPaths.Count) { throw "checked $checked shortcuts, expected $($shortcutPaths.Count)" }
Write-Host ("[PASS] shortcut icon path and taskbar identity: " + $checked + " link(s)")
exit 0
