$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$sourcePath = Join-Path $root 'assets\purifier-control-open-icon-source.jpg'
$iconDir = Join-Path $root 'icons'
if (-not (Test-Path -LiteralPath $iconDir)) { New-Item -ItemType Directory -Path $iconDir | Out-Null }
if (-not (Test-Path -LiteralPath $sourcePath)) { throw "缺少图标源图：$sourcePath" }
$out = Join-Path $iconDir 'purifier-control-open.ico'
$sizes = @(16,20,24,32,40,48,64,128,256)

# 参考图的浅色圆角方块位于 (205,205)-(819,819)，裁掉外围背景后生成透明圆角图标。
function New-RoundPath([single]$x,[single]$y,[single]$w,[single]$h,[single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [single][Math]::Min($r * 2, [Math]::Min($w,$h))
    $p.AddArc($x,$y,$d,$d,180,90)
    $p.AddArc($x+$w-$d,$y,$d,$d,270,90)
    $p.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90)
    $p.AddArc($x,$y+$h-$d,$d,$d,90,90)
    $p.CloseFigure()
    return $p
}

$source = [System.Drawing.Bitmap]::new($sourcePath)
try {
    $cropRect = New-Object System.Drawing.Rectangle(205,205,614,614)
    $crop = $source.Clone($cropRect, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $master = New-Object System.Drawing.Bitmap(614,614,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $mg = [System.Drawing.Graphics]::FromImage($master)
        try {
            $mg.Clear([System.Drawing.Color]::Transparent)
            $mg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $mg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $mg.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $clip = New-RoundPath 0 0 614 614 145
            try {
                $mg.SetClip($clip)
                $mg.DrawImage($crop, 0, 0, 614, 614)
                $mg.ResetClip()
            } finally { $clip.Dispose() }
        } finally { $mg.Dispose() }

        $entries = @()
        foreach ($size in $sizes) {
            $bmp = New-Object System.Drawing.Bitmap($size,$size,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            try {
                $g.Clear([System.Drawing.Color]::Transparent)
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                $g.DrawImage($master, 0, 0, $size, $size)
            } finally { $g.Dispose() }
            $ms = New-Object System.IO.MemoryStream
            $bmp.Save($ms,[System.Drawing.Imaging.ImageFormat]::Png)
            $entries += [pscustomobject]@{ Size=$size; Bytes=$ms.ToArray() }
            $ms.Dispose(); $bmp.Dispose()
        }
        $master.Dispose()
    } finally { $crop.Dispose() }
} finally { $source.Dispose() }

$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)
try {
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$entries.Count)
    $offset = 6 + 16*$entries.Count
    foreach ($e in $entries) {
        $dim = if ($e.Size -eq 256) { 0 } else { $e.Size }
        $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$e.Bytes.Length); $bw.Write([uint32]$offset)
        $offset += $e.Bytes.Length
    }
    foreach ($e in $entries) { $bw.Write($e.Bytes) }
    $bw.Flush()
} finally { $bw.Close(); $fs.Dispose() }
Write-Host ("已生成 {0}（{1} 个尺寸，{2:N0} 字节）" -f $out,$entries.Count,(Get-Item -LiteralPath $out).Length)
try {
    $member = '[System.Runtime.InteropServices.DllImport("shell32.dll")] public static extern void SHChangeNotify(int eventId, uint flags, System.IntPtr item1, System.IntPtr item2);'
    Add-Type -Namespace MiPurifierIcon -Name ShellNotify -MemberDefinition $member
    [MiPurifierIcon.ShellNotify]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
} catch { }