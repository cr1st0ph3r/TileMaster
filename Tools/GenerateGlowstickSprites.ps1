# Generates the sprites of the glowsticks and their icons.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGlowstickSprites.ps1
#
# Items\<glowstick>\<glowstick>.png    16x16, lying flat with its middle at the center. The game turns it
# UI\UI<glowstick>.png                 the icon, 32x32
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['k'] = New-Color 58 60 74       # caps
$colors['K'] = New-Color 104 108 128
$colors['g'] = New-Color 48 128 200     # gel
$colors['G'] = New-Color 122 196 246

$stick = @('................') * 6 + @(
    '...KmmmmmmmmK...',
    '..KkmLLLLWWmkK..',
    '..kkmLLLLLLmkk..',
    '...kmmmmmmmmk...') + @('................') * 6
$gel = @('................') * 5 + @(
    '.....gGg........',
    '......g...gG....',
    '..........g.....',
    '....gG..........',
    '.....g...gGg....',
    '..........g.....') + @('................') * 5

$icon = @(
    '................',
    '...........KK...',
    '..........KKkk..',
    '.........mmkkk..',
    '........mLWmk...',
    '.......mLWLm....',
    '......mLWLm.....',
    '.....mLWLm......',
    '....mLLLm.......',
    '...mLLLm........',
    '..KmLLm.........',
    '..KKmm..........',
    '..Kkkk..........',
    '...kk...........',
    '................',
    '................')
$iconGel = @(
    '................',
    '................',
    '................',
    '.......gG.......',
    '......gGg.......',
    '.......g........',
    '..........gG....',
    '.........gGg....',
    '..........g.....',
    '..gG............',
    '...g............',
    '......gGg.......',
    '.......g........',
    '................',
    '................',
    '................')

function New-Sprite($layers, [int]$scale) {
    $bitmap = [System.Drawing.Bitmap]::new($Tile * $scale, $Tile * $scale)
    foreach ($rows in $layers) {
        if ($rows.Count -ne $Tile) { throw "There are $($rows.Count) rows, and not $Tile" }
        for ($y = 0; $y -lt $Tile; $y++) {
            if ($rows[$y].Length -ne $Tile) { throw "This row is not $Tile wide: $($rows[$y])" }
            for ($x = 0; $x -lt $Tile; $x++) {
                $letter = [string]$rows[$y][$x]
                if ($letter -ceq '.') { continue }
                for ($dy = 0; $dy -lt $scale; $dy++) {
                    for ($dx = 0; $dx -lt $scale; $dx++) { $bitmap.SetPixel($x * $scale + $dx, $y * $scale + $dy, $colors[$letter]) }
                }
            }
        }
    }
    return $bitmap
}

# The colors of the liquid: its edge, its light and its shine
$liquids = [ordered]@{
    Red   = @((New-Color 176 16 48), (New-Color 255 72 92), (New-Color 255 214 214))
    Green = @((New-Color 28 142 40), (New-Color 96 240 96), (New-Color 224 255 216))
    Blue  = @((New-Color 24 84 200), (New-Color 72 172 255), (New-Color 216 240 255))
}
foreach ($name in $liquids.Keys) {
    $colors['m'], $colors['L'], $colors['W'] = $liquids[$name]
    foreach ($sticky in $false, $true) {
        $item = "$name Glowstick"
        $layers = @(, $stick)
        $iconLayers = @(, $icon)
        if ($sticky) {
            $item = "Sticky $item"
            $layers += , $gel
            $iconLayers += , $iconGel
        }
        $file = $item -replace ' ', ''
        $folder = (New-Item -ItemType Directory -Force (Join-Path $ContentDir "Items\$item")).FullName

        $bitmap = New-Sprite $layers 1
        $bitmap.Save((Join-Path $folder "$file.png"))
        $bitmap.Dispose()
        $bitmap = New-Sprite $iconLayers 2
        $bitmap.Save((Join-Path $ContentDir "UI\UI$file.png"))
        $bitmap.Dispose()
    }
}
