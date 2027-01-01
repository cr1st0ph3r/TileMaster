# Generates the heart and the mana star that defeated enemies leave for a player who is running low.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateOrbSprites.ps1
#
# UI\UIHeart.png and UI\UIManaStar.png
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Scale = 2

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# o: outline, d, n and l: from dark to light, w: shine. A dot is transparent
$orbs = [ordered]@{
    Heart = @{
        Colors = @{ o = New-Color 84 12 28; d = New-Color 168 24 44; n = New-Color 226 48 64; l = New-Color 250 112 116; w = New-Color 255 232 228 }
        Rows = @(
            '................',
            '................',
            '...ooo....ooo...',
            '..olllo..onnno..',
            '.ollwnnoonnnnno.',
            '.olwwnnnnnnnnno.',
            '.olwnnnnnnnnndo.',
            '.olnnnnnnnnnndo.',
            '..onnnnnnnnndo..',
            '...onnnnnnndo...',
            '....onnnnndo....',
            '.....onnndo.....',
            '......ondo......',
            '.......oo.......',
            '................',
            '................') }
    ManaStar = @{
        Colors = @{ o = New-Color 16 30 96; d = New-Color 36 76 196; n = New-Color 64 132 244; l = New-Color 136 196 255; w = New-Color 236 248 255 }
        Rows = @(
            '.......oo.......',
            '......ollo......',
            '......olno......',
            '.....ollnno.....',
            '.ooooollnnooooo.',
            'ollllwwlnnnnnndo',
            '.olllwwnnnnnndo.',
            '..ollnnnnnnndo..',
            '...olnnnnnndo...',
            '...olnnnnnndo...',
            '..olnnnnnnnndo..',
            '..olnnnddnnndo..',
            '.olnnddoodnnddo.',
            '.onddoo..oodddo.',
            '.oooo......oooo.',
            '................') }
}

foreach ($name in $orbs.Keys) {
    $icon = [System.Drawing.Bitmap]::new($Scale * $Tile, $Scale * $Tile)
    for ($y = 0; $y -lt $Scale * $Tile; $y++) {
        $row = $orbs[$name].Rows[[Math]::Floor($y / $Scale)]
        if ($row.Length -ne $Tile) { throw "This row is not $Tile wide: $row" }
        for ($x = 0; $x -lt $Scale * $Tile; $x++) {
            $letter = [string]$row[[Math]::Floor($x / $Scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $orbs[$name].Colors[$letter] }
            $icon.SetPixel($x, $y, $color)
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\UI$name.png"))
    $icon.Dispose()
}
