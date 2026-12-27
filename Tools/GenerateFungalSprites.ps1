# Generates the sprites of the fungal biome.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateFungalSprites.ps1
#
# UIFungus.png               the material that fungal trees and creatures leave, which is also their seed
# FungusLamp.png             the placed lamp, one tile, and UIFungusLamp.png, the same at twice the size
# Entities\Fungal Zombie     the zombie with a mushroom for a hat and fungi on its body. Run GenerateZombieSprites.ps1 first if the zombie changes
# atlas.png                  gets the slope of the fungal grass (3, 12) and three kinds of tall fungal grass (5, 13 to 15) and the planted fungus (0, 16); nothing else in it changes
#
# GenerateSlimeSprites.ps1 makes the fungal slime. The game draws the fungal grass and the trees themselves, see GrassAutotile and TreeAutotile.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 14 36 46       # outline
$colors['d'] = New-Color 16 84 78       # cap
$colors['c'] = New-Color 36 158 134
$colors['C'] = New-Color 104 218 170
$colors['w'] = New-Color 214 255 222    # spots
$colors['s'] = New-Color 142 150 132    # stem
$colors['S'] = New-Color 214 218 194
$colors['b'] = New-Color 128 84 50      # wood of the lamp
$colors['B'] = New-Color 170 118 72
$colors['g'] = New-Color 34 98 88       # its glow
$colors['G'] = New-Color 62 140 118

$fungus = @(
    '................',
    '.....ooooo......',
    '...oocCCCCoo....',
    '..ocCCwwCCCco...',
    '.ocCCCwwCCcccoo.',
    '.ocCCCCCccwwcdo.',
    'occwwCccccwwccdo',
    'odcwwcccccccccdo',
    'oddccccccccdddo.',
    '.ooddddddddooo..',
    '...oosSSsoo.....',
    '.....oSSso......',
    '.....oSSso......',
    '....oSSSsso.....',
    '....oosssoo.....',
    '......ooo.......')

$sapling = @(
    '................',
    '................',
    '................',
    '................',
    '......dddd......',
    '....ddCCCCdd....',
    '...dCCwwCCCcd...',
    '..dcCCwwCCwccd..',
    '..dwcCCCCcccwd..',
    '..dddccccccddd..',
    '....ddsSsddd....',
    '......sSs.......',
    '......sSs.dd....',
    '..dd..sSsdCCd...',
    '.dCcd.sSs.Ss....',
    '..Ss.sSSssSs....')

$lamp = @(
    '......oooo......',
    '.....oBooBo.....',
    '.....oo..oo.....',
    '...oooooooooo...',
    '..oBbbbbbbbbBo..',
    '..oooooooooooo..',
    '...ogggggggGo...',
    '...oggcCCcgGo...',
    '...ogcCwCCcgo...',
    '...odcCCCwcdo...',
    '...ogddSsddgo...',
    '...oggGSsGggo...',
    '...oggGSsGggo...',
    '..oooooooooooo..',
    '..oBbbbbbbbbBo..',
    '..oooooooooooo..')

$plants = @(
    @(
        '................',
        '................',
        '................',
        '................',
        '................',
        '.....ddd........',
        '...ddcCCdd......',
        '..dcCwCCCcd.....',
        '..dcccccwcd.....',
        '...ddsSsdd......',
        '......Ss...dd...',
        '......Ss..dcCd..',
        '..dd..Ss.dcwCcd.',
        '.dCcd.Ss..dSsd..',
        '..Ss..Ss...Ss...',
        '..Ss.sSs...Ss...'),
    @(
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '..........dd....',
        '........ddCCdd..',
        '..dd...dcCCwCcd.',
        '.dCCd..dcwccccd.',
        'dcwCcd..ddSsdd..',
        '.dSsd.....Ss....',
        '..Ss..c...Ss..c.',
        '..Ss.C.c..Ss.C..',
        '..Ss.C.C.sSs.Cc.'),
    @(
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '.....c..........',
        '..C..C....c..C..',
        '..cC..C..C..Cc..',
        '...C..C..C..C...',
        '.c.cC.cC.C.cC.c.',
        '.C..C..C.Cc.C.C.',
        '.cC.dc.dcC.dc.C.',
        '..d.dd.dd.dd.dd.'))

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

# The material
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
Set-Sprite $icon $fungus 0 0 2
$icon.Save((Join-Path $ContentDir 'UI\UIFungus.png'))
$icon.Dispose()

# The lamp
$LampDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Fungus Lamp')).FullName
foreach ($target in @{ Path = (Join-Path $LampDir 'FungusLamp.png'); Scale = 1 }, @{ Path = (Join-Path $ContentDir 'UI\UIFungusLamp.png'); Scale = 2 }) {
    $sprite = [System.Drawing.Bitmap]::new($Tile * $target.Scale, $Tile * $target.Scale)
    Set-Sprite $sprite $lamp 0 0 $target.Scale
    $sprite.Save($target.Path)
    $sprite.Dispose()
}

# The atlas
$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = 17 * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
Set-Sprite $atlas $sapling 0 (16 * $Tile) 1
for ($i = 0; $i -lt $plants.Count; $i++) { Set-Sprite $atlas $plants[$i] (5 * $Tile) ((13 + $i) * $Tile) 1 }

# The slope: that of the normal grass (2, 2), with mud (3, 15) in place of the dirt and the blades in the colors
# of the fungal grass. Same as ToFungal in GrassAutotile, which makes the full blocks, so that both look alike
$shadow = New-Color 16 84 78
$middle = New-Color 58 190 132
$highlight = New-Color 196 255 206

function Get-Mix([System.Drawing.Color]$from, [System.Drawing.Color]$to, [double]$amount) {
    return New-Color ([Math]::Floor($from.R + ($to.R - $from.R) * $amount)) ([Math]::Floor($from.G + ($to.G - $from.G) * $amount)) ([Math]::Floor($from.B + ($to.B - $from.B) * $amount))
}

for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) {
        $color = $atlas.GetPixel(2 * $Tile + $x, 2 * $Tile + $y)
        if ($color.A -gt 0) {
            $light = $color.G / 255
            if ($color.G -le $color.R) { $color = $atlas.GetPixel(3 * $Tile + $x, 15 * $Tile + $y) }
            elseif ($light -lt 0.6) { $color = Get-Mix $shadow $middle ($light / 0.6) }
            else { $color = Get-Mix $middle $highlight (($light - 0.6) / 0.4) }
        }
        $atlas.SetPixel(3 * $Tile + $x, 12 * $Tile + $y, $color)
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

# The zombie
$ZombieDir = Join-Path $ContentDir 'Entities\Zombie'
$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Fungal Zombie')).FullName
$FrameWidth = 32

# zombie color -> fungal color, for the skin, the eyes and the clothes. The rest stays
$palette = @{
    '7FA65A' = (New-Color 112 164 150); '56783F' = (New-Color 68 112 108); '9CC072' = (New-Color 164 206 184)
    'B3261E' = (New-Color 120 255 190)
    '4C5A66' = (New-Color 74 70 66); '62727D' = (New-Color 98 92 84); '37424C' = (New-Color 52 48 48)
}

# Covers all the hair, as the helmet of the miner does
$HatX = 4
$hat = @(
    '......oooooooo........',
    '....oocCCCCCCcoo......',
    '..oocCCwwCCCCCccoo....',
    '.ocCCCCwwCCCwwCcccoo..',
    'occCCCCCCCCCwwcccccdo.',
    'ocwwCCCCccccccccwwcddo',
    'odwwcccccccccccccccddo',
    '.oddddddddddddddddddo.',
    '..ooooooooooooooooo...')

# Fungi on the shoulder and the back: column, row and picture
$growths = @(
    @{ X = 11; Y = 17; Rows = @('.cc.', 'cwCc', '.SS.') },
    @{ X = 13; Y = 27; Rows = @('cC.', 'dcw') })

# $bobs: how far down the head is in each frame, as in GenerateZombieSprites.ps1
function Convert-Zombie([string]$source, [string]$target, [int[]]$bobs, [bool]$isHurt) {
    $sprite = [System.Drawing.Bitmap]::new((Join-Path $ZombieDir $source))
    function Get-Shown([System.Drawing.Color]$color) {
        # Reddened like the rest of the body
        if ($isHurt) { return New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)) }
        return $color
    }
    if (-not $isHurt) {
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            for ($x = 0; $x -lt $sprite.Width; $x++) {
                $color = $sprite.GetPixel($x, $y)
                $key = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
                if ($color.A -gt 0 -and $palette.ContainsKey($key)) { $sprite.SetPixel($x, $y, $palette[$key]) }
            }
        }
    }
    for ($frame = 0; $frame -lt $bobs.Count; $frame++) {
        $parts = @(@{ X = $HatX; Y = 0; Rows = $hat }) + $growths
        foreach ($part in $parts) {
            for ($y = 0; $y -lt $part.Rows.Count; $y++) {
                for ($x = 0; $x -lt $part.Rows[$y].Length; $x++) {
                    $letter = [string]$part.Rows[$y][$x]
                    if ($letter -eq '.') { continue }
                    $sprite.SetPixel($frame * $FrameWidth + $part.X + $x, $part.Y + $y + $bobs[$frame], (Get-Shown $colors[$letter]))
                }
            }
        }
    }
    $sprite.Save((Join-Path $OutDir $target), [System.Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose()
}

Convert-Zombie 'Zombie.png' 'Fungal Zombie.png' @(0) $false
Convert-Zombie 'Walk.png' 'Walk.png' @(1, 1, 0, 0, 1, 1, 0, 0) $false
Convert-Zombie 'Damage.png' 'Damage.png' @(0) $true
