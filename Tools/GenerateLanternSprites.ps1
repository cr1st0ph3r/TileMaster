# Generates the sprites of the lantern, and the icon of the granite it is made of.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateLanternSprites.ps1
#
# Lantern.png    the placed lantern, one tile
# UILantern.png  the same at twice the size
# UIGranite.png  2x2 tiles of the granite in atlas.png, which is only read
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$ItemDir = Join-Path $ContentDir 'Items\Lantern'
New-Item -ItemType Directory -Force $ItemDir | Out-Null
$Tile = 16
$GraniteColumn = 3
$GraniteRow = 2

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 30 32 42       # outline
$colors['m'] = New-Color 74 80 98       # metal
$colors['M'] = New-Color 122 130 150
$colors['H'] = New-Color 178 186 204
$colors['b'] = New-Color 158 190 222    # glass
$colors['w'] = New-Color 214 232 248
$colors['W'] = New-Color 255 255 255    # light

$lantern = @(
    '......oooo......',
    '.....oMooMo.....',
    '.....oo..oo.....',
    '......oooo......',
    '....ooHMMmoo....',
    '...oHMMMMmmmo...',
    '...oooooooooo...',
    '...oMbwwwwbmo...',
    '...oMwWWWWwmo...',
    '...oMwWWWWwmo...',
    '...oMwWWWWwmo...',
    '...oMwWWWWwmo...',
    '...oMbwwwwbmo...',
    '...oooooooooo...',
    '..oHMMMMMmmmmo..',
    '..oooooooooooo..')

function New-Sprite([string[]]$rows, [int]$scale) {
    $bitmap = [System.Drawing.Bitmap]::new($Tile * $scale, $Tile * $scale)
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
        }
    }
    return $bitmap
}

$sprite = New-Sprite $lantern 1
$sprite.Save((Join-Path $ItemDir 'Lantern.png'))
$sprite.Dispose()

$icon = New-Sprite $lantern 2
$icon.Save((Join-Path $ContentDir 'UI\UILantern.png'))
$icon.Dispose()

$bytes = [System.IO.File]::ReadAllBytes((Join-Path $ContentDir 'atlas.png'))  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$granite = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $granite.SetPixel($x, $y, $atlas.GetPixel($GraniteColumn * $Tile + $x % $Tile, $GraniteRow * $Tile + $y % $Tile))
    }
}
$granite.Save((Join-Path $ContentDir 'UI\UIGranite.png'))
$granite.Dispose()
$atlas.Dispose()
