# Generates the sprites of the burning debuff and of the void flames, which have the same shape in other colors.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateBurningSprites.ps1
#
# Particles\Flame.png, VoidFlame.png    4 frames of 9x12, side by side: the flames drawn over who burns (FlameManager)
# UI\UIBurning.png, UIVoidFlames.png    the icons, each pixel of the drawing is 2x2
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

# Each letter is a color, a dot is transparent
$outline = [System.Drawing.Color]::FromArgb(255, 34, 38, 58)     # of the icon
$fire = @{
    'x' = $outline
    'r' = [System.Drawing.Color]::FromArgb(255, 206, 52, 18)
    'o' = [System.Drawing.Color]::FromArgb(255, 244, 120, 22)
    'y' = [System.Drawing.Color]::FromArgb(255, 255, 200, 60)
    'w' = [System.Drawing.Color]::FromArgb(255, 255, 244, 190)
}
$voidFire = @{
    'x' = $outline
    'r' = [System.Drawing.Color]::FromArgb(255, 40, 16, 72)
    'o' = [System.Drawing.Color]::FromArgb(255, 98, 40, 168)
    'y' = [System.Drawing.Color]::FromArgb(255, 178, 96, 246)
    'w' = [System.Drawing.Color]::FromArgb(255, 244, 212, 255)
}

$frames = @(
    @(
        '.........',
        '....r....',
        '....r....',
        '...rr....',
        '...ror...',
        '..rroor..',
        '..rooor..',
        '.rooyor..',
        '.royyoor.',
        '.royyyor.',
        '.roywyor.',
        '..rowor..'),
    @(
        '...r.....',
        '.........',
        '...rr....',
        '...ror...',
        '..rroor..',
        '..rooor..',
        '.rrooorr.',
        '.rooyoor.',
        '.royyyor.',
        '.royyyor.',
        '.roywyor.',
        '..rowor..'),
    @(
        '.........',
        '.....r...',
        '....rr...',
        '....ror..',
        '...roor..',
        '.r.roor..',
        '.rrooor..',
        '.rooyoor.',
        '.rooyyor.',
        '.royyyor.',
        '.roywyor.',
        '..rowor..'),
    @(
        '.....r...',
        '.........',
        '.........',
        '....rr...',
        '...ror...',
        '..rroor..',
        '..roooor.',
        '.rooyoor.',
        '.royyoor.',
        '.royyyor.',
        '.roywyor.',
        '..rowor..'))

$icon = @(
    '................',
    '.......xx.......',
    '.......xrx......',
    '......xrrx......',
    '.....xrrorx.....',
    '..x..xroorx.....',
    '.xrxxroooorx.x..',
    '.xrrrrooyorxxrx.',
    '.xrorooyyoorrrx.',
    '.xroooyyyyoorrx.',
    '.xrooyyywyyoorx.',
    '.xrooyywwwyoorx.',
    '.xrooyywwwyoorx.',
    '..xrooywwyoorx..',
    '...xrrooooorx...',
    '....xxxxxxxx....')

function Set-Drawing([System.Drawing.Bitmap]$bitmap, [string[]]$rows, [int]$left, [int]$pixel, $colors) {
    for ($y = 0; $y -lt $rows.Count; $y++) {
        for ($x = 0; $x -lt $rows[$y].Length; $x++) {
            $letter = [string]$rows[$y][$x]
            if ($letter -eq '.') { continue }
            for ($i = 0; $i -lt $pixel * $pixel; $i++) {
                $bitmap.SetPixel($left + $x * $pixel + $i % $pixel, $y * $pixel + [Math]::Floor($i / $pixel), $colors[$letter])
            }
        }
    }
}

function Save-Fire($colors, [string]$flames, [string]$iconName) {
    $width = $frames[0][0].Length
    $sheet = [System.Drawing.Bitmap]::new($width * $frames.Count, $frames[0].Count)
    for ($f = 0; $f -lt $frames.Count; $f++) { Set-Drawing $sheet $frames[$f] ($f * $width) 1 $colors }
    $sheet.Save((Join-Path $ContentDir "Particles\$flames.png"))
    $sheet.Dispose()

    $bitmap = [System.Drawing.Bitmap]::new(32, 32)
    Set-Drawing $bitmap $icon 0 2 $colors
    $bitmap.Save((Join-Path $ContentDir "UI\$iconName.png"))
    $bitmap.Dispose()
}

Save-Fire $fire 'Flame' 'UIBurning'
Save-Fire $voidFire 'VoidFlame' 'UIVoidFlames'
