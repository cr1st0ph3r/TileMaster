# Generates the sprites of the fungal brute, and of the glob of amber sap it throws.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateFungalBruteSprites.ps1
# Sprites face right, like every other mob.
#
# Fungal Brute.png  standing
# Walk.png          8 frames
# Throw.png         the far arm stretched out with a glob
# Damage.png        standing, reddened
# Amber Glob.png    what it throws
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Fungal Brute')).FullName
$Size = 48
$WalkFrames = 8

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

$outline = New-Color 24 17 16
# From dark to light
$bark = (New-Color 46 32 27), (New-Color 70 50 39), (New-Color 98 72 53), (New-Color 128 98 70)
$farBark = (New-Color 36 25 22), (New-Color 52 37 30), (New-Color 72 52 40), (New-Color 92 68 50)
$moss = (New-Color 27 42 20), (New-Color 42 64 26), (New-Color 64 92 34), (New-Color 98 130 46)
$hair = (New-Color 30 21 20), (New-Color 42 30 27), (New-Color 58 42 36), (New-Color 74 55 45)
$cream = (New-Color 158 136 98), (New-Color 200 180 134), (New-Color 226 212 168), (New-Color 243 235 204)
$gills = (New-Color 66 45 33), (New-Color 104 76 52), (New-Color 142 110 74)
$amber = (New-Color 176 88 18), (New-Color 226 136 28), (New-Color 250 190 62), (New-Color 255 232 146)

# The same speckles in every frame, from 0 to 1
function Get-Noise([int]$x, [int]$y) { return ((($x * 73 + $y * 151 + $x * $y * 37) % 97) + 97) % 97 / 97.0 }

function Set-Dot($bitmap, [int]$x, [int]$y, $color) {
    if ($x -ge 0 -and $x -lt $bitmap.Width -and $y -ge 0 -and $y -lt $bitmap.Height) { $bitmap.SetPixel($x, $y, $color) }
}

# Puts a part over the drawing, with an outline around it
function Add-Part($bitmap, [hashtable]$part) {
    foreach ($key in $part.Keys) {
        $x = $key % 1000; $y = [int][Math]::Floor($key / 1000)
        foreach ($next in ($key - 1), ($key + 1), ($key - 1000), ($key + 1000)) {
            if (-not $part.ContainsKey($next)) { Set-Dot $bitmap ($next % 1000) ([int][Math]::Floor($next / 1000)) $outline }
        }
    }
    foreach ($key in $part.Keys) { Set-Dot $bitmap ($key % 1000) ([int][Math]::Floor($key / 1000)) $part[$key] }
}

# A round limb along some points of x, y and radius, with the light from the upper left
function New-Limb([double[][]]$points, $colors, [double]$speckles) {
    $part = @{}
    for ($i = 0; $i -lt $points.Count - 1; $i++) {
        $from = $points[$i]; $to = $points[$i + 1]
        for ($step = 0; $step -le 12; $step++) {
            $t = $step / 12.0
            $cx = $from[0] + ($to[0] - $from[0]) * $t
            $cy = $from[1] + ($to[1] - $from[1]) * $t
            $radius = $from[2] + ($to[2] - $from[2]) * $t
            for ($y = [int][Math]::Ceiling($cy - $radius); $y -le $cy + $radius; $y++) {
                for ($x = [int][Math]::Ceiling($cx - $radius); $x -le $cx + $radius; $x++) {
                    $dx = ($x - $cx) / $radius; $dy = ($y - $cy) / $radius
                    if ($dx * $dx + $dy * $dy -gt 0.96 -or $x -lt 1 -or $y -lt 1 -or $x -gt $Size - 2 -or $y -gt $Size - 2) { continue }
                    $light = -0.75 * $dx - 0.35 * $dy + ((Get-Noise $x $y) - 0.5) * $speckles
                    $shade = if ($light -gt 0.55) { 3 } elseif ($light -gt 0.05) { 2 } elseif ($light -gt -0.45) { 1 } else { 0 }
                    $part[$y * 1000 + $x] = $colors[$shade]
                }
            }
        }
    }
    return $part
}

function Add-Ellipse([hashtable]$part, [double]$cx, [double]$cy, [double]$rx, [double]$ry, $colors, [double]$speckles) {
    for ($y = [int][Math]::Ceiling($cy - $ry); $y -le $cy + $ry; $y++) {
        for ($x = [int][Math]::Ceiling($cx - $rx); $x -le $cx + $rx; $x++) {
            $dx = ($x - $cx) / $rx; $dy = ($y - $cy) / $ry
            if ($dx * $dx + $dy * $dy -gt 1) { continue }
            $light = -0.6 * $dx - 0.6 * $dy + ((Get-Noise $x $y) - 0.5) * $speckles
            $shade = if ($light -gt 0.5) { 3 } elseif ($light -gt 0.05) { 2 } elseif ($light -gt -0.4) { 1 } else { 0 }
            $part[$y * 1000 + $x] = $colors[$shade]
        }
    }
}

# A string of sap, with a drop at the end
function Add-Drip($bitmap, [int]$x, [int]$y, [int]$length) {
    for ($i = 0; $i -lt $length; $i++) { Set-Dot $bitmap $x ($y + $i) $amber[1] }
    Set-Dot $bitmap $x ($y + $length) $amber[2]
    Set-Dot $bitmap ($x + 1) ($y + $length) $amber[1]
    Set-Dot $bitmap $x ($y + $length + 1) $amber[3]
    Set-Dot $bitmap ($x + 1) ($y + $length + 1) $amber[2]
}

function Add-Cap($bitmap, [int]$bob, [double]$drip) {
    $part = @{}
    for ($x = 1; $x -le 46; $x++) {
        $u = ($x - 23.5) / 23.2
        $top = 1 + 16.5 * (1 - [Math]::Sqrt(1 - $u * $u))
        $rim = 8.5 + 10 * $u * $u
        $bottom = 16.5 + 4.5 * $u * $u
        for ($y = [int][Math]::Ceiling($top); $y -le $bottom; $y++) {
            if ($y -le $rim) {
                $depth = ($y - $top) / [Math]::Max(1, $rim - $top)
                $light = 1 - $depth - 0.45 * $u + ((Get-Noise $x $y) - 0.5) * 0.35
                $shade = if ($light -gt 0.8) { 3 } elseif ($light -gt 0.35) { 2 } elseif ($light -gt 0.02) { 1 } else { 0 }
                $color = $cream[$shade]
            }
            elseif ($y -le $rim + 1) { $color = $gills[0] }
            else {
                # The gills spread out from the stem
                $spread = ($x - 23.5) * 14 / ($y + 4)
                $color = $gills[[int]([Math]::Floor([Math]::Abs($spread) * 1.1 + 0.5) % 2) + [int]($y -lt $rim + 4 -and $u -lt 0.3)]
            }
            $part[($y + $bob) * 1000 + $x] = $color
        }
    }
    Add-Part $bitmap $part

    # Spots of sap
    foreach ($spot in @(12, 6, 2), @(17, 4, 2), @(24, 3, 3), @(32, 5, 2), @(38, 9, 1)) {
        for ($i = 0; $i -lt $spot[2]; $i++) {
            Set-Dot $bitmap ($spot[0] + $i) ($spot[1] + $bob) $amber[1]
            Set-Dot $bitmap ($spot[0] + $i - 1) ($spot[1] + 1 + $bob) $amber[0]
        }
    }

    # x, y, length, and how far along it is
    foreach ($string in @(3, 18, 4, 0), @(9, 13, 4, 2), @(25, 10, 1, 4), @(35, 10, 4, 1), @(42, 18, 3, 3), @(45, 18, 4, 5)) {
        Add-Drip $bitmap $string[0] ($string[1] + $bob) ($string[2] + [int][Math]::Round([Math]::Sin($drip + $string[3])))
    }
}

# $phase: where it is in the walk, in radians, or $null standing
function New-Brute($phase, [bool]$isThrowing) {
    $bitmap = [System.Drawing.Bitmap]::new($Size, $Size)
    $swing = 0.0; $nearLift = 0.0; $farLift = 0.0; $bob = 0; $drip = 0.0
    if ($null -ne $phase) {
        $swing = [Math]::Cos($phase)
        $nearLift = [Math]::Max(0.0, - [Math]::Sin($phase)) * 3
        $farLift = [Math]::Max(0.0, [Math]::Sin($phase)) * 3
        $bob = [int]([Math]::Abs($swing) -gt 0.6)
        $drip = $phase
    }

    # The far arm and leg
    $hand = if ($isThrowing) { 42, 28 } else { (35 - 3 * $swing), (38 + $bob) }
    $elbow = if ($isThrowing) { 36, 31 } else { (35 - $swing), (31 + $bob) }
    $farArm = New-Limb @(@(30, (25 + $bob), 4), @($elbow[0], $elbow[1], 3), @($hand[0], $hand[1], 3)) $farBark 0.8
    $foot = 29 - 5 * $swing
    Add-Part $bitmap (New-Limb @(@(27, (33 + $bob), 4.2), @((29 - 2 * $swing), (39 - $farLift), 3.6), @($foot, (44 - $farLift), 2.8), @(($foot + 3), (44.5 - $farLift), 2)) $farBark 0.8)
    Add-Part $bitmap $farArm
    if ($isThrowing) {
        $glob = @{}
        Add-Ellipse $glob 43 25 2.8 2.8 $amber 0
        Add-Part $bitmap $glob
    }
    else { Add-Drip $bitmap ([int]$hand[0] + 1) ([int]$hand[1] + 1) 2 }

    # The near leg, then the body, hunched and overgrown
    $foot = 15 + 5 * $swing
    Add-Part $bitmap (New-Limb @(@(18, (33 + $bob), 4.6), @((16 + 2 * $swing), (39 - $nearLift), 4), @($foot, (44 - $nearLift), 3), @(($foot + 3), (44.5 - $nearLift), 2)) $bark 0.8)
    $body = @{}
    Add-Ellipse $body 23 (26 + $bob) 11 10 $moss 1.3
    foreach ($patch in @(26, 31, 3, 2), @(20, 34, 3, 1.5), @(29, 27, 1.6, 2.4)) { Add-Ellipse $body $patch[0] ($patch[1] + $bob) $patch[2] $patch[3] $bark 0.8 }
    foreach ($strand in @(13, 32, 4), @(16, 34, 3), @(30, 33, 3), @(24, 35, 2)) {
        for ($i = 0; $i -lt $strand[2]; $i++) { $body[($strand[1] + $i + $bob) * 1000 + $strand[0]] = $moss[1 + $i % 2] }
    }
    Add-Part $bitmap $body

    # The head, in the shadow of the cap
    $head = @{}
    Add-Ellipse $head 28 (19 + $bob) 6.5 5.5 $hair 1.2
    Add-Part $bitmap $head
    foreach ($eye in 28, 32) {
        Set-Dot $bitmap $eye (20 + $bob) $amber[2]
        Set-Dot $bitmap ($eye + 1) (20 + $bob) $amber[3]
    }

    # The near arm hangs in front, with sap on its fingers
    $x = 19 + 4 * $swing * -1
    Add-Part $bitmap (New-Limb @(@(16, (24 + $bob), 4), @((17 - $swing), (31 + $bob), 3), @($x, (37 + $bob), 3.2)) $bark 0.8)
    $x = [int]$x
    Set-Dot $bitmap $x (35 + $bob) $amber[1]
    Set-Dot $bitmap ($x + 1) (36 + $bob) $amber[2]
    Add-Drip $bitmap ($x - 1) (38 + $bob) 2
    Add-Drip $bitmap ($x + 2) (37 + $bob) 1

    # Moss over the shoulder
    $shoulder = @{}
    Add-Ellipse $shoulder 16 (22 + $bob) 4.5 3.5 $moss 0.8
    foreach ($key in $shoulder.Keys) { Set-Dot $bitmap ($key % 1000) ([int][Math]::Floor($key / 1000)) $shoulder[$key] }

    Add-Cap $bitmap $bob $drip
    return $bitmap
}

function Save-Sprite($bitmap, [string]$path) {
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

$standing = New-Brute $null $false

# Shown for a moment after a hit, reddened like the zombie
$hurt = [System.Drawing.Bitmap]::new($Size, $Size)
for ($y = 0; $y -lt $Size; $y++) {
    for ($x = 0; $x -lt $Size; $x++) {
        $color = $standing.GetPixel($x, $y)
        if ($color.A -gt 0) { $hurt.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
    }
}
Save-Sprite $hurt (Join-Path $OutDir 'Damage.png')
Save-Sprite $standing (Join-Path $OutDir 'Fungal Brute.png')
Save-Sprite (New-Brute $null $true) (Join-Path $OutDir 'Throw.png')

$walk = [System.Drawing.Bitmap]::new($Size * $WalkFrames, $Size)
for ($frame = 0; $frame -lt $WalkFrames; $frame++) {
    $step = New-Brute (2 * [Math]::PI * $frame / $WalkFrames) $false
    for ($y = 0; $y -lt $Size; $y++) {
        for ($x = 0; $x -lt $Size; $x++) { $walk.SetPixel($frame * $Size + $x, $y, $step.GetPixel($x, $y)) }
    }
    $step.Dispose()
}
Save-Sprite $walk (Join-Path $OutDir 'Walk.png')

$thrown = [System.Drawing.Bitmap]::new(10, 10)
$glob = @{}
Add-Ellipse $glob 4.5 4.5 3.7 3.7 $amber 0
Add-Part $thrown $glob
Save-Sprite $thrown (Join-Path $OutDir 'Amber Glob.png')
