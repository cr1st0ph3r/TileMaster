# Generates the sprite of a torch that stands upright, with the colors of Torch1.png (the one that leans away from a wall).
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateTorchSprites.ps1
#
# TorchUpright.png  fills the height of the tile, so it touches both the floor and the ceiling
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

# Each letter is a color, a dot is transparent
$colors = @{
    'f' = [System.Drawing.Color]::FromArgb(255, 253, 62, 3)     # flame
    'y' = [System.Drawing.Color]::FromArgb(255, 254, 121, 2)    # inside of the flame
    'e' = [System.Drawing.Color]::FromArgb(255, 184, 58, 24)    # embers
    'o' = [System.Drawing.Color]::FromArgb(255, 55, 38, 25)     # outline
    'l' = [System.Drawing.Color]::FromArgb(255, 169, 125, 93)   # wood, light
    'w' = [System.Drawing.Color]::FromArgb(255, 151, 107, 75)   # wood
    'd' = [System.Drawing.Color]::FromArgb(255, 114, 81, 56)    # wood, shade
}

$torch = @(
    '.......ff.......',
    '.......ff.......',
    '.....ffyyff.....',
    '.....ffyyff.....',
    '.....ffyyff.....',
    '.....eeyyff.....',
    '.....eeeeee.....',
    '.....oeeeeo.....',
    '.....oolloo.....',
    '.....oolloo.....',
    '.....oowwoo.....',
    '.....oowwoo.....',
    '.....oowwoo.....',
    '.....ooddoo.....',
    '.....ooddoo.....',
    '.....oooooo.....')

$bitmap = [System.Drawing.Bitmap]::new(16, 16)
for ($y = 0; $y -lt 16; $y++) {
    for ($x = 0; $x -lt 16; $x++) {
        $letter = [string]$torch[$y][$x]
        if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
    }
}
$bitmap.Save((Join-Path $ContentDir 'Items\Torch\TorchUpright.png'))
$bitmap.Dispose()
