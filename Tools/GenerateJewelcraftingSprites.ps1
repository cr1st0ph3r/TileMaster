# Generates the sprites of the gemstones and of the station where they are cut.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateJewelcraftingSprites.ps1
#
# UI\UI<gemstone>.png                                      a cut stone, in the color of the ring that it is for
# JewelcraftingStation.png, UIJewelcraftingStation.png     a bench with a magnifying glass, a ring and gemstones, 2x2 tiles
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) {
    return [System.Drawing.Color]::FromArgb(255, [Math]::Max(0, [Math]::Min(255, $r)), [Math]::Max(0, [Math]::Min(255, $g)), [Math]::Max(0, [Math]::Min(255, $b)))
}

# Each letter is a color, a dot is transparent. Case matters. a, b and c are the stone, from light to dark
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 34 24 32       # outline
$colors['w'] = New-Color 255 255 255
$colors['Y'] = New-Color 255 226 128    # gold
$colors['y'] = New-Color 222 170 62
$colors['k'] = New-Color 150 100 34
$colors['G'] = New-Color 226 244 250    # glass
$colors['g'] = New-Color 160 204 222

$brilliant = @(
    '................',
    '................',
    '................',
    '...oooooooooo...',
    '..oawwabbabbco..',
    '.oawaabbbbabbco.',
    '.oaaaaabbbbbbco.',
    '.oooabbbbbbcooo.',
    '..oaoabbbbcobo..',
    '...oaoabbcobo...',
    '....oaoabobo....',
    '.....oaobbo.....',
    '......oaco......',
    '.......oo.......',
    '................',
    '................')
$square = @(
    '................',
    '................',
    '....oooooooo....',
    '...oawwaaabbo...',
    '..oawaaaaabbbo..',
    '..owaabbbbcbbo..',
    '..oaabwabbbcbo..',
    '..oaabaabbbcbo..',
    '..oaabbbbbbcco..',
    '..oaabbbbbbcco..',
    '..obabbbbbbcco..',
    '..obbccccccbco..',
    '..obbbbbccccco..',
    '...obbbccccco...',
    '....oooooooo....',
    '................')
$oval = @(
    '................',
    '................',
    '.....oooooo.....',
    '...ooawwaaboo...',
    '..oawwaaaabbbo..',
    '..owaabbbbbbbo..',
    '.oawabbbbbbbbco.',
    '.oaabbbbbbbbbco.',
    '.oaabbbbbbbbcco.',
    '.oabbbbbbbbbcco.',
    '..obbbbbbbbcco..',
    '..obbbbbbaccco..',
    '...oobbccccoo...',
    '.....oooooo.....',
    '................',
    '................')

# The stones have the colors of those of the rings (see GenerateRingSprites.ps1)
$gemstones = [ordered]@{
    Ruby     = @{ Shape = $oval;      Stone = @((255, 140, 140), (216, 40, 56), (128, 16, 40)) }
    Topaz    = @{ Shape = $square;    Stone = @((255, 200, 120), (236, 120, 28), (150, 62, 12)) }
    Emerald  = @{ Shape = $square;    Stone = @((160, 250, 170), (48, 186, 84), (18, 104, 56)) }
    Sapphire = @{ Shape = $oval;      Stone = @((150, 200, 255), (52, 110, 220), (24, 54, 136)) }
    Diamond  = @{ Shape = $brilliant; Stone = @((255, 255, 255), (214, 232, 244), (150, 176, 200)) }
    Onyx     = @{ Shape = $oval;      Stone = @((128, 104, 140), (58, 40, 70), (28, 16, 36)) }
}

function Set-Stone([string]$name) {
    $stone = $gemstones[$name].Stone
    $colors['a'] = New-Color $stone[0][0] $stone[0][1] $stone[0][2]
    $colors['b'] = New-Color $stone[1][0] $stone[1][1] $stone[1][2]
    $colors['c'] = New-Color $stone[2][0] $stone[2][1] $stone[2][2]
}

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $rows.Count * $scale; $y++) {
        $row = $rows[[Math]::Floor($y / $scale)]
        if ($row.Length -ne $rows[0].Length) { throw "This row is not as wide as the others: $row" }
        for ($x = 0; $x -lt $row.Length * $scale; $x++) {
            $letter = [string]$row[[Math]::Floor($x / $scale)]
            if ($letter -cne '.') { $bitmap.SetPixel($left + $x, $top + $y, $colors[$letter]) }
        }
    }
}

foreach ($name in $gemstones.Keys) {
    Set-Stone $name
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    Set-Sprite $icon $gemstones[$name].Shape 0 0 2
    $icon.Save((Join-Path $ContentDir "UI\UI$name.png"))
    $icon.Dispose()
}

# --- Station ---

$Size = 32
$TopY = 15        # table top
$TopBottom = 19
$DrawerBottom = 25
$outline = New-Color 44 28 28

# Always the same value for the same position, from 0 to 1
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}

function Test-Bench([int]$x, [int]$y) {
    if ($x -lt 0 -or $x -ge $Size -or $y -lt $TopY -or $y -ge $Size) { return $false }
    if ($y -le $TopBottom) { return $true }
    if ($x -lt 2 -or $x -gt 29) { return $false }
    return $y -le $DrawerBottom -or $x -le 6 -or $x -ge 25     # drawers, and the legs below
}

$bench = [System.Drawing.Bitmap]::new($Size, $Size)
for ($y = 0; $y -lt $Size; $y++) {
    for ($x = 0; $x -lt $Size; $x++) {
        if (-not (Test-Bench $x $y)) { continue }
        $edge = -not (Test-Bench ($x - 1) $y) -or -not (Test-Bench ($x + 1) $y) -or -not (Test-Bench $x ($y - 1)) -or -not (Test-Bench $x ($y + 1))
        $betweenDrawers = $y -gt $TopBottom -and $y -le $DrawerBottom -and ($x -eq 11 -or $x -eq 20)
        if ($edge -or $betweenDrawers -or ($y -eq $TopBottom)) { $color = $outline }
        elseif ($y -lt $TopBottom -and $x -ge 9 -and $x -le 22) {
            # a cloth, so that nothing gets scratched
            $shade = @(24, 0, -18)[$y - $TopY - 1]
            $color = New-Color (112 + $shade) (52 + $shade) (126 + $shade)
        }
        else {
            # The same wood as the crafting table
            $shade = if ($y -lt $TopBottom) { @(34, 16, 0)[$y - $TopY - 1] } elseif ($y -eq $TopBottom + 1) { -30 } else { -8 }
            $shade += 14 * ((Get-Noise ([Math]::Floor($x / 3)) $y) - 0.5)
            $color = New-Color (150 + $shade) (94 + $shade * 0.8) (52 + $shade * 0.55)
        }
        $bench.SetPixel($x, $y, $color)
    }
}
# Knobs of the drawers
foreach ($x in 6, 15, 24) {
    $bench.SetPixel($x, 22, $colors['Y'])
    $bench.SetPixel($x + 1, 22, $colors['y'])
    $bench.SetPixel($x, 23, $colors['y'])
    $bench.SetPixel($x + 1, 23, $colors['k'])
}

# The magnifying glass, on an arm over the cloth
Set-Sprite $bench @(
    '.....ooooo....',
    '...ooYYyyyo...',
    '..oYyoooooyo..',
    '.oYyo...oGGGo.',
    '.oyo...oGwGggo',
    '.oyo...oGGgggo',
    '.oyo....ogggo.',
    '.oyo.....ooo..',
    '.oyo..........',
    '.oyo..........',
    '.oyo..........',
    'ooyoo.........',
    'oYyyko........',
    'oooooo........') 1 2 1
# A ring on the cloth, below it
Set-Stone 'Ruby'
Set-Sprite $bench @(
    '..ooo..',
    '.oabco.',
    '..ooo..',
    '.oYyyo.',
    'oYo.oyo',
    'oyo.oko',
    '.oyyko.') 9 10 1
Set-Stone 'Sapphire'
Set-Sprite $bench @(
    '..oooo..',
    '.owaabo.',
    'oaabbbco',
    '.oabbco.',
    '..obco..',
    '...oo...') 18 10 1
Set-Stone 'Emerald'
Set-Sprite $bench @(
    '.oooo.',
    'owabbo',
    'oabbco',
    'oabbco',
    'obccco',
    '.oooo.') 25 10 1

$StationDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Jewelcrafting Station')).FullName
$bench.Save((Join-Path $StationDir 'JewelcraftingStation.png'))
$bench.Save((Join-Path $ContentDir 'UI\UIJewelcraftingStation.png'))
$bench.Dispose()
