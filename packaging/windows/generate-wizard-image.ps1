# Gera as imagens do assistente do Inno Setup com a marca do OrbisExtract: a ilustração lateral das
# páginas inicial e final e o selo pequeno do cabeçalho das páginas internas, em todas as escalas de DPI.
# Usa o logo e a fonte do próprio instalador (installer\assets). Só precisa do Windows (System.Drawing).
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$assets = Join-Path $root 'installer\assets'
$out = $PSScriptRoot
$background = [System.Drawing.ColorTranslator]::FromHtml('#0B0F14')
$text = [System.Drawing.ColorTranslator]::FromHtml('#F5F7FA')
$muted = [System.Drawing.ColorTranslator]::FromHtml('#AAB4C3')

$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path $assets 'FamiljenGrotesk-Bold.ttf'))
$family = $fonts.Families[0]
$logo = [System.Drawing.Image]::FromFile((Join-Path $assets 'logo.png'))

function New-Canvas([int] $width, [int] $height) {
    $bitmap = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    return @{ Bitmap = $bitmap; Graphics = $g }
}
function Save-Canvas($canvas, [string] $name, [string] $format) {
    $canvas.Graphics.Dispose()
    $canvas.Bitmap.Save((Join-Path $out $name), $format)
    $canvas.Bitmap.Dispose()
}
function Draw-Centered($g, [string] $value, [single] $size, $brush, [single] $width, [single] $top) {
    $font = New-Object System.Drawing.Font($family, $size, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $g.DrawString($value, $font, $brush, ([System.Drawing.RectangleF]::new(0, $top, $width, ($size * 1.6))), $format)
    $font.Dispose(); $format.Dispose()
}

$brush = New-Object System.Drawing.SolidBrush($text)
# Ilustração lateral das páginas inicial e final: 164x314 a 100%, e as escalas de DPI.
foreach ($scale in 100, 125, 150, 200) {
    $width = [int](164 * $scale / 100); $height = [int](314 * $scale / 100)
    $side = New-Canvas $width $height
    $mark = [int]($width * 0.62)
    $side.Graphics.DrawImage($logo, ([System.Drawing.Rectangle]::new([int](($width - $mark) / 2), [int]($height * 0.30), $mark, $mark)))
    Draw-Centered $side.Graphics 'OrbisExtract' ([single](22 * $scale / 100)) $brush $width ([single]($height * 0.30 + $mark + 14 * $scale / 100))
    Save-Canvas $side "wizard-side-$scale.png" ([System.Drawing.Imaging.ImageFormat]::Png)
}

# Selo pequeno do cabeçalho das páginas internas: 55x55 a 100%, PNG com fundo transparente.
foreach ($scale in 100, 125, 150, 200) {
    $size = [int](55 * $scale / 100)
    $bitmap = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $inset = [int]($size * 0.08)
    $g.DrawImage($logo, ([System.Drawing.Rectangle]::new($inset, $inset, ($size - 2 * $inset), ($size - 2 * $inset))))
    $g.Dispose()
    $bitmap.Save((Join-Path $out "wizard-small-$scale.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}
$logo.Dispose(); $brush.Dispose(); $fonts.Dispose()
Write-Host "Imagens do assistente criadas em $out"
