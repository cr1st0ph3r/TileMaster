# Generates the sprites of the clay, the mud and their bricks.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateClaySprites.ps1
#
# UIClay.png, UIMud.png  the icons
# UIClayBrick.png, UIMudBrick.png  the icons of their bricks
# atlas.png              gets the 15th and 16th rows, which are added if missing; nothing else in it changes:
#                        three variants of the clay, its slope and its brick; below them, the same for the mud
#
# Everything is placed at random, but always the same. One slope is enough for the four rotations.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 14
$SlopeColumn = 3
$BrickColumn = 4
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Clay is smooth, with a few smears along it that wrap around the tile
function Get-Clay([int]$seed) {
    $random = [System.Random]::new($seed)
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $pixels.Count; $i++) {
        $pixels[$i] = if ($random.Next(100) -lt 12) { New-Color 171 107 79 } else { New-Color 180 115 86 }
    }
    for ($smear = 0; $smear -lt 16; $smear++) {
        $x = $random.Next($Tile); $y = $random.Next($Tile); $length = $random.Next(3, 7)
        $color = if ($smear -lt 6) { New-Color 199 136 105 } elseif ($smear -lt 13) { New-Color 160 97 71 } else { New-Color 139 81 59 }
        for ($i = 0; $i -lt $length; $i++) { $pixels[$y * $Tile + ($x + $i) % $Tile] = $color }
    }
    return ,$pixels
}

# Mud is dark and lumpy, with wet glints on the lumps
function Get-Mud([int]$seed) {
    $random = [System.Random]::new($seed)
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $pixels.Count; $i++) {
        $pixels[$i] = if ($random.Next(100) -lt 20) { New-Color 66 48 41 } else { New-Color 76 56 47 }
    }
    for ($lump = 0; $lump -lt 9; $lump++) {
        $x = $random.Next($Tile); $y = $random.Next($Tile); $length = $random.Next(2, 5)
        for ($i = 0; $i -lt $length; $i++) {
            $pixels[$y * $Tile + ($x + $i) % $Tile] = New-Color 94 71 59
            $pixels[(($y + 1) % $Tile) * $Tile + ($x + $i) % $Tile] = New-Color 52 37 33
        }
        if ($lump -lt 5) { $pixels[$y * $Tile + ($x + 1) % $Tile] = New-Color 134 113 100 }
    }
    return ,$pixels
}

# Bricks with the same pattern as the stone brick of GenerateFurnaceSprites.ps1: 8x4 pixels, every other row shifted by half a brick
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}
function Get-Brick([int[]]$base, $mortar, $straw) {
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $line = [Math]::Floor($y / 4)
            $shifted = $x + 4 * ($line % 2)
            $inX = $shifted % 8
            $inY = $y % 4
            $color = $mortar
            if ($inY -ne 3 -and $inX -ne 7) {
                $brick = [Math]::Floor(($shifted % $Tile) / 8)
                $shade = 22 * ((Get-Noise ($brick + 3) $line) - 0.5) + 10 * ((Get-Noise $x $y) - 0.5)
                if ($inY -eq 0 -or $inX -eq 0) { $shade += 14 }
                $color = New-Color ($base[0] + $shade) ($base[1] + $shade) ($base[2] + $shade)
                # Pieces of straw, two pixels long
                if ($null -ne $straw -and (Get-Noise ([Math]::Floor($x / 2) + 40) ($y + 9)) -gt 0.87) { $color = $straw }
            }
            $pixels[$y * $Tile + $x] = $color
        }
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

$blocks = @(
    @{ Name = 'UIClay'; Variants = @((Get-Clay 211), (Get-Clay 212), (Get-Clay 213)); Trim = (New-Color 199 136 105); Edge = (New-Color 84 44 32)
        Brick = (Get-Brick @(168, 84, 62) (New-Color 198 172 150) $null) },
    @{ Name = 'UIMud'; Variants = @((Get-Mud 241), (Get-Mud 242), (Get-Mud 243)); Trim = (New-Color 94 71 59); Edge = (New-Color 30 20 18)
        Brick = (Get-Brick @(126, 96, 72) (New-Color 74 55 45) (New-Color 184 154 102)) })
for ($b = 0; $b -lt $blocks.Count; $b++) {
    $block = $blocks[$b]
    $top = ($Row + $b) * $Tile
    $first = $block.Variants[0]
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            for ($variant = 0; $variant -lt 3; $variant++) {
                $atlas.SetPixel($variant * $Tile + $x, $top + $y, $block.Variants[$variant][$y * $Tile + $x])
            }
            $depth = $x + $y - $last
            $color = if ($depth -lt 0) { [System.Drawing.Color]::Transparent } elseif ($depth -eq 0) { $block.Trim } else { $first[$y * $Tile + $x] }
            $atlas.SetPixel($SlopeColumn * $Tile + $x, $top + $y, $color)
            $atlas.SetPixel($BrickColumn * $Tile + $x, $top + $y, $block.Brick[$y * $Tile + $x])
        }
    }

    # The icon is the first variant at double size, with an outline
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) {
            $tileX = [Math]::Floor($x / 2)
            $tileY = [Math]::Floor($y / 2)
            $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
            $icon.SetPixel($x, $y, $(if ($isEdge) { $block.Edge } else { $first[$tileY * $Tile + $tileX] }))
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\$($block.Name).png"))

    # The one of the brick is 2x2 tiles, like those of the other bricks
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) { $icon.SetPixel($x, $y, $block.Brick[($y % $Tile) * $Tile + $x % $Tile]) }
    }
    $icon.Save((Join-Path $ContentDir "UI\$($block.Name)Brick.png"))
    $icon.Dispose()
}
$atlas.Save($atlasPath)
$atlas.Dispose()
