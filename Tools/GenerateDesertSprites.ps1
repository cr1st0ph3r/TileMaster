# Generates the sprites of the desert: sand and cactus.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateDesertSprites.ps1
#
# UISand.png    the icon of the sand
# UICactus.png  the icon of the cactus
# atlas.png     gets the 9th row, which is added if missing; nothing else in it changes:
#             three variants of the sand, its slope, and the cactus, from which the game only takes the color
#
# Grains are placed at random, but always the same ones. The pattern has no direction, so one slope is enough for
# the four rotations.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 8
$SlopeColumn = 3
$CactusColumn = 4

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

$base = New-Color 219 192 124
$light = New-Color 233 211 150
$dark = New-Color 201 171 104
$darker = New-Color 180 148 86
$edge = New-Color 240 222 168
$cactus = New-Color 74 138 62

function Get-Sand([int]$seed) {
    $random = [System.Random]::new($seed)
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $pixels.Count; $i++) {
        $roll = $random.Next(100)
        $pixels[$i] = if ($roll -lt 14) { $light } elseif ($roll -lt 32) { $dark } elseif ($roll -lt 36) { $darker } else { $base }
    }
    return ,$pixels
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

$top = $Row * $Tile
$last = $Tile - 1
for ($variant = 0; $variant -lt 3; $variant++) {
    $sand = Get-Sand (31 + $variant)
    for ($i = 0; $i -lt $sand.Count; $i++) {
        $atlas.SetPixel($variant * $Tile + $i % $Tile, $top + [Math]::Floor($i / $Tile), $sand[$i])
    }
}
$sand = Get-Sand 31
for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) {
        $depth = $x + $y - $last
        $color = if ($depth -lt 0) { [System.Drawing.Color]::Transparent } elseif ($depth -eq 0) { $edge } else { $sand[$y * $Tile + $x] }
        $atlas.SetPixel($SlopeColumn * $Tile + $x, $top + $y, $color)
        $atlas.SetPixel($CactusColumn * $Tile + $x, $top + $y, $cactus)
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

# The icon is the first variant at double size, with an outline
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $tileX = [Math]::Floor($x / 2)
        $tileY = [Math]::Floor($y / 2)
        $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
        $color = if ($isEdge) { New-Color 84 62 36 } else { $sand[$tileY * $Tile + $tileX] }
        $icon.SetPixel($x, $y, $color)
    }
}
$icon.Save((Join-Path $ContentDir 'UI\UISand.png'))
$icon.Dispose()

# Each letter is a color, a dot is transparent
$colors = @{
    'o' = New-Color 28 58 32       # outline
    'l' = New-Color 122 186 88     # ribs, lit from the left
    'g' = New-Color 74 138 62
    'd' = New-Color 50 102 50
    'w' = New-Color 226 224 178    # spines
    'p' = New-Color 196 214 140    # cut end
}
$segment = @(
    '................',
    '......oooo......',
    '....oolggdoo....',
    '...olgdlggdgo...',
    '..wolgdlggdgow..',
    '...olwdlgwdgo...',
    '...olgdlggdgo...',
    '..wolgdlggdgow..',
    '...olgdwggdwo...',
    '...olgdlggdgo...',
    '..wolwdlgwdgow..',
    '...olgdlggdgo...',
    '...olgdlggdgo...',
    '...oppppppppo...',
    '....oooooooo....',
    '................')
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $letter = [string]$segment[[Math]::Floor($y / 2)][[Math]::Floor($x / 2)]
        $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
        $icon.SetPixel($x, $y, $color)
    }
}
$icon.Save((Join-Path $ContentDir 'UI\UICactus.png'))
$icon.Dispose()
