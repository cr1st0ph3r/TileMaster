# Generates the sprites of the geodes: quartz in its three colors, and the seed and the sapling of the crystal trees.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateQuartzSprites.ps1
#
# UIQuartz.png, UIAmethyst.png, UICitrine.png  the icons
# UICrystalSeed.png  the seed
# atlas.png  gets the 65th to 67th rows, which are added if missing; nothing else in it changes:
#            three variants of each color, one color per row. The sapling is in the fourth cell of the first
#
# The rows above them are free, for GenerateSlopeSprites.ps1 to grow into. It also draws the slopes of these blocks:
# run it after this one.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 64
$Variants = 3
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Tones from the darkest, between the crystals, to the glints
$blocks = @(
    @{ Name = 'Quartz'; Edge = (New-Color 92 102 128); Tones = @((New-Color 156 166 190), (New-Color 188 198 216), (New-Color 210 218 232), (New-Color 230 236 245), (New-Color 255 255 255)) },
    @{ Name = 'Amethyst'; Edge = (New-Color 44 18 78); Tones = @((New-Color 78 40 128), (New-Color 112 62 170), (New-Color 142 88 200), (New-Color 176 126 226), (New-Color 230 204 252)) },
    @{ Name = 'Citrine'; Edge = (New-Color 96 50 10); Tones = @((New-Color 154 90 22), (New-Color 200 130 34), (New-Color 226 162 52), (New-Color 244 196 90), (New-Color 255 236 176)) })

# Middle of each crystal, and its tone. The last two don't touch the border, so they can change between variants
$crystals = @(@(1, 2, 2), @(8, 0, 1), @(13, 5, 3), @(2, 10, 3), @(12, 13, 2), @(6, 14, 1), @(6, 6, 2), @(9, 9, 1))
$fixed = 6

function Get-Wrapped([int]$distance) {
    if ($distance -gt $Tile / 2) { return $distance - $Tile }
    if ($distance -lt -$Tile / 2) { return $distance + $Tile }
    return $distance
}

# The crystal each pixel belongs to. They are long and lean to the right, and wrap around the tile
function Get-Crystal([int]$x, [int]$y) {
    $best = 0
    $closest = [double]::MaxValue
    for ($i = 0; $i -lt $crystals.Count; $i++) {
        $dx = Get-Wrapped (($x - $crystals[$i][0] + $Tile) % $Tile)
        $dy = Get-Wrapped (($y - $crystals[$i][1] + $Tile) % $Tile)
        $across = $dx + 0.5 * $dy
        $distance = 1.8 * $across * $across + 0.6 * $dy * $dy
        if ($distance -lt $closest) { $closest = $distance; $best = $i }
    }
    return $best
}

$owner = [int[]]::new($Tile * $Tile)
for ($y = 0; $y -lt $Tile; $y++) { for ($x = 0; $x -lt $Tile; $x++) { $owner[$y * $Tile + $x] = Get-Crystal $x $y } }

function Get-Quartz($tones, [int]$variant) {
    $random = [System.Random]::new(311 + $variant)
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $own = $owner[$y * $Tile + $x]
            $right = $owner[$y * $Tile + ($x + 1) % $Tile]
            $below = $owner[(($y + 1) % $Tile) * $Tile + $x]
            $left = $owner[$y * $Tile + ($x + $last) % $Tile]
            $tone = $crystals[$own][2]
            if ($own -ge $fixed) { $tone = 1 + ($tone + $variant) % 3 }
            # Dark where the next one starts, and lit on the other side
            if ($own -ne $right -or $own -ne $below) { $tone = 0 } elseif ($own -ne $left) { $tone = [Math]::Min(4, $tone + 1) }
            $pixels[$y * $Tile + $x] = $tones[$tone]
        }
    }
    for ($glint = 0; $glint -lt 2; $glint++) {
        $x = $random.Next(2, $Tile - 4); $y = $random.Next(4, $Tile - 2)
        for ($i = 0; $i -lt 3; $i++) { $pixels[($y - $i) * $Tile + $x + [Math]::Floor($i / 2)] = $tones[4] }
    }
    return ,$pixels
}

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($Row + $blocks.Count) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}

for ($b = 0; $b -lt $blocks.Count; $b++) {
    $block = $blocks[$b]
    for ($variant = 0; $variant -lt $Variants; $variant++) {
        $pixels = Get-Quartz $block.Tones $variant
        for ($y = 0; $y -lt $Tile; $y++) {
            for ($x = 0; $x -lt $Tile; $x++) { $atlas.SetPixel($variant * $Tile + $x, ($Row + $b) * $Tile + $y, $pixels[$y * $Tile + $x]) }
        }
    }

    # The icon is the first variant at double size, with an outline
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) {
            $tileX = [Math]::Floor($x / 2)
            $tileY = [Math]::Floor($y / 2)
            $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
            $color = if ($isEdge) { $block.Edge } else { $atlas.GetPixel($tileX, ($Row + $b) * $Tile + $tileY) }
            $icon.SetPixel($x, $y, $color)
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\UI$($block.Name).png"))
    $icon.Dispose()
}

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 58 54 86       # outline of the seed
$colors['t'] = New-Color 116 112 150    # stem
$colors['T'] = New-Color 190 187 216
$colors['d'] = New-Color 112 126 172    # crystals
$colors['m'] = New-Color 188 200 230
$colors['h'] = New-Color 226 234 248
$colors['W'] = New-Color 255 255 255

$sapling = @(
    '................',
    '................',
    '.......W........',
    '......Whd.......',
    '......Whd.......',
    '......Wmd.......',
    '..W...Wmd.......',
    '.Whd..hmd...W...',
    '.Wmd..hmd..Whd..',
    '.hmd...T...Wmd..',
    '..Td...T...hmd..',
    '...Tt..Tt..Tt...',
    '....TttTtTTt....',
    '.......Tt.......',
    '.......Tt.......',
    '......TTtt......')

$seed = @(
    '................',
    '........o.......',
    '.......oWo......',
    '......oWhdo.....',
    '......oWhdo.....',
    '.....oWhmddo....',
    '.....oWhmddo....',
    '....oWhhmmddo...',
    '....oWhhmmddo...',
    '....oWhhmmddo...',
    '....ohhhmmddo...',
    '.....ohhmddo....',
    '.....oTTTtto....',
    '......oTtto.....',
    '.......ooo......',
    '................')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

Set-Sprite $atlas $sapling ($Variants * $Tile) ($Row * $Tile) 1
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
Set-Sprite $icon $seed 0 0 2
$icon.Save((Join-Path $ContentDir 'UI\UICrystalSeed.png'))
$icon.Dispose()

$atlas.Save($atlasPath)
$atlas.Dispose()
