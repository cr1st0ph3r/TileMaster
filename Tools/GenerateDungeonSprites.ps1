# Generates the sprites of the dungeon: its brick, which is the one of stone in other colors, and its icon.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateDungeonSprites.ps1
#
# UIDungeonBrick.png  the icon
# atlas.png           gets the 72nd row, which is added if missing; nothing else in it changes:
#                     three variants of the brick, one whole, one cracked and one with moss in its joints
#
# Run GenerateSlopeSprites.ps1 after this one.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 71
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

function Get-Mix([System.Drawing.Color]$from, [System.Drawing.Color]$to, [double]$amount) {
    return New-Color ([Math]::Floor($from.R + ($to.R - $from.R) * $amount)) ([Math]::Floor($from.G + ($to.G - $from.G) * $amount)) ([Math]::Floor($from.B + ($to.B - $from.B) * $amount))
}

function Get-Gray([System.Drawing.Color]$color) { return $color.R * 0.3 + $color.G * 0.59 + $color.B * 0.11 }

$joint = New-Color 16 26 34
$dark = New-Color 40 66 80
$light = New-Color 78 116 128
$moss = New-Color 46 96 66
$outline = New-Color 10 16 22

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

# Steps of the crack, away from the sides so that it doesn't end at the next tile
$crack = @(@(5, 2), @(6, 3), @(6, 4), @(7, 5), @(8, 6), @(8, 7), @(7, 8), @(8, 9), @(9, 10), @(10, 10), @(9, 11), @(6, 9), @(5, 10))

# The joints of the stone brick are darker than this
$JointGray = 100
for ($variant = 0; $variant -lt 3; $variant++) {
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $gray = Get-Gray $atlas.GetPixel($x, 6 * $Tile + $y)  # the brick of stone
            $color = if ($gray -lt $JointGray) { $joint } else { Get-Mix $dark $light ([Math]::Max(0, [Math]::Min(1, ($gray - 120) / 40))) }
            # Around a single place, so that the sides of the tile don't show
            if ($variant -eq 2 -and [Math]::Pow($x - 7.5, 2) + [Math]::Pow(($y - 7) * 1.3, 2) -lt 30 -and ($x * 7 + $y * 3) % 5 -lt 4) {
                $above = if ($y -gt 0) { Get-Gray $atlas.GetPixel($x, 6 * $Tile + $y - 1) } else { 255 }
                if ($gray -lt $JointGray) { $color = Get-Mix $moss $joint 0.35 } elseif ($above -lt $JointGray) { $color = $moss }
            }
            $atlas.SetPixel($variant * $Tile + $x, $Row * $Tile + $y, $color)
        }
    }
}
foreach ($step in $crack) { $atlas.SetPixel($Tile + $step[0], $Row * $Tile + $step[1], $joint) }

# The icon is the whole brick at double size, with an outline
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $tileX = [Math]::Floor($x / 2)
        $tileY = [Math]::Floor($y / 2)
        $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
        $icon.SetPixel($x, $y, $(if ($isEdge) { $outline } else { $atlas.GetPixel($tileX, $Row * $Tile + $tileY) }))
    }
}
$icon.Save((Join-Path $ContentDir 'UI\UIDungeonBrick.png'))
$icon.Dispose()
$atlas.Save($atlasPath)
$atlas.Dispose()
