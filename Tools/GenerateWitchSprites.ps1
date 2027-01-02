# Generates the sprites of the witch, who rides a broom during nightmares.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateWitchSprites.ps1
# Sprites face right, like every other mob.
#
# Witch.png     on her broom
# Walk.png      4 frames, flying: she bobs, and her hair, her cape and the twigs of the broom flutter
# Damage.png    like Witch.png, reddened
# Throw.png     a hand held out, with a spell in it. Of no color in particular, because she casts any of three
param(
    [string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Witch'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$OutDir = (New-Item -ItemType Directory -Force $OutDir).FullName
$FrameWidth = 52
$FrameHeight = 46
$Frames = 4

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['k'] = New-Color 20 12 26       # outline
$colors['u'] = New-Color 44 28 62       # cloth, from dark to light
$colors['v'] = New-Color 74 46 102
$colors['y'] = New-Color 116 76 148
$colors['b'] = New-Color 168 108 36     # buckle and band
$colors['g'] = New-Color 236 184 72
$colors['s'] = New-Color 78 122 62      # skin, from dark to light
$colors['S'] = New-Color 122 172 84
$colors['L'] = New-Color 168 212 116
$colors['e'] = New-Color 255 232 96     # eye
$colors['h'] = New-Color 150 62 36      # hair, from dark to light
$colors['H'] = New-Color 208 100 48
$colors['d'] = New-Color 84 54 32       # wood, from dark to light
$colors['w'] = New-Color 134 90 50
$colors['W'] = New-Color 180 130 76
$colors['t'] = New-Color 150 112 48     # twigs, from dark to light
$colors['T'] = New-Color 206 166 82
$colors['m'] = New-Color 196 156 255    # spell, from dark to light
$colors['M'] = New-Color 232 214 255
$colors['i'] = New-Color 255 255 255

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

# Pieces from one point to another: @(x1, y1, x2, y2, radius, tones), with one outline around all of them.
# Tones: the side in the light, the middle, the side in the shade
function Add-Limb($bitmap, [object[]]$pieces) {
    foreach ($isOutline in $true, $false) {
        foreach ($piece in $pieces) {
            $x1, $y1, $x2, $y2, $radius, $tones = $piece
            $dx = $x2 - $x1; $dy = $y2 - $y1
            $squaredLength = [Math]::Max(0.0001, $dx * $dx + $dy * $dy)
            for ($y = 0; $y -lt $bitmap.Height; $y++) {
                for ($x = 0; $x -lt $bitmap.Width; $x++) {
                    $px = $x + 0.5 - $x1; $py = $y + 0.5 - $y1
                    $along = [Math]::Max(0.0, [Math]::Min(1.0, ($px * $dx + $py * $dy) / $squaredLength))
                    $ox = $px - $along * $dx; $oy = $py - $along * $dy
                    $distance = [Math]::Sqrt($ox * $ox + $oy * $oy)
                    if ($isOutline) {
                        if ($distance -le $radius + 1) { Set-Letter $bitmap $x $y 'k' }
                    }
                    elseif ($distance -le $radius) {
                        $side = $ox * 0.5 + $oy * 0.8
                        $tone = if ($side -lt -0.35 * $radius) { 0 } elseif ($side -lt 0.45 * $radius) { 1 } else { 2 }
                        Set-Letter $bitmap $x $y ([string]$tones[$tone])
                    }
                }
            }
        }
    }
}

$head = @(
    '..kkk................',
    '.kyvukk..............',
    'kvkkuvvk.............',
    'kk..kuvyk............',
    '.....kuvyk...........',
    '.....kuvvyk..........',
    '....kuuvvyyk.........',
    '....kuuvvvyk.........',
    '...kbbbggggbk........',
    '...kbbbgkkgbk........',
    'kkkkuuvvvvyyykkkk....',
    'kuvvvvyyyyyyyyyvvkk..',
    '.kkkkkkkkkkkkkkkkk...',
    '....kHhkSSLLLk.......',
    '....khkSSLkkLLk......',
    '....khkSSSkeLLLkk....',
    '....khksSSSSLLLLLk...',
    '....khkssSSSSSkkk....',
    '.....kkssSkkkSk......',
    '......kkssSSSSk......',
    '........kkkkkk.......')

# $flutter: -1, 0 or 1, where the loose things are
function New-Witch([int]$bob, [int]$flutter, [bool]$isCasting) {
    $bitmap = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
    $b = $bob
    # The cape and the hair, blown to the back
    Add-Limb $bitmap @(
        @(23, (23 + $b), 14, (28 + $b + $flutter), 2.4, 'vuu'),
        @(14, (28 + $b + $flutter), 8, (28 + $b - $flutter), 1.4, 'vuu'))
    Add-Limb $bitmap @(
        @(20, (16 + $b), 15, (20 + $b), 1.8, 'HHh'),
        @(15, (20 + $b), 10, (21 + $b + $flutter), 1.1, 'Hhh'))
    # The far leg
    Add-Limb $bitmap @(
        @(27, (34 + $b), 33, (38 + $b), 1.5, 'uuu'),
        @(33, (38 + $b), 31, (42 + $b), 1.0, 'sss'),
        @(31, (43 + $b), 35, (43 + $b), 1.0, 'duu'))
    # The broom, from the twigs to the tip
    Add-Limb $bitmap @(
        @(13, (36 + $b), 3, (34 + $b + $flutter), 1.6, 'TTt'),
        @(13, (36 + $b), 2, (37 + $b), 1.8, 'TTt'),
        @(13, (37 + $b), 3, (40 + $b - $flutter), 1.6, 'Ttt'))
    foreach ($x in 3, 5, 7, 9) { Set-Letter $bitmap $x (36 + $b) 'd'; Set-Letter $bitmap ($x + 1) (38 + $b) 'd' }
    Add-Limb $bitmap @(
        , @(13, (36.5 + $b), 48, (33 + $b), 1.1, 'Wwd'))
    Add-Limb $bitmap @(
        , @(13, (34.5 + $b), 13, (38.5 + $b), 0.9, 'gbb'))
    # The near leg, the skirt and the body
    Add-Limb $bitmap @(
        @(25, (35 + $b), 30, (39 + $b), 1.6, 'vvu'),
        @(30, (39 + $b), 27, (42 + $b), 1.0, 'SSs'),
        @(27, (43 + $b), 31, (43 + $b), 1.1, 'wdd'))
    Add-Limb $bitmap @(
        @(24, (24 + $b), 23, (32 + $b), 3.8, 'yvu'),
        @(21, (34 + $b), 28, (35 + $b), 2.8, 'yvu'))
    Add-Limb $bitmap @(
        , @(20, (30.5 + $b), 27, (30.5 + $b), 0.8, 'gbb'))
    Add-Rows $bitmap 14 $b $head
    # The hand on the broom, or held out with the spell
    if ($isCasting) {
        Add-Limb $bitmap @(
            @(25, (25 + $b), 35, (23 + $b), 1.8, 'yvu'),
            @(38, (22 + $b), 39, (22 + $b), 1.2, 'LSs'))
        Add-Limb $bitmap @(
            , @(44, (21 + $b), 44, (21 + $b), 3.0, 'iMm'))
        foreach ($spark in @(49, 17), @(41, 15), @(50, 24), @(46, 27), @(46, 14)) { Set-Letter $bitmap $spark[0] ($spark[1] + $b) 'm' }
    }
    else {
        Add-Limb $bitmap @(
            @(25, (25 + $b), 30, (29 + $b), 1.8, 'yvu'),
            @(30, (29 + $b), 34, (32 + $b), 1.5, 'yvu'),
            @(36, (33 + $b), 36, (33 + $b), 1.2, 'LSs'))
    }
    return $bitmap
}

function Save-Sprite($bitmap, [string]$name) {
    $bitmap.Save((Join-Path $OutDir $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

$flying = New-Witch 0 0 $false
$hurt = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
for ($y = 0; $y -lt $FrameHeight; $y++) {
    for ($x = 0; $x -lt $FrameWidth; $x++) {
        $color = $flying.GetPixel($x, $y)
        if ($color.A -gt 0) { $hurt.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
    }
}
Save-Sprite $hurt 'Damage.png'
Save-Sprite $flying 'Witch.png'
Save-Sprite (New-Witch 0 0 $true) 'Throw.png'

$bobs = 0, 1, 1, 0
$flutters = 0, 1, 0, -1
$walk = [System.Drawing.Bitmap]::new($FrameWidth * $Frames, $FrameHeight)
for ($frame = 0; $frame -lt $Frames; $frame++) {
    $pose = New-Witch $bobs[$frame] $flutters[$frame] $false
    for ($y = 0; $y -lt $FrameHeight; $y++) {
        for ($x = 0; $x -lt $FrameWidth; $x++) { $walk.SetPixel($frame * $FrameWidth + $x, $y, $pose.GetPixel($x, $y)) }
    }
    $pose.Dispose()
}
Save-Sprite $walk 'Walk.png'
