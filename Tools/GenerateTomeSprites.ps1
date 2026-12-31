# Generates the sprites of the tomes and of the spells they cast.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateTomeSprites.ps1
#
# UI\UIArcaneTome.png, UIFireTome.png, UIIceTome.png, UIAnglerTome.png   closed books with a sign on the cover
# ArcaneBolt.png, FireBolt.png, IceBolt.png, AnglerBolt.png            the spells in flight. They point right, the game turns them to where they fly
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters.
# o, s, g and l are the cover, from dark to light. D, M, L and W are the spell and the sign, from dark to light
function New-Palette($cover, $spell) {
    $colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
    $colors['o'] = $cover[0]; $colors['s'] = $cover[1]; $colors['g'] = $cover[2]; $colors['l'] = $cover[3]
    $colors['D'] = $spell[0]; $colors['M'] = $spell[1]; $colors['L'] = $spell[2]; $colors['W'] = $spell[3]
    $colors['y'] = New-Color 232 196 92     # gold of the corners
    $colors['p'] = New-Color 240 230 204    # pages
    $colors['q'] = New-Color 196 180 146    # shade of the pages
    return $colors
}

$arcane = New-Palette @((New-Color 30 14 48), (New-Color 56 28 90), (New-Color 88 46 138), (New-Color 126 76 184)) `
    @((New-Color 112 40 190), (New-Color 186 84 236), (New-Color 236 164 255), (New-Color 255 246 255))
$fire = New-Palette @((New-Color 52 14 12), (New-Color 94 26 20), (New-Color 146 42 28), (New-Color 190 70 42)) `
    @((New-Color 200 52 20), (New-Color 248 132 28), (New-Color 255 206 80), (New-Color 255 250 206))
$ice = New-Palette @((New-Color 14 34 60), (New-Color 26 62 104), (New-Color 42 98 150), (New-Color 84 146 194)) `
    @((New-Color 52 128 212), (New-Color 118 196 246), (New-Color 196 236 255), (New-Color 255 255 255))

$angler = New-Palette @((New-Color 10 8 20), (New-Color 26 16 42), (New-Color 46 28 70), (New-Color 78 50 110)) `
    @((New-Color 92 20 120), (New-Color 178 50 190), (New-Color 246 130 232), (New-Color 255 236 255))

# The cover, with room for a sign of 7 x 7 at (4, 3)
$book = @(
    '................',
    '..oooooooooooo..',
    '.osllllllllyyo..',
    '.osgggggggggyo..',
    '.osggggggggggo..',
    '.osggggggggggo..',
    '.osggggggggggo..',
    '.osggggggggggo..',
    '.osggggggggggo..',
    '.osggggggggggo..',
    '.osgggggggggyo..',
    '.osggggggggyyo..',
    '.osooooooooooo..',
    '.osppppppppppo..',
    '.osqqqqqqqqqqo..',
    '..oooooooooooo..')

$star = @(
    '...L...',
    '...L...',
    '..MWM..',
    'LLWWWLL',
    '..MWM..',
    '...L...',
    '...L...')
$flame = @(
    '...M...',
    '..MM...',
    '..MLM.M',
    '.MLLMM.',
    '.MLWLM.',
    '.MLWLM.',
    '..MLM..')
$flake = @(
    '...L...',
    '.M.L.M.',
    '..MLM..',
    'LLLWLLL',
    '..MLM..',
    '.M.L.M.',
    '...L...')

# A light on a stalk over a row of teeth
$lure = @(
    '..LL...',
    '.LWWL..',
    '..LL.M.',
    '.....M.',
    'MMMMMMM',
    'W.W.W.W',
    'MMMMMMM')

$arcaneBolt = @(
    '......DDDD..',
    '....DDMMMMD.',
    '.DDMMLLLLMMD',
    'DMMLLWWWWLMD',
    'DMMLLWWWWLMD',
    '.DDMMLLLLMMD',
    '....DDMMMMD.',
    '......DDDD..')
$fireBolt = @(
    '..D...DDDD...',
    'D..DDDMMMMDD.',
    '.DDMMMLLLLMMD',
    '..DMLLLWWWLMD',
    'DDMMLLWWWWLMD',
    '.DMMMLLWWWLMD',
    '...DDMLLLLMMD',
    '.D...DMMMMDD.',
    '......DDDD...')
$iceBolt = @(
    '......D.......',
    '...DDDMDD.....',
    '.DDMMMLLMDDD..',
    'DMLLLLWWWLLMDD',
    'DMMLLLLWWWWWLM',
    '.DDMMMMLLLMDD.',
    '...DDDMMDD....',
    '......D.......')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale, $colors) {
    for ($y = 0; $y -lt $rows.Count * $scale; $y++) {
        $row = $rows[[Math]::Floor($y / $scale)]
        if ($row.Length -ne $rows[0].Length) { throw "This row is not as wide as the others: $row" }
        for ($x = 0; $x -lt $row.Length * $scale; $x++) {
            $letter = [string]$row[[Math]::Floor($x / $scale)]
            if ($letter -cne '.') { $bitmap.SetPixel($left * $scale + $x, $top * $scale + $y, $colors[$letter]) }
        }
    }
}

function Save-Tome([string]$name, [string[]]$sign, [string[]]$bolt, $colors) {
    $icon = [System.Drawing.Bitmap]::new(32, 32)
    Set-Sprite $icon $book 0 0 2 $colors
    Set-Sprite $icon $sign 4 3 2 $colors
    $icon.Save((Join-Path $ContentDir "UI\UI${name}Tome.png"))
    $icon.Dispose()

    $flying = [System.Drawing.Bitmap]::new($bolt[0].Length, $bolt.Count)
    Set-Sprite $flying $bolt 0 0 1 $colors
    $folder = (New-Item -ItemType Directory -Force (Join-Path $ContentDir "Items\$name Tome")).FullName
    $flying.Save((Join-Path $folder "${name}Bolt.png"))
    $flying.Dispose()
}

Save-Tome 'Arcane' $star $arcaneBolt $arcane
Save-Tome 'Fire' $flame $fireBolt $fire
Save-Tome 'Ice' $flake $iceBolt $ice
Save-Tome 'Angler' $lure $arcaneBolt $angler
