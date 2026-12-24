# Generates the sprites of the iron ore: rusty nuggets over the stone tiles.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateIronOreSprites.ps1
#
# UIIronOre.png  the icon
# atlas.png      gets the three variants of the block in the free cells of its 7th and 8th rows; nothing else in it
#                changes. Run GenerateWoodenBlockSprites.ps1 first if the 8th row is missing
#
# No nugget touches a side of the tile, so that the ore repeats, and meets plain stone, without a seam.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot leaves the stone as it is. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 90 46 34       # outline
$colors['d'] = New-Color 138 68 48      # rust
$colors['n'] = New-Color 181 98 63
$colors['h'] = New-Color 219 154 115    # lit from the top left
$colors['w'] = New-Color 240 205 176    # glint

$variants = @(
    @(
        '................',
        '..ooo...........',
        '.onhdo....ooo...',
        '.hwnndo..onhdo..',
        '.onnddo..hwnndo.',
        '..onddo..onnndo.',
        '...ooo....oddo..',
        '...........oo...',
        '.....oooo.......',
        '....onhndo......',
        '...ohwnnddo.....',
        '...onnndddo.oo..',
        '....ondddo.ohno.',
        '.....oooo..ondo.',
        '............oo..',
        '................'),
    @(
        '................',
        '.........oooo...',
        '..oo....onhndo..',
        '.ohno..ohwnnddo.',
        '.ondo..onnndddo.',
        '..oo....ondddo..',
        '.........oooo...',
        '................',
        '...oooo.........',
        '..onhndo...oo...',
        '.ohwnnddo.ohno..',
        '.onnndddo.hwndo.',
        '..ondddo..onndo.',
        '...oooo....odo..',
        '............o...',
        '................'),
    @(
        '................',
        '....oooo........',
        '...onhndo...oo..',
        '..ohwnnddo.ohno.',
        '..onnndddo.ondo.',
        '...ondddo...oo..',
        '....oooo........',
        '................',
        '..oo.....oooo...',
        '.ohho...onhndo..',
        '.hwndo.ohwnnddo.',
        '.onndo.onnndddo.',
        '..odo...ondddo..',
        '...o.....oooo...',
        '................',
        '................'))

# Column and row in the atlas of each variant, and of the stone below them, the only one the game draws
$cells = @(@(5, 6), @(4, 7), @(5, 7))
$StoneRow = 3

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
for ($i = 0; $i -lt $variants.Count; $i++) {
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $letter = [string]$variants[$i][$y][$x]
            $color = if ($letter -eq '.') { $atlas.GetPixel($x, $StoneRow * $Tile + $y) } else { $colors[$letter] }
            $atlas.SetPixel($cells[$i][0] * $Tile + $x, $cells[$i][1] * $Tile + $y, $color)
        }
    }
}
$atlas.Save($atlasPath)

# The icon is the first variant at double size, with an outline
$last = $Tile - 1
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $tileX = [Math]::Floor($x / 2)
        $tileY = [Math]::Floor($y / 2)
        $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
        $color = if ($isEdge) { New-Color 44 40 42 } else { $atlas.GetPixel($cells[0][0] * $Tile + $tileX, $cells[0][1] * $Tile + $tileY) }
        $icon.SetPixel($x, $y, $color)
    }
}
$icon.Save((Join-Path $ContentDir 'UI\UIIronOre.png'))
$icon.Dispose()
$atlas.Dispose()
