# Generates the slopes of the blocks of stone, ice, brick, glass and ore, cut out of the blocks themselves.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSlopeSprites.ps1
#
# atlas.png  gets the slopes from its 48th row on, which are added if missing: four for each block, one for each
#            direction, six in a row; nothing else in it changes
#
# There is room for the slopes of 25 blocks before the rows of GenerateQuartzSprites.ps1.
#
# Run it again after another script changes one of these blocks. The slopes of the other blocks are drawn by their own scripts.
#
# The game turns slopes clockwise once per rotation when it draws them. They are saved turned the other way,
# so that bricks stay level, light comes from above, and the pattern is in line with the blocks around.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 47
$PerRow = 6
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b, [int]$a = 255) { return [System.Drawing.Color]::FromArgb($a, $r, $g, $b) }

$stone = New-Color 142 139 138
$voidStone = New-Color 108 110 148

# In the order of Data/TileMap.json: where the first variant of the block is in the atlas, and the trim along the cut.
# New ones go at the end
$blocks = @(
    @{ Name = 'Stone'; X = 0; Y = 3; Trim = $stone },
    @{ Name = 'Granite'; X = 3; Y = 2; Trim = (New-Color 180 130 119) },
    @{ Name = 'StoneBrick'; X = 0; Y = 6; Trim = (New-Color 80 80 83) },
    @{ Name = 'IronOre'; X = 5; Y = 6; Trim = $stone },
    @{ Name = 'Sandstone'; X = 0; Y = 9; Trim = (New-Color 187 154 97) },
    @{ Name = 'SandstoneBrick'; X = 3; Y = 9; Trim = (New-Color 122 91 50) },
    @{ Name = 'Ice'; X = 0; Y = 12; Trim = (New-Color 206 234 249) },
    @{ Name = 'ClayBrick'; X = 4; Y = 14; Trim = (New-Color 198 172 150) },
    @{ Name = 'MudBrick'; X = 4; Y = 15; Trim = (New-Color 74 55 45) },
    @{ Name = 'CopperOre'; X = 4; Y = 10; Trim = $stone },
    @{ Name = 'TinOre'; X = 5; Y = 11; Trim = $stone },
    @{ Name = 'Glass'; X = 5; Y = 8; Trim = (New-Color 214 240 246 210) },
    @{ Name = 'VoidStone'; X = 0; Y = 44; Trim = $voidStone },
    @{ Name = 'VoidGranite'; X = 3; Y = 44; Trim = (New-Color 112 66 136) },
    @{ Name = 'VoidOre'; X = 3; Y = 45; Trim = $voidStone },
    @{ Name = 'Quartz'; X = 0; Y = 64; Trim = (New-Color 255 255 255) },
    @{ Name = 'Amethyst'; X = 0; Y = 65; Trim = (New-Color 230 204 252) },
    @{ Name = 'Citrine'; X = 0; Y = 66; Trim = (New-Color 255 236 176) },
    @{ Name = 'Basalt'; X = 0; Y = 69; Trim = (New-Color 98 86 88) },
    @{ Name = 'BasaltBrick'; X = 5; Y = 70; Trim = (New-Color 116 98 98) },
    @{ Name = 'DungeonBrick'; X = 0; Y = 71; Trim = (New-Color 104 142 152) },
    @{ Name = 'Plaster'; X = 0; Y = 75; Trim = (New-Color 180 160 130) },
    @{ Name = 'TimberBeam'; X = 3; Y = 75; Trim = (New-Color 52 34 26) })

# The slope as it is seen: 0 is /, 1 is \, 2 and 3 are the same upside down
function Get-Slope($atlas, $block, [int]$rotation) {
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $depth = switch ($rotation) { 0 { $x + $y - $last } 1 { $y - $x } 2 { $last - $x - $y } 3 { $x - $y } }
            $pixels[$y * $Tile + $x] = if ($depth -lt 0) { [System.Drawing.Color]::Transparent } elseif ($depth -eq 0) { $block.Trim }
                else { $atlas.GetPixel($block.X * $Tile + $x, $block.Y * $Tile + $y) }
        }
    }
    return ,$pixels
}

function Get-TurnedCounterclockwise([System.Drawing.Color[]]$pixels) {
    $turned = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) { $turned[$y * $Tile + $x] = $pixels[$x * $Tile + $last - $y] }
    }
    return ,$turned
}

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($Row + [Math]::Ceiling($blocks.Count * 4 / $PerRow)) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
for ($b = 0; $b -lt $blocks.Count; $b++) {
    for ($rotation = 0; $rotation -lt 4; $rotation++) {
        $slope = Get-Slope $atlas $blocks[$b] $rotation
        for ($i = 0; $i -lt $rotation; $i++) { $slope = Get-TurnedCounterclockwise $slope }
        $cell = $b * 4 + $rotation
        $left = ($cell % $PerRow) * $Tile
        $top = ($Row + [Math]::Floor($cell / $PerRow)) * $Tile
        for ($y = 0; $y -lt $Tile; $y++) {
            for ($x = 0; $x -lt $Tile; $x++) { $atlas.SetPixel($left + $x, $top + $y, $slope[$y * $Tile + $x]) }
        }
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()
