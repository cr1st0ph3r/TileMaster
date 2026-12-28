# Generates the icons of the books.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateBookSprites.ps1
#
# UIBasicSurvivalBook.png  a closed book with a green cover and a tree on it
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = [System.Drawing.Color]::FromArgb(255, 20, 40, 28)     # outline
$colors['s'] = [System.Drawing.Color]::FromArgb(255, 34, 74, 46)     # spine
$colors['g'] = [System.Drawing.Color]::FromArgb(255, 52, 112, 66)    # cover
$colors['l'] = [System.Drawing.Color]::FromArgb(255, 82, 148, 92)    # light edge of the cover
$colors['y'] = [System.Drawing.Color]::FromArgb(255, 232, 196, 92)   # gold
$colors['d'] = [System.Drawing.Color]::FromArgb(255, 176, 132, 52)   # dark gold
$colors['p'] = [System.Drawing.Color]::FromArgb(255, 240, 230, 204)  # pages
$colors['q'] = [System.Drawing.Color]::FromArgb(255, 196, 180, 146)  # shade of the pages

$book = @(
    '................',
    '..oooooooooooo..',
    '.osllllllllllgo.',
    '.osgggggggggggo.',
    '.osggggyygggggo.',
    '.osgggyyyyggggo.',
    '.osggyyyyyygggo.',
    '.osgggyyyyggggo.',
    '.osggyyyyyygggo.',
    '.osggggddgggggo.',
    '.osggggddgggggo.',
    '.osgggggggggggo.',
    '.osooooooooooo..',
    '.osppppppppppo..',
    '.osqqqqqqqqqqo..',
    '..oooooooooooo..')

$bitmap = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
for ($y = 0; $y -lt $bitmap.Height; $y++) {
    for ($x = 0; $x -lt $bitmap.Width; $x++) {
        $letter = [string]$book[[Math]::Floor($y / $Scale)][[Math]::Floor($x / $Scale)]
        if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
    }
}
$bitmap.Save((Join-Path $ContentDir 'UI\UIBasicSurvivalBook.png'))
$bitmap.Dispose()
