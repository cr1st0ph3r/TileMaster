# Generates the sprite of a torch that stands upright and those of the green torch, with the colors of Torch1.png (the one that leans away from a wall).
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateTorchSprites.ps1
#
# TorchUpright.png  fills the height of the tile, so it touches both the floor and the ceiling
# GreenTorch*.png, UIGreenTorch.png  the sprites of the torch with a green flame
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

# The flame has much more saturated colors than the wood. Swapping its red and green turns it green.
New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Green Torch') | Out-Null
$sprites = @{
    'Items\Torch\Torch1.png' = 'Items\Green Torch\GreenTorch.png'
    'Items\Torch\TorchUpright.png' = 'Items\Green Torch\GreenTorchUpright.png'
    'UI\UITorch.png' = 'UI\UIGreenTorch.png'
}
foreach ($source in $sprites.Keys) {
    $bitmap = [System.Drawing.Bitmap]::new((Join-Path $ContentDir $source))
    $green = [System.Drawing.Bitmap]::new($bitmap.Width, $bitmap.Height)
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            $c = $bitmap.GetPixel($x, $y)
            $isFlame = $c.R -gt 100 -and ($c.R - $c.B) / $c.R -gt 0.6
            if ($isFlame) { $c = [System.Drawing.Color]::FromArgb($c.A, [int]($c.G * 0.8), $c.R, $c.B) }
            $green.SetPixel($x, $y, $c)
        }
    }
    $green.Save((Join-Path $ContentDir $sprites[$source]))
    $green.Dispose()
    $bitmap.Dispose()
}
