<#
.SYNOPSIS
    Site görsellerini üretir: favicon.ico, apple-touch-icon.png ve paylaşım önizleme görseli og-image.png.

.DESCRIPTION
    Windows'un yerleşik çizim kütüphanesini (GDI+) kullanır; ek bir program gerekmez.
    Avukat adı veya alt başlık değişirse betiği yeniden çalıştırmanız yeterlidir:

        powershell -ExecutionPolicy Bypass -File tools\generate-brand-images.ps1 -Title "Av. Ad Soyad"

    favicon.svg elle düzenlenir (wwwroot/favicon.svg).
#>
param(
    [string] $Title = "Av. Ad Soyad",
    [string] $Eyebrow = "AVUKATLIK VE HUKUKİ DANIŞMANLIK",
    [string] $Subtitle = "Online randevu · 30 dakikalık ön görüşme",
    [string] $OutputDirectory = (Join-Path $PSScriptRoot "..\src\MizanHukuk.Web\wwwroot")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$Navy = [System.Drawing.ColorTranslator]::FromHtml("#13254a")
$NavyDeep = [System.Drawing.ColorTranslator]::FromHtml("#0b1730")
$Gold = [System.Drawing.ColorTranslator]::FromHtml("#d4b06a")
$Ivory = [System.Drawing.ColorTranslator]::FromHtml("#f2efe7")
$Muted = [System.Drawing.ColorTranslator]::FromHtml("#b9c2d6")

function New-Canvas([int] $width, [int] $height) {
    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    return @{ Bitmap = $bitmap; Graphics = $graphics }
}

# Logodaki terazi; sitedeki SVG ile aynı geometri (34x34 birimlik çizim alanı).
function Draw-Scales($graphics, [float] $x, [float] $y, [float] $scale, [float] $strokeWidth) {
    $state = $graphics.Save()
    $graphics.TranslateTransform($x, $y)
    $graphics.ScaleTransform($scale, $scale)
    $pen = New-Object System.Drawing.Pen $Gold, ($strokeWidth / $scale)
    $pen.StartCap = $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $graphics.DrawLine($pen, 17, 4, 17, 28)      # direk
    $graphics.DrawLine($pen, 9, 28, 25, 28)      # taban
    $graphics.DrawLine($pen, 6, 9, 28, 9)        # kol
    $graphics.DrawPolygon($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 6, 9), (New-Object System.Drawing.PointF 2, 18), (New-Object System.Drawing.PointF 10, 18)))
    $graphics.DrawPolygon($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 28, 9), (New-Object System.Drawing.PointF 24, 18), (New-Object System.Drawing.PointF 32, 18)))
    $graphics.DrawArc($pen, 2, 15.6, 8, 4.8, 0, 180)    # sol kefe
    $graphics.DrawArc($pen, 24, 15.6, 8, 4.8, 0, 180)   # sağ kefe
    $brush = New-Object System.Drawing.SolidBrush $Gold
    $graphics.FillEllipse($brush, 15.6, 2.6, 2.8, 2.8)

    $pen.Dispose(); $brush.Dispose()
    $graphics.Restore($state)
}

function New-IconImage([int] $size) {
    $canvas = New-Canvas $size $size
    $g = $canvas.Graphics
    $radius = [float]($size * 0.2)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $radius, $radius, 180, 90)
    $path.AddArc($size - $radius - 1, 0, $radius, $radius, 270, 90)
    $path.AddArc($size - $radius - 1, $size - $radius - 1, $radius, $radius, 0, 90)
    $path.AddArc(0, $size - $radius - 1, $radius, $radius, 90, 90)
    $path.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush $Navy), $path)
    $scale = $size * 0.8 / 34
    $offset = $size * 0.1
    Draw-Scales $g $offset $offset $scale ([Math]::Max(1.2, $size / 28))
    $g.Dispose()
    return $canvas.Bitmap
}

function Save-Png($bitmap, [string] $path) {
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    "{0,-22} {1,6:N0} KB" -f (Split-Path $path -Leaf), ((Get-Item $path).Length / 1KB)
}

# favicon.ico: içinde 32x32 PNG bulunan ICO dosyası (tüm güncel tarayıcılar destekler).
function Save-Ico($bitmap, [string] $path) {
    $png = New-Object System.IO.MemoryStream
    $bitmap.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $png.ToArray()
    $writer = New-Object System.IO.BinaryWriter ([System.IO.File]::Create($path))
    $writer.Write([UInt16]0); $writer.Write([UInt16]1); $writer.Write([UInt16]1)          # ICONDIR
    $writer.Write([byte]$bitmap.Width); $writer.Write([byte]$bitmap.Height)               # ICONDIRENTRY
    $writer.Write([byte]0); $writer.Write([byte]0); $writer.Write([UInt16]1); $writer.Write([UInt16]32)
    $writer.Write([UInt32]$bytes.Length); $writer.Write([UInt32]22)
    $writer.Write($bytes)
    $writer.Dispose(); $bitmap.Dispose()
    "{0,-22} {1,6:N0} KB" -f (Split-Path $path -Leaf), ((Get-Item $path).Length / 1KB)
}

function New-OpenGraphImage {
    $width = 1200; $height = 630
    $canvas = New-Canvas $width $height
    $g = $canvas.Graphics

    $background = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Point 0, 0), (New-Object System.Drawing.Point $width, $height), $Navy, $NavyDeep
    $g.FillRectangle($background, 0, 0, $width, $height)
    $g.FillRectangle((New-Object System.Drawing.SolidBrush $Gold), 0, 0, $width, 8)

    Draw-Scales $g 90 165 9 5     # 306 piksellik terazi

    $left = 470
    $eyebrowFont = New-Object System.Drawing.Font "Segoe UI Semibold", 20
    $titleFont = New-Object System.Drawing.Font "Georgia", 50
    $subtitleFont = New-Object System.Drawing.Font "Segoe UI", 26
    $titleArea = New-Object System.Drawing.RectangleF $left, 250, ($width - $left - 70), 150

    $g.DrawString($Eyebrow, $eyebrowFont, (New-Object System.Drawing.SolidBrush $Gold), $left, 200)
    $g.DrawString($Title, $titleFont, (New-Object System.Drawing.SolidBrush $Ivory), $titleArea)
    $g.FillRectangle((New-Object System.Drawing.SolidBrush $Gold), $left, 420, 90, 3)
    $g.DrawString($Subtitle, $subtitleFont, (New-Object System.Drawing.SolidBrush $Muted), $left, 445)

    $g.Dispose()
    return $canvas.Bitmap
}

New-Item -ItemType Directory -Force $OutputDirectory | Out-Null
Save-Ico (New-IconImage 32) (Join-Path $OutputDirectory "favicon.ico")
Save-Png (New-IconImage 180) (Join-Path $OutputDirectory "apple-touch-icon.png")
Save-Png (New-OpenGraphImage) (Join-Path $OutputDirectory "og-image.png")
