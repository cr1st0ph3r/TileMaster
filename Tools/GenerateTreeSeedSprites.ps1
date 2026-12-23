# Generates the sprites of the tree seed and of the sapling that grows from it.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateTreeSeedSprites.ps1
#
# UITreeSeed.png  an acorn
# atlas.png       gets the sapling in the second cell of its 7th row; nothing else in it changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$SaplingColumn = 1
$SaplingRow = 6

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 28 28       # outline
$colors['c'] = New-Color 104 66 38      # cup
$colors['C'] = New-Color 138 92 54
$colors['n'] = New-Color 150 94 44      # nut
$colors['N'] = New-Color 190 128 64
$colors['h'] = New-Color 230 180 108
$colors['s'] = New-Color 98 64 38       # stem
$colors['d'] = New-Color 30 84 40       # leaves
$colors['g'] = New-Color 52 128 48
$colors['G'] = New-Color 112 182 66

$seed = @(
    '................',
    '.........oo.....',
    '........oCo.....',
    '.......oco......',
    '.....oooooo.....',
    '...ooCCCCccoo...',
    '..oCCcCCcCccco..',
    '..oCcCCcCcccco..',
    '..oooooooooooo..',
    '...oNhNNNNnno...',
    '...oNhNNNNnno...',
    '...oNNhNNNnno...',
    '....oNNNNnno....',
    '.....oNNnno.....',
    '......oooo......',
    '.......oo.......')

$sapling = @(
    '................',
    '................',
    '.......dd.......',
    '......dGgd......',
    '......dGgd......',
    '..ddd..dgd......',
    '.dGGgd..sd.ddd..',
    '.dgGGgd.s.dGGgd.',
    '..ddgggdsdGGggd.',
    '....dddss.ggdd..',
    '.......sssdd....',
    '.......ss.......',
    '.......ss.......',
    '.......ss.......',
    '.......sss......',
    '......ssss......')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
Set-Sprite $icon $seed 0 0 2
$icon.Save((Join-Path $ContentDir 'UI\UITreeSeed.png'))
$icon.Dispose()

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
Set-Sprite $atlas $sapling ($SaplingColumn * $Tile) ($SaplingRow * $Tile) 1
$atlas.Save($atlasPath)
$atlas.Dispose()
