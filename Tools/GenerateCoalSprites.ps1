# Generates the icon of the coal that the furnace makes from wood.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCoalSprites.ps1
#
# UICoal.png  two lumps of coal
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = [System.Drawing.Color]::FromArgb(255, 14, 14, 18)     # outline
$colors['d'] = [System.Drawing.Color]::FromArgb(255, 34, 34, 42)     # shade
$colors['b'] = [System.Drawing.Color]::FromArgb(255, 54, 54, 64)     # body
$colors['l'] = [System.Drawing.Color]::FromArgb(255, 86, 88, 102)    # light
$colors['w'] = [System.Drawing.Color]::FromArgb(255, 146, 150, 168)  # shine

$coal = @(
    '................',
    '................',
    '.....ooooo......',
    '....ollllboo....',
    '...olwwlbbbdo...',
    '...olwlbbdbbdo..',
    '..ollbbbdbbbdo..',
    '..olbbbddbbddo..',
    '..obbddbbboooo..',
    '..oddbbbbollllo.',
    '..oddbbbolwlbbdo',
    '...odddbollbbddo',
    '....oooodbbbdddo',
    '........oddddoo.',
    '.........oooo...',
    '................')

$bitmap = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
for ($y = 0; $y -lt $bitmap.Height; $y++) {
    for ($x = 0; $x -lt $bitmap.Width; $x++) {
        $letter = [string]$coal[[Math]::Floor($y / $Scale)][[Math]::Floor($x / $Scale)]
        if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
    }
}
$bitmap.Save((Join-Path $ContentDir 'UI\UICoal.png'))
$bitmap.Dispose()
