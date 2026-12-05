<#
  Regenerates every Maqloub icon from the master artwork.

  1. Draws the icon at 1024px with Avalonia Headless (tools/Maqloub.Snapshots, mode "icon").
  2. Uses ImageMagick (magick) to make:
       Assets/maqloub.ico        app, window and tray icon (16-256 px)
       Assets/maqloub-256.png    header image in the settings window
       packaging/Images/*.png    MSIX / Microsoft Store logos

  The "small" artwork (one key, no arrows) is used at 24 px and below so the icon stays readable in the tray.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $root 'artifacts\icons'
New-Item -ItemType Directory -Force -Path $work | Out-Null

dotnet run --project (Join-Path $root 'tools\Maqloub.Snapshots') -- icon $work
if ($LASTEXITCODE -ne 0) { throw 'Rendering the icon failed.' }

$full  = Join-Path $work 'icon-1024.png'
$small = Join-Path $work 'icon-small-1024.png'

function Resize([string]$source, [int]$size, [string]$target) {
    magick $source -resize "${size}x${size}" -strip $target
    if ($LASTEXITCODE -ne 0) { throw "magick failed for $target" }
}

# Icon centred on a transparent canvas (tiles and splash screen).
function Centered([int]$width, [int]$height, [int]$iconSize, [string]$target) {
    magick -size "${width}x${height}" xc:none `( $full -resize "${iconSize}x${iconSize}" `) -gravity center -composite -strip $target
    if ($LASTEXITCODE -ne 0) { throw "magick failed for $target" }
}

# --- Assets ---------------------------------------------------------------
$icoParts = @()
foreach ($size in 16, 20, 24, 32, 40, 48, 64, 128, 256) {
    $part = Join-Path $work "ico-$size.png"
    Resize ($(if ($size -le 24) { $small } else { $full })) $size $part
    $icoParts += $part
}
magick @icoParts (Join-Path $root 'Assets\maqloub.ico')
Resize $full 256 (Join-Path $root 'Assets\maqloub-256.png')

# --- MSIX logos -----------------------------------------------------------
$images = Join-Path $root 'packaging\Images'

foreach ($size in 16, 24, 32, 48, 256) {
    $source = if ($size -le 24) { $small } else { $full }
    Resize $source $size (Join-Path $images "Square44x44Logo.targetsize-$size.png")
    Resize $source $size (Join-Path $images "Square44x44Logo.targetsize-${size}_altform-unplated.png")
}
Resize $full 44  (Join-Path $images 'Square44x44Logo.scale-100.png')
Resize $full 88  (Join-Path $images 'Square44x44Logo.scale-200.png')
Resize $full 50  (Join-Path $images 'StoreLogo.scale-100.png')
Resize $full 100 (Join-Path $images 'StoreLogo.scale-200.png')

Centered 150 150 104 (Join-Path $images 'Square150x150Logo.scale-100.png')
Centered 300 300 208 (Join-Path $images 'Square150x150Logo.scale-200.png')
Centered 310 150 104 (Join-Path $images 'Wide310x150Logo.scale-100.png')
Centered 620 300 208 (Join-Path $images 'Wide310x150Logo.scale-200.png')
Centered 620 300 208 (Join-Path $images 'SplashScreen.scale-100.png')

Write-Host "Icons written to Assets\ and packaging\Images\"
