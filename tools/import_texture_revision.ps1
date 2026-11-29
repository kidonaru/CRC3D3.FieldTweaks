param(
    [Parameter(Mandatory = $true)][string]$Manifest,
    [Parameter(Mandatory = $true)][string]$Destination,
    [Parameter(Mandatory = $true)][string]$Backup,
    [int]$Size = 2048
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$revision = Get-Content -LiteralPath $Manifest -Raw -Encoding UTF8 | ConvertFrom-Json
if ($Size -le 0 -or $Size % 4 -ne 0) { throw '画像の辺は正の4の倍数にしてください。' }
foreach ($texture in $revision.textures) {
    if ($texture.name -notmatch '^crc_[A-Za-z0-9_]+$') { throw '画像名に使用できない文字があります。' }
    if (-not (Test-Path -LiteralPath $texture.source -PathType Leaf)) { throw "生成画像がありません: $($texture.source)" }
}
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
New-Item -ItemType Directory -Path $Backup -Force | Out-Null
foreach ($texture in $revision.textures) {
    $name = $texture.name + '.png'
    $target = Join-Path $Destination $name
    $original = Join-Path $Backup $name
    if (Test-Path -LiteralPath $target) {
        if (Test-Path -LiteralPath $original) { throw "バックアップが既にあります: $original" }
        Copy-Item -LiteralPath $target -Destination $original
    }
    $inputImage = [System.Drawing.Image]::FromFile($texture.source)
    $outputImage = New-Object System.Drawing.Bitmap($Size, $Size)
    $graphics = [System.Drawing.Graphics]::FromImage($outputImage)
    $attributes = New-Object System.Drawing.Imaging.ImageAttributes
    try {
        $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $attributes.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)
        $rectangle = New-Object System.Drawing.Rectangle(0, 0, $Size, $Size)
        $graphics.DrawImage($inputImage, $rectangle, 0, 0, $inputImage.Width, $inputImage.Height, [System.Drawing.GraphicsUnit]::Pixel, $attributes)
        $outputImage.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)
        Write-Output "保存しました: $name ($Size x $Size)"
    }
    finally {
        $attributes.Dispose()
        $graphics.Dispose()
        $outputImage.Dispose()
        $inputImage.Dispose()
    }
}
