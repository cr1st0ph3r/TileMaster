# Generates the sprites of the void: its blocks, which are the common ones in other colors, its wisps of grass and its zombie.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateVoidSprites.ps1
#
# UIVoidDirt.png, UIVoidStone.png, UIVoidGranite.png, UIVoidOre.png  the icons
# Entities\Void Zombie  the zombie as a shadow with horns and burning eyes. Run GenerateZombieSprites.ps1 first if the zombie changes
# atlas.png             gets the 44th to 46th rows, which are added if missing; nothing else in it changes:
#                       four variants of the dirt, its slope and that of its grass; three variants of the stone and
#                       three of the granite; three kinds of tall grass and three variants of the ore
#
# Run GenerateDirtAndStoneSprites.ps1, GenerateGraniteSprites.ps1 and GenerateIronOreSprites.ps1 first if those blocks change.
# GenerateWoodenBlockSprites.ps1 makes the void wood, GenerateSlimeSprites.ps1 the slime and GenerateCaveBatSprites.ps1 the bat.
# The game draws the grass and the trees itself, see GrassAutotile and TreeAutotile.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 43
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

function Get-Mix([System.Drawing.Color]$from, [System.Drawing.Color]$to, [double]$amount) {
    return New-Color ([Math]::Floor($from.R + ($to.R - $from.R) * $amount)) ([Math]::Floor($from.G + ($to.G - $from.G) * $amount)) ([Math]::Floor($from.B + ($to.B - $from.B) * $amount))
}

# Each block goes from its darkest color to its lightest one, between the darkest and the lightest gray of the original.
# Not darker than this: the light of the void takes most of it away
$dirtTones = @{ Dark = (New-Color 34 26 48); Light = (New-Color 86 70 112); From = 50; To = 140 }
$stoneTones = @{ Dark = (New-Color 34 34 54); Light = (New-Color 84 86 122); From = 82; To = 144 }
$graniteTones = @{ Dark = (New-Color 22 14 36); Light = (New-Color 88 48 110); From = 60; To = 170 }

function Get-Void([System.Drawing.Color]$color, $tones) {
    if ($color.A -eq 0) { return [System.Drawing.Color]::Transparent }
    $gray = $color.R * 0.3 + $color.G * 0.59 + $color.B * 0.11
    return Get-Mix $tones.Dark $tones.Light ([Math]::Max(0, [Math]::Min(1, ($gray - $tones.From) / ($tones.To - $tones.From))))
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

function Copy-Block([int[]]$from, [int[]]$to, $tones) {
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $color = $atlas.GetPixel($from[0] * $Tile + $x, $from[1] * $Tile + $y)
            $atlas.SetPixel($to[0] * $Tile + $x, $to[1] * $Tile + $y, (Get-Void $color $tones))
        }
    }
}
for ($i = 0; $i -lt 5; $i++) { Copy-Block @($i, 0) @($i, $Row) $dirtTones }  # with the slope
for ($i = 0; $i -lt 3; $i++) { Copy-Block @($i, 3) @($i, ($Row + 1)) $stoneTones }
$granites = @(@(3, 2), @(4, 9), @(5, 9))
for ($i = 0; $i -lt 3; $i++) { Copy-Block $granites[$i] @((3 + $i), ($Row + 1)) $graniteTones }

# The ore: the nuggets of the iron ore, in other colors and turned over the diagonal, in void stone
$iron = @((New-Color 90 46 34), (New-Color 138 68 48), (New-Color 181 98 63), (New-Color 219 154 115), (New-Color 240 205 176)) | ForEach-Object { $_.ToArgb() }
$nuggets = @((New-Color 40 12 48), (New-Color 112 30 108), (New-Color 168 48 154), (New-Color 226 96 208), (New-Color 255 204 250))
$ironCells = @(@(5, 6), @(4, 7), @(5, 7))
for ($i = 0; $i -lt 3; $i++) {
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $shade = [Array]::IndexOf($iron, $atlas.GetPixel($ironCells[$i][0] * $Tile + $y, $ironCells[$i][1] * $Tile + $x).ToArgb())
            $color = if ($shade -ge 0) { $nuggets[$shade] } else { $atlas.GetPixel($x, ($Row + 1) * $Tile + $y) }
            $atlas.SetPixel((3 + $i) * $Tile + $x, ($Row + 2) * $Tile + $y, $color)
        }
    }
}

# The slope of the grass: that of the normal one (2, 2) with the void dirt under it. The blades have the same colors as in GrassAutotile
$shadow = New-Color 22 12 40
$middle = New-Color 74 44 122
$highlight = New-Color 178 122 246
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
$colors['o'] = New-Color 16 8 28        # outline
$colors['d'] = $shadow                  # blades
$colors['v'] = $middle
$colors['V'] = $highlight
$colors['h'] = New-Color 62 50 84       # horns
$colors['H'] = New-Color 136 116 168

# Thin and twisted, most of the tile stays empty
$plants = @(
    @(
        '........V.......',
        '........v.......',
        '...V...vv.......',
        '...v...v....V...',
        '...vv..v...vv...',
        '....v.vd...v....',
        '....v.v...vd.V..',
        '.V..vdv...v..v..',
        '.vv.dv.v.vd.vv..',
        '..v..d.v.d..v...',
        '..dv.d.dvd.dd...'),
    @(
        '....V...........',
        '....vv..........',
        '.....v.....VV...',
        '.....vd...v..v..',
        '......v..v...V..',
        '..V...v..v......',
        '..vv.dv..dv.....',
        '...v.d....v.V...',
        '...dvd..v.dvv...',
        '....dd..dvdd....'),
    @(
        '..........V.....',
        '..V......vv.....',
        '..v......v...V..',
        '..dv..V..v..vv..',
        '...v..v..dv.v...',
        '...dv.vv..vdd...',
        '....d..dv.dd....'))
for ($i = 0; $i -lt $plants.Count; $i++) {
    $rows = $plants[$i]
    $top = $Tile - $rows.Count
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $letter = if ($y -lt $top) { '.' } else { [string]$rows[$y - $top][$x] }
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $atlas.SetPixel($i * $Tile + $x, ($Row + 2) * $Tile + $y, $color)
        }
    }
}

# The icons are the first variant at double size, with an outline
foreach ($block in @{ Name = 'UIVoidDirt'; Cell = @(0, $Row) }, @{ Name = 'UIVoidStone'; Cell = @(0, ($Row + 1)) }, @{ Name = 'UIVoidGranite'; Cell = @(3, ($Row + 1)) }, @{ Name = 'UIVoidOre'; Cell = @(3, ($Row + 2)) }) {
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
$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Void Zombie')).FullName
$FrameWidth = 32

# zombie color -> void color, for the skin, the eyes, the hair and the clothes. What is brown becomes a dark purple, and the rest stays
$palette = @{
    '7FA65A' = (New-Color 78 62 108); '56783F' = (New-Color 48 36 72); '9CC072' = (New-Color 116 96 152)
    'B3261E' = (New-Color 255 92 246)
    '3A3F35' = (New-Color 26 18 40); '4F5546' = (New-Color 44 32 64); '292D28' = (New-Color 16 10 26)
    '4C5A66' = (New-Color 36 28 52); '62727D' = (New-Color 56 44 78); '37424C' = (New-Color 24 18 36)
}

$clothTones = @{ Dark = (New-Color 20 14 32); Light = (New-Color 66 52 90); From = 20; To = 130 }

# Over the hair, one at each side
$parts = @(
    @{ X = 7; Y = 0; Rows = @(
        'oo..',
        'oHo.',
        'ohHo',
        '.ohh',
        '..oh') },
    @{ X = 18; Y = 0; Rows = @(
        '..oo',
        '.oHo',
        'oHho',
        'hho.',
        'ho..') })

# $bobs: how far down the head is in each frame, as in GenerateZombieSprites.ps1
function Convert-Zombie([string]$source, [string]$target, [int[]]$bobs, [bool]$isHurt) {
    $sprite = [System.Drawing.Bitmap]::new((Join-Path $ZombieDir $source))
    if (-not $isHurt) {
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            for ($x = 0; $x -lt $sprite.Width; $x++) {
                $color = $sprite.GetPixel($x, $y)
                $key = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
                if ($color.A -gt 0 -and $palette.ContainsKey($key)) { $sprite.SetPixel($x, $y, $palette[$key]) }
                elseif ($color.A -gt 0 -and $color.R -gt $color.B) { $sprite.SetPixel($x, $y, (Get-Void $color $clothTones)) }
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

Convert-Zombie 'Zombie.png' 'Void Zombie.png' @(0) $false
Convert-Zombie 'Walk.png' 'Walk.png' @(1, 1, 0, 0, 1, 1, 0, 0) $false
Convert-Zombie 'Damage.png' 'Damage.png' @(0) $true
