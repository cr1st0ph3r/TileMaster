# Generates the sprites of the grappling hooks, one of each metal.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGrapplingHookSprites.ps1
#
# For each metal:
# UI<Metal>GrapplingHook.png  the icon
# <Metal>GrapplingHook.png    the hook in flight, pointing to the right
# <Metal>Chain.png            two links of the chain, which are repeated along it
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Outline, dark, middle and light
$metals = [ordered]@{
    'Copper' = @((New-Color 58 28 20), (New-Color 138 62 38), (New-Color 190 98 60), (New-Color 236 164 122))
    'Bronze' = @((New-Color 54 36 14), (New-Color 128 88 34), (New-Color 180 132 56), (New-Color 232 196 116))
    'Iron'   = @((New-Color 34 36 42), (New-Color 92 98 108), (New-Color 140 147 158), (New-Color 206 212 222))
    'Void'   = @((New-Color 18 10 30), (New-Color 62 34 100), (New-Color 104 62 158), (New-Color 180 130 232))
}

# Each letter is a color of the metal, a dot is transparent
$hook = @(
    '....ooooo...',
    '...olllloo..',
    '...oooolmo..',
    '......oomlo.',
    'oooooooommoo',
    'llllllllmmmo',
    'mmmmmmmmmddo',
    'oooooooomdoo',
    '......oomdo.',
    '...ooooddo..',
    '...oddddoo..',
    '....ooooo...')

# One link from the side and one from the edge
$chain = @(
    '.oooo...',
    'ollmmo..',
    'mo..olmm',
    'oddddo..',
    '.oooo...')

$icon = @(
    '.......oo.......',
    '.....oolloo.....',
    '....ollmmmdo....',
    '...olmommomdo...',
    '..olmoolmoodo...',
    '..olo.olmo.odo..',
    '..omo.olmo.odo..',
    '..ooo.olmo.ooo..',
    '......olmo......',
    '......olmo......',
    '.....oollmo.....',
    '....olmoomdo....',
    '....olo..odo....',
    '....omdoomdo....',
    '.....oddddo.....',
    '......oooo......')

function Save-Sprite([string[]]$rows, [System.Drawing.Color[]]$colors, [int]$scale, [string]$path) {
    $bitmap = [System.Drawing.Bitmap]::new($scale * $rows[0].Length, $scale * $rows.Count)
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            $index = 'odml'.IndexOf($rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)])
            $color = if ($index -lt 0) { [System.Drawing.Color]::Transparent } else { $colors[$index] }
            $bitmap.SetPixel($x, $y, $color)
        }
    }
    $path = Join-Path $ContentDir $path
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $bitmap.Save($path)
    $bitmap.Dispose()
}

foreach ($metal in $metals.Keys) {
    Save-Sprite $icon $metals[$metal] 2 "UI\UI${metal}GrapplingHook.png"
    Save-Sprite $hook $metals[$metal] 1 "Items\$metal Grappling Hook\${metal}GrapplingHook.png"
    Save-Sprite $chain $metals[$metal] 1 "Items\$metal Grappling Hook\${metal}Chain.png"
}
