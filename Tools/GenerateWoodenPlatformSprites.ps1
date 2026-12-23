# Generates the sprites of the wooden platform.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateWoodenPlatformSprites.ps1
#
# UIWoodenPlatform.png  the icon
# atlas.png             gets the platform in the third cell of its 7th row; nothing else in it changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$PlatformColumn = 2
$PlatformRow = 6

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 28 28       # outline
$colors['d'] = New-Color 104 66 38      # gaps and supports
$colors['n'] = New-Color 146 92 50      # planks
$colors['N'] = New-Color 176 116 64
$colors['h'] = New-Color 208 150 90

# The top row is where the feet are. Both sides match, to repeat it without a seam
$platform = @(
    'hhhhhhhdhhhhhhhd',
    'NNNnNNNdNNNNNnNd',
    'NnNNNNndNNnNNNNd',
    'nnnnnnndnnnnnnnd',
    'oooooooooooooooo',
    '..odo......odo..',
    '...o........o...',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................')

$icon = @(
    '................',
    '................',
    '................',
    '................',
    'oooooooooooooooo',
    'ohhhhhhdhhhhhhho',
    'oNNnNNNdNNNNnNNo',
    'oNNNNnNdNnNNNNNo',
    'onnnnnndnnnnnnno',
    'oooooooooooooooo',
    '..odo......odo..',
    '...o........o...',
    '................',
    '................',
    '................',
    '................')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

$iconBitmap = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
Set-Sprite $iconBitmap $icon 0 0 2
$iconBitmap.Save((Join-Path $ContentDir 'UI\UIWoodenPlatform.png'))
$iconBitmap.Dispose()

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
Set-Sprite $atlas $platform ($PlatformColumn * $Tile) ($PlatformRow * $Tile) 1
$atlas.Save($atlasPath)
$atlas.Dispose()
