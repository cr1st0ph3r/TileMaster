# Generates the sprites of the gel that slimes drop.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGelSprites.ps1
#
# Gel.png, UIGel.png  a blob of blue gel (the same picture)
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

# Each letter is a color, a dot is transparent. Case matters. The inside is slightly see-through
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = [System.Drawing.Color]::FromArgb(255, 24, 48, 112)    # outline
$colors['d'] = [System.Drawing.Color]::FromArgb(235, 40, 88, 184)    # shade
$colors['b'] = [System.Drawing.Color]::FromArgb(225, 64, 132, 228)   # body
$colors['l'] = [System.Drawing.Color]::FromArgb(225, 116, 180, 248)  # light
$colors['w'] = [System.Drawing.Color]::FromArgb(255, 236, 248, 255)  # shine

$gel = @(
    '................',
    '................',
    '................',
    '......oooo......',
    '....oollbboo....',
    '...ollllbbbbo...',
    '...olwwlbbbbo...',
    '..ollwlbbbbbdo..',
    '..ollbbbbbbbdo..',
    '.olbbbbbbblbbdo.',
    '.olbbbbbbbbbbdo.',
    '.obbbbbbbbbbddo.',
    '.oddbbbbbbddddo.',
    '..oddddddddddo..',
    '...oooooooooo...',
    '................')

$bitmap = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
for ($y = 0; $y -lt $bitmap.Height; $y++) {
    for ($x = 0; $x -lt $bitmap.Width; $x++) {
        $letter = [string]$gel[[Math]::Floor($y / $Scale)][[Math]::Floor($x / $Scale)]
        if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
    }
}
New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Gel') | Out-Null
$bitmap.Save((Join-Path $ContentDir 'Items\Gel\Gel.png'))
$bitmap.Save((Join-Path $ContentDir 'UI\UIGel.png'))
$bitmap.Dispose()
