# Generates the icons of the seeds of each kind of grass: the same ear of grass with some loose grains, in other colors.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGrassSeedSprites.ps1
#
# UI\UIGrassSeed.png, UI\UIFungalGrassSeed.png, UI\UIVoidGrassSeed.png, UI\UIAshGrassSeed.png and UI\UIDarkForestGrassSeed.png
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# o: outline, d, n and h: grains from dark to light, s and l: stem and leaf. A dot is transparent
$grasses = [ordered]@{
    Grass = @{
        o = New-Color 62 44 22; d = New-Color 158 112 44; n = New-Color 208 164 72; h = New-Color 246 220 134
        s = New-Color 40 104 40; l = New-Color 96 176 62 }
    FungalGrass = @{
        o = New-Color 18 52 54; d = New-Color 40 132 104; n = New-Color 92 204 140; h = New-Color 206 255 206
        s = New-Color 74 62 92; l = New-Color 128 112 150 }
    VoidGrass = @{
        o = New-Color 30 16 52; d = New-Color 92 54 156; n = New-Color 148 100 220; h = New-Color 222 190 255
        s = New-Color 52 36 84; l = New-Color 100 72 150 }
    AshGrass = @{
        o = New-Color 44 22 22; d = New-Color 184 58 22; n = New-Color 242 116 34; h = New-Color 255 214 110
        s = New-Color 72 62 64; l = New-Color 122 106 104 }
    DarkForestGrass = @{
        o = New-Color 30 50 14; d = New-Color 92 150 20; n = New-Color 148 214 36; h = New-Color 230 255 140
        s = New-Color 74 54 36; l = New-Color 116 88 56 }
}

$seed = @(
    '..........oo....',
    '.........ohno...',
    '.......ooohdoo..',
    '......ohnosohno.',
    '......onddsondo.',
    '.....ooooosoooo.',
    '....ohnooso.....',
    '....onddsooo....',
    '.....ooosohno...',
    '..oo...so.ndo...',
    '.ohno..s..oo....',
    '.ondo.ls........',
    '..oo.lls..oo....',
    '....ll.s.ohno...',
    '.......s.ondo...',
    '......ss..oo....')

foreach ($name in $grasses.Keys) {
    $colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
    $source = $grasses[$name]
    foreach ($key in $source.Keys) { $colors[$key] = $source[$key] }

    $icon = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
    for ($y = 0; $y -lt $Scale * $Tile; $y++) {
        $row = $seed[[Math]::Floor($y / $Scale)]
        if ($row.Length -ne $Tile) { throw "This row is not $Tile wide: $row" }
        for ($x = 0; $x -lt $Scale * $Tile; $x++) {
            $letter = [string]$row[[Math]::Floor($x / $Scale)]
            $color = if ($letter -ceq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $icon.SetPixel($x, $y, $color)
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\UI${name}Seed.png"))
    $icon.Dispose()
}
