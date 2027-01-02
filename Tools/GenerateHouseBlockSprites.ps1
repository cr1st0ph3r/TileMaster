# Generates the sprites of the blocks that the houses are made of: plaster and timber beams.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateHouseBlockSprites.ps1
#
# UIPlaster.png, UITimberBeam.png  the icons
# atlas.png  gets the three variants of the plaster and the two of the beam in its 76th row, which is added if missing;
#            nothing else in it changes
#
# Run GenerateSlopeSprites.ps1 after it, which cuts their slopes. GenerateRoofTilesSprites.ps1 draws the slate tiles.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 75

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 28 28       # outline of the icons
$colors['p'] = New-Color 226 212 184    # plaster
$colors['P'] = New-Color 236 224 198
$colors['q'] = New-Color 210 194 164
$colors['c'] = New-Color 180 160 130    # cracks
$colors['d'] = New-Color 52 34 26       # beam
$colors['n'] = New-Color 78 51 36
$colors['N'] = New-Color 98 66 46
$colors['h'] = New-Color 124 86 60

$plain = @(
    'pppppppPPppppppp',
    'ppqppppppppppppp',
    'pppppppppppqpppp',
    'ppppPPpppppppppp',
    'pppppppppppppppp',
    'ppppppppqppppPPp',
    'pqpppppppppppppp',
    'pppppppppppppppp',
    'ppppppPPpppppppp',
    'pppqppppppppqppp',
    'pppppppppppppppp',
    'ppppppppppPPpppp',
    'pppppppqpppppppp',
    'pPPppppppppppppp',
    'ppppppppppppppqp',
    'pppppppppppppppp')
$rough = @(
    'pppppppppppppppp',
    'pppPPppppppppppp',
    'ppppppppppqqpppp',
    'pppppppppqqppppp',
    'ppqppppppppppppp',
    'pppppppppppppppp',
    'ppppppPPpppppppp',
    'pppppppppppppPPp',
    'pppqqppppppppppp',
    'ppqqqppppppppppp',
    'pppppppppppqpppp',
    'pppppppppppppppp',
    'pPPppppqpppppppp',
    'pppppppppppPPppp',
    'pppppppppppppppp',
    'pppppqpppppppppp')
$cracked = @(
    'pppppppppppppppp',
    'pppppPPppppppppp',
    'pppppppppppppppp',
    'pppppppppcpppppp',
    'ppqpppppccpppppp',
    'ppppppppcqpppppp',
    'pppppppccppppPPp',
    'pppppppcqppppppp',
    'pPPppppccppppppp',
    'ppppppppccpppppp',
    'pppppppppqcppppp',
    'pppqpppppppppppp',
    'pppppppppppppppp',
    'ppppppppppppqppp',
    'pppPPppppppppppp',
    'pppppppppppppppp')

# An upright trunk, squared with an axe. The top and the bottom match, to stack it into a post
$beam = @(
    'dhNNnNNNNnNNNnnd',
    'dhNNnNNNNnNNNnnd',
    'dhNNnNNNNnNNNnnd',
    'dhNNNnNNNnNNNnnd',
    'dhNNNnNNNnNnNnnd',
    'dhNNNnNNNNnnNnnd',
    'dhNnNnNNNNnnNnnd',
    'dhNnNnNNNNnNNnnd',
    'dhNnNnNNNnNNNnnd',
    'dhNnNNnNNnNNNnnd',
    'dhNNNNnNNnNNNnnd',
    'dhNNNNnNNnNNNnnd',
    'dhNNNnNNNnNNNnnd',
    'dhNNNnNNNNnNNnnd',
    'dhNNnNNNNNnNNnnd',
    'dhNNnNNNNnNNNnnd')
$knot = @(
    'dhNNnNNNNnNNNnnd',
    'dhNNnNNNNnNNNnnd',
    'dhNNnNNNNnNNNnnd',
    'dhNNNnNNnNNNNnnd',
    'dhNNNnNnNnnNNnnd',
    'dhNNnNnnddnNnNnd',
    'dhNNnNndnNdnnNnd',
    'dhNNnNndNndnnNnd',
    'dhNNnNnnddnNnNnd',
    'dhNNNnNnnnNNnNnd',
    'dhNNNnNNnNNNNnnd',
    'dhNnNNnNNnNNNnnd',
    'dhNnNNnNNnNNNnnd',
    'dhNNNnNNNnNNNnnd',
    'dhNNnNNNNnNNNnnd',
    'dhNNnNNNNnNNNnnd')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $bitmap.SetPixel($left + $x, $top + $y, $colors[[string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]])
        }
    }
}

foreach ($icon in @(@{ Name = 'Plaster'; Rows = $cracked }, @{ Name = 'TimberBeam'; Rows = $knot })) {
    $rows = for ($y = 0; $y -lt $Tile; $y++) {
        if ($y -eq 0 -or $y -eq $Tile - 1) { 'o' * $Tile } else { 'o' + $icon.Rows[$y].Substring(1, $Tile - 2) + 'o' }
    }
    $bitmap = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    Set-Sprite $bitmap $rows 0 0 2
    $bitmap.Save((Join-Path $ContentDir "UI\UI$($icon.Name).png"))
    $bitmap.Dispose()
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
$column = 0
foreach ($block in $plain, $rough, $cracked, $beam, $knot) { Set-Sprite $atlas $block ($column++ * $Tile) ($Row * $Tile) 1 }
$atlas.Save($atlasPath)
$atlas.Dispose()
