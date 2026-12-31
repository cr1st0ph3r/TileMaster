# Draws the sprites of the snails.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSnailSprites.ps1
#
# Writes Entities\Snail\Snail.png and Entities\Glowing Snail\Glowing Snail.png: the same drawing with other colors.
# Also UI\UISnail.png and UI\UIGlowingSnail.png, twice as large, for those caught with a bug net.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$EntitiesDir = Join-Path (Resolve-Path $ContentDir).Path 'Entities'

# Each letter is a color, a dot is transparent. Case matters
$snail = @(
    '..........ee..ee',
    '..........we..we',
    '...ooooo...B..B.',
    '..ollllso..B..B.',
    '.olhhlssdoOBOOBO',
    'olhlooosdoOBBBLO',
    'olloslsodoOBLLBO',
    'olsolosodoOBBBBO',
    'olsossoddoOBBbO.',
    'odssooddsoOLBbO.',
    'oddssssddoOLBbO.',
    '.oddddddooOLBbO.',
    '..ooooooooLBBbO.',
    '.OBBBBBBBLLBbO..',
    'OBLLLLLLBBBbO...',
    'OOOOOOOOOOOOO...')

$letters = 'o', 'd', 's', 'l', 'h', 'O', 'b', 'B', 'L', 'e', 'w'
#                     shell: outline, dark, middle, light, shine      body: outline, dark, middle, light      eyes: dark, shine
$variants = [ordered]@{
    'Snail'         = '4a2118', '94481f', 'c8742a', 'f0ac3c', 'ffe08a', '7a4038', 'c07e62', 'e8ae8c', 'fbdcb8', '2a2238', 'ffffff'
    'Glowing Snail' = '0c2f3a', '12625e', '1f9a80', '4ed8a2', 'd6ffde', '24405e', '5a88a2', '94c0cc', 'd4f4ee', '14203a', 'ffffff'
}

foreach ($name in $variants.Keys) {
    $colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
    for ($i = 0; $i -lt $letters.Count; $i++) {
        $colors[$letters[$i]] = [System.Drawing.Color]::FromArgb(255, [System.Drawing.Color]::FromArgb([Convert]::ToInt32($variants[$name][$i], 16)))
    }

    $bitmap = [System.Drawing.Bitmap]::new(16, 16)
    for ($y = 0; $y -lt 16; $y++) {
        if ($snail[$y].Length -ne 16) { throw "Row $y is not 16 wide." }
        for ($x = 0; $x -lt 16; $x++) {
            $letter = [string]$snail[$y][$x]
            if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
        }
    }
    $dir = Join-Path $EntitiesDir $name
    New-Item -ItemType Directory -Force $dir | Out-Null
    $bitmap.Save((Join-Path $dir "$name.png"))

    $icon = [System.Drawing.Bitmap]::new(32, 32)
    for ($y = 0; $y -lt 32; $y++) {
        for ($x = 0; $x -lt 32; $x++) { $icon.SetPixel($x, $y, $bitmap.GetPixel([Math]::Floor($x / 2), [Math]::Floor($y / 2))) }
    }
    $icon.Save((Join-Path (Resolve-Path $ContentDir).Path "UI\UI$($name.Replace(' ', '')).png"))
    $icon.Dispose()
    $bitmap.Dispose()
}
