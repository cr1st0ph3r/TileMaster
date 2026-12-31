# Draws the sprites of fishing: the rod, its float, the bug net, the fish, and the meals and weapons made from them. The icons of the snails are in GenerateSnailSprites.ps1.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateFishingSprites.ps1
#
# Items\Fishing Rod\FishingRod.png, Bobber.png, Items\Bug Net\BugNet.png, Items\Rockfish\Rockfish.png   in the world
# Items\Rockfish Maul\RockfishMaul.png, Items\Icefin Blade\IcefinBlade.png                               in the world
# UI\UI<name>.png                                                                                       the icons
#
# To add a fish, add it to $fish with one of the shapes and its colors.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function Get-Color([string]$hex, [int]$alpha = 255) {
    return [System.Drawing.Color]::FromArgb($alpha, [System.Drawing.Color]::FromArgb([Convert]::ToInt32($hex, 16)))
}

function Save-Sprite([System.Drawing.Bitmap]$bitmap, [string]$path) {
    $file = Join-Path $ContentDir $path
    New-Item -ItemType Directory -Force (Split-Path $file) | Out-Null
    $bitmap.Save($file)
    $bitmap.Dispose()
}

# Each letter is a color, a dot is transparent. Case matters
function New-Drawing([string[]]$rows, $colors, [int]$scale) {
    $width = $rows[0].Length
    $bitmap = [System.Drawing.Bitmap]::new($width * $scale, $rows.Count * $scale)
    for ($y = 0; $y -lt $rows.Count; $y++) {
        if ($rows[$y].Length -ne $width) { throw "Row $y ('$($rows[$y])') is not $width wide." }
        for ($x = 0; $x -lt $width; $x++) {
            $letter = [string]$rows[$y][$x]
            if ($letter -eq '.') { continue }
            if (-not $colors.ContainsKey($letter)) { throw "There is no color '$letter'." }
            for ($i = 0; $i -lt $scale * $scale; $i++) {
                $bitmap.SetPixel($x * $scale + $i % $scale, $y * $scale + [Math]::Floor($i / $scale), $colors[$letter])
            }
        }
    }
    return $bitmap
}

function New-Palette([string]$letters, [string[]]$hex) {
    $colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
    for ($i = 0; $i -lt $letters.Length; $i++) { $colors[[string]$letters[$i]] = Get-Color $hex[$i] }
    return , $colors
}

#region Fish
$shapes = @{
    # Tall in the middle, like a carp
    Round = @(
        '................',
        '................',
        '......ooo.......',
        '.....offfo......',
        '...oooffffoo..o.',
        '..odddddddddooFo',
        '.oddddddddddoFFo',
        'oewdmdmdmdmdmFFo',
        'oeemmmmmmmmmmFo.',
        'ommmommlmlmlmFo.',
        '.ollllfflllloFFo',
        '..olllfFllloooFo',
        '...ooooFoooo..o.',
        '......oFo.......',
        '.......o........',
        '................')
    # Long and thin, with spots
    Slim = @(
        '................',
        '................',
        '................',
        '................',
        '......oooo......',
        '....oofFFfoo..oo',
        '..oodddddddoooFo',
        '.oddsddsddsddFFo',
        'oewdddsddsddmFo.',
        'oeemmmmmmmmmmFo.',
        '.ommlllllllmoFFo',
        '..oollfllllooooF',
        '....ooFooFoo..oo',
        '......o..o......',
        '................',
        '................')
    # No eyes at all
    Blind = @(
        '................',
        '................',
        '................',
        '................',
        '.....oo.oo......',
        '....offoffoo..o.',
        '..ooddddddddooFo',
        '.oddddddddddmFFo',
        'oddmmmmmmmmmmFo.',
        'ommmmmmmmmmmmFo.',
        '.oollllllllloFFo',
        'o..ooflloofoo.Fo',
        '.oo..offo.oo..o.',
        '......oo........',
        '................',
        '................')
    # Blown up, with spores all over
    Puffed = @(
        '................',
        '.....o.oo.o.....',
        '....oooddooo....',
        '...oddsdddddo...',
        '.oodddddsdddooo.',
        '..oddsdddddsdo.o',
        '.oewdddddsdddoFo',
        '.oeeddsdddddmFFo',
        'oommmmmmmsmmmFFo',
        '.omoommsmmmmoFFo',
        '.oolllllllmmo.oo',
        '..olfFllslllo...',
        '.ooolFlllloooo..',
        '...oollllloo....',
        '.....ooooo......',
        '................')
    # Flat and full of corners, like a cut stone
    Crystal = @(
        '................',
        '.......o........',
        '......owo.......',
        '.....owlfo....o.',
        '....owlldfo..oFo',
        '...owlldddfooFFo',
        '..owlldddddodFo.',
        '.oewldddddmddFo.',
        '.oeedddddmmmdFo.',
        '..omddddmmmodFo.',
        '...ommdmmmfooFFo',
        '....ommmmfo..oFo',
        '.....ommfo....o.',
        '......ofo.......',
        '.......o........',
        '................')
    # With a light on its head, and more teeth than it needs
    Angler = @(
        '..ss............',
        '.sSSs.ooo.......',
        '.sSSso...oo.....',
        '..ss.o..offo....',
        '......ooooffoo..',
        '....oodddddddoo.',
        '..ooddddddddddoo',
        '.oddewddddddddFo',
        '.oddeeddddddmFFo',
        'owowodwdmmmmmFFo',
        '.o.o.o.ommmmmoFo',
        'o.w.w.wmmmmmoooo',
        'owmwmwmmmmfmo...',
        '.ommmmmmoofFo...',
        '..oooooo..oo....',
        '................')
}

# outline, back, side, belly, fins, dark of the fins, spots, light of the spots, eye, shine
$letters = 'odmlfFsSew'
$fish = [ordered]@{
    'Carp'          = 'Round',   '2e2a1c', '6e6436', '968a4c', 'd6cc94', '8a5a30', 'a86a38', '4c4424', '4c4424', '14120c', 'ffffff'
    'GoldenCarp'    = 'Round',   '5a2c08', 'd88a18', 'f4b830', 'ffeaa0', 'e8641c', 'f47c28', 'b86a10', 'b86a10', '2a1404', 'ffffff'
    'Trout'         = 'Slim',    '1e2e2a', '4a7058', 'c08a84', 'e8e0cc', '5e8468', '6e9476', '22382e', '22382e', '101814', 'ffffff'
    'Sandfish'      = 'Slim',    '4c3418', 'c49a58', 'dcb878', 'f6e4b4', 'b07c3c', 'c08c48', '8c6430', '8c6430', '241808', 'ffffff'
    'Icefin'        = 'Slim',    '1c3454', '5a9ad0', '94cbea', 'e4f8ff', '3c74b4', '4c88c8', 'd4f2ff', 'd4f2ff', '0c1828', 'ffffff'
    'BlindCavefish' = 'Blind',   '5c4450', 'd8b4b8', 'ecd0cc', 'faeae4', 'c48c98', 'd09ca4', 'ffffff', 'ffffff', 'ffffff', 'ffffff'
    'Sporefish'     = 'Puffed',  '163430', '2c7468', '48a08a', 'b8e8c4', '7c4c94', '9460ac', '9cffc8', '9cffc8', '0a1814', 'ffffff'
    'CrystalTetra'  = 'Crystal', '4a3a78', 'b49ce8', '8c70cc', 'dccffa', '7458b4', 'a488e0', 'ffffff', 'ffffff', '1c1434', 'ffffff'
    'VoidAngler'    = 'Angler',  '120a1e', '3c2458', '2a183e', '583878', '6c3c8c', '7c489c', 'c050b0', 'ffc4f4', 'f060d8', 'ffe8fc'
}
foreach ($name in $fish.Keys) {
    $colors = New-Palette $letters $fish[$name][1..10]
    Save-Sprite (New-Drawing $shapes[$fish[$name][0]] $colors 2) "UI\UI$name.png"
}
#endregion

#region Rockfish
# A stone club: its mouth is at the top left, where swords have their tip, and the hand holds its tail
$rock = @(
    '........................',
    '...oooooo...............',
    '..olwlllmoo.............',
    '.oowlllmmmmoo...........',
    '.olllewmmmmmmoo.........',
    '.ollleemmcmmmmmoo.......',
    '.olmmmmmmcmmmmmmfo......',
    '.oomlmmmmmcmmmdmfFo.....',
    '..olmmmmmmmmdmmdffFo....',
    '..ommmmmmmmmmmmdofo.....',
    '...ommcmmmlmmmmddo......',
    '...ommmccmmmmmdmdo......',
    '....ommmmmmmmmmmddo.....',
    '....ommmmmmmmcmmddo.....',
    '.....ommmdmmmmcddddo....',
    '......offmmdmmddddddo...',
    '......offFdddddddddddo..',
    '.......ofFo.ooodddddfoo.',
    '........oo.....oddddffFo',
    '................oddffFFo',
    '.................offFFo.',
    '.................offFo..',
    '..................oFo...',
    '...................o....')
$rockColors = New-Palette 'odmlwecfF' @('26262e', '545460', '7a7a86', 'a4a4ae', 'dcdce4', '101014', '3e3e48', '5e6e4c', '7c8e60')
Save-Sprite (New-Drawing $rock $rockColors 1) 'Items\Rockfish\Rockfish.png'
$icon = [System.Drawing.Bitmap]::new(32, 32)
$small = New-Drawing $rock $rockColors 1
for ($y = 0; $y -lt 24; $y++) { for ($x = 0; $x -lt 24; $x++) { $icon.SetPixel($x + 4, $y + 4, $small.GetPixel($x, $y)) } }
$small.Dispose()
Save-Sprite $icon 'UI\UIRockfish.png'
#endregion

#region Rod and net
function Set-Pixel([System.Drawing.Bitmap]$bitmap, [int]$x, [int]$y, [System.Drawing.Color]$color) {
    if ($x -ge 0 -and $y -ge 0 -and $x -lt $bitmap.Width -and $y -lt $bitmap.Height) { $bitmap.SetPixel($x, $y, $color) }
}

$outline = Get-Color '301e12'
$wood = Get-Color '86582f'
$woodLight = Get-Color 'b8824c'
$cord = Get-Color 'cebA8a'

# From the tip at the top left to the handle at the bottom right. It gets thinner towards the tip
function Add-Pole([System.Drawing.Bitmap]$bitmap, [int]$from, [int]$to, [int]$thickFrom) {
    for ($i = $from; $i -le $to; $i++) {
        if ($i -ge $thickFrom) {
            Set-Pixel $bitmap ($i + 1) ($i - 1) $outline
            Set-Pixel $bitmap ($i - 1) ($i + 1) $outline
        }
        Set-Pixel $bitmap ($i + 1) $i $woodLight
        Set-Pixel $bitmap $i ($i + 1) $outline
        Set-Pixel $bitmap $i $i $wood
    }
}

function New-Rod {
    $bitmap = [System.Drawing.Bitmap]::new(32, 32)
    Add-Pole $bitmap 0 30 17
    # Cord around the handle, and rings that hold the line
    foreach ($i in 22, 24, 26) { Set-Pixel $bitmap $i $i $cord; Set-Pixel $bitmap ($i + 1) $i $cord }
    foreach ($i in 5, 11, 17) { Set-Pixel $bitmap ($i - 1) ($i + 1) $cord }
    return $bitmap
}
Save-Sprite (New-Rod) 'Items\Fishing Rod\FishingRod.png'

$bobber = @(
    '..oo..',
    '.orro.',
    'orhrro',
    'orrrro',
    'owwwwo',
    'owwwgo',
    '.owgo.',
    '..oo..')
$bobberColors = New-Palette 'orhwg' @('3a1414', 'd8342c', 'ff9080', 'f4f0e6', 'bcb4a8')
Save-Sprite (New-Drawing $bobber $bobberColors 1) 'Items\Fishing Rod\Bobber.png'

# In the icon the line hangs from the tip
$icon = New-Rod
for ($y = 2; $y -le 20; $y++) { Set-Pixel $icon 3 $y (Get-Color 'e1e1d7') }
$small = New-Drawing $bobber $bobberColors 1
for ($y = 0; $y -lt 8; $y++) {
    for ($x = 0; $x -lt 6; $x++) { if ($small.GetPixel($x, $y).A -gt 0) { Set-Pixel $icon ($x + 1) ($y + 20) $small.GetPixel($x, $y) } }
}
$small.Dispose()
Save-Sprite $icon 'UI\UIFishingRod.png'

function New-Net([int]$size) {
    $bitmap = [System.Drawing.Bitmap]::new($size, $size)
    $radius = $size * 0.27
    $center = $radius + 1
    Add-Pole $bitmap ([int]($center + $radius * 0.7)) ($size - 2) ($size)
    $mesh = Get-Color 'e6ece0' 200
    $hole = Get-Color 'c4d0c8' 90
    for ($y = 0; $y -lt $size; $y++) {
        for ($x = 0; $x -lt $size; $x++) {
            $distance = [Math]::Sqrt(($x - $center) * ($x - $center) + ($y - $center) * ($y - $center))
            if ($distance -gt $radius + 0.9) { continue }
            $color = if ($distance -gt $radius) { $outline } elseif ($distance -gt $radius - 1.2) { $woodLight }
                elseif (($x + $y) % 3 -eq 0 -or ($x - $y + 30) % 3 -eq 0) { $mesh } else { $hole }
            $bitmap.SetPixel($x, $y, $color)
        }
    }
    return $bitmap
}
Save-Sprite (New-Net 24) 'Items\Bug Net\BugNet.png'
Save-Sprite (New-Net 32) 'UI\UIBugNet.png'
#endregion

#region Meals
# Lies on a plate, over the bottom of the drawing
function Add-Plate([System.Drawing.Bitmap]$bitmap) {
    $rows = @(
        'o..............o',
        'owWWWWWWWWWWWWgo',
        '.oggggggggggggo.',
        '..oooooooooooo..')
    $plate = New-Drawing $rows (New-Palette 'owWg' @('3a3a4a', 'ffffff', 'e4e8f0', 'a8b0c4')) 2
    for ($y = 0; $y -lt $plate.Height; $y++) {
        for ($x = 0; $x -lt $plate.Width; $x++) { if ($plate.GetPixel($x, $y).A -gt 0) { $bitmap.SetPixel($x, $y + 24, $plate.GetPixel($x, $y)) } }
    }
    $plate.Dispose()
}

# The same fish, but browned
$cooked = New-Drawing $shapes['Slim'] (New-Palette $letters @('3c1c0c', '8a4a1c', 'b8702c', 'e8b468', '6e3814', '8a4a1c', '4c2410', '4c2410', '3c1c0c', 'e8b468')) 2
Add-Plate $cooked
Save-Sprite $cooked 'UI\UICookedFish.png'
$roast = New-Drawing $shapes['Round'] (New-Palette $letters @('4a2006', 'c86c14', 'e8982c', 'ffdc84', 'a84c10', 'c86018', '8c4408', '8c4408', '4a2006', 'ffdc84')) 2
Add-Plate $roast
# Petals of the sunpetal
foreach ($spot in @(3, 21), @(13, 23), @(25, 21)) {
    foreach ($step in @(0, -1), @(-1, 0), @(1, 0), @(0, 1)) { $roast.SetPixel($spot[0] + $step[0], $spot[1] + $step[1], (Get-Color 'fff07a')) }
    $roast.SetPixel($spot[0], $spot[1], (Get-Color 'c87818'))
}
Save-Sprite $roast 'UI\UIGoldenRoast.png'

$stew = @(
    '................',
    '....w.....w.....',
    '...w.....w......',
    '....w.....w.....',
    '.....ooo........',
    '....orrwo..oo...',
    '...orwrrro.ofo..',
    '.oooooeooooffoo.',
    'osSssscsssmffsso',
    'obsssScssmSsssbo',
    'oBbbbbbbbbbbbbdo',
    '.oBBbbbbbbbbbdo.',
    '.oBBbbbbbbbbddo.',
    '..oBbbbbbbbddo..',
    '...oodddddoo....',
    '.....ooooo......')
$stewColors = New-Palette 'owresScfmbBd' @('2c1a14', 'e8f4ee', '3cb890', 'c8f0dc', 'b08850', 'd8b478', 'e8e0cc', '7cc0a4', '7c5a30', '8c5830', 'b47c48', '5e3820')
Save-Sprite (New-Drawing $stew $stewColors 2) 'UI\UIMushroomStew.png'
#endregion

#region Weapons
# The rockfish across the end of a pole, with its mouth to the ground
function New-Maul {
    $bitmap = [System.Drawing.Bitmap]::new(32, 32)
    Add-Pole $bitmap 9 30 9
    foreach ($i in 25, 27) { Set-Pixel $bitmap $i $i $cord; Set-Pixel $bitmap ($i + 1) $i $cord }
    $fish = New-Drawing $rock $rockColors 1
    for ($y = 0; $y -lt 24; $y++) {
        for ($x = 0; $x -lt 24; $x++) { if ($fish.GetPixel($x, $y).A -gt 0) { Set-Pixel $bitmap ($x - 1) (22 - $y) $fish.GetPixel($x, $y) } }
    }
    $fish.Dispose()
    # A cord that ties it to the pole
    for ($i = -4; $i -le 4; $i++) { Set-Pixel $bitmap (12 + $i) (11 + $i) $cord; Set-Pixel $bitmap (11 + $i) (11 + $i) (Get-Color '8c7c50') }
    return $bitmap
}
Save-Sprite (New-Maul) 'Items\Rockfish Maul\RockfishMaul.png'
Save-Sprite (New-Maul) 'UI\UIRockfishMaul.png'

# The fish is the blade: its nose is the tip, and its tail the guard
function New-Blade {
    $bitmap = [System.Drawing.Bitmap]::new(32, 32)
    Add-Pole $bitmap 21 30 21
    $edge = Get-Color '1c3454'
    for ($y = 0; $y -lt 32; $y++) {
        for ($x = 0; $x -lt 32; $x++) {
            # Along the blade, and to its side: above it is the back
            $along = ($x + $y) / 2
            $side = ($x - $y) / 2
            if ($along -lt 0.5 -or $along -gt 22.5) { continue }
            $width = if ($along -lt 18) { [Math]::Min(0.4 + $along * 0.5, 2.6) } else { 1.6 + ($along - 18) * 0.9 }
            # Fins on the back, like teeth
            $fin = if ($along -gt 8 -and $along -lt 17) { 1.6 - (($along - 8) % 3) * 0.6 } else { 0 }
            if ($side -gt $width + $fin -or $side -lt -$width) { continue }
            $color = if ($side -gt $width) { Get-Color '3c74b4' }
                elseif ([Math]::Abs($side) -gt $width - 0.6) { $edge }
                elseif ($along -ge 18) { Get-Color '4c88c8' }
                elseif ($side -gt 0.6) { Get-Color '5a9ad0' }
                elseif ($side -gt -0.6) { Get-Color '94cbea' }
                else { Get-Color 'e4f8ff' }
            $bitmap.SetPixel($x, $y, $color)
        }
    }
    Set-Pixel $bitmap 6 5 (Get-Color '0c1828')
    return $bitmap
}
Save-Sprite (New-Blade) 'Items\Icefin Blade\IcefinBlade.png'
Save-Sprite (New-Blade) 'UI\UIIcefinBlade.png'
#endregion
