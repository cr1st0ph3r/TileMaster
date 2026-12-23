# Generates the icons of the bucket, one for each content.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateBucketSprites.ps1
#
# UIIronBucket.png, UIWaterBucket.png, UILavaBucket.png  the same bucket, empty and with each liquid
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

# Each letter is a color, a dot is transparent. Case matters. 1, 2 and 3 are the inside: light, middle and dark
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = [System.Drawing.Color]::FromArgb(40, 42, 52)     # outline
$colors['d'] = [System.Drawing.Color]::FromArgb(92, 98, 112)    # shade
$colors['m'] = [System.Drawing.Color]::FromArgb(136, 143, 158)  # iron
$colors['l'] = [System.Drawing.Color]::FromArgb(184, 191, 204)  # light
$colors['w'] = [System.Drawing.Color]::FromArgb(228, 233, 240)  # shine

$contents = @{
    'UIIronBucket'  = @((70, 74, 86), (58, 62, 73), (48, 51, 61))
    'UIWaterBucket' = @((140, 200, 250), (64, 132, 228), (40, 88, 184))
    'UILavaBucket'  = @((255, 220, 96), (250, 132, 32), (208, 60, 20))
}

$bucket = @(
    '................',
    '.....oooooo.....',
    '....ommmmmmo....',
    '...omo....omo...',
    '..omo......omo..',
    '..oooooooooooo..',
    '.ollllllllllmmo.',
    '.ol3321111233mo.',
    '.odl22222222mdo.',
    '..omllllmmmmdo..',
    '..omwlmmmmmddo..',
    '..odwlmmmmmddo..',
    '...omlmmmmddo...',
    '...omlmmmmddo...',
    '...oddddddddo...',
    '....oooooooo....')

foreach ($name in $contents.Keys) {
    for ($i = 0; $i -lt 3; $i++) {
        $rgb = $contents[$name][$i]
        $colors["$($i + 1)"] = [System.Drawing.Color]::FromArgb($rgb[0], $rgb[1], $rgb[2])
    }
    $bitmap = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            $letter = [string]$bucket[[Math]::Floor($y / $Scale)][[Math]::Floor($x / $Scale)]
            if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
        }
    }
    $bitmap.Save((Join-Path $ContentDir "UI\$name.png"))
    $bitmap.Dispose()
}
