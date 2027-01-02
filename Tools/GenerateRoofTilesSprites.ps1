# Generates the sprites of the roof tiles, and of the slate tiles, which are the same in other colors.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateRoofTilesSprites.ps1
#
# UIRoofTiles.png, UISlateTiles.png  the icons
# atlas.png  gets the block in the first cell of a row, the 14th for the roof tiles and the 75th for the slate tiles,
#            and its four slopes in the next ones. Rows are added if missing; nothing else in it changes
#
# The game turns slopes clockwise once per rotation when it draws them. They are saved turned the other way,
# so that the tiles always hang down and are in line with the blocks around.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$SlopeColumn = 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# From the darkest to the lightest color of each kind: outline of the icon, gaps between tiles, and three tones of the tiles
$kinds = @(
    @{ Name = 'RoofTiles';  Row = 13; Tones = @((New-Color 52 22 22), (New-Color 98 38 32), (New-Color 150 60 44), (New-Color 178 76 54), (New-Color 208 106 76)) },
    @{ Name = 'SlateTiles'; Row = 74; Tones = @((New-Color 22 26 36), (New-Color 40 48 64), (New-Color 66 80 102), (New-Color 84 100 124), (New-Color 118 138 162)) })

# Each letter is a color, a dot is transparent. Case matters. They are the tones of the kind
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()

# Rows of round tiles, each row shifted by half a tile. All sides match, to repeat it without a seam
$block = @(
    'ddnnndddddnnnddd',
    'hNNNNNndhNNNNNnd',
    'hNNNNNndhNNNNNnd',
    'dhNNNndddhNNNndd',
    'ndddddnnndddddnn',
    'NNndhNNNNNndhNNN',
    'NNndhNNNNNndhNNN',
    'NndddhNNNndddhNN',
    'ddnnndddddnnnddd',
    'hNNNNNndhNNNNNnd',
    'hNNNNNndhNNNNNnd',
    'dhNNNndddhNNNndd',
    'ndddddnnndddddnn',
    'NNndhNNNNNndhNNN',
    'NNndhNNNNNndhNNN',
    'NndddhNNNndddhNN')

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
        $line = ''
        for ($x = 0; $x -lt $Tile; $x++) {
            $depth = switch ($rotation) { 0 { $x + $y - $last } 1 { $y - $x } 2 { $last - $x - $y } 3 { $x - $y } }
            $line += if ($depth -lt 0) { '.' } elseif ($depth -eq 0) { 'd' } else { $block[$y][$x] }
        }
        $line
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

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = (($kinds | ForEach-Object { $_.Row } | Measure-Object -Maximum).Maximum + 1) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
foreach ($kind in $kinds) {
    $letters = 'o', 'd', 'n', 'N', 'h'
    for ($i = 0; $i -lt $letters.Count; $i++) { $colors[$letters[$i]] = $kind.Tones[$i] }

    $iconBitmap = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    Set-Sprite $iconBitmap $icon 0 0 2
    $iconBitmap.Save((Join-Path $ContentDir "UI\UI$($kind.Name).png"))
    $iconBitmap.Dispose()

    Set-Sprite $atlas $block 0 ($kind.Row * $Tile) 1
    for ($rotation = 0; $rotation -lt 4; $rotation++) {
        $slope = Get-Slope $rotation
        for ($i = 0; $i -lt $rotation; $i++) { $slope = Get-TurnedCounterclockwise $slope }
        Set-Sprite $atlas $slope (($SlopeColumn + $rotation) * $Tile) ($kind.Row * $Tile) 1
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()
