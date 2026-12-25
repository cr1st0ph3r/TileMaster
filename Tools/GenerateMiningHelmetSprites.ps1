# Generates the sprites of the mining helmet, and the outlines of the empty slots in the equipment window.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateMiningHelmetSprites.ps1
#
# MiningHelmet.png    the item on the ground, one tile
# UIMiningHelmet.png  the same at twice the size
# UISlot<Type>.png    one for each EquipmentType
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$ItemDir = Join-Path $ContentDir 'Items\Mining Helmet'
New-Item -ItemType Directory -Force $ItemDir | Out-Null
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 36 22 28       # outline
$colors['y'] = New-Color 190 124 30     # shell
$colors['Y'] = New-Color 232 172 48
$colors['H'] = New-Color 255 222 120
$colors['m'] = New-Color 122 130 150    # lamp
$colors['W'] = New-Color 255 255 255
$colors['s'] = New-Color 98 98 98       # empty slot, a bit darker than its background

$helmet = @(
    '................',
    '................',
    '................',
    '.....ooooo......',
    '...ooYYYYYoo....',
    '..oYHHYYYYYyo...',
    '..oYHYYYYYyooo..',
    '.oYHYYYYYyommmo.',
    '.oYYYYYYYyomWWo.',
    '.oYYYYYYYyomWWo.',
    '.oYYYYYYYyommmo.',
    'oYYYYYYYYYyoooo.',
    'oyyyyyyyyyyyyyyo',
    '.oooooooooooooo.',
    '................',
    '................')

$slots = [ordered]@{
    Head = @(
        '................', '................', '................',
        '.....ssssss.....',
        '...ssssssssss...',
        '..ssssssssssss..',
        '..ssssssssssss..',
        '..ssssssssssss..',
        '..sss......sss..',
        '..sss......sss..',
        '..sss......sss..',
        '..ssss....ssss..',
        '...sss....sss...',
        '................', '................', '................')
    Chest = @(
        '................', '................',
        '...sss....sss...',
        '.ssssssssssssss.',
        '.ssssssssssssss.',
        '.ssssssssssssss.',
        '.ss.ssssssss.ss.',
        '....ssssssss....',
        '....ssssssss....',
        '....ssssssss....',
        '....ssssssss....',
        '....ssssssss....',
        '....ssssssss....',
        '................', '................', '................')
    Legs = @(
        '................', '................',
        '....ssssssss....',
        '....ssssssss....',
        '....ssssssss....',
        '....ssssssss....',
        '....sss..sss....',
        '....sss..sss....',
        '....sss..sss....',
        '....sss..sss....',
        '....sss..sss....',
        '....sss..sss....',
        '....sss..sss....',
        '....sss..sss....',
        '................', '................')
    Feet = @(
        '................', '................', '................',
        '..ssss...ssss...',
        '..ssss...ssss...',
        '..ssss...ssss...',
        '..ssss...ssss...',
        '..ssss...ssss...',
        '..sssss..sssss..',
        '..ssssss.ssssss.',
        '..ssssss.ssssss.',
        '..ssssss.ssssss.',
        '................', '................', '................', '................')
    Hands = @(
        '................', '................',
        '.....s.s.s......',
        '....ss.s.ss.....',
        '....ss.s.ss.....',
        '....ss.s.ss.....',
        '....sssssss.ss..',
        '....sssssss.ss..',
        '....ssssssssss..',
        '....sssssssss...',
        '....ssssssss....',
        '.....ssssss.....',
        '................',
        '.....ssssss.....',
        '.....ssssss.....',
        '................')
    Accessory = @(
        '................', '................',
        '......ssss......',
        '.....ssssss.....',
        '......ssss......',
        '.......ss.......',
        '.....ssssss.....',
        '....ss....ss....',
        '...ss......ss...',
        '...ss......ss...',
        '...ss......ss...',
        '....ss....ss....',
        '.....ssssss.....',
        '................', '................', '................')
}
# A wrong width would cut the drawing off without a word
foreach ($name in $slots.Keys) {
    if ($slots[$name].Count -ne $Tile -or ($slots[$name] | Where-Object { $_.Length -ne $Tile })) { throw "The outline $name is not $Tile x $Tile" }
}

function Save-Sprite([string[]]$rows, [int]$scale, [string]$path) {
    $bitmap = [System.Drawing.Bitmap]::new($Tile * $scale, $Tile * $scale)
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
        }
    }
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

Save-Sprite $helmet 1 (Join-Path $ItemDir 'MiningHelmet.png')
Save-Sprite $helmet 2 (Join-Path $ContentDir 'UI\UIMiningHelmet.png')
foreach ($name in $slots.Keys) { Save-Sprite $slots[$name] 2 (Join-Path $ContentDir "UI\UISlot$name.png") }
