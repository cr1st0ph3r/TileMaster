# Generates the icons of the magical rings.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateRingSprites.ps1
#
# UIRingOf<Name>.png  a gold or silver ring with a stone, each of its own color
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

# Each letter is a color, a dot is transparent:
# o outline, l light, m middle and d dark metal, w shine, a light, b middle and c dark stone
$ring = @(
    '......oooo......',
    '.....oawbbo.....',
    '....oawabbco....',
    '....oaabbbco....',
    '....oobbbcoo....',
    '...ollobcomdo...',
    '..ollmoooommdo..',
    '..olmo....omdo..',
    '.olmo......omdo.',
    '.olmo......omdo.',
    '.olmo......omdo.',
    '.olmo......omdo.',
    '..olmo....omdo..',
    '..olmmoooommdo..',
    '...oddmmmmddo...',
    '....oooooooo....')

$gold = @((255, 226, 128), (222, 170, 62), (150, 100, 34))
$silver = @((236, 240, 246), (168, 176, 192), (98, 104, 124))

# The metal, and the light, middle and dark colors of the stone
$rings = [ordered]@{
    Vigor      = @{ Metal = $gold;   Stone = @((255, 140, 140), (216, 40, 56), (128, 16, 40)) }
    Might      = @{ Metal = $silver; Stone = @((255, 200, 120), (236, 120, 28), (150, 62, 12)) }
    Swiftness  = @{ Metal = $gold;   Stone = @((160, 250, 170), (48, 186, 84), (18, 104, 56)) }
    Resilience = @{ Metal = $silver; Stone = @((150, 200, 255), (52, 110, 220), (24, 54, 136)) }
    Peace      = @{ Metal = $gold;   Stone = @((255, 255, 255), (214, 232, 244), (150, 176, 200)) }
    War        = @{ Metal = $silver; Stone = @((128, 104, 140), (58, 40, 70), (28, 16, 36)) }
}

foreach ($name in $rings.Keys) {
    $metal = $rings[$name].Metal
    $stone = $rings[$name].Stone
    $colors = @{
        o = (34, 24, 32); w = (255, 255, 255)
        l = $metal[0]; m = $metal[1]; d = $metal[2]
        a = $stone[0]; b = $stone[1]; c = $stone[2]
    }

    $bitmap = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            $letter = [string]$ring[[Math]::Floor($y / $Scale)][[Math]::Floor($x / $Scale)]
            if ($letter -eq '.') { continue }
            $rgb = $colors[$letter]
            $bitmap.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(255, $rgb[0], $rgb[1], $rgb[2]))
        }
    }
    $bitmap.Save((Join-Path $ContentDir "UI\UIRingOf$name.png"))
    $bitmap.Dispose()
}
