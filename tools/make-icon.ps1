Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$assets = Join-Path $root 'assets'
New-Item -ItemType Directory -Force -Path $assets | Out-Null

$size = 256
$bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

$left = 10.0; $top = 10.0; $w = 236.0; $h = 236.0; $r = 52.0; $d = $r * 2.0
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$path.AddArc($left, $top, $d, $d, 180, 90)
$path.AddArc($left + $w - $d, $top, $d, $d, 270, 90)
$path.AddArc($left + $w - $d, $top + $h - $d, $d, $d, 0, 90)
$path.AddArc($left, $top + $h - $d, $d, $d, 90, 90)
$path.CloseFigure()

$rect = New-Object System.Drawing.RectangleF $left, $top, $w, $h
$c1 = [System.Drawing.Color]::FromArgb(255, 59, 130, 246)
$c2 = [System.Drawing.Color]::FromArgb(255, 29, 78, 216)
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, $c1, $c2, ([single]45)
$g.FillPath($brush, $path)
$brush.Dispose()

# subtle inner highlight
$hlPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(46, 255, 255, 255)), 2.0
$g.DrawPath($hlPen, $path)
$hlPen.Dispose()

$white = [System.Drawing.Color]::White
$pen = New-Object System.Drawing.Pen $white, 21.0
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawArc($pen, 70, 82, 116, 116, -52, 284)
$g.DrawLine($pen, 128, 58, 128, 132)
$pen.Dispose()
$g.Dispose()

$pngPath = Join-Path $assets 'app-icon.png'
$icoPath = Join-Path $assets 'app.ico'
$bmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()

$png = [System.IO.File]::ReadAllBytes($pngPath)
$stream = [System.IO.File]::Create($icoPath)
$writer = New-Object System.IO.BinaryWriter $stream
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]1)
$writer.Write([Byte]0)
$writer.Write([Byte]0)
$writer.Write([Byte]0)
$writer.Write([Byte]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]32)
$writer.Write([UInt32]$png.Length)
$writer.Write([UInt32]22)
$writer.Write($png)
$writer.Close()
$stream.Close()
Write-Host "Icon written: $icoPath"
