# Generates the sprites of the campfire.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCampfireSprites.ps1
#
# Campfire.png      logs in a ring of stones, without fire, 2x2 tiles
# CampfireFire.png  the flames, one frame after another. Drawn over the logs at full brightness while it burns
# UICampfire.png    both together, for the inventory and for the status effect of being warm
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$ItemDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Campfire')).FullName

$Size = 32
$Frames = 4

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['x'] = [System.Drawing.Color]::FromArgb(255, 36, 26, 30)      # outline
$colors['L'] = [System.Drawing.Color]::FromArgb(255, 176, 116, 66)    # wood, from light to dark
$colors['l'] = [System.Drawing.Color]::FromArgb(255, 138, 86, 48)
$colors['d'] = [System.Drawing.Color]::FromArgb(255, 94, 56, 34)
$colors['e'] = [System.Drawing.Color]::FromArgb(255, 216, 168, 108)   # cut end of a log
$colors['S'] = [System.Drawing.Color]::FromArgb(255, 156, 156, 164)   # stone, from light to dark
$colors['s'] = [System.Drawing.Color]::FromArgb(255, 116, 116, 126)
$colors['g'] = [System.Drawing.Color]::FromArgb(255, 78, 78, 88)

# The lower 13 rows of the 32
$logs = @(
    '......xxx..............xxx......',
    '.....xeeLxx..........xxLeex.....',
    '.....xeeLLlxx......xxlLLeex.....',
    '......xxlLLllxx..xxllLLlxx......',
    '........xxlLLllxxllLLlxx........',
    '..........xxlLLllLLlxx..........',
    '....xxxx....xxlLLlxx....xxxx....',
    '...xSSSsxxxxxllLLllxxxxxSSssx...',
    '.xxxSsssgxSSsxxllxxSSsxSssssxxx.',
    'xSSsxssgxSSsssxxxxSSsssxssgxSSsx',
    'xSsssxxxxSssssgxxSssssgxxxxSsssx',
    'xssssggxxsssgggxxsssgggxxssssggx',
    '.xxxxxx..xxxxxx..xxxxxx..xxxxxx.')

# Height of the flames in each column, from the left to the right of the fire, starting at column 7
$flames = @(
    @(3, 6, 9, 8, 11, 14, 18, 22, 25, 21, 17, 19, 14, 10, 11, 7, 5, 2),
    @(2, 5, 7, 10, 13, 12, 16, 20, 23, 26, 22, 17, 13, 15, 10, 8, 4, 3),
    @(3, 5, 8, 11, 9, 13, 17, 19, 22, 24, 20, 20, 16, 12, 9, 9, 6, 2),
    @(2, 6, 8, 7, 12, 16, 20, 24, 21, 19, 21, 16, 15, 11, 12, 6, 4, 3))
$sparks = @(@(10, 9), @(21, 7), @(12, 5), @(20, 3))
$FireLeft = 7
$FireBottom = 26      # behind the stones at the front

$cold = [System.Drawing.Bitmap]::new($Size, $Size)
$top = $Size - $logs.Count
for ($y = 0; $y -lt $logs.Count; $y++) {
    if ($logs[$y].Length -ne $Size) { throw "This row is not $Size wide: $($logs[$y])" }
    for ($x = 0; $x -lt $Size; $x++) {
        $letter = [string]$logs[$y][$x]
        if ($letter -cne '.') { $cold.SetPixel($x, $top + $y, $colors[$letter]) }
    }
}
$cold.Save((Join-Path $ItemDir 'Campfire.png'))

$fire = [System.Drawing.Bitmap]::new($Size * $Frames, $Size)
for ($f = 0; $f -lt $Frames; $f++) {
    for ($i = 0; $i -lt $flames[$f].Count; $i++) {
        $x = $FireLeft + $i
        $height = $flames[$f][$i]
        # Hotter towards the middle of the fire, so the flames have the shape of a drop inside too
        $side = [Math]::Abs($i - 8.5) / 9
        for ($up = 0; $up -lt $height; $up++) {
            $part = $up / $height + $side * 0.55
            if ($part -lt 0.28) { $color = [System.Drawing.Color]::FromArgb(255, 255, 244, 190) }
            elseif ($part -lt 0.55) { $color = [System.Drawing.Color]::FromArgb(255, 255, 200, 60) }
            elseif ($part -lt 0.85) { $color = [System.Drawing.Color]::FromArgb(255, 244, 120, 22) }
            else { $color = [System.Drawing.Color]::FromArgb(255, 206, 52, 18) }
            $fire.SetPixel($f * $Size + $x, $FireBottom - $up, $color)
        }
    }
    $fire.SetPixel($f * $Size + $sparks[$f][0], $sparks[$f][1], [System.Drawing.Color]::FromArgb(255, 255, 200, 60))
}
$fire.Save((Join-Path $ItemDir 'CampfireFire.png'))

$icon = [System.Drawing.Bitmap]::new($Size, $Size)
$graphics = [System.Drawing.Graphics]::FromImage($icon)
$area = [System.Drawing.Rectangle]::new(0, 0, $Size, $Size)
$graphics.DrawImage($cold, $area, 0, 0, $Size, $Size, [System.Drawing.GraphicsUnit]::Pixel)
$graphics.DrawImage($fire, $area, 0, 0, $Size, $Size, [System.Drawing.GraphicsUnit]::Pixel)
$graphics.Dispose()
$icon.Save((Join-Path $ContentDir 'UI\UICampfire.png'))

$cold.Dispose()
$fire.Dispose()
$icon.Dispose()
