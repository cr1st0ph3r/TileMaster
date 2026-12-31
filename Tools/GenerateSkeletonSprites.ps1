# Generates the sprites of the skeletons of the dungeon: the armored one, a skull in a big open helmet and bones in old plates of steel
# and bronze, the archer, with a hood, a bow and a quiver over bare ribs, and the casters of fire and ice, with a pointed hat, a robe and a staff.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSkeletonSprites.ps1
# Sprites face right, like every other mob.
#
# <Name>.png      standing
# Walk.png        8 frames, running
# Damage.png      standing, reddened
# Throw.png       archer: the bow drawn. Casters: the staff held out, with its orb burning bright
# Bone Arrow.png  archer: what it shoots, pointing right. The game turns it to where it flies
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Frames = 8

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters.
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['k'] = New-Color 14 10 14       # outline, and the dark inside the skull
$colors['x'] = New-Color 62 54 52       # steel, from dark to light
$colors['s'] = New-Color 94 82 78
$colors['m'] = New-Color 134 122 114
$colors['l'] = New-Color 170 160 146
$colors['h'] = New-Color 208 196 180
$colors['w'] = New-Color 246 232 214
$colors['d'] = New-Color 92 78 54       # bronze, from dark to light
$colors['b'] = New-Color 166 138 100
$colors['g'] = New-Color 216 188 148
$colors['c'] = New-Color 240 222 180    # bone
$colors['u'] = New-Color 40 50 42       # cloth, from dark to light
$colors['v'] = New-Color 66 84 60
$colors['y'] = New-Color 98 120 82
$colors['n'] = New-Color 178 160 126    # bone in the shade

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

# The pieces of a limb, each from one joint to the next: @(from, to, radius, tones). The outline goes around all of them together, so
# that they don't look apart. Tones: the side in the light, the middle, the side in the shade
function Add-Limb($bitmap, [object[]]$pieces) {
    foreach ($isOutline in $true, $false) {
        foreach ($piece in $pieces) {
            $from, $to, $radius, $tones = $piece
            $dx = $to[0] - $from[0]; $dy = $to[1] - $from[1]
            $squaredLength = [Math]::Max(0.0001, $dx * $dx + $dy * $dy)
            for ($y = 0; $y -lt $bitmap.Height; $y++) {
                for ($x = 0; $x -lt $bitmap.Width; $x++) {
                    $px = $x + 0.5 - $from[0]; $py = $y + 0.5 - $from[1]
                    $along = [Math]::Max(0.0, [Math]::Min(1.0, ($px * $dx + $py * $dy) / $squaredLength))
                    $ox = $px - $along * $dx; $oy = $py - $along * $dy
                    $distance = [Math]::Sqrt($ox * $ox + $oy * $oy)
                    if ($isOutline) {
                        if ($distance -le $radius + 1) { Set-Letter $bitmap $x $y 'k' }
                    }
                    elseif ($distance -le $radius) {
                        # The light comes from the top left
                        $side = $ox * 0.8 + $oy * 0.6
                        $tone = if ($side -lt -0.35 * $radius) { 0 } elseif ($side -lt 0.45 * $radius) { 1 } else { 2 }
                        Set-Letter $bitmap $x $y ([string]$tones[$tone])
                    }
                }
            }
        }
    }
}

# Where a bone ends. The angle is in degrees from straight down, positive to the front
function Get-End([double[]]$from, [double]$angle, [double]$length) {
    $radians = $angle * [Math]::PI / 180
    return , [double[]]@(($from[0] + $length * [Math]::Sin($radians)), ($from[1] + $length * [Math]::Cos($radians)))
}

$Thigh = 7
$Shin = 7
$FootHeight = 2.6   # from the ankle to the ground

function Get-FootDepth([double[]]$leg) {
    $knee = Get-End @(0, 0) $leg[0] $Thigh
    return (Get-End $knee ($leg[0] - $leg[1]) $Shin)[1] + $FootHeight
}

# $leg: angle of the thigh, and how far the knee is bent
function Add-Leg($bitmap, [double[]]$hip, [double[]]$leg, [bool]$isNear) {
    $knee = Get-End $hip $leg[0] $Thigh
    $shinAngle = $leg[0] - $leg[1]
    $ankle = Get-End $knee $shinAngle $Shin
    $toe = Get-End $ankle ($shinAngle * 0.8 + 90) 3.6
    # The greave leaves some bone above the foot, and has a bronze plate on the knee
    $greaveStart = Get-End $knee $shinAngle 2
    $greaveEnd = Get-End $knee $shinAngle ($Shin - 2.8)
    Add-Limb $bitmap @(
        @($hip, $knee, 1.0, $(if ($isNear) { 'ccn' } else { 'nsx' })),
        @($knee, $ankle, 0.8, $(if ($isNear) { 'ccn' } else { 'nsx' })),
        @($ankle, $toe, 1.5, $(if ($isNear) { 'lms' } else { 'sxx' })),
        @($greaveStart, $greaveEnd, 1.9, $(if ($isNear) { 'hlm' } else { 'msx' })),
        @($knee, $knee, 1.7, $(if ($isNear) { 'cgb' } else { 'bdd' })))
}

# $arm: angle of the upper arm, and how far the elbow is bent
function Add-Arm($bitmap, [double[]]$shoulder, [double[]]$arm, [bool]$isNear) {
    $elbow = Get-End $shoulder $arm[0] 5.5
    $wrist = Get-End $elbow ($arm[0] + $arm[1]) 5
    $hand = Get-End $elbow ($arm[0] + $arm[1]) 7
    Add-Limb $bitmap @(
        @($shoulder, $elbow, 0.9, $(if ($isNear) { 'ccn' } else { 'nsx' })),
        @($hand, $hand, 1.9, $(if ($isNear) { 'whm' } else { 'msx' })),
        @((Get-End $elbow ($arm[0] + $arm[1]) 2), $wrist, 1.7, $(if ($isCaster) { if ($isNear) { 'yvu' } else { 'vuu' } } elseif ($isNear) { 'gbd' } else { 'bdx' })))
}

$head = @(
    '......kkkkkkk........',
    '....kksmbbgcckk......',
    '...ksmllldbgcwkkk....',
    '..ksmlhhlldbgcwdlk...',
    '.ksmlhwwhlddbgcdllk..',
    '.ksmlhwhllmdbbcgdmk..',
    'ksmmlhhllmmdbbcgdmsk.',
    'ksmmllllmmddbbcgddsk.',
    'ksmmmmddddddbbcgdddk.',
    'ksmmddbggggggbcgggbdk',
    'ksmmdbgkkkkkkgcgkkkxk',
    'ksmmdbkkkkkkkkbckkkxk',
    'ksmmdbknkkkkkkbckkkxk',
    'ksmsdbkcnkkkkkgckkkxk',
    'ksmsdbkcckkkkccckkcxk',
    'kssddbgkccncccckkcwbk',
    'kbbbddbgkkcccccccckgk',
    '.kkkbddbgkkcncncwckgk',
    '....kkddbgkkkkkkkkkgk',
    '......kkdbkckkkkkckbk',
    '........kkkcwnwnwkkkk',
    '..........kkccccckk..',
    '............kkkkk....')

$torso = @(
    '..kkkkkkkkkk..',
    '.ksmmmkkkkgkk.',
    '.ksmllllmggmk.',
    '.kxsmlhhlmgmk.',
    '.kxsmllhlmgsk.',
    '..kxsmmmmsgk..',
    '..kdbggggbdk..',
    '...kkkkkkkk...',
    '...kncknckk...',
    '..kddbbbbddk..',
    '..kdbggmbddk..',
    '..kkdbbkkbdk..',
    '....kkk..kk...')

$pauldron = @(
    '..kkkk..',
    '.klhhmk.',
    'klhwhlmk',
    'kmlhlmsk',
    'ksmmmsgk',
    '.kggggk.',
    '..kkkk..')

$hood = @(
    '.....kkkkkkkk........',
    '...kkvyyyvvukk.......',
    '..kuvyyyyvvvuukk.....',
    '.kuvyyyyvvvvvuuuk....',
    '.kuvyyyvvvvvvvvuuk...',
    'kuvvyyvvvuuuuuvvuuk..',
    'kuvvyvvuukkkkkuuvuk..',
    'kuvvvvukkncccckkuvuk.',
    'kuvvvukkccccccccckuuk',
    'kuvvvukkccccccccccknk',
    'kuvvukkcckkkkkcckkkuk',
    'kuvvukkckkkkkkkckkkuk',
    'kuvvukkckkkkkkkckkkuk',
    'kuvvukkcckkkkkcckkkuk',
    'kuvvukkccckkkccckkcuk',
    'kuuvuukkccncccckkccuk',
    '.kuvvuukkcccccccccwuk',
    '.kuuvvuukkcncncwckkuk',
    '..kkuuvuukkkkkkkkkuk.',
    '....kkuuukckkkkkckuk.',
    '......kkkkkcwnwnwkkk.',
    '..........kkccccckk..',
    '............kkkkk....')

# Bare ribs, with the strap of the quiver across
$ribs = @(
    '..kkkkkkkkkk..',
    '..kccnkkkbkk..',
    '..kkkkkkbdck..',
    '..kncccbdcck..',
    '..kkkkbdkkkk..',
    '..kncbdcccnk..',
    '..kkbdkkkkkk..',
    '...kkkcnkkk...',
    '...kkkcnkkk...',
    '..kddbbbbddk..',
    '..kuvvyvvuuk..',
    '..kkuvvkkvuk..',
    '....kkk..kk...')

$mantle = @(
    '..kkkk..',
    '.kvyyvk.',
    'kvyyvvuk',
    'kuvvvuuk',
    '.kuuuuk.',
    '..kkkk..')

$quiver = @(
    '.kk.kk....',
    'kywkywk...',
    'kvykvyk...',
    '.kckckk...',
    '.kdbbbdk..',
    '.kdbbbdk..',
    '..kdbbbdk.',
    '..kggggbk.',
    '..kdbbbdk.',
    '...kdbbbdk',
    '...kdbbddk',
    '....kkkkk.')

# The skull under it has a light in the eyes
$hat = @(
    '.....kkkk................',
    '....kvyyvkk..............',
    '...kuvkkvyvk.............',
    '...kkk.kuvyvkk...........',
    '........kuvyyvk..........',
    '........kuvvyyvk.........',
    '.......kuvvvyyyvk........',
    '.......kuvvvvyyvvk.......',
    '......kuuvvvvvyyvvk......',
    '......kbbggggcgggbbk.....',
    '......kddbbbbgbbbddk.....',
    '..kkkkkuuvvvvvvvvvukkkkk.',
    '.kvyyyyyyvvvvvvvvvvvvuuuk',
    '..kkuuuuuuuuuuuuuuuuukkk.',
    '....kkkkkkkkkkkkkkkkk....',
    '..kuvvukkcccccccccckuk...',
    '..kuvvukkcckkkkkcckkkuk..',
    '..kuvvukkckkkeekkckekuk..',
    '..kuvvukkckkkfekkckfkuk..',
    '..kuvvukkcckkkkkcckkkuk..',
    '..kuvvukkccckkkccckkcuk..',
    '..kuuvuukkccncccckkccuk..',
    '...kuvvuukkcccccccccwuk..',
    '...kuuvvuukkcncncwckkuk..',
    '....kkuuvuukkkkkkkkkuk...',
    '......kkuuukckkkkkckuk...',
    '........kkkkkcwnwnwkkk...',
    '............kkccccckk....',
    '..............kkkkk......')

# Down to the shins, so that only the boots show
$robe = @(
    '..kkkkkkkkkk..',
    '..kuvvyvgbvk..',
    '.kuvvyyvgbvk..',
    '.kuvvyvvgbvuk.',
    '.kuvvyvvgbvuk.',
    '.kuuvvvvgbuuk.',
    '..kuuvvvgbuk..',
    '..kddbggbbdk..',
    '..kdbbgwbddk..',
    '..kuvvyvgbvk..',
    '.kuuvvyvgbvuk.',
    '.kuuvyyvgbvuk.',
    '.kuuvyvvgbvvuk',
    'kuuvvyvvgbvvuk',
    'kuuvvyvuugbvuk',
    'kuuvyyvuugbvvuk',
    'kuuvyvvuugbvuuk',
    'kbgggbgkkbggbbk',
    '.kkkkkkk.kkkkk.')

# $x, $y: where the hand holds it
function Add-Staff($bitmap, [double]$x, [double]$y, [bool]$isCasting) {
    $foot = if ($isCasting) { @(($x - 6), ($y + 12)) } else { @(($x - 1), ($y + 13)) }
    $orb = if ($isCasting) { @(($x + 5), ($y - 11)) } else { @(($x + 1), ($y - 13)) }
    Add-Limb $bitmap @(
        @($foot, $orb, 0.7, 'gbd'),
        @(@(($orb[0] - 2.5), ($orb[1] - 1)), @(($orb[0] - 1), ($orb[1] + 3)), 0.6, 'gbb'),
        @(@(($orb[0] + 2.5), ($orb[1] - 1)), @(($orb[0] + 1), ($orb[1] + 3)), 0.6, 'bbd'),
        @($orb, $orb, $(if ($isCasting) { 3.2 } else { 2.0 }), $(if ($isCasting) { 'iff' } else { 'fee' })))
    if (-not $isCasting) { return }
    # Sparks around it
    foreach ($spark in @(-6, -3), @(-4, 5), @(1, -7), @(5, -5), @(-3, -6)) {
        Set-Letter $bitmap ([int][Math]::Floor($orb[0] + $spark[0])) ([int][Math]::Floor($orb[1] + $spark[1])) 'f'
    }
}

# $x, $y: where the hand holds it. $pull: how far the string is drawn back, with an arrow on it if it is
function Add-Bow($bitmap, [double]$x, [double]$y, [double]$pull) {
    $string = $x - 4
    Add-Limb $bitmap @(
        @(@($string, ($y - 10)), @($x, ($y - 5)), 0.7, 'gbb'),
        @(@($x, ($y - 5)), @(($x + 1), $y), 0.9, 'gbd'),
        @(@(($x + 1), $y), @($x, ($y + 5)), 0.9, 'gbd'),
        @(@($x, ($y + 5)), @($string, ($y + 10)), 0.7, 'bbd'))
    for ($row = -9; $row -le 9; $row++) {
        Set-Letter $bitmap ([int][Math]::Floor($string - $pull * (1 - [Math]::Abs($row) / 10))) ([int][Math]::Floor($y + $row)) 'h'
    }
    if ($pull -gt 0) {
        Add-Limb $bitmap @(
            @(@(($string - $pull), $y), @(($x + 3), $y), 0.5, 'cnn'),
            @(@(($x + 4), $y), @(($x + 5), $y), 0.9, 'whl'))
    }
}

# $isShooting: only for the archer and the casters, whose far hand holds the bow or the staff
function New-Skeleton([double[]]$nearLeg, [double[]]$farLeg, [double[]]$nearArm, [double[]]$farArm, [bool]$isShooting = $false) {
    $bitmap = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
    # The lowest foot is on the ground, and the rest goes up and down with it
    $hipY = $FrameHeight - [Math]::Max((Get-FootDepth $nearLeg), (Get-FootDepth $farLeg))
    $top = [int][Math]::Round($hipY) - 12    # of the torso
    # Wider frames have the body in the middle too
    $left = ($FrameWidth - 40) / 2

    $farShoulder = @(($left + 24), ($top + 3.5))
    $elbow = Get-End $farShoulder $farArm[0] 5.5
    $hand = Get-End $elbow ($farArm[0] + $farArm[1]) 7
    if ($isArcher -and -not $isShooting) { Add-Bow $bitmap $hand[0] $hand[1] 0 }
    if ($isCaster) { Add-Staff $bitmap $hand[0] $hand[1] $isShooting }
    Add-Arm $bitmap $farShoulder $farArm $false
    Add-Leg $bitmap @(($left + 21), $hipY) $farLeg $false
    Add-Leg $bitmap @(($left + 18), $hipY) $nearLeg $true
    if ($isArcher) { Add-Rows $bitmap ($left + 5) ($top - 1) $quiver }
    Add-Rows $bitmap ($left + 12) $top $(if ($isArcher) { $ribs } elseif ($isCaster) { $robe } else { $torso })
    # The string goes in front of the chest
    if ($isArcher -and $isShooting) { Add-Bow $bitmap $hand[0] $hand[1] 10 }
    Add-Arm $bitmap @(($left + 14), ($top + 4)) $nearArm $true
    Add-Rows $bitmap ($left + 9) $top $(if ($isArcher -or $isCaster) { $mantle } else { $pauldron })
    if ($isCaster) { Add-Rows $bitmap ($left + 9) ($top + 3 - $hat.Count) $hat }
    else { Add-Rows $bitmap ($left + 11) ($top - 20) $(if ($isArcher) { $hood } else { $head }) }
    return $bitmap
}

function Save-Sprite($bitmap, [string]$path) {
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

# The thigh swings to the front and back, and the knee bends while the foot comes forward again
function Get-RunningLeg([double]$phase) { return , [double[]]@((8 + 36 * [Math]::Cos($phase)), (12 + 62 * [Math]::Max(0.0, -[Math]::Sin($phase)))) }
function Get-RunningArm([double]$phase) { return , [double[]]@((-6 + 42 * [Math]::Cos($phase)), (55 + 20 * [Math]::Cos($phase))) }

foreach ($name in 'Armored Skeleton', 'Skeleton Archer', 'Skeleton Pyromancer', 'Skeleton Cryomancer') {
    $isArcher = $name -eq 'Skeleton Archer'
    $isCaster = $name -like '*mancer'
    # Room for the bow, the staff and the hat
    $FrameWidth = if ($isArcher) { 48 } elseif ($isCaster) { 52 } else { 40 }
    $FrameHeight = if ($isCaster) { 60 } else { 52 }
    # The cloth, and the orb and the eyes: e, f and i from dark to light
    if ($name -eq 'Skeleton Pyromancer') {
        $colors['u'] = New-Color 76 24 28; $colors['v'] = New-Color 134 40 36; $colors['y'] = New-Color 186 72 46
        $colors['e'] = New-Color 226 84 24; $colors['f'] = New-Color 255 168 48; $colors['i'] = New-Color 255 238 170
    }
    elseif ($name -eq 'Skeleton Cryomancer') {
        $colors['u'] = New-Color 30 42 82; $colors['v'] = New-Color 48 78 136; $colors['y'] = New-Color 92 138 190
        $colors['e'] = New-Color 60 140 214; $colors['f'] = New-Color 140 214 250; $colors['i'] = New-Color 236 250 255
    }
    $OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir "Entities\$name")).FullName

    $standing = New-Skeleton @(-8, 2) @(14, 8) @(-14, 25) $(if ($isArcher -or $isCaster) { @(35, 40) } else { @(20, 50) })

    # Shown for a moment after a hit, reddened like the zombie
    $hurt = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
    for ($y = 0; $y -lt $FrameHeight; $y++) {
        for ($x = 0; $x -lt $FrameWidth; $x++) {
            $color = $standing.GetPixel($x, $y)
            if ($color.A -gt 0) { $hurt.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
        }
    }
    Save-Sprite $hurt (Join-Path $OutDir 'Damage.png')
    Save-Sprite $standing (Join-Path $OutDir "$name.png")

    $walk = [System.Drawing.Bitmap]::new($FrameWidth * $Frames, $FrameHeight)
    for ($frame = 0; $frame -lt $Frames; $frame++) {
        $phase = 2 * [Math]::PI * $frame / $Frames
        $opposite = $phase + [Math]::PI
        # The bow and the staff hardly swing
        $farArm = if ($isArcher -or $isCaster) { [double[]]@((35 + 8 * [Math]::Cos($phase)), 40) } else { Get-RunningArm $phase }
        $pose = New-Skeleton (Get-RunningLeg $phase) (Get-RunningLeg $opposite) (Get-RunningArm $opposite) $farArm
        for ($y = 0; $y -lt $FrameHeight; $y++) {
            for ($x = 0; $x -lt $FrameWidth; $x++) { $walk.SetPixel($frame * $FrameWidth + $x, $y, $pose.GetPixel($x, $y)) }
        }
        $pose.Dispose()
    }
    Save-Sprite $walk (Join-Path $OutDir 'Walk.png')

    if ($isCaster) { Save-Sprite (New-Skeleton @(-20, 4) @(28, 14) @(35, 75) @(80, 15) $true) (Join-Path $OutDir 'Throw.png') }
    if (-not $isArcher) { continue }
    Save-Sprite (New-Skeleton @(-20, 4) @(28, 14) @(30, 100) @(85, 5) $true) (Join-Path $OutDir 'Throw.png')
    $arrow = [System.Drawing.Bitmap]::new(17, 5)
    Add-Rows $arrow 0 0 @(
        'uv..........kk...',
        'kvvk.......khlkk.',
        'kccccncccncchwwlk',
        'kvvk.......kmmkk.',
        'uv..........kk...')
    Save-Sprite $arrow (Join-Path $OutDir 'Bone Arrow.png')
}
