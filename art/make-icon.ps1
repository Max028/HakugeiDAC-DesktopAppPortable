# Builds HakugeiDesk/Assets/app.ico from art/hakugei-logo.svg with WPF's renderer (no external tools).
# The logo is drawn on a white disc cut to its outer ring, transparent outside, so it stays visible on dark taskbars.
# Usage (Windows PowerShell): powershell -File art/make-icon.ps1
param(
    [string]$Svg = (Join-Path $PSScriptRoot 'hakugei-logo.svg'),
    [string]$Out = (Join-Path $PSScriptRoot '..\HakugeiDesk\Assets\app.ico'),
    [string]$Preview = ''
)
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
$ErrorActionPreference = 'Stop'

[xml]$doc = Get-Content -LiteralPath $Svg -Raw
$ns = @{ s = 'http://www.w3.org/2000/svg' }
$black = New-Object System.Windows.Media.GeometryGroup
$white = New-Object System.Windows.Media.GeometryGroup
$ring = $null
# Only the shapes of the logo group: the background rect and the rounded square around the circle are left out.
foreach ($node in (Select-Xml -Xml $doc -Namespace $ns -XPath '//s:g//s:path | //s:g//s:polygon').Node) {
    $data = if ($node.LocalName -eq 'path') { $node.d } else {
        $n = ($node.points -split '[\s,]+' | Where-Object { $_ }) ; 'M' + (($n | ForEach-Object { $_ }) -join ' ') + 'Z'
    }
    $geometry = [System.Windows.Media.Geometry]::Parse('F1 ' + $data)   # F1 = nonzero, the SVG default
    $isWhite = $node.class -eq 'cls-1'
    if ($isWhite -and $data.StartsWith('M0,894')) { continue }          # the rounded square outside the ring
    if ($isWhite) { [void]$white.Children.Add($geometry) } else {
        [void]$black.Children.Add($geometry)
        if ($ring -eq $null -or $geometry.Bounds.Width -gt $ring.Width) { $ring = $geometry.Bounds }
    }
}
"ring: $ring"

function Render([int]$size) {
    $margin = $ring.Width * 0.012
    $scale = $size / ($ring.Width + 2 * $margin)
    $visual = New-Object System.Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    $dc.PushTransform((New-Object System.Windows.Media.ScaleTransform $scale, $scale))
    $dc.PushTransform((New-Object System.Windows.Media.TranslateTransform (-$ring.X + $margin), (-$ring.Y + $margin)))
    $center = New-Object System.Windows.Point ($ring.X + $ring.Width / 2), ($ring.Y + $ring.Height / 2)
    $dc.DrawEllipse([System.Windows.Media.Brushes]::White, $null, $center, $ring.Width / 2 - 1, $ring.Height / 2 - 1)
    $dc.DrawGeometry([System.Windows.Media.Brushes]::White, $null, $white)
    $dc.DrawGeometry([System.Windows.Media.Brushes]::Black, $null, $black)
    $dc.Close()
    $bitmap = New-Object System.Windows.Media.Imaging.RenderTargetBitmap $size, $size, 96, 96, ([System.Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = New-Object System.IO.MemoryStream
    $encoder.Save($stream)
    , $stream.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$pngs = foreach ($s in $sizes) { , (Render $s) }
if ($Preview) { [System.IO.File]::WriteAllBytes($Preview, (Render 512)) }

$file = [System.IO.File]::Create([System.IO.Path]::GetFullPath($Out))
$w = New-Object System.IO.BinaryWriter $file
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $b = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
"written: $Out"
