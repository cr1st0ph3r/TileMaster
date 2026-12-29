# Generates the sprites of the underworld: its blocks, which are the common ones in other colors, its burning grass and its zombie.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateUnderworldSprites.ps1
#
# UIAsh.png, UIBasalt.png, UIBasaltBrick.png  the icons
# Entities\Lava Zombie  the zombie turned to coal, with its hair on fire. Run GenerateZombieSprites.ps1 first if the zombie changes
# atlas.png             gets the 69th and 70th rows and the last cell of the 71st, which are added if missing; nothing else in it changes:
#                       four variants of the ash, its slope and that of its grass; three variants of the basalt and
#                       three kinds of tall grass; and the basalt brick
#
# Run GenerateDirtAndStoneSprites.ps1 first if those blocks change, and GenerateSlopeSprites.ps1 after this one.
# GenerateWoodenBlockSprites.ps1 makes the ash wood, GenerateSlimeSprites.ps1 the slime and GenerateCaveBatSprites.ps1 the bat.
# The game draws the grass and the trees itself, see GrassAutotile and TreeAutotile.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 68
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

function Get-Mix([System.Drawing.Color]$from, [System.Drawing.Color]$to, [double]$amount) {
    return New-Color ([Math]::Floor($from.R + ($to.R - $from.R) * $amount)) ([Math]::Floor($from.G + ($to.G - $from.G) * $amount)) ([Math]::Floor($from.B + ($to.B - $from.B) * $amount))
}

# Each block goes from its darkest color to its lightest one, between the darkest and the lightest gray of the original
$ashTones = @{ Dark = (New-Color 66 56 54); Light = (New-Color 128 114 108); From = 50; To = 140 }
$basaltTones = @{ Dark = (New-Color 22 18 22); Light = (New-Color 74 64 68); From = 82; To = 144 }
$brickTones = @{ Dark = (New-Color 40 32 36); Light = (New-Color 92 78 80); From = 120; To = 160 }

function Get-Gray([System.Drawing.Color]$color) { return $color.R * 0.3 + $color.G * 0.59 + $color.B * 0.11 }

function Get-Toned([System.Drawing.Color]$color, $tones) {
    if ($color.A -eq 0) { return [System.Drawing.Color]::Transparent }
    return Get-Mix $tones.Dark $tones.Light ([Math]::Max(0, [Math]::Min(1, ((Get-Gray $color) - $tones.From) / ($tones.To - $tones.From))))
}

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($Row + 3) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}

$ember = New-Color 216 78 22
$dimEmber = New-Color 126 38 18

# $embers: how much of the gaps between the rocks glows, from 0 to 1. They are those with the least gray
function Copy-Block([int[]]$from, [int[]]$to, $tones, [double]$embers = 0, [int]$gap = 0) {
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $color = $atlas.GetPixel($from[0] * $Tile + $x, $from[1] * $Tile + $y)
            $result = Get-Toned $color $tones
            if ($embers -gt 0 -and (Get-Gray $color) -lt $gap) {
                # In the middle of the tile, so that it fades out before its sides
                $glow = $embers * (1 - ([Math]::Max([Math]::Abs($x - 7.5), [Math]::Abs($y - 7.5)) / 8))
                $result = if ($glow -gt 0.45) { $ember } elseif ($glow -gt 0.15) { $dimEmber } else { $result }
            }
            $atlas.SetPixel($to[0] * $Tile + $x, $to[1] * $Tile + $y, $result)
        }
    }
}
for ($i = 0; $i -lt 5; $i++) { Copy-Block @($i, 0) @($i, $Row) $ashTones }  # with the slope
$embers = @(0, 0, 0.9)
for ($i = 0; $i -lt 3; $i++) { Copy-Block @($i, 3) @($i, ($Row + 1)) $basaltTones $embers[$i] 95 }

# The brick, whose joints still glow
for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) {
        $color = $atlas.GetPixel($x, 6 * $Tile + $y)
        $atlas.SetPixel(5 * $Tile + $x, ($Row + 2) * $Tile + $y, $(if ((Get-Gray $color) -lt 100) { $dimEmber } else { Get-Toned $color $brickTones }))
    }
}

# The slope of the grass: that of the normal one (2, 2) with the ash under it. The blades have the same colors as in GrassAutotile
$shadow = New-Color 92 22 14
$middle = New-Color 206 74 24
$highlight = New-Color 255 196 84
for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) {
        $color = $atlas.GetPixel(2 * $Tile + $x, 2 * $Tile + $y)
        if ($color.A -gt 0) {
            $light = $color.G / 255
            if ($color.G -le $color.R) { $color = $atlas.GetPixel(4 * $Tile + $x, $Row * $Tile + $y) }
            elseif ($light -lt 0.6) { $color = Get-Mix $shadow $middle ($light / 0.6) }
            else { $color = Get-Mix $middle $highlight (($light - 0.6) / 0.4) }
        }
        $atlas.SetPixel(5 * $Tile + $x, $Row * $Tile + $y, $color)
    }
}

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 24 14 14       # outline
$colors['d'] = $shadow                  # blades and flames
$colors['v'] = $middle
$colors['V'] = $highlight

# Like small flames: wide at the foot, and with a bright tip
$plants = @(
    @(
        '.......V........',
        '.......v........',
        '...V..vv....V...',
        '...v..vv...vv...',
        '..vv..dvv..v....',
        '..vdv.dvv.vv.V..',
        '...dv..dv.vd.v..',
        '.V.dvv.dvvvd.vv.',
        '.vv.dv.dvvd.dv..',
        '..dvdd.dddddvd..'),
    @(
        '..........V.....',
        '....V.....vv....',
        '....vv...vv.....',
        '.....vv..vd..V..',
        '..V..dv.vvd..v..',
        '..vv.dvvvd..vv..',
        '...dv.dvvdvvd...',
        '...dddddvddd....'),
    @(
        '.....V..........',
        '.....v.....V....',
        '..V..vv...vv....',
        '..vv..vv..vd.V..',
        '...dv.dv.vd.vv..',
        '...ddvddvvddd...'))
for ($i = 0; $i -lt $plants.Count; $i++) {
    $rows = $plants[$i]
    $top = $Tile - $rows.Count
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $letter = if ($y -lt $top) { '.' } else { [string]$rows[$y - $top][$x] }
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $atlas.SetPixel((3 + $i) * $Tile + $x, ($Row + 1) * $Tile + $y, $color)
        }
    }
}

# The icons are a variant at double size, with an outline
foreach ($block in @{ Name = 'UIAsh'; Cell = @(0, $Row) }, @{ Name = 'UIBasalt'; Cell = @(2, ($Row + 1)) }, @{ Name = 'UIBasaltBrick'; Cell = @(5, ($Row + 2)) }) {
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) {
            $tileX = [Math]::Floor($x / 2)
            $tileY = [Math]::Floor($y / 2)
            $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
            $color = if ($isEdge) { $colors['o'] } else { $atlas.GetPixel($block.Cell[0] * $Tile + $tileX, $block.Cell[1] * $Tile + $tileY) }
            $icon.SetPixel($x, $y, $color)
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\$($block.Name).png"))
    $icon.Dispose()
}
$atlas.Save($atlasPath)
$atlas.Dispose()

# The zombie
$ZombieDir = Join-Path $ContentDir 'Entities\Zombie'
$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Lava Zombie')).FullName
$FrameWidth = 32

# zombie color -> burnt color, for the skin, the eyes, the hair and the clothes. What is brown becomes charred, and the rest stays
$palette = @{
    '7FA65A' = (New-Color 82 58 54); '56783F' = (New-Color 54 38 38); '9CC072' = (New-Color 250 124 40)
    'B3261E' = (New-Color 255 236 120)
    '3A3F35' = (New-Color 206 74 24); '4F5546' = (New-Color 255 160 52); '292D28' = (New-Color 136 34 16)
    '4C5A66' = (New-Color 58 44 44); '62727D' = (New-Color 84 66 62); '37424C' = (New-Color 38 28 30)
}

$clothTones = @{ Dark = (New-Color 26 18 20); Light = (New-Color 96 68 58); From = 20; To = 130 }

# The flames over the hair
$parts = @(
    @{ X = 8; Y = 0; Rows = @(
        '..V...V.....',
        '..vV..vV..V.',
        'V.vv.vvv.vv.',
        'vvvVvvVvvvv.') })

# $bobs: how far down the head is in each frame, as in GenerateZombieSprites.ps1
function Convert-Zombie([string]$source, [string]$target, [int[]]$bobs, [bool]$isHurt) {
    $sprite = [System.Drawing.Bitmap]::new((Join-Path $ZombieDir $source))
    if (-not $isHurt) {
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            for ($x = 0; $x -lt $sprite.Width; $x++) {
                $color = $sprite.GetPixel($x, $y)
                $key = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
                if ($color.A -gt 0 -and $palette.ContainsKey($key)) { $sprite.SetPixel($x, $y, $palette[$key]) }
                elseif ($color.A -gt 0 -and $color.R -gt $color.B) { $sprite.SetPixel($x, $y, (Get-Toned $color $clothTones)) }
            }
        }
    }
    for ($frame = 0; $frame -lt $bobs.Count; $frame++) {
        foreach ($part in $parts) {
            for ($y = 0; $y -lt $part.Rows.Count; $y++) {
                for ($x = 0; $x -lt $part.Rows[$y].Length; $x++) {
                    $letter = [string]$part.Rows[$y][$x]
                    if ($letter -eq '.') { continue }
                    $color = $colors[$letter]
                    # Reddened like the rest of the body
                    if ($isHurt) { $color = New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)) }
                    $sprite.SetPixel($frame * $FrameWidth + $part.X + $x, $part.Y + $y + $bobs[$frame], $color)
                }
            }
        }
    }
    $sprite.Save((Join-Path $OutDir $target), [System.Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose()
}

Convert-Zombie 'Zombie.png' 'Lava Zombie.png' @(0) $false
Convert-Zombie 'Walk.png' 'Walk.png' @(1, 1, 0, 0, 1, 1, 0, 0) $false
Convert-Zombie 'Damage.png' 'Damage.png' @(0) $true
