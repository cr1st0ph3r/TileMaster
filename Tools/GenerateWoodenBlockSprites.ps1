# Generates the sprites of the wooden block.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateWoodenBlockSprites.ps1
#
# UIWoodenBlock.png  the icon
# atlas.png          gets the block in the fourth cell of its 7th row, and its four slopes in the 8th row, which is
#                    added if missing; nothing else in it changes
#
# The game turns slopes clockwise once per rotation when it draws them. They are saved turned the other way,
# so that the planks end up horizontal and in line with the blocks around.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$BlockColumn = 3
$BlockRow = 6
$SlopeRow = 7

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters. The same colors as the wooden platform
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 28 28       # outline of the icon
$colors['d'] = New-Color 104 66 38      # gaps between planks
$colors['n'] = New-Color 146 92 50      # planks
$colors['N'] = New-Color 176 116 64
$colors['h'] = New-Color 208 150 90

# Four rows of planks with staggered ends. All sides match, to repeat it without a seam
$block = @(
    'hhhhhhhhhhhdhhhh',
    'NNNnnNNNNNNdNNNN',
    'nNNNNNNnnNndNNnn',
    'dddddddddddddddd',
    'hhhdhhhhhhhhhhhh',
    'NNNdNNNNnnnNNNNN',
    'NnndNnNNNNNNNnNN',
    'dddddddddddddddd',
    'hhhhhhhhhdhhhhhh',
    'NNnnNNNNNdNNNnnN',
    'NNNNNnnNndNNNNNN',
    'dddddddddddddddd',
    'hhhhhdhhhhhhhhhh',
    'NnNNNdNNNNnnnNNN',
    'NNNnndNnNNNNNNnN',
    'dddddddddddddddd')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

# The slope as it is seen: 0 is /, 1 is \, 2 and 3 are the same upside down. A dark trim runs along the cut
function Get-Slope([int]$rotation) {
    $last = $Tile - 1
    for ($y = 0; $y -lt $Tile; $y++) {
        $row = ''
        for ($x = 0; $x -lt $Tile; $x++) {
            $depth = switch ($rotation) { 0 { $x + $y - $last } 1 { $y - $x } 2 { $last - $x - $y } 3 { $x - $y } }
            $row += if ($depth -lt 0) { '.' } elseif ($depth -eq 0) { 'd' } else { $block[$y][$x] }
        }
        $row
    }
}

function Get-TurnedCounterclockwise([string[]]$rows) {
    for ($y = 0; $y -lt $Tile; $y++) {
        -join (0..($Tile - 1) | ForEach-Object { $rows[$_][$Tile - 1 - $y] })
    }
}

# The icon is the block with an outline
$icon = for ($y = 0; $y -lt $Tile; $y++) {
    if ($y -eq 0 -or $y -eq $Tile - 1) { 'o' * $Tile } else { 'o' + $block[$y].Substring(1, $Tile - 2) + 'o' }
}
$iconBitmap = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
Set-Sprite $iconBitmap $icon 0 0 2
$iconBitmap.Save((Join-Path $ContentDir 'UI\UIWoodenBlock.png'))
$iconBitmap.Dispose()

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
Set-Sprite $atlas $block ($BlockColumn * $Tile) ($BlockRow * $Tile) 1

$height = ($SlopeRow + 1) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
for ($rotation = 0; $rotation -lt 4; $rotation++) {
    $slope = Get-Slope $rotation
    for ($i = 0; $i -lt $rotation; $i++) { $slope = Get-TurnedCounterclockwise $slope }
    Set-Sprite $atlas $slope ($rotation * $Tile) ($SlopeRow * $Tile) 1
}
$atlas.Save($atlasPath)
$atlas.Dispose()
