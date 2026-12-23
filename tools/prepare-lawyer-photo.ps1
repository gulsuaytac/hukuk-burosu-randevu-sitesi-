# Prepares the lawyer photo for the website:
#   - crops to a 4:5 portrait (keeps the top of the image, where the face usually is)
#   - resizes to 720x900 and saves as JPEG (quality 85)
#   - re-draws the pixels into a new image, so EXIF data (GPS location, phone model, date) is NOT copied
#
# Usage:
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools/prepare-lawyer-photo.ps1 -Source "C:\path\to\photo.jpg"
# Output: src/MizanHukuk.Web/wwwroot/img/avukat.jpg

param(
    [Parameter(Mandatory = $true)] [string] $Source,
    [double] $TopBias = 0.15,  # 0 = keep the very top, 0.5 = centered crop
    # Optional manual crop (pixels in the source image). Height is derived from width (4:5).
    [int] $CropX = -1,
    [int] $CropY = -1,
    [int] $CropWidth = -1
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'src/MizanHukuk.Web/wwwroot/img'
$outFile = Join-Path $outDir 'avukat.jpg'
New-Item -ItemType Directory -Force $outDir | Out-Null

$width = 720; $height = 900
$image = [System.Drawing.Image]::FromFile((Resolve-Path $Source))
try {
    # Respect the phone's rotation flag (EXIF orientation) before cropping.
    $orientationId = 0x0112
    if ($image.PropertyIdList -contains $orientationId) {
        switch ($image.GetPropertyItem($orientationId).Value[0]) {
            3 { $image.RotateFlip([System.Drawing.RotateFlipType]::Rotate180FlipNone) }
            6 { $image.RotateFlip([System.Drawing.RotateFlipType]::Rotate90FlipNone) }
            8 { $image.RotateFlip([System.Drawing.RotateFlipType]::Rotate270FlipNone) }
        }
    }

    $targetRatio = $width / $height
    if ($CropWidth -gt 0) {
        $cropW = $CropWidth; $cropH = [int]($cropW / $targetRatio); $x = $CropX; $y = $CropY
    } elseif ($image.Width / $image.Height -gt $targetRatio) {
        $cropH = $image.Height; $cropW = [int]($cropH * $targetRatio)
        $x = [int](($image.Width - $cropW) / 2); $y = 0
    } else {
        $cropW = $image.Width; $cropH = [int]($cropW / $targetRatio)
        $x = 0; $y = [int](($image.Height - $cropH) * $TopBias)
    }

    $canvas = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($canvas)
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.DrawImage($image, (New-Object System.Drawing.Rectangle 0, 0, $width, $height), $x, $y, $cropW, $cropH, [System.Drawing.GraphicsUnit]::Pixel)
    $graphics.Dispose()

    $codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $params = New-Object System.Drawing.Imaging.EncoderParameters 1
    $params.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 85L
    $canvas.Save($outFile, $codec, $params)
    $canvas.Dispose()
}
finally {
    $image.Dispose()
}

$kb = [math]::Round((Get-Item $outFile).Length / 1KB)
Write-Host "Saved: $outFile ($width x $height, $kb KB)"
