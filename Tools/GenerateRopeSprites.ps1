# Generates the sprites of the rope, and of the shears and the leaves it is made with.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateRopeSprites.ps1
#
# UIRope.png, UILeaves.png, UIShears.png  the icons
# Shears.png                              the shears in the hand, pointing to the top left like every tool
# atlas.png                               gets the rope in the last cell of its 68th row; nothing else in it changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$RopeColumn = 5
$RopeRow = 67

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 34 28       # outline
$colors['d'] = New-Color 112 94 48      # rope
$colors['n'] = New-Color 158 138 74
$colors['h'] = New-Color 206 188 116
$colors['g'] = New-Color 38 92 40       # leaves
$colors['G'] = New-Color 66 142 54
$colors['H'] = New-Color 132 196 88
$colors['s'] = New-Color 104 74 44      # stem
$colors['m'] = New-Color 184 92 56      # copper
$colors['l'] = New-Color 232 158 116
$colors['p'] = New-Color 84 44 34       # pivot
$colors['w'] = New-Color 128 82 48      # wooden grips

# The strands repeat every four rows, so the tiles of a long rope join without a seam
$strands = @(
    '.....ohnndo.....',
    '.....odhnno.....',
    '.....ondhno.....',
    '.....onndho.....')
$rope = 0..($Tile - 1) | ForEach-Object { $strands[$_ % 4] }

# The outline of these is added around them
$coil = @(
    '................',
    '.....hnhnhn.....',
    '...nhn....hnh...',
    '..hn........nh..',
    '..nh........hn..',
    '..dnhn....hnhd..',
    '..ndhnhnhnhndn..',
    '..hndndndndnnh..',
    '..nhnhnhnhnhhn..',
    '..dndndndndndd..',
    '..hnhnhnhnhnhn..',
    '...dndndndndnn..',
    '.....dddddd.nh..',
    '............hn..',
    '............dn..',
    '................')

$leaves = @(
    '................',
    '..........ggg...',
    '........gGGHg...',
    '..ggg..gGGHGg...',
    '.gHGGg.gGHGGg...',
    '.gGHGGggHGGg....',
    '.gGGHGGgGGg.....',
    '..gGGHGGgg......',
    '...ggGGHs.......',
    '.....gggsggggg..',
    '.......sGGGGGGg.',
    '.......ssHHHHGg.',
    '......s.gGGGGg..',
    '.....s...gggg...',
    '................',
    '................')

$shears = @(
    '................',
    '....l...........',
    '....lm..........',
    '....llm.........',
    '.....lm.........',
    '.lll.llm........',
    '..mlllmm........',
    '....mmlmm.www...',
    '......mmpw...w..',
    '.......mpw...w..',
    '.......wwpw..w..',
    '......w...www...',
    '......w...w.....',
    '......w...w.....',
    '.......www......',
    '................')

function Add-Outline([string[]]$rows) {
    return 0..($rows.Count - 1) | ForEach-Object {
        $y = $_
        $line = ''
        for ($x = 0; $x -lt $rows[$y].Length; $x++) {
            $letter = [string]$rows[$y][$x]
            $touches = ($x -gt 0 -and $rows[$y][$x - 1] -ne '.') -or ($x -lt $rows[$y].Length - 1 -and $rows[$y][$x + 1] -ne '.') -or
                ($y -gt 0 -and $rows[$y - 1][$x] -ne '.') -or ($y -lt $rows.Count - 1 -and $rows[$y + 1][$x] -ne '.')
            $line += if ($letter -eq '.' -and $touches) { 'o' } else { $letter }
        }
        $line
    }
}

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

function Save-Sprite([string[]]$rows, [int]$scale, [string]$path) {
    $bitmap = [System.Drawing.Bitmap]::new($scale * $Tile, $scale * $Tile)
    Set-Sprite $bitmap $rows 0 0 $scale
    $path = Join-Path $ContentDir $path
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $bitmap.Save($path)
    $bitmap.Dispose()
}

Save-Sprite (Add-Outline $coil) 2 'UI\UIRope.png'
Save-Sprite (Add-Outline $leaves) 2 'UI\UILeaves.png'
Save-Sprite (Add-Outline $shears) 2 'UI\UIShears.png'
Save-Sprite (Add-Outline $shears) 1 'Items\Shears\Shears.png'

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
Set-Sprite $atlas $rope ($RopeColumn * $Tile) ($RopeRow * $Tile) 1
$atlas.Save($atlasPath)
$atlas.Dispose()
