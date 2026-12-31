# Generates the sprites of the stone with gemstones: cut crystals over the stone tiles.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGemstoneOreSprites.ps1
#
# atlas.png  gets three variants of each block in the free cells of its 66th, 67th and 72nd rows; nothing else in it
#            changes. Run GenerateDirtAndStoneSprites.ps1 first if the stone changes
#
# The blocks have no icon, as mining them gives the gemstone itself (see GenerateJewelcraftingSprites.ps1).
# No crystal touches a side of the tile, so that the block repeats, and meets plain stone, without a seam.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$StoneRow = 3

function New-Color([int[]]$rgb) { return [System.Drawing.Color]::FromArgb(255, $rgb[0], $rgb[1], $rgb[2]) }

# o is the outline, a, b and c the crystal from light to dark, w the glint. A dot leaves the stone as it is
$variants = @(
    @(
        '................',
        '....oo..........',
        '...oabo.........',
        '..oawbbo....oo..',
        '..oaabco...oabo.',
        '..oabbco...oabo.',
        '...obco....obco.',
        '....oo......oo..',
        '................',
        '.......ooo......',
        '..oo..oawbo.....',
        '.oabo.oaabbo....',
        '.obco.oabbco....',
        '..oo...obcco....',
        '........ooo.....',
        '................'),
    @(
        '................',
        '..........ooo...',
        '..oo.....oawbo..',
        '.oabo....oaabbo.',
        '.obco....oabbco.',
        '..oo......obcco.',
        '...........ooo..',
        '.....oo.........',
        '....oawo........',
        '...oaabbo.......',
        '...oabbco...oo..',
        '...oabbco..oabo.',
        '....obco...obco.',
        '.....oo.....oo..',
        '................',
        '................'),
    @(
        '................',
        '................',
        '.....ooo....oo..',
        '....oawbo..oabo.',
        '...oaabbco.obco.',
        '...oabbbco..oo..',
        '....obcco.......',
        '.....ooo........',
        '................',
        '..oo......oo....',
        '.oawo....oawo...',
        '.oabbo..oaabbo..',
        '.obbco..oabbco..',
        '..oco....obco...',
        '...o......oo....',
        '................'))

# The stones have the colors of their icons. Cells are the column and row in the atlas of each variant
$ores = @(
    @{ Cells = @(@(3, 65), @(4, 65), @(5, 65)); Colors = @{ o = (76, 10, 28); a = (255, 140, 140); b = (216, 40, 56); c = (128, 16, 40); w = (255, 236, 236) } },
    @{ Cells = @(@(3, 66), @(4, 66), @(5, 66)); Colors = @{ o = (8, 60, 36); a = (160, 250, 170); b = (48, 186, 84); c = (18, 104, 56); w = (240, 255, 240) } },
    @{ Cells = @(@(3, 71), @(4, 71), @(5, 71)); Colors = @{ o = (14, 30, 82); a = (150, 200, 255); b = (52, 110, 220); c = (24, 54, 136); w = (240, 248, 255) } })

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
foreach ($ore in $ores) {
    for ($i = 0; $i -lt $variants.Count; $i++) {
        for ($y = 0; $y -lt $Tile; $y++) {
            if ($variants[$i][$y].Length -ne $Tile) { throw "This row is not as wide as a tile: $($variants[$i][$y])" }
            for ($x = 0; $x -lt $Tile; $x++) {
                $letter = [string]$variants[$i][$y][$x]
                $color = if ($letter -eq '.') { $atlas.GetPixel($x, $StoneRow * $Tile + $y) } else { New-Color $ore.Colors[$letter] }
                $atlas.SetPixel($ore.Cells[$i][0] * $Tile + $x, $ore.Cells[$i][1] * $Tile + $y, $color)
            }
        }
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()
