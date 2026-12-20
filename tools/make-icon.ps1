# Gera o ícone do FonteMt2BR ("BR" dourado pincelado sobre mancha vermelha) em src\app.ico.
# Uso: powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-icon.ps1 [-Font "Brush Script MT"] [-Preview arquivo.png]
param(
    [string]$Out = (Join-Path $PSScriptRoot '..\src\app.ico'),
    [string]$Preview = '',
    [string]$Font = 'Brush Script MT',
    [double]$Skew = 0.0,
    [switch]$PreviewOnly
)
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

function C([int]$a, [int]$r, [int]$g, [int]$b) { [System.Drawing.Color]::FromArgb($a, $r, $g, $b) }

function New-IconBitmap([int]$S) {
    $bmp = New-Object System.Drawing.Bitmap $S, $S, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.ScaleTransform([single]($S / 256.0), [single]($S / 256.0))

    # fundo: quadrado escuro arredondado
    $bg = New-Object System.Drawing.Drawing2D.GraphicsPath
    $r = 44
    $bg.AddArc(4, 4, $r, $r, 180, 90); $bg.AddArc(252 - $r, 4, $r, $r, 270, 90)
    $bg.AddArc(252 - $r, 252 - $r, $r, $r, 0, 90); $bg.AddArc(4, 252 - $r, $r, $r, 90, 90); $bg.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush (C 255 14 8 6)), $bg)
    $g.SetClip($bg)

    # mancha vermelha (manchas de tinta sobrepostas, posições fixas)
    $blobs = @(
        @(128, 132, 92, 78), @(84, 118, 46, 54), @(176, 104, 50, 44), @(168, 170, 56, 46),
        @(92, 178, 50, 40), @(132, 82, 54, 36), @(206, 150, 26, 30), @(56, 150, 24, 22),
        @(196, 64, 10, 10), @(214, 86, 7, 7), @(48, 92, 8, 8), @(120, 214, 30, 16)
    )
    foreach ($b in $blobs) {
        $p = New-Object System.Drawing.Drawing2D.GraphicsPath
        $p.AddEllipse([single]($b[0] - $b[2]), [single]($b[1] - $b[3]), [single](2 * $b[2]), [single](2 * $b[3]))
        $pb = New-Object System.Drawing.Drawing2D.PathGradientBrush $p
        $pb.CenterColor = C 255 196 24 14
        $pb.SurroundColors = @((C 255 110 8 6))
        $g.FillPath($pb, $p)
    }
    # respingos
    $sb = New-Object System.Drawing.SolidBrush (C 255 150 14 10)
    foreach ($d in @(@(204, 50, 6), @(222, 120, 4), @(40, 196, 5), @(60, 60, 3), @(226, 196, 4))) {
        $g.FillEllipse($sb, [single]($d[0] - $d[2]), [single]($d[1] - $d[2]), [single](2 * $d[2]), [single](2 * $d[2]))
    }

    # texto "BR"
    $ff = New-Object System.Drawing.FontFamily $Font
    $style = if ($ff.IsStyleAvailable([System.Drawing.FontStyle]::Bold)) { [System.Drawing.FontStyle]::Bold } else { [System.Drawing.FontStyle]::Regular }
    $tp = New-Object System.Drawing.Drawing2D.GraphicsPath
    $sf = New-Object System.Drawing.StringFormat
    $tp.AddString('BR', $ff, [int]$style, 200, (New-Object System.Drawing.PointF 0, 0), $sf)
    # inclina (opcional) e centraliza/escala para caber
    if ($Skew -ne 0) { $tp.Transform((New-Object System.Drawing.Drawing2D.Matrix 1, 0, ([single]$Skew), 1, 0, 0)) }
    $bb = $tp.GetBounds()
    $scale = [Math]::Min(196 / $bb.Width, 150 / $bb.Height)
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate([single](128), [single](134))
    $m.Scale([single]$scale, [single]$scale)
    $m.Translate([single](-($bb.X + $bb.Width / 2)), [single](-($bb.Y + $bb.Height / 2)))
    $tp.Transform($m)
    $tb = $tp.GetBounds()

    # sombra
    $sh = $tp.Clone(); $sm = New-Object System.Drawing.Drawing2D.Matrix; $sm.Translate(5, 6); $sh.Transform($sm)
    $g.FillPath((New-Object System.Drawing.SolidBrush (C 170 20 0 0)), $sh)
    # contorno escuro
    $pen = New-Object System.Drawing.Pen (C 255 58 12 2), ([single]10); $pen.LineJoin = 'Round'
    $g.DrawPath($pen, $tp)
    # preenchimento dourado (creme em cima -> laranja embaixo)
    $lg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.PointF 0, $tb.Top), (New-Object System.Drawing.PointF 0, $tb.Bottom), (C 255 255 246 205), (C 255 226 92 18)
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend 4
    $blend.Colors = @((C 255 255 248 214), (C 255 250 214 128), (C 255 240 160 60), (C 255 214 80 14))
    $blend.Positions = @([single]0, [single]0.35, [single]0.7, [single]1)
    $lg.InterpolationColors = $blend
    $g.FillPath($lg, $tp)
    # brilho fino por dentro
    $g.DrawPath((New-Object System.Drawing.Pen (C 90 255 255 230), ([single]2)), $tp)

    $g.ResetClip()
    $g.Dispose()
    return $bmp
}

if ($Preview) {
    $b = New-IconBitmap 256
    $sheet = New-Object System.Drawing.Bitmap 420, 266
    $sg = [System.Drawing.Graphics]::FromImage($sheet)
    $sg.Clear((C 255 40 40 40))
    $sg.DrawImage($b, 5, 5, 256, 256)
    $x = 272
    foreach ($s in 48, 32, 16) { $small = New-IconBitmap $s; $sg.DrawImage($small, $x, 10, $s, $s); $x += $s + 12 }
    $sg.InterpolationMode = 'NearestNeighbor'; $sg.PixelOffsetMode = 'Half'
    $sg.DrawImage((New-IconBitmap 32), 272, 100, 128, 128)
    $sheet.Save($Preview)
    if ($PreviewOnly) { return }
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()
foreach ($s in $sizes) {
    $b = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    $b.Dispose()
}

# ICO com imagens PNG (Windows Vista+)
$fs = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $d = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $bw.Write([byte]$d); $bw.Write([byte]$d); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngs[$i].Length); $bw.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Flush()
$full = Join-Path (Resolve-Path (Split-Path $Out)).Path (Split-Path $Out -Leaf)
[System.IO.File]::WriteAllBytes($full, $fs.ToArray())
Write-Host "Icone gerado: $full"
