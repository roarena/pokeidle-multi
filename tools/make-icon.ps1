# Generates src\app.ico (original artwork, no game assets). Each size is drawn separately so small
# sizes stay crisp. Run from anywhere:
#   .\tools\make-icon.ps1                 # default design
#   .\tools\make-icon.ps1 -Design types   # another design
#   .\tools\make-icon.ps1 -PreviewOnly -PreviewPath x.png   # only write a 256 px preview
#
# Designs:
#   types  2x2 tiles with fire / water / grass / electric symbols (the app's icon)
#   egg    a hatching monster egg with spots in the four slot colours
#   tiles  plain 2x2 tiles in the slot colours
param(
    [ValidateSet('egg', 'types', 'tiles')] [string]$Design = 'types',
    [switch]$PreviewOnly,
    [string]$PreviewPath = (Join-Path $PSScriptRoot 'app-icon-preview.png')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$out = Join-Path $PSScriptRoot '..\src\app.ico'
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
function C([string]$hex, [int]$a = 255) { [Drawing.Color]::FromArgb($a, [Drawing.ColorTranslator]::FromHtml($hex)) }
function P([double]$x, [double]$y) { New-Object Drawing.PointF ([float]$x), ([float]$y) }
$slotColors = (C '#3B82F6'), (C '#22C55E'), (C '#F59E0B'), (C '#EC4899')

function New-RoundRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Min($r * 2, [Math]::Min($w, $h))
    if ($d -le 0.5) { $p.AddRectangle((New-Object Drawing.RectangleF $x, $y, $w, $h)); return , $p }
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return , $p
}

function Fill-Gradient($g, $path, [Drawing.RectangleF]$rect, $top, $bottom) {
    $b = New-Object Drawing.Drawing2D.LinearGradientBrush $rect, $top, $bottom, 90.0
    $g.FillPath($b, $path)
    $b.Dispose()
}

function Lighter($c, [int]$by = 40) {
    [Drawing.Color]::FromArgb($c.A, [Math]::Min(255, $c.R + $by), [Math]::Min(255, $c.G + $by), [Math]::Min(255, $c.B + $by))
}

# ---------------------------------------------------------------- designs
# Each draws into the square content box (x, y, size) and gets the full icon size $s for line widths.

function Draw-Egg($g, [float]$x, [float]$y, [float]$box, [int]$s) {
    $w = $box * 0.74; $h = $box * 0.96
    $cx = $x + $box / 2; $t = $y + ($box - $h) / 2; $b = $t + $h
    $egg = New-Object Drawing.Drawing2D.GraphicsPath
    $egg.AddBezier((P $cx $t), (P ($cx + $w * 0.30) $t), (P ($cx + $w / 2) ($t + $h * 0.32)), (P ($cx + $w / 2) ($t + $h * 0.62)))
    $egg.AddBezier((P ($cx + $w / 2) ($t + $h * 0.62)), (P ($cx + $w / 2) ($t + $h * 0.88)), (P ($cx + $w * 0.27) $b), (P $cx $b))
    $egg.AddBezier((P $cx $b), (P ($cx - $w * 0.27) $b), (P ($cx - $w / 2) ($t + $h * 0.88)), (P ($cx - $w / 2) ($t + $h * 0.62)))
    $egg.AddBezier((P ($cx - $w / 2) ($t + $h * 0.62)), (P ($cx - $w / 2) ($t + $h * 0.32)), (P ($cx - $w * 0.30) $t), (P $cx $t))
    $egg.CloseFigure()
    $rect = New-Object Drawing.RectangleF ($cx - $w / 2), $t, $w, $h
    Fill-Gradient $g $egg $rect (C '#FFF8E7') (C '#EBD6AA')

    # Spots in the slot colours, clipped to the egg.
    $state = $g.Save()
    $g.SetClip($egg)
    $spots = @(
        @(0.30, 0.36, 0.20, 0), @(0.70, 0.52, 0.24, 1), @(0.34, 0.74, 0.22, 2), @(0.66, 0.88, 0.16, 3),
        @(0.86, 0.30, 0.12, 3), @(0.12, 0.56, 0.12, 1))
    foreach ($sp in $spots) {
        $d = $w * $sp[2]
        $sx = $cx - $w / 2 + $w * $sp[0] - $d / 2; $sy = $t + $h * $sp[1] - $d / 2
        $sb = New-Object Drawing.SolidBrush $slotColors[$sp[3]]
        $g.FillEllipse($sb, $sx, $sy, $d, $d)
        $sb.Dispose()
    }
    # Soft highlight, upper left.
    $hl = New-Object Drawing.SolidBrush (C '#FFFFFF' 70)
    $g.FillEllipse($hl, $cx - $w * 0.36, $t + $h * 0.12, $w * 0.26, $h * 0.30)
    $g.Restore($state)

    # Hatching crack across the upper third.
    if ($s -ge 24) {
        $pen = New-Object Drawing.Pen (C '#4A3B2C'), ([Math]::Max(1.2, $s * 0.028))
        $pen.LineJoin = 'Round'; $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
        $cy = $t + $h * 0.40
        $pts = [Drawing.PointF[]]@(
            (P ($cx - $w * 0.47) ($cy + $h * 0.02)), (P ($cx - $w * 0.30) ($cy - $h * 0.07)),
            (P ($cx - $w * 0.14) ($cy + $h * 0.05)), (P ($cx + $w * 0.02) ($cy - $h * 0.07)),
            (P ($cx + $w * 0.18) ($cy + $h * 0.05)), (P ($cx + $w * 0.34) ($cy - $h * 0.06)),
            (P ($cx + $w * 0.47) ($cy + $h * 0.01)))
        $g.DrawLines($pen, $pts)
        $pen.Dispose()
    }
    $outline = New-Object Drawing.Pen (C '#000000' 60), ([Math]::Max(1, $s / 128))
    $g.DrawPath($outline, $egg)
}

function Draw-TypeGlyph($g, [int]$kind, [float]$cx, [float]$cy, [float]$u) {
    # u = glyph height. White symbols: 0 fire, 1 water, 2 grass, 3 electric.
    $white = New-Object Drawing.SolidBrush (C '#FFFFFF' 245)
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    switch ($kind) {
        0 { # flame: a teardrop with a flicked tip and a notch
            $t = $cy - $u * 0.50; $b = $cy + $u * 0.46; $r = $u * 0.34
            $p.AddBezier((P ($cx + $u * 0.06) $t), (P ($cx + $u * 0.10) ($cy - $u * 0.18)), (P ($cx + $r) ($cy - $u * 0.10)), (P ($cx + $r) ($cy + $u * 0.14)))
            $p.AddBezier((P ($cx + $r) ($cy + $u * 0.14)), (P ($cx + $r) ($b)), (P ($cx - $r) ($b)), (P ($cx - $r) ($cy + $u * 0.14)))
            $p.AddBezier((P ($cx - $r) ($cy + $u * 0.14)), (P ($cx - $r) ($cy - $u * 0.06)), (P ($cx - $u * 0.16) ($cy - $u * 0.12)), (P ($cx - $u * 0.12) ($cy - $u * 0.26)))
            $p.AddBezier((P ($cx - $u * 0.12) ($cy - $u * 0.26)), (P ($cx - $u * 0.02) ($cy - $u * 0.12)), (P ($cx + $u * 0.02) ($cy - $u * 0.34)), (P ($cx + $u * 0.06) $t))
            $p.CloseFigure()
        }
        1 { # water drop
            $t = $cy - $u * 0.50; $r = $u * 0.32; $mid = $cy + $u * 0.16
            $p.AddBezier((P $cx $t), (P ($cx + $u * 0.06) ($cy - $u * 0.30)), (P ($cx + $r) ($cy - $u * 0.10)), (P ($cx + $r) $mid))
            $p.AddArc($cx - $r, $mid - $r, $r * 2, $r * 2, 0, 180)
            $p.AddBezier((P ($cx - $r) $mid), (P ($cx - $r) ($cy - $u * 0.10)), (P ($cx - $u * 0.06) ($cy - $u * 0.30)), (P $cx $t))
            $p.CloseFigure()
        }
        2 { # leaf (lens shape, tilted) with a vein
            $m = New-Object Drawing.Drawing2D.Matrix
            $m.RotateAt(-40, (P $cx $cy))
            $L = $u * 0.52; $W = $u * 0.30
            $p.AddBezier((P $cx ($cy - $L)), (P ($cx + $W * 1.3) ($cy - $L * 0.4)), (P ($cx + $W * 1.1) ($cy + $L * 0.6)), (P $cx ($cy + $L)))
            $p.AddBezier((P $cx ($cy + $L)), (P ($cx - $W * 1.1) ($cy + $L * 0.6)), (P ($cx - $W * 1.3) ($cy - $L * 0.4)), (P $cx ($cy - $L)))
            $p.CloseFigure()
            $p.Transform($m)
            $g.FillPath($white, $p)
            if ($u -ge 14) {
                $vein = New-Object Drawing.Drawing2D.GraphicsPath
                $vein.AddLine((P $cx ($cy - $L * 0.6)), (P $cx ($cy + $L * 1.15)))
                $vein.Transform($m)
                $pen = New-Object Drawing.Pen $slotColors[1], ([Math]::Max(1, $u * 0.07))
                $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
                $g.DrawPath($pen, $vein)
            }
            return
        }
        3 { # lightning bolt
            $pts = [Drawing.PointF[]]@(
                (P ($cx + $u * 0.12) ($cy - $u * 0.52)), (P ($cx - $u * 0.30) ($cy + $u * 0.08)),
                (P ($cx - $u * 0.02) ($cy + $u * 0.08)), (P ($cx - $u * 0.14) ($cy + $u * 0.52)),
                (P ($cx + $u * 0.30) ($cy - $u * 0.10)), (P ($cx + $u * 0.02) ($cy - $u * 0.10)))
            $p.AddPolygon($pts)
        }
    }
    $g.FillPath($white, $p)
}

function Draw-Tiles($g, [float]$x, [float]$y, [float]$box, [int]$s, [bool]$glyphs) {
    $small = $s -le 24
    $gap = if ($small) { [Math]::Max(1.5, $box * 0.1) } else { $box * 0.11 }
    $tile = ($box - $gap) / 2
    $colors = if ($glyphs) { (C '#EF4444'), (C '#3B82F6'), (C '#22C55E'), (C '#EAB308') } else { $slotColors }
    for ($i = 0; $i -lt 4; $i++) {
        $tx = $x + ($i % 2) * ($tile + $gap)
        $ty = $y + [Math]::Floor($i / 2) * ($tile + $gap)
        $path = New-RoundRect $tx $ty $tile $tile ($tile * 0.26)
        Fill-Gradient $g $path (New-Object Drawing.RectangleF $tx, $ty, $tile, $tile) (Lighter $colors[$i]) $colors[$i]
        if ($glyphs -and $s -ge 20) { Draw-TypeGlyph $g $i ($tx + $tile / 2) ($ty + $tile / 2) ($tile * 0.64) }
    }
}

# ---------------------------------------------------------------- render

function New-IconBitmap([int]$s) {
    $bmp = New-Object Drawing.Bitmap $s, $s, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([Drawing.Color]::Transparent)

    $small = $s -le 24
    if (-not $small) {
        # Dark rounded square with a soft vertical gradient.
        $inset = $s * 0.04; $bgSize = $s - 2 * $inset
        $bg = New-RoundRect $inset $inset $bgSize $bgSize ($s * 0.22)
        Fill-Gradient $g $bg (New-Object Drawing.RectangleF $inset, $inset, $bgSize, $bgSize) (C '#2A2F3A') (C '#12151B')
        $g.DrawPath((New-Object Drawing.Pen (C '#FFFFFF' 40), ([Math]::Max(1, $s / 128))), $bg)
    }
    $pad = if ($small) { $s * 0.04 } else { $s * 0.17 }
    $box = $s - 2 * $pad
    switch ($Design) {
        'egg' { Draw-Egg $g $pad $pad $box $s }
        'types' { Draw-Tiles $g $pad $pad $box $s $true }
        'tiles' { Draw-Tiles $g $pad $pad $box $s $false }
    }
    $g.Dispose()
    return , $bmp
}

# 32-bit BMP (DIB) entry: BITMAPINFOHEADER, bottom-up BGRA pixels, then an all-zero AND mask.
function ConvertTo-DibEntry([Drawing.Bitmap]$bmp) {
    $s = $bmp.Width
    $ms = New-Object IO.MemoryStream
    $w = New-Object IO.BinaryWriter $ms
    $w.Write([UInt32]40); $w.Write([Int32]$s); $w.Write([Int32]($s * 2))
    $w.Write([UInt16]1); $w.Write([UInt16]32); $w.Write([UInt32]0)
    $w.Write([UInt32]($s * $s * 4)); $w.Write([Int32]0); $w.Write([Int32]0); $w.Write([UInt32]0); $w.Write([UInt32]0)
    for ($y = $s - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $s; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $w.Write([byte]$c.B); $w.Write([byte]$c.G); $w.Write([byte]$c.R); $w.Write([byte]$c.A)
        }
    }
    $maskRow = [Math]::Ceiling($s / 32) * 4
    $w.Write((New-Object byte[] ($maskRow * $s)))
    $w.Flush()
    return , $ms.ToArray()
}

if ($PreviewOnly) {
    foreach ($s in 256, 48, 32, 16) {
        $bmp = New-IconBitmap $s
        $path = if ($s -eq 256) { $PreviewPath } else { $PreviewPath -replace '\.png$', "-$s.png" }
        $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    }
    Write-Host "Wrote previews for '$Design' next to $PreviewPath"
    return
}

# Multi-size .ico: BMP entries for the small sizes, PNG for 256 px (the standard layout).
$images = foreach ($s in $sizes) {
    $bmp = New-IconBitmap $s
    if ($s -ge 256) {
        $ms = New-Object IO.MemoryStream
        $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
        $bmp.Save($PreviewPath, [Drawing.Imaging.ImageFormat]::Png)
        $bytes = $ms.ToArray()
    } else {
        $bytes = ConvertTo-DibEntry $bmp
    }
    $bmp.Dispose()
    , $bytes
}
$fs = [IO.File]::Create($out)
$w = New-Object IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$images[$i].Length); $w.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write($img) }
$w.Close()
Write-Host "Wrote $out ('$Design', $($sizes -join ', ') px) and preview $PreviewPath"
