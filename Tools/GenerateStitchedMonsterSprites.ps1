# Generates the sprites of the stitched monster, of the shock he gives, and of what nightmares leave. The potion is in GeneratePotionSprites.ps1.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateStitchedMonsterSprites.ps1
# Sprites face right, like every other mob.
#
# Entities\Stitched Monster\
#   Stitched Monster.png   standing
#   Damage.png             standing, reddened
#   Walk.png               8 frames, with the arms stretched out
#   Charge.png             8 frames, running with the head down
#   Brace.png              the head down, before a charge
#   Stunned.png            after running into a wall
#   Eyes.png               only the burning eyes and the sparks of the bolts: one frame for each of those above, in the order standing, Walk, Charge, Brace, Stunned
# UI\UIShocked.png, UI\UINightmareEssence.png, UI\UIDreamcatcher.png, Items\Dreamcatcher\Dreamcatcher.png
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Stitched Monster')).FullName
$Size = 64

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

$outline = New-Color 18 20 24
# From dark to light
$skin = (New-Color 54 82 58), (New-Color 84 118 76), (New-Color 118 152 98), (New-Color 154 184 126)
$farSkin = (New-Color 42 64 48), (New-Color 62 90 62), (New-Color 84 114 76), (New-Color 104 134 92)
$coat = (New-Color 30 28 38), (New-Color 44 41 54), (New-Color 62 58 72), (New-Color 84 79 92)
$farCoat = (New-Color 24 22 31), (New-Color 34 31 43), (New-Color 46 43 56), (New-Color 58 54 68)
$trousers = (New-Color 46 40 36), (New-Color 66 57 48), (New-Color 88 76 62), (New-Color 108 95 78)
$farTrousers = (New-Color 34 30 28), (New-Color 48 42 37), (New-Color 62 54 46), (New-Color 76 66 56)
$boots = (New-Color 20 18 20), (New-Color 34 30 32), (New-Color 50 45 46), (New-Color 70 64 64)
$shirt = (New-Color 96 88 84), (New-Color 128 118 108), (New-Color 156 146 130), (New-Color 178 168 150)

$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['k'] = $outline
$colors['h'] = New-Color 30 28 36; $colors['H'] = New-Color 60 58 74      # hair
$colors['g'] = $skin[0]; $colors['G'] = $skin[1]; $colors['l'] = $skin[2]; $colors['L'] = $skin[3]
$colors['s'] = New-Color 92 34 40                                         # scar
$colors['e'] = New-Color 236 226 168; $colors['p'] = New-Color 40 20 20   # eyes
$colors['m'] = New-Color 96 104 120; $colors['M'] = New-Color 178 188 204 # bolts
$colors['y'] = New-Color 255 214 70; $colors['Y'] = New-Color 255 250 200 # burning eyes
$colors['c'] = New-Color 96 190 255; $colors['C'] = New-Color 226 246 255 # sparks

$head = @(
    '...kkkkkkkkkkkkk..',
    '..khHHHHHHHHhhhhk.',
    '..khhhhhhhhhhhhhk.',
    '..khhhhhhhhhhhhhk.',
    '..khhhlhhlhhlhlhk.',
    '..khhllslllLLLLlk.',
    '..khhlsslllLLLLlk.',
    '..khGlslslkkklkkk.',
    '..khGkkkkkkkkkkkk.',
    '..kGGGGkeplGkepk..',
    '..klGGGGkkllGkkGk.',
    '..kGgGGGllllLlGGk.',
    '..kkGGGGGGGlllGGk.',
    'kkkkGsGskkkkkkkGk.',
    'MMmmGGsGGlLlLlGGk.',
    'kkkkGGGGGGGGGGGk..',
    '...kgggGGGGGGGk...',
    '....kkkkkkkkkk....')
$eyes = @{ X = 8, 13; Y = 9 }

function Set-Dot($bitmap, [int]$x, [int]$y, $color) {
    if ($x -ge 0 -and $x -lt $bitmap.Width -and $y -ge 0 -and $y -lt $bitmap.Height) { $bitmap.SetPixel($x, $y, $color) }
}

function Add-Rows($bitmap, [int]$left, [int]$top, [string[]]$rows, [int]$scale = 1) {
    for ($y = 0; $y -lt $rows.Count * $scale; $y++) {
        $row = $rows[[Math]::Floor($y / $scale)]
        if ($row.Length -ne $rows[0].Length) { throw "This row is not as wide as the others: $row" }
        for ($x = 0; $x -lt $row.Length * $scale; $x++) {
            $letter = [string]$row[[Math]::Floor($x / $scale)]
            if ($letter -cne '.') { Set-Dot $bitmap ($left + $x) ($top + $y) $colors[$letter] }
        }
    }
}

# Puts a part over the drawing, with an outline around it
function Add-Part($bitmap, [hashtable]$part) {
    foreach ($key in $part.Keys) {
        $x = $key % 1000; $y = [int][Math]::Floor($key / 1000)
        foreach ($next in @(($x - 1), $y), @(($x + 1), $y), @($x, ($y - 1)), @($x, ($y + 1))) {
            if (-not $part.ContainsKey($next[1] * 1000 + $next[0])) { Set-Dot $bitmap $next[0] $next[1] $outline }
        }
    }
    foreach ($key in $part.Keys) { Set-Dot $bitmap ($key % 1000) ([int][Math]::Floor($key / 1000)) $part[$key] }
}

# A round limb along some points of x, y and radius, with the light from the upper left
function Add-Limb($bitmap, [double[][]]$points, $shades) {
    $part = @{}
    for ($i = 0; $i -lt $points.Count - 1; $i++) {
        $from = $points[$i]; $to = $points[$i + 1]
        for ($step = 0; $step -le 10; $step++) {
            $t = $step / 10.0
            $cx = $from[0] + ($to[0] - $from[0]) * $t
            $cy = $from[1] + ($to[1] - $from[1]) * $t
            $radius = $from[2] + ($to[2] - $from[2]) * $t
            for ($y = [int][Math]::Ceiling($cy - $radius); $y -le $cy + $radius; $y++) {
                for ($x = [int][Math]::Ceiling($cx - $radius); $x -le $cx + $radius; $x++) {
                    $dx = ($x - $cx) / $radius; $dy = ($y - $cy) / $radius
                    if ($dx * $dx + $dy * $dy -gt 0.98 -or $x -lt 1 -or $y -lt 1 -or $x -gt $Size - 2 -or $y -gt $Size - 2) { continue }
                    $light = -0.7 * $dx - 0.45 * $dy
                    $part[$y * 1000 + $x] = $shades[$(if ($light -gt 0.55) { 3 } elseif ($light -gt 0.05) { 2 } elseif ($light -gt -0.45) { 1 } else { 0 })]
                }
            }
        }
    }
    Add-Part $bitmap $part
}

# The coat, from its top to its hem, wider at the shoulders. It hangs open over the shirt
function Add-Torso($bitmap, [double]$lean, [int]$drop) {
    $part = @{}
    for ($y = 23; $y -le 46; $y++) {
        $t = ($y - 23) / 23.0
        $half = if ($y -lt 26) { 10 + ($y - 23) } else { 13 - 3.5 * $t }
        $middle = 30 + $lean * (1 - $t)
        for ($x = [int][Math]::Ceiling($middle - $half); $x -le $middle + $half; $x++) {
            # The hem is ragged
            if ($y -ge 45 -and ($x * 7 + 3) % 5 -lt 2 * ($y - 44)) { continue }
            $u = ($x - $middle) / $half
            $shades = if ($u -gt 0.12 -and $u -lt 0.72 -and $y -lt 43) { $shirt } else { $coat }
            $light = -$u * 0.8 - $t * 0.35 + 0.15
            $color = $shades[$(if ($light -gt 0.6) { 3 } elseif ($light -gt 0.1) { 2 } elseif ($light -gt -0.5) { 1 } else { 0 })]
            # The lapels
            if ([Math]::Abs($u - 0.12) -lt 0.05 -or [Math]::Abs($u - 0.72) -lt 0.05) { $color = $coat[0] }
            # The belt
            if ($shades -eq $shirt -and $y -ge 40) { $color = if ($y -eq 40) { $boots[3] } else { $boots[1] } }
            $part[($y + $drop) * 1000 + $x] = $color
        }
    }
    Add-Part $bitmap $part
    # A patch on the back of the coat, sewn on with large stitches
    for ($y = 32; $y -le 37; $y++) { for ($x = 21; $x -le 26; $x++) { Set-Dot $bitmap $x ($y + $drop) $(if (($x + $y) % 3) { $trousers[2] } else { $trousers[1] }) } }
    foreach ($i in 0, 2, 4) {
        Set-Dot $bitmap (21 + $i) (31 + $drop) $shirt[3]; Set-Dot $bitmap (22 + $i) (38 + $drop) $shirt[3]
        Set-Dot $bitmap 20 (33 + $i + $drop) $shirt[3]; Set-Dot $bitmap 27 (32 + $i + $drop) $shirt[3]
    }
}

# $foot: x and y of the ankle
function Add-Leg($bitmap, [double]$hip, [double]$top, [double[]]$foot, $shades) {
    $knee = ($hip + $foot[0]) / 2 + 2
    Add-Limb $bitmap @(@($hip, $top, 5), @($knee, (($top + $foot[1]) / 2), 4.4), @($foot[0], $foot[1], 4)) $shades
    # A heavy boot with a thick sole
    $part = @{}
    $x = [int][Math]::Round($foot[0]); $y = [int][Math]::Round($foot[1])
    for ($row = 0; $row -le 6; $row++) {
        $end = if ($row -lt 2) { 4 } elseif ($row -lt 4) { 7 } else { 9 }
        for ($i = -5; $i -le $end; $i++) {
            $part[($y + $row) * 1000 + $x + $i] = $boots[$(if ($row -ge 5) { 0 } elseif ($row -le 2 -and $i -lt 1) { 3 } elseif ($row -le 3) { 2 } else { 1 })]
        }
    }
    Add-Part $bitmap $part
}

# $hand: x and y of the fist
function Add-Arm($bitmap, [double[]]$shoulder, [double[]]$hand, $sleeve, $flesh, [double]$sag) {
    $elbow = (($shoulder[0] + $hand[0]) / 2), (($shoulder[1] + $hand[1]) / 2 + $sag)
    $wrist = ($elbow[0] + ($hand[0] - $elbow[0]) * 0.75), ($elbow[1] + ($hand[1] - $elbow[1]) * 0.75)
    Add-Limb $bitmap @(@($wrist[0], $wrist[1], 3), @($hand[0], $hand[1], 4)) $flesh
    Add-Limb $bitmap @(@($shoulder[0], $shoulder[1], 5), @($elbow[0], $elbow[1], 4.2), @(($elbow[0] + ($hand[0] - $elbow[0]) * 0.45), ($elbow[1] + ($hand[1] - $elbow[1]) * 0.45), 3.8)) $sleeve
    # The stitches that hold the hand
    foreach ($i in -2, 0, 2) { Set-Dot $bitmap ([int]$wrist[0] + $(if ($sag -gt 1) { 0 } else { $i })) ([int]$wrist[1] + $(if ($sag -gt 1) { $i } else { 0 })) $colors['s'] }
}

# Every pose is where its parts are. Gives the body and, apart, what burns
$script:frame = 0
function New-Monster([hashtable]$pose) {
    $body = [System.Drawing.Bitmap]::new($Size, $Size)
    $glow = [System.Drawing.Bitmap]::new($Size, $Size)
    $drop = $pose.Drop; $lean = $pose.Lean
    Add-Arm $body @((36 + $lean), (28 + $drop)) $pose.FarHand $farCoat $farSkin $pose.Sag
    Add-Leg $body 34 (45 + $drop / 2) $pose.FarFoot $farTrousers
    Add-Leg $body 27 (45 + $drop / 2) $pose.NearFoot $trousers
    Add-Torso $body $lean $drop
    $left = [int]$pose.Head[0]; $top = [int]$pose.Head[1]
    Add-Rows $body $left $top $head
    Add-Arm $body @((22 + $lean), (29 + $drop)) $pose.NearHand $coat $skin $pose.Sag

    foreach ($x in $eyes.X) {
        Set-Dot $glow ($left + $x) ($top + $eyes.Y) $colors['Y']
        Set-Dot $glow ($left + $x + 1) ($top + $eyes.Y) $colors['y']
        Set-Dot $glow ($left + $x - 1) ($top + $eyes.Y) $colors['y']
    }
    # Small bolts of lightning around the bolt of the neck, never the same twice in a row
    $sparks = @(@(-1, 14), @(-2, 13), @(-1, 12), @(-3, 11)), @(@(-1, 15), @(-2, 16), @(-3, 16), @(-4, 17)), @(@(-1, 13), @(-2, 12), @(-4, 13), @(-3, 12))
    foreach ($spark in $sparks[$script:frame % 3]) { Set-Dot $glow ($left + $spark[0]) ($top + $spark[1]) $colors['c'] }
    foreach ($x in 0..2) { Set-Dot $glow ($left + $x) ($top + 14) $colors[$(if ($x -lt 2) { 'C' } else { 'c' })] }
    $script:frame++
    return $body, $glow
}

function Join-Frames([object[]]$frames) {
    $strip = [System.Drawing.Bitmap]::new($Size * $frames.Count, $Size)
    for ($i = 0; $i -lt $frames.Count; $i++) {
        for ($y = 0; $y -lt $Size; $y++) { for ($x = 0; $x -lt $Size; $x++) { $strip.SetPixel($i * $Size + $x, $y, $frames[$i].GetPixel($x, $y)) } }
    }
    return $strip
}

function Save-Sprite($bitmap, [string]$path) {
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

$Ground = 56 # of the ankles
$poses = @(@{ Drop = 0; Lean = 0; Head = @(24, 5); NearFoot = @(24, $Ground); FarFoot = @(36, $Ground); NearHand = @(21, 48); FarHand = @(41, 47); Sag = 0 })
for ($i = 0; $i -lt 8; $i++) {
    $phase = 2 * [Math]::PI * $i / 8
    $swing = [Math]::Cos($phase)
    $bob = [int]([Math]::Abs($swing) -gt 0.6)
    $sway = [Math]::Round([Math]::Sin($phase))
    $poses += @{
        Drop = $bob; Lean = 1; Head = @(25, (5 + $bob))
        NearFoot = @((28 + 7 * $swing), ($Ground - 3 * [Math]::Max(0, - [Math]::Sin($phase)))); FarFoot = @((31 - 7 * $swing), ($Ground - 3 * [Math]::Max(0, [Math]::Sin($phase))))
        NearHand = @(44, (31 + $bob + $sway)); FarHand = @(55, (28 + $bob - $sway)); Sag = 2
    }
}
for ($i = 0; $i -lt 8; $i++) {
    $phase = 2 * [Math]::PI * $i / 8
    $swing = [Math]::Cos($phase)
    $bob = [int]([Math]::Abs($swing) -gt 0.6)
    $poses += @{
        Drop = 3 + $bob; Lean = 7; Head = @(37, (14 + $bob))
        NearFoot = @((27 + 10 * $swing), ($Ground - 6 * [Math]::Max(0, - [Math]::Sin($phase)))); FarFoot = @((30 - 10 * $swing), ($Ground - 6 * [Math]::Max(0, [Math]::Sin($phase))))
        NearHand = @((22 - 7 * $swing), 45); FarHand = @((44 + 7 * $swing), 46); Sag = 1
    }
}
$poses += @{ Drop = 4; Lean = 5; Head = @(34, 15); NearFoot = @(20, $Ground); FarFoot = @(37, $Ground); NearHand = @(17, 46); FarHand = @(48, 46); Sag = 1 }
$poses += @{ Drop = 5; Lean = -2; Head = @(20, 13); NearFoot = @(22, $Ground); FarFoot = @(39, $Ground); NearHand = @(17, 53); FarHand = @(42, 53); Sag = 0 }

$bodies = @(); $glows = @()
foreach ($pose in $poses) { $body, $glow = New-Monster $pose; $bodies += $body; $glows += $glow }

# Shown for a moment after a hit, reddened like the zombie
$hurt = [System.Drawing.Bitmap]::new($Size, $Size)
for ($y = 0; $y -lt $Size; $y++) {
    for ($x = 0; $x -lt $Size; $x++) {
        $color = $bodies[0].GetPixel($x, $y)
        if ($color.A -gt 0) { $hurt.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
    }
}
Save-Sprite $hurt (Join-Path $OutDir 'Damage.png')
Save-Sprite (Join-Frames $bodies[1..8]) (Join-Path $OutDir 'Walk.png')
Save-Sprite (Join-Frames $bodies[9..16]) (Join-Path $OutDir 'Charge.png')
Save-Sprite (Join-Frames $glows) (Join-Path $OutDir 'Eyes.png')
Save-Sprite $bodies[17] (Join-Path $OutDir 'Brace.png')
Save-Sprite $bodies[18] (Join-Path $OutDir 'Stunned.png')
Save-Sprite $bodies[0] (Join-Path $OutDir 'Stitched Monster.png')

# ---- The icons ----

function Save-Rows([string[]]$rows, [int]$scale, [string]$path) {
    $icon = [System.Drawing.Bitmap]::new($rows[0].Length * $scale, $rows.Count * $scale)
    Add-Rows $icon 0 0 $rows $scale
    Save-Sprite $icon $path
}

$colors['k'] = New-Color 34 38 58
$colors['y'] = New-Color 255 190 40; $colors['o'] = New-Color 226 128 24
Save-Rows @(
    '................',
    '.......kkkkkk...',
    '......kYYyyk....',
    '.....kYYyyk.....',
    '.....kYyyk......',
    '....kYyyk.......',
    '....kYyykkkk....',
    '...kYyyyyyok....',
    '...kkkkyyok.....',
    '......kyyok.....',
    '......kyok......',
    '.....kyok.......',
    '.....kok........',
    '....kok.........',
    '....kk..........',
    '................') 2 (Join-Path $ContentDir 'UI\UIShocked.png')

# A wisp of smoke with an eye in it
$colors['a'] = New-Color 52 14 50; $colors['b'] = New-Color 104 26 82; $colors['d'] = New-Color 168 50 112; $colors['f'] = New-Color 232 112 150
$colors['r'] = New-Color 255 92 40
Save-Rows @(
    '.........kk.....',
    '........kfk.....',
    '.......kfdk.....',
    '..kk...kdbk.kk..',
    '.kfk..kfdk.kfk..',
    '.kdk.kfddbkkdk..',
    '.kbdkfdddbbdbk..',
    '..kdfddbbbbbak..',
    '..kfddkkkkbbak..',
    '.kfddkYrrYkbbak.',
    '.kfdkYrkkrYkbak.',
    '.kfddkYrrYkbbak.',
    '.kddbbkkkkbbaak.',
    '..kdbbbbbbbaak..',
    '...kkbbbaaakk...',
    '.....kkkkkk.....') 2 (Join-Path $ContentDir 'UI\UINightmareEssence.png')

# A hoop with a net, a bead and three feathers
$colors['w'] = New-Color 214 206 190; $colors['W'] = New-Color 244 238 224
$colors['u'] = New-Color 112 70 40; $colors['U'] = New-Color 160 106 62
$dreamcatcher = @(
    '.......u........',
    '.....UUUUu......',
    '....U.w.w.u.....',
    '...Uw..w..wu....',
    '...U.w.w.w.u....',
    '...UwwwdWwwu....',
    '...U.w.w.w.u....',
    '...Uw..w..wu....',
    '....U.w.w.u.....',
    '.....uuuuu......',
    '...r...d...r....',
    '..fdb.fdb.fdb...',
    '..fdb.fdb.fdb...',
    '..fdb.fdb.fdb...',
    '...d..fdb..d....',
    '.......d........')
$dir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Dreamcatcher')).FullName
Save-Rows $dreamcatcher 1 (Join-Path $dir 'Dreamcatcher.png')
Save-Rows $dreamcatcher 2 (Join-Path $ContentDir 'UI\UIDreamcatcher.png')
