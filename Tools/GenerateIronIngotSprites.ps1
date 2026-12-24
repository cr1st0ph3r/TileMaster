# Generates the sprites of the iron ingot.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateIronIngotSprites.ps1
#
# IronIngot.png, UIIronIngot.png  a bar of cool gray iron, unlike the rusty ore (the same picture)
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

# Each letter is a color, a dot is transparent. Case matters.
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = [System.Drawing.Color]::FromArgb(255, 36, 38, 48)     # outline
$colors['d'] = [System.Drawing.Color]::FromArgb(255, 84, 90, 106)    # end, in the shade
$colors['n'] = [System.Drawing.Color]::FromArgb(255, 122, 130, 148)  # front
$colors['l'] = [System.Drawing.Color]::FromArgb(255, 176, 184, 200)  # top
$colors['w'] = [System.Drawing.Color]::FromArgb(255, 232, 238, 246)  # shine

$ingot = @(
    '................',
    '................',
    '................',
    '................',
    '....ooooooooo...',
    '...owwwllllldo..',
    '..owwlllllllddo.',
    '..ollllllllodddo',
    '.owwwwwwwwwodddo',
    '.onnnnnnnnnnoddo',
    'onnnnnnnnnnnoddo',
    'onnnnnnnnnnnnodo',
    'oddddddddddddoo.',
    '.oooooooooooo...',
    '................',
    '................')

$bitmap = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
for ($y = 0; $y -lt $bitmap.Height; $y++) {
    for ($x = 0; $x -lt $bitmap.Width; $x++) {
        $letter = [string]$ingot[[Math]::Floor($y / $Scale)][[Math]::Floor($x / $Scale)]
        if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
    }
}
New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Iron Ingot') | Out-Null
$bitmap.Save((Join-Path $ContentDir 'Items\Iron Ingot\IronIngot.png'))
$bitmap.Save((Join-Path $ContentDir 'UI\UIIronIngot.png'))
$bitmap.Dispose()
