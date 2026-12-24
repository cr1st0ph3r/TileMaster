# Generates the sprites of the seeds of the ipes (trees of the genus Handroanthus) and of their saplings.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateIpeSprites.ps1
#
# UI<Color>IpeSeed.png  a seed between its two papery wings, tinted with the color of the blossoms
# atlas.png             gets the four saplings in its 11th row, which is added if missing; nothing else in it changes
#
# The game draws the trees themselves, see TreeAutotile.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 10

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# In the order of their columns in the atlas: dark, middle and light color of the blossoms
$species = @(
    @{ Name = 'Yellow'; Dark = (New-Color 168 104 16);  Middle = (New-Color 238 178 22);  Light = (New-Color 255 236 108) },
    @{ Name = 'Pink';   Dark = (New-Color 158 58 104);  Middle = (New-Color 230 112 164); Light = (New-Color 255 200 222) },
    @{ Name = 'Purple'; Dark = (New-Color 92 36 116);   Middle = (New-Color 158 68 176);  Light = (New-Color 224 150 232) },
    @{ Name = 'White';  Dark = (New-Color 146 138 164); Middle = (New-Color 222 214 226); Light = (New-Color 255 253 248) })

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 28 28       # outline
$colors['n'] = New-Color 112 70 40      # seed
$colors['N'] = New-Color 160 108 62
$colors['s'] = New-Color 104 88 78      # stem
$colors['d'] = New-Color 30 84 40       # leaves
$colors['g'] = New-Color 52 128 48
$colors['G'] = New-Color 112 182 66
# b, B and h are the dark, middle and light color of the blossoms

$seed = @(
    '................',
    '................',
    '...........ooo..',
    '.........oohhBo.',
    '........ohhBBBo.',
    '.......ohBBbBBo.',
    '......oooBBBbo..',
    '.....oNNnoBbo...',
    '....oNNnnobo....',
    '...ooNnnooo.....',
    '..ohhonoo.......',
    '.ohBBboo........',
    '.oBBbBo.........',
    '.oBBbo..........',
    '..ooo...........',
    '................')

$sapling = @(
    '................',
    '.......bb.......',
    '......bhBb......',
    '......bBBb......',
    '.......bb.......',
    '..ddd...s..ddd..',
    '.dGGgd..s.dGGgd.',
    '..dggds.s.dggd..',
    '....ddss.sdd....',
    '..bb...sss..bb..',
    '.bhBb..ss..bhBb.',
    '..bbss.ss.ssbb..',
    '.....ssssss.....',
    '.......ss.......',
    '.......ss.......',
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

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($Row + 1) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}

for ($column = 0; $column -lt $species.Count; $column++) {
    $colors['b'] = $species[$column].Dark
    $colors['B'] = $species[$column].Middle
    $colors['h'] = $species[$column].Light

    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    Set-Sprite $icon $seed 0 0 2
    $icon.Save((Join-Path $ContentDir "UI\UI$($species[$column].Name)IpeSeed.png"))
    $icon.Dispose()

    Set-Sprite $atlas $sapling ($column * $Tile) ($Row * $Tile) 1
}
$atlas.Save($atlasPath)
$atlas.Dispose()
