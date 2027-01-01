# Generates the sprites of the enemies of the dark forest, but for the moss slime, which is in GenerateSlimeSprites.ps1, and the icon of the poison.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateDarkForestMobSprites.ps1
# Sprites face right, like every other mob.
#
# Entities\Overgrown Zombie  the zombie with leaves for hair and vines around it. Run GenerateZombieSprites.ps1 first if the zombie changes
# Entities\Hornet            Hornet.png and Walk.png, 4 frames flapping
# Entities\Vine Spider       Vine Spider.png standing, Walk.png with 4 frames and Hang.png, head down on its thread
# Entities\Treant            Treant.png standing, Walk.png with 8 frames, Throw.png with a log over its head, and Log.png, what it throws
# Each also has a Damage.png, reddened.
# UI\UIPoisoned.png          each pixel of the drawing is 2x2
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

function Get-Folder([string]$name) { return (New-Item -ItemType Directory -Force (Join-Path $ContentDir "Entities\$name")).FullName }

function Save-Sprite($bitmap, [string]$path) {
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

# The same drawing, reddened like every mob that is hurt
function New-Hurt($bitmap) {
    $hurt = [System.Drawing.Bitmap]::new($bitmap.Width, $bitmap.Height)
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            $color = $bitmap.GetPixel($x, $y)
            if ($color.A -gt 0) { $hurt.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($color.A, [int]($color.R * 0.5 + 110), [int]($color.G * 0.55), [int]($color.B * 0.55))) }
        }
    }
    return $hurt
}

function Join-Frames([object[]]$frames) {
    $width = $frames[0].Width
    $sheet = [System.Drawing.Bitmap]::new($width * $frames.Count, $frames[0].Height)
    for ($i = 0; $i -lt $frames.Count; $i++) {
        for ($y = 0; $y -lt $sheet.Height; $y++) {
            for ($x = 0; $x -lt $width; $x++) { $sheet.SetPixel($i * $width + $x, $y, $frames[$i].GetPixel($x, $y)) }
        }
        $frames[$i].Dispose()
    }
    return $sheet
}

# The lime green of the grass of the forest and the darker one of its leaves, from dark to light
$lime = (New-Color 58 98 14), (New-Color 96 150 22), (New-Color 142 204 34), (New-Color 204 246 104)
$leaf = (New-Color 22 50 20), (New-Color 36 78 26), (New-Color 58 112 34), (New-Color 98 156 48)
$bark = (New-Color 44 30 22), (New-Color 70 49 34), (New-Color 102 74 50), (New-Color 138 104 70)
$farBark = (New-Color 32 22 18), (New-Color 50 35 26), (New-Color 72 52 37), (New-Color 94 70 48)
$outline = New-Color 20 18 14

# ---- Overgrown zombie ----

$ZombieDir = Join-Path $ContentDir 'Entities\Zombie'
$FrameWidth = 32
# zombie color -> that of the overgrown one: skin, eyes, hair, and clothes gone to moss. The rest stays
$palette = @{
    '7FA65A' = (New-Color 146 150 104); '56783F' = (New-Color 98 102 66); '9CC072' = (New-Color 186 188 138)
    'B3261E' = (New-Color 226 255 96); 'E8E3A0' = (New-Color 110 150 30)
    '4F5546' = $leaf[3]; '3A3F35' = $leaf[2]; '292D28' = $leaf[1]
    '4C5A66' = (New-Color 72 74 50); '62727D' = (New-Color 94 98 64); '37424C' = (New-Color 50 52 36)
}

# L and l: light and dark lime, G and g: leaves, w: a flower, y: its middle, o: outline
$letters = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$letters['L'] = $lime[2]; $letters['l'] = $lime[1]; $letters['H'] = $lime[3]
$letters['G'] = $leaf[2]; $letters['g'] = $leaf[1]; $letters['o'] = $outline
$letters['w'] = New-Color 250 244 226; $letters['y'] = New-Color 246 190 60

# Column, row, whether it moves with the head, and the picture. The last ones hang from the arms and go around the chest
$growths = @(
    @{ X = 6; Y = 0; Rows = @(
            '....oo....oo.o......',
            '...oHLo.ooLLoHo.....',
            '..oLLLoowwLLLLLoo...',
            '.oLLlLLLwywLLlLLLo..',
            'oLLlLLHLLwwLLLlLLLo.',
            'olLLLLlLLLLLHLLLlLo.',
            '.olllLLL.lLLL.lLLlo.',
            '.olL.lLl..lL...ll.o.',
            '.olL..l....l........',
            '.ollL..l............',
            '..olL..L............',
            '..olL...............',
            '...oL...............',
            '...lL...............',
            '...L................',
            '...lL...............',
            '....L...............') },
    @{ X = 9; Y = 18; Rows = @(
            'LLl.........',
            '.lLLl.......',
            '..glLLl.....',
            '..L.glLLl...',
            '.lLL..glLLl.',
            '..l.L...glLL',
            '...lLl...L.g',
            '.....L..lLl.',
            '.....l...L..',
            '.........l..',
            '....LLl.....',
            '....glLLlg..',
            '......glLLL.') },
    @{ X = 23; Y = 23; Rows = @('L.l', 'l.L', 'Ll.', '.L.', '.l.') })

# $bobs: how far down the body is in each frame, as in GenerateZombieSprites.ps1
function New-Zombie([string]$source, [int[]]$bobs) {
    $sprite = [System.Drawing.Bitmap]::new((Join-Path $ZombieDir $source))
    $result = [System.Drawing.Bitmap]::new($sprite.Width, $sprite.Height)
    for ($y = 0; $y -lt $sprite.Height; $y++) {
        for ($x = 0; $x -lt $sprite.Width; $x++) {
            $color = $sprite.GetPixel($x, $y)
            if ($color.A -eq 0) { continue }
            $key = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
            $result.SetPixel($x, $y, $(if ($palette.ContainsKey($key)) { $palette[$key] } else { $color }))
        }
    }
    $sprite.Dispose()
    for ($frame = 0; $frame -lt $bobs.Count; $frame++) {
        foreach ($part in $growths) {
            for ($y = 0; $y -lt $part.Rows.Count; $y++) {
                for ($x = 0; $x -lt $part.Rows[$y].Length; $x++) {
                    $letter = [string]$part.Rows[$y][$x]
                    if ($letter -ne '.') { $result.SetPixel($frame * $FrameWidth + $part.X + $x, $part.Y + $y + $bobs[$frame], $letters[$letter]) }
                }
            }
        }
    }
    return $result
}

$folder = Get-Folder 'Overgrown Zombie'
$standing = New-Zombie 'Zombie.png' @(0)
Save-Sprite (New-Hurt $standing) (Join-Path $folder 'Damage.png')
Save-Sprite $standing (Join-Path $folder 'Overgrown Zombie.png')
Save-Sprite (New-Zombie 'Walk.png' @(1, 1, 0, 0, 1, 1, 0, 0)) (Join-Path $folder 'Walk.png')

# ---- Hornet ----

$hornetColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$hornetColors['o'] = New-Color 30 22 14      # outline and stripes
$hornetColors['k'] = New-Color 62 44 22
$hornetColors['y'] = New-Color 232 178 28    # body, from dark to light
$hornetColors['Y'] = New-Color 255 216 72
$hornetColors['d'] = New-Color 176 116 20
$hornetColors['e'] = New-Color 206 34 30     # eye
$hornetColors['E'] = New-Color 255 132 104
$hornetColors['s'] = New-Color 190 255 90    # the poison on the sting
$hornetColors['w'] = [System.Drawing.Color]::FromArgb(190, 214, 236, 232)   # wings
$hornetColors['W'] = [System.Drawing.Color]::FromArgb(225, 244, 255, 250)
$hornetColors['v'] = [System.Drawing.Color]::FromArgb(230, 120, 148, 146)

$hornetBody = @(
    '........................',
    '........................',
    '........................',
    '........................',
    '........................',
    '...............o...o....',
    '................o.o.....',
    '..........ooo..oooooo...',
    '......oooookkkookYYyo...',
    '.....oYoYYokYYkoyYeEo...',
    '....oYYoyyokyykoyyeeo...',
    '...oYoyyoydokkkoodyyoo..',
    '..oyyoydood.ooo..ooo.o..',
    '..oYodyoo..o.o.o........',
    '..oooyo....o..o.o.......',
    '..so.o......o..o........',
    '..s.....................',
    '........................')

$wingsUp = @{ X = 3; Y = 0; Rows = @(
        '.vvv....vvv.',
        'vWWWv..vWWWv',
        'vWwWWv.vWwWv',
        '.vWwWWvvWwWv',
        '..vWwWWvWwv.',
        '...vWwWvWwv.',
        '....vWwvWv..',
        '.....vvwv...',
        '.......v....') }
$wingsLevel = @{ X = 0; Y = 4; Rows = @(
        '..vvvvvv......',
        '.vWWWWWWvvv...',
        'vWwwwwwWWWWvv.',
        '.vvvWWwwwwwwWv',
        '....vvvvvvvvv.') }
$wingsDown = @{ X = 4; Y = 8; Rows = @(
        '........vvv',
        '......vvwWv',
        '....vvWwWv.',
        '...vWWwWv..',
        '..vWwwWv...',
        '.vWwWWv....',
        '.vWWvv.....',
        '..vv.......') }

function New-Hornet($wings) {
    $bitmap = [System.Drawing.Bitmap]::new(24, 18)
    foreach ($part in @(@{ X = 0; Y = 0; Rows = $hornetBody }, $wings)) {
        for ($y = 0; $y -lt $part.Rows.Count; $y++) {
            for ($x = 0; $x -lt $part.Rows[$y].Length; $x++) {
                $letter = [string]$part.Rows[$y][$x]
                if ($letter -ne '.') { $bitmap.SetPixel($part.X + $x, $part.Y + $y, $hornetColors[$letter]) }
            }
        }
    }
    return $bitmap
}

$folder = Get-Folder 'Hornet'
$flying = New-Hornet $wingsUp
Save-Sprite (New-Hurt $flying) (Join-Path $folder 'Damage.png')
Save-Sprite $flying (Join-Path $folder 'Hornet.png')
Save-Sprite (Join-Frames @((New-Hornet $wingsUp), (New-Hornet $wingsLevel), (New-Hornet $wingsDown), (New-Hornet $wingsLevel))) (Join-Path $folder 'Walk.png')

# ---- Shapes of the spider and the treant ----

# The same speckles in every frame, from 0 to 1
function Get-Noise([int]$x, [int]$y) { return ((($x * 73 + $y * 151 + $x * $y * 37) % 97) + 97) % 97 / 97.0 }

function Set-Dot($bitmap, [int]$x, [int]$y, $color) {
    if ($x -ge 0 -and $x -lt $bitmap.Width -and $y -ge 0 -and $y -lt $bitmap.Height) { $bitmap.SetPixel($x, $y, $color) }
}

# Puts a part over the drawing, with an outline around it. Its keys are y * 1000 + x
function Add-Part($bitmap, [hashtable]$part, $edge = $outline) {
    foreach ($key in $part.Keys) {
        foreach ($next in ($key - 1), ($key + 1), ($key - 1000), ($key + 1000)) {
            if (-not $part.ContainsKey($next)) { Set-Dot $bitmap ($next % 1000) ([int][Math]::Floor($next / 1000)) $edge }
        }
    }
    foreach ($key in $part.Keys) { Set-Dot $bitmap ($key % 1000) ([int][Math]::Floor($key / 1000)) $part[$key] }
}

function Add-Ellipse([hashtable]$part, [double]$cx, [double]$cy, [double]$rx, [double]$ry, $colors, [double]$speckles) {
    for ($y = [int][Math]::Ceiling($cy - $ry); $y -le $cy + $ry; $y++) {
        for ($x = [int][Math]::Ceiling($cx - $rx); $x -le $cx + $rx; $x++) {
            $dx = ($x - $cx) / $rx; $dy = ($y - $cy) / $ry
            if ($dx * $dx + $dy * $dy -gt 1 -or $x -lt 1 -or $y -lt 1) { continue }
            $light = -0.5 * $dx - 0.7 * $dy + ((Get-Noise $x $y) - 0.5) * $speckles
            $shade = if ($light -gt 0.5) { 3 } elseif ($light -gt 0.05) { 2 } elseif ($light -gt -0.4) { 1 } else { 0 }
            $part[$y * 1000 + $x] = $colors[$shade]
        }
    }
}

# A round limb along some points of x, y and radius, with the light from the left
function New-Limb([double[][]]$points, $colors, [double]$speckles) {
    $part = @{}
    for ($i = 0; $i -lt $points.Count - 1; $i++) {
        $from = $points[$i]; $to = $points[$i + 1]
        for ($step = 0; $step -le 14; $step++) {
            $t = $step / 14.0
            $cx = $from[0] + ($to[0] - $from[0]) * $t
            $cy = $from[1] + ($to[1] - $from[1]) * $t
            $radius = $from[2] + ($to[2] - $from[2]) * $t
            for ($y = [int][Math]::Ceiling($cy - $radius); $y -le $cy + $radius; $y++) {
                for ($x = [int][Math]::Ceiling($cx - $radius); $x -le $cx + $radius; $x++) {
                    $dx = ($x - $cx) / $radius; $dy = ($y - $cy) / $radius
                    if ($dx * $dx + $dy * $dy -gt 0.96 -or $x -lt 1 -or $y -lt 1) { continue }
                    $light = -0.75 * $dx - 0.35 * $dy + ((Get-Noise $x $y) - 0.5) * $speckles
                    $shade = if ($light -gt 0.55) { 3 } elseif ($light -gt 0.05) { 2 } elseif ($light -gt -0.45) { 1 } else { 0 }
                    $part[$y * 1000 + $x] = $colors[$shade]
                }
            }
        }
    }
    return $part
}

function Add-Line($bitmap, [double]$x1, [double]$y1, [double]$x2, [double]$y2, $color) {
    $steps = [int][Math]::Max(1, [Math]::Ceiling([Math]::Max([Math]::Abs($x2 - $x1), [Math]::Abs($y2 - $y1))))
    for ($i = 0; $i -le $steps; $i++) { Set-Dot $bitmap ([int][Math]::Round($x1 + ($x2 - $x1) * $i / $steps)) ([int][Math]::Round($y1 + ($y2 - $y1) * $i / $steps)) $color }
}

# ---- Vine spider ----

$SpiderWidth = 32
$SpiderHeight = 20
$eyes = New-Color 255 74 60
$fang = New-Color 236 240 214

# Four legs of a side
function Add-SpiderLegs($bitmap, $phase, [bool]$isNear) {
    $dark = $outline
    $light = if ($isNear) { $lime[2] } else { $leaf[2] }
    # From the back to the front: the columns of the hip, the knee and the foot
    $legs = @(15, 6, 2), @(16, 12, 9), @(19, 23, 23), @(21, 27, 30)
    for ($i = 0; $i -lt 4; $i++) {
        $shift = 0.0; $lift = 0.0
        if ($null -ne $phase) {
            $turn = $phase + $i * [Math]::PI * 0.9 + $(if ($isNear) { 0 } else { [Math]::PI })
            $shift = 2 * [Math]::Cos($turn)
            $lift = [Math]::Max(0.0, [Math]::Sin($turn)) * 2
        }
        $side = if ($isNear) { 0 } else { 1 }
        $knee = $legs[$i][1] + $side + $shift / 2
        $kneeY = $(if ($i -eq 0 -or $i -eq 3) { 5 } else { 4 }) - $side - $lift / 2
        $foot = $legs[$i][2] + $side + $shift
        Add-Line $bitmap $legs[$i][0] 11 $knee $kneeY $dark
        Add-Line $bitmap ($legs[$i][0]) 12 $knee ($kneeY + 1) $light
        Add-Line $bitmap $knee $kneeY $foot (19 - $lift) $light
        Add-Line $bitmap ($knee + 1) ($kneeY + 1) ($foot + 1) (19 - $lift) $dark
    }
}

# $phase: where it is in the walk, in radians, or $null standing
function New-Spider($phase) {
    $bitmap = [System.Drawing.Bitmap]::new($SpiderWidth, $SpiderHeight)
    # The far legs, the body, and the near legs over it
    Add-SpiderLegs $bitmap $phase $false
    $body = @{}
    Add-Ellipse $body 9.5 10 7 5.4 $leaf 0.7
    Add-Part $bitmap $body
    # A leaf on its back
    Add-Line $bitmap 4 10 14 7 $lime[1]
    foreach ($vein in @(6, 9, 5, 6), @(9, 8, 8, 5), @(11, 8, 11, 11), @(8, 9, 9, 12)) { Add-Line $bitmap $vein[0] $vein[1] $vein[2] $vein[3] $lime[1] }
    Add-SpiderLegs $bitmap $phase $true
    $head = @{}
    Add-Ellipse $head 20 12 4 3.5 $leaf 0.5
    Add-Part $bitmap $head
    foreach ($eye in @(21, 10), @(23, 10), @(22, 12)) { Set-Dot $bitmap $eye[0] $eye[1] $eyes }
    Set-Dot $bitmap 22 15 $fang; Set-Dot $bitmap 24 14 $fang; Set-Dot $bitmap 24 15 $fang
    return $bitmap
}

# Head down, with the legs around the thread. The hitbox starts 6 pixels below the top, where the thread ends
function New-HangingSpider {
    $bitmap = [System.Drawing.Bitmap]::new($SpiderWidth, $SpiderHeight)
    foreach ($side in -1, 1) {
        foreach ($leg in @(4, 11, 9, 2, 1), @(4, 13, 12, 7, 5), @(4, 14, 11, 12, 15), @(3, 15, 7, 17, 19)) {
            $knee = 16 + $side * $leg[2]; $hip = 16 + $side * $leg[0]
            $foot = 16 + $side * $(if ($leg[4] -lt 3) { 3 } elseif ($leg[4] -lt 10) { 14 } else { $leg[2] - 2 })
            Add-Line $bitmap $hip ($leg[1] + 1) $knee ($leg[3] + 1) $leaf[1]
            Add-Line $bitmap $hip $leg[1] $knee $leg[3] $lime[2]
            Add-Line $bitmap $knee $leg[3] $foot $leg[4] $lime[2]
        }
    }
    $body = @{}
    Add-Ellipse $body 16 7.5 5 5.4 $leaf 0.7
    Add-Part $bitmap $body
    Add-Line $bitmap 16 3 16 12 $lime[1]
    foreach ($y in 5, 8, 11) { Add-Line $bitmap 16 $y 13 ($y - 2) $lime[2]; Add-Line $bitmap 16 $y 19 ($y - 2) $lime[2] }
    $head = @{}
    Add-Ellipse $head 16 15 3.2 2.8 $leaf 0.5
    Add-Part $bitmap $head
    foreach ($eye in @(14, 15), @(18, 15), @(15, 17), @(17, 17)) { Set-Dot $bitmap $eye[0] $eye[1] $eyes }
    Set-Dot $bitmap 15 19 $fang; Set-Dot $bitmap 17 19 $fang
    return $bitmap
}

$folder = Get-Folder 'Vine Spider'
$standing = New-Spider $null
Save-Sprite (New-Hurt $standing) (Join-Path $folder 'Damage.png')
Save-Sprite $standing (Join-Path $folder 'Vine Spider.png')
Save-Sprite (Join-Frames @(0..3 | ForEach-Object { New-Spider ([Math]::PI * $_ / 2) })) (Join-Path $folder 'Walk.png')
Save-Sprite (New-HangingSpider) (Join-Path $folder 'Hang.png')

# ---- Treant ----

$TreantWidth = 64
$TreantHeight = 75
$wood = (New-Color 142 104 62), (New-Color 186 146 90), (New-Color 220 186 126)
$glow = (New-Color 156 220 40), (New-Color 236 255 150)

# The cut end of a trunk, with its rings
function Add-Rings($bitmap, [double]$cx, [double]$cy, [double]$rx, [double]$ry) {
    $part = @{}
    for ($y = [int][Math]::Ceiling($cy - $ry); $y -le $cy + $ry; $y++) {
        for ($x = [int][Math]::Ceiling($cx - $rx); $x -le $cx + $rx; $x++) {
            $far = [Math]::Sqrt([Math]::Pow(($x - $cx) / $rx, 2) + [Math]::Pow(($y - $cy) / $ry, 2))
            if ($far -gt 1) { continue }
            $part[$y * 1000 + $x] = $wood[$(if ($far -gt 0.85) { 0 } else { 1 + [int][Math]::Floor($far * 5) % 2 })]
        }
    }
    Add-Part $bitmap $part
}

function Add-Log($bitmap, [double]$x, [double]$y, [double]$length, [double]$radius) {
    Add-Part $bitmap (New-Limb @(@($x, $y, $radius), @(($x + $length), $y, $radius)) $bark 0.6)
    Add-Rings $bitmap ($x + $length + 1) $y ($radius * 0.6) $radius
}

function Add-Leaves($bitmap, [double]$x, [double]$y, [double]$size) {
    $part = @{}
    Add-Ellipse $part $x $y $size ($size * 0.75) $lime 1.1
    Add-Ellipse $part ($x - $size * 0.7) ($y + 1.5) ($size * 0.7) ($size * 0.6) $lime 1.1
    Add-Ellipse $part ($x + $size * 0.7) ($y + 1) ($size * 0.75) ($size * 0.6) $lime 1.1
    Add-Part $bitmap $part $leaf[0]
}

function New-Treant($phase, [bool]$isThrowing) {
    $bitmap = [System.Drawing.Bitmap]::new($TreantWidth, $TreantHeight)
    $swing = 0.0; $nearLift = 0.0; $farLift = 0.0; $bob = 0
    if ($null -ne $phase) {
        $swing = [Math]::Cos($phase)
        $nearLift = [Math]::Max(0.0, - [Math]::Sin($phase)) * 4
        $farLift = [Math]::Max(0.0, [Math]::Sin($phase)) * 4
        $bob = [int]([Math]::Abs($swing) -gt 0.6)
    }

    # The far leg, with its roots, and the far arm
    $foot = 39 - 5 * $swing
    $ground = 72
    Add-Part $bitmap (New-Limb @(@(38, (54 + $bob), 6), @((39 - 2 * $swing), (63 - $farLift), 4.5), @($foot, ($ground - $farLift), 3), @(($foot + 7), ($ground + 1 - $farLift), 1.6)) $farBark 0.9)
    if ($isThrowing) {
        Add-Part $bitmap (New-Limb @(@(40, 34, 4), @(51, 29, 3.2), @(49, 14, 3)) $farBark 0.9)
    }
    else {
        $hand = 52 - 3 * $swing
        Add-Part $bitmap (New-Limb @(@(41, (34 + $bob), 4), @((51 - $swing), (41 + $bob), 3.2), @($hand, (52 + $bob), 2.8)) $farBark 0.9)
        foreach ($twig in @(3, 5), @(0, 6), @(-3, 5)) { Add-Line $bitmap $hand (53 + $bob) ($hand + $twig[0]) (53 + $bob + $twig[1]) $farBark[1] }
    }

    # A branch that is still alive behind the stump
    Add-Part $bitmap (New-Limb @(@(36, (22 + $bob), 2.6), @(41, (13 + $bob), 2), @(45, (9 + $bob), 1.4)) $farBark 0.9)
    if (-not $isThrowing) { Add-Leaves $bitmap 46 (8 + $bob) 6 }

    # The near leg
    $foot = 23 + 5 * $swing
    Add-Part $bitmap (New-Limb @(@(26, (54 + $bob), 7), @((24 + 2 * $swing), (63 - $nearLift), 5.2), @($foot, ($ground - $nearLift), 3.4), @(($foot + 8), ($ground + 1 - $nearLift), 1.8)) $bark 0.9)
    Add-Part $bitmap (New-Limb @(@($foot, ($ground - 1 - $nearLift), 3), @(($foot - 7), ($ground + 1 - $nearLift), 1.6)) $bark 0.9)

    # The stump: wider at the bottom, with furrows down the bark
    $trunk = @{}
    for ($y = 18; $y -le 59; $y++) {
        $half = 12 + 2.5 * [Math]::Pow([Math]::Abs($y - 36) / 22.0, 2) + 0.7 * [Math]::Sin($y * 0.7)
        for ($x = [int][Math]::Ceiling(32 - $half); $x -le 32 + $half; $x++) {
            $u = ($x - 32) / $half
            $furrow = [Math]::Sin($x * 1.7 + [Math]::Sin($y * 0.23) * 1.6)
            $light = -0.75 * $u + 0.35 * $furrow + ((Get-Noise $x $y) - 0.5) * 0.5
            $shade = if ($light -gt 0.6) { 3 } elseif ($light -gt 0) { 2 } elseif ($light -gt -0.6) { 1 } else { 0 }
            $trunk[($y + $bob) * 1000 + $x] = $bark[$shade]
        }
    }
    Add-Part $bitmap $trunk
    Add-Rings $bitmap 32 (18 + $bob) 11.5 3.6

    # Moss over the edge, hanging down the bark
    foreach ($strand in @(20, 7), @(21, 10), @(22, 6), @(23, 4), @(24, 8), @(25, 3), @(38, 3), @(39, 6), @(40, 9), @(41, 5), @(42, 7)) {
        for ($i = 0; $i -lt $strand[1]; $i++) { Set-Dot $bitmap $strand[0] (20 + $i + $bob) $lime[$(if ($i -eq 0) { 3 } elseif ($i -lt $strand[1] - 2) { 2 } else { 1 })] }
    }
    foreach ($patch in @(21, 50, 4, 2.5), @(40, 55, 4, 2)) {
        $moss = @{}
        Add-Ellipse $moss $patch[0] ($patch[1] + $bob) $patch[2] $patch[3] $lime 1
        foreach ($key in $moss.Keys) { Set-Dot $bitmap ($key % 1000) ([int][Math]::Floor($key / 1000)) $moss[$key] }
    }

    # The face: hollow eyes that glow, under a heavy brow, and a crooked mouth
    foreach ($eye in 30, 39) {
        $hole = @{}
        Add-Ellipse $hole $eye (33 + $bob) 2.6 2.8 @($outline, $outline, $outline, $outline) 0
        foreach ($key in $hole.Keys) { Set-Dot $bitmap ($key % 1000) ([int][Math]::Floor($key / 1000)) $outline }
        foreach ($dot in @(0, 33), @(1, 33), @(0, 34)) { Set-Dot $bitmap ($eye + $dot[0]) ($dot[1] + $bob) $glow[0] }
        Set-Dot $bitmap ($eye + 1) (34 + $bob) $glow[1]
    }
    Add-Line $bitmap 26 (28 + $bob) 33 (31 + $bob) $bark[3]; Add-Line $bitmap 26 (29 + $bob) 33 (32 + $bob) $bark[0]
    Add-Line $bitmap 42 (28 + $bob) 37 (31 + $bob) $bark[3]; Add-Line $bitmap 42 (29 + $bob) 37 (32 + $bob) $bark[0]
    Add-Line $bitmap 34 (36 + $bob) 36 (40 + $bob) $bark[3]
    $mouth = @(27, 43), @(28, 44), @(29, 43), @(30, 44), @(31, 45), @(32, 44), @(33, 45), @(34, 46), @(35, 45), @(36, 45), @(37, 46), @(38, 45), @(39, 44), @(40, 45), @(41, 43)
    foreach ($dot in $mouth) { foreach ($i in 0, 1, 2) { Set-Dot $bitmap $dot[0] ($dot[1] + $i + $bob) $(if ($i -eq 2) { $bark[3] } else { $outline }) } }

    # The near arm in front
    if ($isThrowing) {
        Add-Part $bitmap (New-Limb @(@(21, 35, 4.6), @(12, 28, 3.8), @(16, 13, 3.4)) $bark 0.9)
        Add-Log $bitmap 14 8 34 5
    }
    else {
        $hand = 13 + 4 * $swing
        Add-Part $bitmap (New-Limb @(@(21, (35 + $bob), 4.6), @((13 + $swing), (43 + $bob), 3.8), @($hand, (54 + $bob), 3.2)) $bark 0.9)
        foreach ($twig in @(4, 5), @(1, 7), @(-3, 6)) {
            Add-Line $bitmap $hand (56 + $bob) ($hand + $twig[0]) (56 + $bob + $twig[1]) $outline
            Add-Line $bitmap ($hand - 1) (56 + $bob) ($hand + $twig[0] - 1) (56 + $bob + $twig[1]) $bark[2]
        }
        Add-Leaves $bitmap 18 (33 + $bob) 4
    }
    return $bitmap
}

$folder = Get-Folder 'Treant'
$standing = New-Treant $null $false
Save-Sprite (New-Hurt $standing) (Join-Path $folder 'Damage.png')
Save-Sprite $standing (Join-Path $folder 'Treant.png')
Save-Sprite (New-Treant $null $true) (Join-Path $folder 'Throw.png')
Save-Sprite (Join-Frames @(0..7 | ForEach-Object { New-Treant (2 * [Math]::PI * $_ / 8) $false })) (Join-Path $folder 'Walk.png')
$log = [System.Drawing.Bitmap]::new(24, 12)
Add-Log $log 5 5.5 12 4
Save-Sprite $log (Join-Path $folder 'Log.png')

# ---- The icon of the poison ----

$iconColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$iconColors['x'] = New-Color 34 38 58
$iconColors['d'] = $lime[0]; $iconColors['g'] = $lime[1]; $iconColors['G'] = $lime[2]; $iconColors['w'] = New-Color 244 255 206
$drop = @(
    '.......xx.......',
    '......xGgx......',
    '......xGgx......',
    '.....xGGggx.....',
    '.....xGGggx.....',
    '....xGGGgggx....',
    '...xGwGGggggx...',
    '...xwwGGggggx...',
    '..xGwxxGgxxggx..',
    '..xGGxxGgxxgdx..',
    '..xGGGGxxgggdx..',
    '..xgGGGGgggddx..',
    '...xgxGxgxgdx...',
    '...xggxgxgddx...',
    '....xxggddxx....',
    '......xxxx......')
$icon = [System.Drawing.Bitmap]::new(32, 32)
for ($y = 0; $y -lt 32; $y++) {
    for ($x = 0; $x -lt 32; $x++) {
        $letter = [string]$drop[[Math]::Floor($y / 2)][[Math]::Floor($x / 2)]
        if ($letter -ne '.') { $icon.SetPixel($x, $y, $iconColors[$letter]) }
    }
}
Save-Sprite $icon (Join-Path $ContentDir 'UI\UIPoisoned.png')
