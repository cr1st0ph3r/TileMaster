# Generates the sprites of the desert: sand, sandstone and cactus.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateDesertSprites.ps1
#
# UISand.png    the icon of the sand
# UISandstone.png, UISandstoneBrick.png  the icons of the sandstone and its brick
# UICactus.png  the icon of the cactus
# atlas.png     gets the 9th and 10th rows, which are added if missing; nothing else in it changes:
#             three variants of the sand, its slope, and the cactus, from which the game only takes the color;
#             below them, three variants of the sandstone, and its brick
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
$BrickColumn = 3  # in the row below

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
$height = ($Row + 2) * $Tile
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

# Sandstone has the colors of the sand but darker, in short streaks that look like layers
$stoneColors = @((New-Color 172 138 82), (New-Color 187 154 97), (New-Color 154 121 70), (New-Color 128 97 54))
function Get-Sandstone([int]$seed) {
    $random = [System.Random]::new($seed)
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $pixels.Count; $i++) { $pixels[$i] = $stoneColors[0] }
    for ($streak = 0; $streak -lt 44; $streak++) {
        $roll = $random.Next(100)
        $color = if ($roll -lt 40) { $stoneColors[1] } elseif ($roll -lt 80) { $stoneColors[2] } else { $stoneColors[3] }
        $y = $random.Next($Tile)
        $x = $random.Next($Tile)
        $length = $random.Next(2, 6)
        for ($i = 0; $i -lt $length; $i++) { $pixels[$y * $Tile + ($x + $i) % $Tile] = $color }
    }
    return ,$pixels
}
for ($variant = 0; $variant -lt 3; $variant++) {
    $stone = Get-Sandstone (71 + $variant)
    for ($i = 0; $i -lt $stone.Count; $i++) {
        $atlas.SetPixel($variant * $Tile + $i % $Tile, $top + $Tile + [Math]::Floor($i / $Tile), $stone[$i])
    }
}

# Bricks with the same pattern as the stone brick of GenerateFurnaceSprites.ps1: 8x4 pixels, every other row shifted by half a brick
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}
function Get-BrickColor([int]$x, [int]$y) {
    $row = [Math]::Floor($y / 4)
    $shifted = $x + 4 * ($row % 2)
    $inX = $shifted % 8
    $inY = $y % 4
    if ($inY -eq 3 -or $inX -eq 7) { return New-Color 122 91 50 }

    $brick = [Math]::Floor(($shifted % $Tile) / 8)
    $shade = 14 * ((Get-Noise ($brick + 3) ($row % 4)) - 0.5) + 12 * ((Get-Noise $x $y) - 0.5)
    if ($inY -eq 0 -or $inX -eq 0) { $shade += 16 }
    return New-Color (188 + $shade) (153 + $shade) (95 + $shade)
}
$brickIcon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $color = Get-BrickColor ($x % $Tile) ($y % $Tile)
        $brickIcon.SetPixel($x, $y, $color)
        if ($x -lt $Tile -and $y -lt $Tile) { $atlas.SetPixel($BrickColumn * $Tile + $x, $top + $Tile + $y, $color) }
    }
}
$brickIcon.Save((Join-Path $ContentDir 'UI\UISandstoneBrick.png'))
$brickIcon.Dispose()
$atlas.Save($atlasPath)
$atlas.Dispose()

# The icons are the first variant at double size, with an outline
$stone = Get-Sandstone 71
foreach ($block in @{ Name = 'UISand'; Pixels = $sand }, @{ Name = 'UISandstone'; Pixels = $stone }) {
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) {
            $tileX = [Math]::Floor($x / 2)
            $tileY = [Math]::Floor($y / 2)
            $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
            $color = if ($isEdge) { New-Color 84 62 36 } else { $block.Pixels[$tileY * $Tile + $tileX] }
            $icon.SetPixel($x, $y, $color)
        }
}
$icon.Save((Join-Path $ContentDir "UI\$($block.Name).png"))
$icon.Dispose()
}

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
