# Generates the sprites of the quartz guardian, and of the shard it throws.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateQuartzGuardianSprites.ps1
# Sprites face right, like every other mob.
#
# Quartz Guardian.png  standing
# Walk.png             4 frames, heavy steps
# Throw.png            the arm up with a shard
# Damage.png           standing, reddened
# Quartz Shard.png     what it throws, pointing right: the game turns it to where it flies
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Quartz Guardian')).FullName
$FrameWidth = 44
$FrameHeight = 56

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters. Close to those of the quartz slime, see GenerateSlimeSprites.ps1
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 36 72       # outline
$colors['x'] = New-Color 84 74 128      # quartz, from dark to light
$colors['d'] = New-Color 124 114 172
$colors['m'] = New-Color 170 162 210
$colors['l'] = New-Color 214 208 240
$colors['W'] = New-Color 255 255 255
$colors['p'] = New-Color 150 36 160     # the light inside it
$colors['P'] = New-Color 236 84 226
$colors['q'] = New-Color 255 206 250

function Set-Letter($bitmap, [int]$x, [int]$y, [string]$letter) {
    if ($x -ge 0 -and $x -lt $bitmap.Width -and $y -ge 0 -and $y -lt $bitmap.Height) { $bitmap.SetPixel($x, $y, $colors[$letter]) }
}

function Add-Rows($bitmap, [int]$left, [int]$top, [string[]]$rows) {
    for ($y = 0; $y -lt $rows.Count; $y++) {
        for ($x = 0; $x -lt $rows[$y].Length; $x++) {
            $letter = [string]$rows[$y][$x]
            if ($letter -ne '.') { Set-Letter $bitmap ($left + $x) ($top + $y) $letter }
        }
    }
}

function Test-Inside([double[]]$points, [double]$x, [double]$y) {
    $inside = $false
    $count = $points.Count / 2
    for ($i = 0; $i -lt $count; $i++) {
        $j = ($i + $count - 1) % $count
        $x1 = $points[2 * $i]; $y1 = $points[2 * $i + 1]; $x2 = $points[2 * $j]; $y2 = $points[2 * $j + 1]
        if (($y1 -gt $y) -ne ($y2 -gt $y) -and $x -lt ($x2 - $x1) * ($y - $y1) / ($y2 - $y1) + $x1) { $inside = -not $inside }
    }
    return $inside
}

# A crystal with an outline, given by its corners (x, y, x, y...). An edge goes from $ridge at its top to $ridge at its bottom:
# the facets to the left of it are lit, and those to the right are in the shade. $tones: lit edge, lit, shade, dark edge
function Add-Crystal($bitmap, [double]$left, [double]$top, [double[]]$points, [double]$ridge, [string]$tones = 'lmdx') {
    $moved = [double[]]::new($points.Count)
    for ($i = 0; $i -lt $points.Count; $i += 2) { $moved[$i] = $points[$i] + $left; $moved[$i + 1] = $points[$i + 1] + $top }
    $center = $ridge + $left
    $inside = @{}
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            if (Test-Inside $moved ($x + 0.5) ($y + 0.5)) { $inside["$x,$y"] = $true }
        }
    }
    foreach ($key in $inside.Keys) {
        $x, $y = $key.Split(',') | ForEach-Object { [int]$_ }
        $isEdge = -not ($inside["$($x - 1),$y"] -and $inside["$($x + 1),$y"] -and $inside["$x,$($y - 1)"] -and $inside["$x,$($y + 1)"])
        $isLitEdge = -not $inside["$($x - 2),$y"] -or -not $inside["$x,$($y - 2)"]
        $isDarkEdge = -not $inside["$($x + 2),$y"] -or -not $inside["$x,$($y + 2)"]
        $isLit = $x + 0.5 -lt $center
        $letter = if ($isEdge) { 'o' } elseif ($isLit -and $isLitEdge) { [string]$tones[0] } elseif ($isLit) { [string]$tones[1] } elseif ($isDarkEdge) { [string]$tones[3] } else { [string]$tones[2] }
        Set-Letter $bitmap $x $y $letter
    }
}

# $step: how far the near leg is ahead of the far one. $bob: how far down the rest is
function New-Guardian([int]$step, [int]$bob, [bool]$isThrowing) {
    $bitmap = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
    $lift = if ($step -eq 0) { 0 } else { 1 }

    # Far side, in the shade: arm, leg, and the crystals on its back
    Add-Crystal $bitmap (30 - $step / 2) (20 + $bob) @(1, 0, 7, 3, 9, 12, 8, 19, 5, 24, 1, 18, 0, 8) 4 'mdxx'
    Add-Crystal $bitmap (22 - $step) (38 - $lift) @(1, 0, 9, 0, 9, 10, 11, 18, 0, 18) 5 'mdxx'
    Add-Crystal $bitmap 4 (6 + $bob) @(2, 0, 7, 8, 11, 18, 4, 18) 5 'lmdx'
    Add-Crystal $bitmap 28 (6 + $bob) @(8, 0, 9, 9, 6, 18, 0, 18) 5 'lmdx'

    # The near leg
    Add-Crystal $bitmap (11 + $step) 38 @(1, 0, 10, 0, 10, 10, 11, 18, 0, 18) 5

    # The body, wide at the shoulders, with its light in the middle
    Add-Crystal $bitmap 8 (17 + $bob) @(3, 1, 13, 0, 24, 1, 27, 8, 22, 19, 19, 25, 8, 25, 4, 18, 0, 8) 13
    Add-Rows $bitmap 18 (23 + $bob) @(
        '...o...',
        '..oPo..',
        '.oPqPo.',
        '.oPqPo.',
        'opPWqPo',
        'opPWqPo',
        '.oPqPo.',
        '.oPqPo.',
        '..opo..',
        '...o...')
    Add-Rows $bitmap 13 (24 + $bob) @('W..', '.W.')
    Add-Rows $bitmap 14 (33 + $bob) @('..o', '.o.', 'o..')
    Add-Rows $bitmap 28 (29 + $bob) @('o..', '.o.', '.oo')

    # The head: a point, a brow and burning eyes
    Add-Crystal $bitmap 15 (1 + $bob) @(7, 0, 12, 6, 15, 11, 13, 18, 4, 18, 1, 12, 2, 6) 7
    Add-Rows $bitmap 19 (10 + $bob) @(
        'oo....oo',
        '.ooo.oo.',
        '.PqoPqo.',
        '.pPopPo.',
        '........',
        '..oooo..')

    # The near arm
    if ($isThrowing) {
        Add-Crystal $bitmap 1 (13 + $bob) @(2, 0, 8, 0, 13, 9, 9, 14, 3, 11, 0, 5) 6
        Add-Crystal $bitmap 0 0 @(3, 0, 8, 6, 9, 12, 5, 16, 1, 12, 0, 5) 4 'WlmP'
    }
    else {
        Add-Crystal $bitmap (2 + $step / 2) (18 + $bob) @(3, 0, 9, 1, 11, 8, 10, 13, 11, 20, 7, 27, 2, 22, 0, 12, 0, 5) 6
        Add-Rows $bitmap (4 + $step / 2) (30 + $bob) @('ooooooo')
    }
    return $bitmap
}

function Save-Sprite($bitmap, [string]$path) {
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

$standing = New-Guardian 0 0 $false

# Shown for a moment after a hit, reddened like the zombie
$hurt = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
for ($y = 0; $y -lt $FrameHeight; $y++) {
    for ($x = 0; $x -lt $FrameWidth; $x++) {
        $color = $standing.GetPixel($x, $y)
        if ($color.A -gt 0) { $hurt.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
    }
}
Save-Sprite $hurt (Join-Path $OutDir 'Damage.png')
Save-Sprite $standing (Join-Path $OutDir 'Quartz Guardian.png')
Save-Sprite (New-Guardian 0 0 $true) (Join-Path $OutDir 'Throw.png')

$walk = [System.Drawing.Bitmap]::new($FrameWidth * 4, $FrameHeight)
$steps = 4, 0, -4, 0
$bobs = 1, 0, 1, 0
for ($frame = 0; $frame -lt 4; $frame++) {
    $pose = New-Guardian $steps[$frame] $bobs[$frame] $false
    for ($y = 0; $y -lt $FrameHeight; $y++) {
        for ($x = 0; $x -lt $FrameWidth; $x++) { $walk.SetPixel($frame * $FrameWidth + $x, $y, $pose.GetPixel($x, $y)) }
    }
    $pose.Dispose()
}
Save-Sprite $walk (Join-Path $OutDir 'Walk.png')

$shard = [System.Drawing.Bitmap]::new(14, 7)
Add-Rows $shard 0 0 @(
    '...ooooo......',
    '.oolWWWWooo...',
    'olllWWWllllooo',
    'ommmmmmmmmmmPo',
    'odddddmmmmmooo',
    '.oxddddxooo...',
    '...ooooo......')
Save-Sprite $shard (Join-Path $OutDir 'Quartz Shard.png')
