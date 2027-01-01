# Generates the sprites of the dark forest.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateDarkForestSprites.ps1
#
# atlas.png   gets a 74th row with the slope of its grass (0, 73), three kinds of tall grass (1 to 3, 73) and two pieces of vine
#             (4 and 5, 73), and the tip of a vine at (5, 72); nothing else in it changes
#
# The game draws the full blocks of the grass and the trees themselves, see GrassAutotile and TreeAutotile.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['d'] = New-Color 44 84 12       # blades
$colors['c'] = New-Color 88 148 20
$colors['C'] = New-Color 140 212 34
$colors['w'] = New-Color 222 255 120
$colors['v'] = New-Color 30 66 18       # vines, darker than the grass, like the leaves they hang from
$colors['n'] = New-Color 62 122 32
$colors['l'] = New-Color 92 164 42
$colors['L'] = New-Color 150 214 64

$plants = @(
    @(
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '.......w........',
        '.......C....w...',
        '..w....C...C....',
        '..C...cC...C....',
        '...C..cC..cC..w.',
        '...C..c...c..C..',
        '.w.cC.cC.cC..C..',
        '.C..C.dC.c..cC..',
        '.cC.dcdc.dcCc.C.',
        '..d.dd.dddd.d.d.'),
    @(
        '................',
        '................',
        '................',
        '................',
        '................',
        '....ww..........',
        '..wCCCCw........',
        '.CC.cC.CC.......',
        '.C..c...C..ww...',
        '....c.....CCCC..',
        '....c....C.c.C..',
        '....cd.....c....',
        '.w...c....dc..w.',
        '.C.w.c.w..c..C..',
        '.cCC.dCc.dc.cC..',
        '..dd.dd..dd.dd..'),
    @(
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '................',
        '..w.......w.....',
        '..C..w....C..w..',
        '...C.C.w..cC.C..',
        '.w.C..CC...CcC..',
        '.C.cC.cC.w.cc.w.',
        '.cC.cdc.Cc.dc.C.',
        '..d.dd.dd.dd.dd.'))

# The stem starts and ends at the same place, so that any two pieces match
$vines = @(
    @(
        '.......nv.......',
        '.......nv.......',
        '...lL..nv.......',
        '..lLLlnnv.......',
        '..vllnnv........',
        '...vv.nv........',
        '......nv........',
        '......nv.lL.....',
        '......nnlLLl....',
        '.......nvllv....',
        '.......nv.v.....',
        '........nv......',
        '........nv......',
        '........nv......',
        '.......nv.......',
        '.......nv.......'),
    @(
        '.......nv.......',
        '.......nv.......',
        '........nv......',
        '........nv.lL...',
        '........nnlLLl..',
        '........nv.llv..',
        '.......nv...v...',
        '.......nv.......',
        '.......nv.......',
        '..lL...nv.......',
        '.lLLlnnv........',
        '.vlln.nv........',
        '..vv..nv........',
        '......nv........',
        '.......nv.......',
        '.......nv.......'))
$tip = @(
    '.......nv.......',
    '.......nv.......',
    '.......nv.lL....',
    '.......nnlLLl...',
    '..lL...nv.llv...',
    '.lLLlnnv...v....',
    '.vlln.nv........',
    '..vv..nv........',
    '......nv........',
    '.......nl.......',
    '......lLL.......',
    '......lLl.......',
    '......vlv.......',
    '.......v........',
    '................',
    '................')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top) {
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $letter = [string]$rows[$y][$x]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = 74 * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
for ($i = 0; $i -lt $plants.Count; $i++) { Set-Sprite $atlas $plants[$i] ((1 + $i) * $Tile) (73 * $Tile) }
for ($i = 0; $i -lt $vines.Count; $i++) { Set-Sprite $atlas $vines[$i] ((4 + $i) * $Tile) (73 * $Tile) }
Set-Sprite $atlas $tip (5 * $Tile) (72 * $Tile)

# The slope: that of the normal grass (2, 2), with mud (3, 15) in place of the dirt and the blades in the colors of this grass.
# Same as GetBladeColor in GrassAutotile, which makes the full blocks, so that both look alike
$shadow = New-Color 44 84 12
$middle = New-Color 132 206 28
$highlight = New-Color 222 255 120

function Get-Mix([System.Drawing.Color]$from, [System.Drawing.Color]$to, [double]$amount) {
    return New-Color ([Math]::Floor($from.R + ($to.R - $from.R) * $amount)) ([Math]::Floor($from.G + ($to.G - $from.G) * $amount)) ([Math]::Floor($from.B + ($to.B - $from.B) * $amount))
}

for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) {
        $color = $atlas.GetPixel(2 * $Tile + $x, 2 * $Tile + $y)
        if ($color.A -gt 0) {
            $light = $color.G / 255
            if ($color.G -le $color.R) { $color = $atlas.GetPixel(3 * $Tile + $x, 15 * $Tile + $y) }
            elseif ($light -lt 0.6) { $color = Get-Mix $shadow $middle ($light / 0.6) }
            else { $color = Get-Mix $middle $highlight (($light - 0.6) / 0.4) }
        }
        $atlas.SetPixel($x, 73 * $Tile + $y, $color)
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()
