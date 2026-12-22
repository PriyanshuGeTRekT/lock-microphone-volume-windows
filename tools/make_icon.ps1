# Generates src\MicLock.ico (16-256 px) and docs\icon.png for MicLock using System.Drawing (no extra installs).
# Usage: powershell -ExecutionPolicy Bypass -File tools\make_icon.ps1
# Design: teal->indigo rounded square, white microphone, padlock badge.
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot

function New-RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Render-Icon([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.Clear([System.Drawing.Color]::Transparent)
    $small = $s -le 32
    $m = if ($small) { 0 } else { $s * 0.06 }
    $rad = $s * 0.22
    $tile = New-RoundRect $m $m ($s - 2 * $m) ($s - 2 * $m) $rad

    if (-not $small) {
        $sh = New-RoundRect $m ($m + $s * 0.02) ($s - 2 * $m) ($s - 2 * $m) $rad
        $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(60, 0, 0, 0))), $sh)
    }
    $sky = [System.Drawing.Color]::FromArgb(0x2D, 0xD4, 0xBF); $vio = [System.Drawing.Color]::FromArgb(0x63, 0x66, 0xF1)
    $gb = New-Object System.Drawing.Drawing2D.LinearGradientBrush ((New-Object System.Drawing.RectangleF 0, 0, $s, $s)), $sky, $vio, 45.0
    $g.FillPath($gb, $tile)

    # soft highlight on the upper half
    $g.SetClip($tile)
    $hl = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(34, 255, 255, 255))
    $g.FillEllipse($hl, - $s * 0.3, - $s * 0.75, $s * 1.6, $s * 1.17)
    $g.ResetClip()

    $white = [System.Drawing.Brushes]::White
    $k = if ($small) { 1.15 } else { 1.0 }   # bolder art on tiny sizes
    $cx = $s * 0.43
    # microphone capsule
    $mw = $s * 0.20 * $k; $mh = $s * 0.36 * $k; $mt = $s * 0.17
    $cap = New-RoundRect ($cx - $mw / 2) $mt $mw $mh ($mw / 2)
    $g.FillPath($white, $cap)
    # holder arc + stem + base
    $lw = $s * 0.05 * $k
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $lw
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $aw = $s * 0.34 * $k; $ay = $mt + $mh * 0.30
    $g.DrawArc($pen, ($cx - $aw / 2), $ay, $aw, ($mh * 0.95), 0, 180)
    $sy0 = $ay + $mh * 0.95; $sy1 = $sy0 + $s * 0.09
    $g.DrawLine($pen, $cx, $sy0, $cx, $sy1)
    $g.DrawLine($pen, ($cx - $s * 0.11 * $k), $sy1, ($cx + $s * 0.11 * $k), $sy1)

    # padlock badge, bottom-right
    $dark = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0x12, 0x16, 0x2A))
    $bw = $s * 0.30; $bh = $s * 0.23; $bx = $s * 0.62; $by = $s * 0.62
    $ring = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0x12, 0x16, 0x2A)), ($s * 0.085)
    $shR = $bw * 0.30
    $g.DrawArc($ring, ($bx + $bw / 2 - $shR), ($by - $shR * 1.35), ($shR * 2), ($shR * 2.4), 180, 180)
    $g.DrawLine($ring, ($bx + $bw / 2 - $shR), ($by - $shR * 0.15), ($bx + $bw / 2 - $shR), ($by + $s * 0.02))
    $g.DrawLine($ring, ($bx + $bw / 2 + $shR), ($by - $shR * 0.15), ($bx + $bw / 2 + $shR), ($by + $s * 0.02))
    $outline = New-RoundRect ($bx - $s * 0.03) ($by - $s * 0.03) ($bw + $s * 0.06) ($bh + $s * 0.06) ($s * 0.06)
    $g.FillPath($dark, $outline)
    $shackle = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ($s * 0.035 * $k)
    $g.DrawArc($shackle, ($bx + $bw / 2 - $shR), ($by - $shR * 1.35), ($shR * 2), ($shR * 2.4), 180, 180)
    $g.DrawLine($shackle, ($bx + $bw / 2 - $shR), ($by - $shR * 0.15), ($bx + $bw / 2 - $shR), ($by + $s * 0.01))
    $g.DrawLine($shackle, ($bx + $bw / 2 + $shR), ($by - $shR * 0.15), ($bx + $bw / 2 + $shR), ($by + $s * 0.01))
    $body = New-RoundRect $bx $by $bw $bh ($s * 0.04)
    $g.FillPath($white, $body)
    $g.FillEllipse($dark, ($bx + $bw / 2 - $s * 0.022), ($by + $bh * 0.32), ($s * 0.044), ($s * 0.044))
    $g.Dispose()
    return $bmp
}

function Get-DibBytes([System.Drawing.Bitmap]$b) {
    $w = $b.Width; $h = $b.Height
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms
    $bw.Write([int]40); $bw.Write([int]$w); $bw.Write([int]($h * 2)); $bw.Write([int16]1); $bw.Write([int16]32)
    $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0)
    for ($y = $h - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $w; $x++) {
            $c = $b.GetPixel($x, $y)
            $bw.Write([byte]$c.B); $bw.Write([byte]$c.G); $bw.Write([byte]$c.R); $bw.Write([byte]$c.A)
        }
    }
    $maskRow = [int]([math]::Ceiling($w / 32.0) * 4)
    $bw.Write((New-Object byte[] ($maskRow * $h)))
    $bw.Flush()
    return $ms.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$images = @()
foreach ($n in $sizes) {
    # render large and downsample for smooth edges
    $big = Render-Icon ([math]::Max(256, $n * 4))
    $bmp = New-Object System.Drawing.Bitmap $n, $n, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($big, 0, 0, $n, $n); $g.Dispose(); $big.Dispose()
    if ($n -eq 256) {
        $ms = New-Object System.IO.MemoryStream; $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $data = $ms.ToArray()
        $bmp.Save((Join-Path $root 'docs\icon.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    } else { $data = Get-DibBytes $bmp }
    $images += , @($n, $data)
    $bmp.Dispose()
}

$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($img in $images) {
    $n = $img[0]; $len = $img[1].Length
    $dim = if ($n -ge 256) { 0 } else { $n }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$len); $w.Write([int]$offset)
    $offset += $len
}
foreach ($img in $images) { $w.Write([byte[]]$img[1]) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $root 'src\MicLock.ico'), $out.ToArray())
Write-Output "Wrote src\MicLock.ico and docs\icon.png"
