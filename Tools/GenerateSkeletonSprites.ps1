# Generates the sprites of the skeletons of the dungeon: the armored one, a skull in a big open helmet and bones in old plates of steel
# and bronze, the archer, with a hood, a bow and a quiver over bare ribs, and the casters of fire and ice, with a pointed hat, a robe and a staff.
# Also their king, his throne, his sword and his crown, see the end.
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
            $reach = $radius + 2
            $lastX = [Math]::Min($bitmap.Width - 1, [Math]::Max($from[0], $to[0]) + $reach); $lastY = [Math]::Min($bitmap.Height - 1, [Math]::Max($from[1], $to[1]) + $reach)
            for ($y = [int][Math]::Max(0.0, [Math]::Floor([Math]::Min($from[1], $to[1]) - $reach)); $y -le $lastY; $y++) {
                for ($x = [int][Math]::Max(0.0, [Math]::Floor([Math]::Min($from[0], $to[0]) - $reach)); $x -le $lastX; $x++) {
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

# The king of the skeletons, his throne, and what he leaves ------------------------------------------------------------------------------
# He is made of the same pieces, twice as large, so his joints are twice as far apart. All his poses have the same frame.
#
# Skeleton King.png, Damage.png, Walk.png   like the others
# Charge.png      8 frames, running with the head down
# Raise.png       the sword over the head, before a blow, and Swing.png, right after it
# Brace.png       the head down, before a charge
# Stunned.png     leaning on the sword
# Eyes.png        only the burning eyes, for the second half of the fight: one frame for each of those above, in this order without Damage
# Items\Bone Throne\BoneThrone.png, BoneThroneKing.png   the empty throne, and the king on it, which is drawn over it
$colors['r'] = New-Color 206 44 56      # ruby
$colors['u'] = New-Color 52 16 32; $colors['v'] = New-Color 94 26 46; $colors['y'] = New-Color 140 46 62
$colors['e'] = New-Color 214 40 24; $colors['f'] = New-Color 255 128 40; $colors['i'] = New-Color 255 236 160

# Twice as large, with the corners smoothed (Scale2x)
function Get-Doubled([string[]]$rows) {
    $height = $rows.Count
    for ($y = 0; $y -lt $height; $y++) {
        $upper = [System.Text.StringBuilder]::new(); $lower = [System.Text.StringBuilder]::new()
        $width = $rows[$y].Length
        for ($x = 0; $x -lt $width; $x++) {
            $p = $rows[$y][$x]
            $a = if ($y -gt 0) { $rows[$y - 1][$x] } else { [char]'.' }
            $d = if ($y -lt $height - 1) { $rows[$y + 1][$x] } else { [char]'.' }
            $c = if ($x -gt 0) { $rows[$y][$x - 1] } else { [char]'.' }
            $b = if ($x -lt $width - 1) { $rows[$y][$x + 1] } else { [char]'.' }
            [void]$upper.Append($(if ($c -ceq $a -and $c -cne $d -and $a -cne $b) { $a } else { $p }))
            [void]$upper.Append($(if ($a -ceq $b -and $a -cne $c -and $b -cne $d) { $b } else { $p }))
            [void]$lower.Append($(if ($d -ceq $c -and $d -cne $b -and $c -cne $a) { $c } else { $p }))
            [void]$lower.Append($(if ($b -ceq $d -and $b -cne $a -and $d -cne $c) { $d } else { $p }))
        }
        $upper.ToString(); $lower.ToString()
    }
}

$crown = @(
    '......kk.......kk......kk....',
    '.....kggk.....kggk....kggk...',
    '.....kwgk.....kwgk....kwgk...',
    '..kk.kggbk...kkgbkk...kgbk.k.',
    '.kggkkgggkk.kkgggbkk.kggbkkgk',
    '.kwgbkgggbkkkggggbbkkgggbkgbk',
    '.kggbbggggbbggwgggbbggggbbgbk',
    '.kgggggkkgggggkkggggggkkggbdk',
    '.kbggwkrrkgwgkrrkggwgkrrkgbdk',
    '.kbgggkrrkgggkrrkggggkrrkbbdk',
    '.kdbbbbkkbbbbbkkbbbbbbkkbbddk',
    '.kkddddddddddddddddddddddddkk',
    '...kkkkkkkkkkkkkkkkkkkkkkkk..')

$bigHead = Get-Doubled $head
$bigTorso = Get-Doubled $torso
$bigPauldron = Get-Doubled $pauldron
$KingWidth = 160
$KingHeight = 136
$BladeLength = 58

function Add-KingLeg($bitmap, [double[]]$hip, [double[]]$leg, [bool]$isNear) {
    $knee = Get-End $hip $leg[0] (2 * $Thigh)
    $shinAngle = $leg[0] - $leg[1]
    $ankle = Get-End $knee $shinAngle (2 * $Shin)
    $toe = Get-End $ankle ($shinAngle * 0.8 + 90) 7.5
    Add-Limb $bitmap @(
        @($hip, $knee, 2.2, $(if ($isNear) { 'ccn' } else { 'nsx' })),
        @((Get-End $hip $leg[0] 1), (Get-End $hip $leg[0] 8), 4.2, $(if ($isNear) { 'lms' } else { 'sxx' })),
        @($knee, $ankle, 1.8, $(if ($isNear) { 'ccn' } else { 'nsx' })),
        @($ankle, $toe, 3.0, $(if ($isNear) { 'lms' } else { 'sxx' })),
        @((Get-End $knee $shinAngle 4), (Get-End $knee $shinAngle 9), 3.9, $(if ($isNear) { 'hlm' } else { 'msx' })),
        @($knee, $knee, 3.6, $(if ($isNear) { 'cgb' } else { 'bdd' })))
}

function Get-Hand([double[]]$shoulder, [double[]]$arm) { return , (Get-End (Get-End $shoulder $arm[0] 11) ($arm[0] + $arm[1]) 14) }

function Add-KingArm($bitmap, [double[]]$shoulder, [double[]]$arm, [bool]$isNear) {
    $elbow = Get-End $shoulder $arm[0] 11
    $angle = $arm[0] + $arm[1]
    Add-Limb $bitmap @(
        @($shoulder, $elbow, 2.0, $(if ($isNear) { 'ccn' } else { 'nsx' })),
        @((Get-End $elbow $angle 14), (Get-End $elbow $angle 14), 3.9, $(if ($isNear) { 'whm' } else { 'msx' })),
        @((Get-End $elbow $angle 3), (Get-End $elbow $angle 10), 3.5, $(if ($isNear) { 'gbd' } else { 'bdx' })))
}

# From the hand to the tip. The angle is like those of the limbs
function Add-Greatsword($bitmap, [double[]]$hand, [double]$angle, [double]$length, [double]$size = 1) {
    $guard = Get-End $hand $angle (5 * $size)
    $tip = Get-End $hand $angle $length
    Add-Limb $bitmap @(
        @((Get-End $hand ($angle + 180) (7 * $size)), $guard, (1.3 * $size), 'bdd'),
        @((Get-End $hand ($angle + 180) (8 * $size)), (Get-End $hand ($angle + 180) (8 * $size)), (2.3 * $size), 'gbr'),
        @($guard, (Get-End $hand $angle ($length - 9 * $size)), (3.3 * $size), 'hlm'),
        @((Get-End $hand $angle ($length - 10 * $size)), (Get-End $hand $angle ($length - 4 * $size)), (2.4 * $size), 'hlm'),
        @((Get-End $hand $angle ($length - 5 * $size)), $tip, (1.2 * $size), 'whl'),
        @((Get-End $guard ($angle + 90) (7.5 * $size)), (Get-End $guard ($angle - 90) (7.5 * $size)), (1.5 * $size), 'gbd'))
    # The groove along the blade, and notches of old battles
    for ($i = 8 * $size; $i -lt $length - 12 * $size; $i += 0.5) {
        $point = Get-End $hand $angle $i
        Set-Letter $bitmap ([int][Math]::Floor($point[0])) ([int][Math]::Floor($point[1])) 's'
    }
}

# Torn at the end. $sway: how far its end goes to the back
function Add-Cape($bitmap, [double]$left, [double]$top, [double]$length, [double]$sway) {
    $tears = 0, 3, 7, 2, 0, 5, 10, 6, 1, 0, 4, 8, 3, 0, 2, 6, 11, 5, 1, 0, 3, 7, 4, 0, 2, 5, 9, 3, 0, 1
    $width = 24
    foreach ($isOutline in $true, $false) {
        for ($column = 0; $column -lt $width; $column++) {
            for ($row = 0; $row -lt $length - $tears[$column]; $row += 0.5) {
                $part = $row / $length
                $x = $left + $column * (1 + 0.15 * $part) - $sway * $part * $part - 3 * $part
                if ($isOutline) {
                    foreach ($side in @(-1, 0), @(1, 0), @(0, 1), @(0, -1)) { Set-Letter $bitmap ([int][Math]::Floor($x + $side[0])) ([int][Math]::Floor($top + $row + $side[1])) 'k' }
                    continue
                }
                $fold = [Math]::Sin($column * 0.9 + $part * 1.5)
                Set-Letter $bitmap ([int][Math]::Floor($x)) ([int][Math]::Floor($top + $row)) $(if ($fold -gt 0.45) { 'y' } elseif ($fold -gt -0.4) { 'v' } else { 'u' })
            }
        }
    }
}

function Add-BurningEyes($bitmap, [double]$left, [double]$top) {
    foreach ($eye in @(20, 25), @(35, 26)) {
        $x = $left + $eye[0]; $y = $top + $eye[1]
        # Flames go up and back
        Add-Glow $bitmap ($x - 1) ($y - 2) 2.6 'e'
        Add-Glow $bitmap ($x - 3) ($y - 5) 1.5 'e'
        Add-Glow $bitmap ($x - 4) ($y - 8) 0.8 'e'
        Add-Glow $bitmap $x $y 2.4 'f'
        Add-Glow $bitmap $x $y 1.2 'i'
    }
}

function Add-Glow($bitmap, [double]$x, [double]$y, [double]$radius, [string]$letter) {
    for ($row = [int][Math]::Floor($y - $radius); $row -le $y + $radius; $row++) {
        for ($column = [int][Math]::Floor($x - $radius); $column -le $x + $radius; $column++) {
            if (($column + 0.5 - $x) * ($column + 0.5 - $x) + ($row + 0.5 - $y) * ($row + 0.5 - $y) -le $radius * $radius) { Set-Letter $bitmap $column $row $letter }
        }
    }
}

# Returns the sprite, and that of the eyes alone, in a frame of the same size
# $bow: how far the head is to the front and down. $isCarried: whether the sword goes behind the head
function New-King([hashtable]$pose, [int]$width = $KingWidth, [int]$height = $KingHeight, [double]$middle = $KingWidth / 2, $hipY = $null) {
    $bitmap = [System.Drawing.Bitmap]::new($width, $height)
    $eyes = [System.Drawing.Bitmap]::new($width, $height)
    $near = [double[]]$pose.NearLeg; $far = [double[]]$pose.FarLeg
    $bow = if ($pose.Bow) { $pose.Bow } else { @(0, 0) }
    $lean = $bow[0] / 2
    if ($null -eq $hipY) { $hipY = $height - 2 * [Math]::Max((Get-FootDepth $near), (Get-FootDepth $far)) }
    $top = [int][Math]::Round($hipY - 24 + $bow[1] / 3)
    $left = [int][Math]::Round($middle - 40)
    $nearShoulder = @(($left + 28 + $lean), ($top + 8))
    $farShoulder = @(($left + 48 + $lean), ($top + 7))
    $hand = Get-Hand $nearShoulder $pose.NearArm

    if ($pose.Cape -ne 0) { Add-Cape $bitmap ($left + 20 + $lean) ($top + 3) $pose.Cape $pose.Sway }
    Add-KingArm $bitmap $farShoulder $pose.FarArm $false
    Add-KingLeg $bitmap @(($left + 42), $hipY) $far $false
    Add-KingLeg $bitmap @(($left + 36), $hipY) $near $true
    Add-Rows $bitmap ($left + 24 + [int]$lean) $top $bigTorso
    if ($pose.IsCarried) { Add-Greatsword $bitmap $hand $pose.Sword $BladeLength 1.3 }
    $headLeft = $left + 22 + $bow[0]; $headTop = $top - 40 + $bow[1]
    Add-Rows $bitmap $headLeft $headTop $bigHead
    Add-Rows $bitmap ($headLeft + 5) ($headTop - 6) $crown
    if (-not $pose.IsCarried) { Add-Greatsword $bitmap $hand $pose.Sword $(if ($pose.Blade) { $pose.Blade } else { $BladeLength }) 1.3 }
    Add-KingArm $bitmap $nearShoulder $pose.NearArm $true
    Add-Rows $bitmap ($left + 18 + [int]$lean) $top $bigPauldron
    Add-BurningEyes $eyes $headLeft $headTop
    return $bitmap, $eyes
}

# Puts frames side by side
function Join-Frames([object[]]$frames) {
    $sheet = [System.Drawing.Bitmap]::new($KingWidth * $frames.Count, $KingHeight)
    $graphics = [System.Drawing.Graphics]::FromImage($sheet)
    for ($i = 0; $i -lt $frames.Count; $i++) { $graphics.DrawImage($frames[$i], [System.Drawing.Rectangle]::new($i * $KingWidth, 0, $KingWidth, $KingHeight)) }
    $graphics.Dispose()
    return $sheet
}

function Get-KingLeg([double]$phase, [double]$reach) { return , [double[]]@((8 + $reach * [Math]::Cos($phase)), (12 + 1.5 * $reach * [Math]::Max(0.0, -[Math]::Sin($phase)))) }

$standing = @{ NearLeg = @(-10, 2); FarLeg = @(16, 8); NearArm = @(35, 85); FarArm = @(20, 50); Sword = 246; IsCarried = $true; Cape = 52; Sway = 0 }
$poses = [System.Collections.Generic.List[hashtable]]::new()
$poses.Add($standing)
foreach ($isCharging in $false, $true) {
    for ($frame = 0; $frame -lt $Frames; $frame++) {
        $phase = 2 * [Math]::PI * $frame / $Frames
        $wave = [Math]::Sin($phase * 2)
        $pose = @{ NearLeg = (Get-KingLeg $phase 28); FarLeg = (Get-KingLeg ($phase + [Math]::PI) 28); NearArm = @((35 + 5 * [Math]::Cos($phase)), 85)
            FarArm = @((-6 - 30 * [Math]::Cos($phase)), 50); Sword = 246; IsCarried = $true; Cape = 52; Sway = (8 + 3 * $wave) }
        if ($isCharging) {
            $pose.NearLeg = Get-KingLeg $phase 42; $pose.FarLeg = Get-KingLeg ($phase + [Math]::PI) 42
            $pose.NearArm = @(-40, 15); $pose.FarArm = @(40, 70); $pose.Sword = -80; $pose.IsCarried = $false; $pose.Bow = @(12, 10); $pose.Sway = 24 + 4 * $wave; $pose.Blade = 48
        }
        $poses.Add($pose)
    }
}
$poses.Add(@{ NearLeg = @(-24, 4); FarLeg = @(26, 14); NearArm = @(160, 10); FarArm = @(40, 40); Sword = 226; Cape = 52; Sway = 4; Bow = @(-3, 0) })
$poses.Add(@{ NearLeg = @(-34, 4); FarLeg = @(40, 30); NearArm = @(70, 4); FarArm = @(-30, 30); Sword = 74; Cape = 52; Sway = 14; Bow = @(6, 4) })
$poses.Add(@{ NearLeg = @(-30, 8); FarLeg = @(50, 55); NearArm = @(-45, 15); FarArm = @(45, 60); Sword = -70; Cape = 48; Sway = 6; Bow = @(12, 14); Blade = 48 })
$poses.Add(@{ NearLeg = @(-14, 14); FarLeg = @(34, 44); NearArm = @(35, 30); FarArm = @(20, 60); Sword = 6; Cape = 48; Sway = 0; Bow = @(8, 16); Blade = 48 })

$bodies = @(); $glows = @()
foreach ($pose in $poses) { $body, $glow = New-King $pose; $bodies += $body; $glows += $glow }

# The path of the blade, over the pose after the blow. The center is the shoulder
$swing = $bodies[18]
for ($angle = 80.0; $angle -lt 165; $angle += 0.4) {
    $part = ($angle - 80) / 85
    for ($radius = 62 + 6 * $part; $radius -lt 74; $radius += 0.5) {
        $point = Get-End @(71, ($KingHeight - 48)) $angle $radius
        $x = [int][Math]::Floor($point[0]); $y = [int][Math]::Floor($point[1])
        if ($x -ge 0 -and $x -lt $KingWidth -and $y -ge 0 -and $swing.GetPixel($x, $y).A -eq 0) { $swing.SetPixel($x, $y, [System.Drawing.Color]::FromArgb([int](170 * (1 - $part)), 246, 232, 214)) }
    }
}
# What he sees while he is stunned
foreach ($star in @(84, 46), @(101, 39), @(118, 47)) {
    foreach ($arm in @(0, 0, 'i'), @(-1, 0, 'g'), @(1, 0, 'g'), @(0, -1, 'g'), @(0, 1, 'g'), @(-2, 0, 'b'), @(2, 0, 'b'), @(0, -2, 'b'), @(0, 2, 'b')) { Set-Letter $bodies[20] ($star[0] + $arm[0]) ($star[1] + $arm[1]) $arm[2] }
}

$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Skeleton King')).FullName
$hurt = [System.Drawing.Bitmap]::new($KingWidth, $KingHeight)
for ($y = 0; $y -lt $KingHeight; $y++) {
    for ($x = 0; $x -lt $KingWidth; $x++) {
        $color = $bodies[0].GetPixel($x, $y)
        if ($color.A -gt 0) { $hurt.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
    }
}
Save-Sprite $hurt (Join-Path $OutDir 'Damage.png')
Save-Sprite (Join-Frames $bodies[1..8]) (Join-Path $OutDir 'Walk.png')
Save-Sprite (Join-Frames $bodies[9..16]) (Join-Path $OutDir 'Charge.png')
Save-Sprite (Join-Frames $glows) (Join-Path $OutDir 'Eyes.png')
Save-Sprite $bodies[0] (Join-Path $OutDir 'Skeleton King.png')
Save-Sprite $bodies[17] (Join-Path $OutDir 'Raise.png')
Save-Sprite $bodies[18] (Join-Path $OutDir 'Swing.png')
Save-Sprite $bodies[19] (Join-Path $OutDir 'Brace.png')
Save-Sprite $bodies[20] (Join-Path $OutDir 'Stunned.png')

# The throne, 4x5 tiles, seen from the side: a back of long bones with a skull on top, and a seat on more of them
$ThroneWidth = 64
$ThroneHeight = 80
$skull = @(
    '...kkkkkk...',
    '.kkcccccckk.',
    '.kccccccccnk',
    'kcccccccccnk',
    'kckkkcckkknk',
    'kckkkcckkknk',
    'kcckccckcnnk',
    '.kcccknccnk.',
    '..kkccccnk..',
    '...kcncnk...',
    '....kkkk....')
$throne = [System.Drawing.Bitmap]::new($ThroneWidth, $ThroneHeight)
Add-Limb $throne @(@(@(3, 74), @(60, 74), 4.6, 'msx'), @(@(6, 68), @(54, 68), 2.6, 'lms'))
foreach ($bone in @(@(8, 66), @(4, 6)), @(@(20, 66), @(17, 3)), @(@(14, 66), @(10, 0))) {
    Add-Limb $throne @(@($bone[0], $bone[1], 2.4, 'ccn'), @($bone[1], $bone[1], 3.4, 'ccn'))
}
foreach ($y in 24, 36, 48) { Add-Limb $throne @(@(@(4, $y), @(21, ($y - 2)), 1.8, 'cnn'), @(@(4, $y), @(4, $y), 2.8, 'ccn'), @(@(21, ($y - 2)), @(21, ($y - 2)), 2.8, 'ccn')) }
Add-Limb $throne @(@(@(12, 58), @(44, 58), 4.4, 'yvu'), @(@(12, 63), @(46, 63), 2.0, 'gbd'))
Add-Limb $throne @(@(@(42, 64), @(44, 72), 2.4, 'ccn'), @(@(44, 72), @(44, 72), 3.2, 'ccn'))
Add-Rows $throne 6 6 $skull
$throneDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Bone Throne')).FullName
Save-Sprite ([System.Drawing.Bitmap]$throne.Clone()) (Join-Path $throneDir 'BoneThrone.png')

# Asleep, or whatever it is that skeletons do, with the sword in front of him
$seated, $unused = New-King @{ NearLeg = @(76, 70); FarLeg = @(88, 78); NearArm = @(35, 45); FarArm = @(45, 45); Sword = 4; Blade = 30; Cape = 0; Bow = @(3, 12) } $ThroneWidth $ThroneHeight 27 57
Save-Sprite ([System.Drawing.Bitmap]$seated.Clone()) (Join-Path $throneDir 'BoneThroneKing.png')

function Save-Scaled($bitmap, [int]$width, [int]$height, [string]$path) {
    $icon = [System.Drawing.Bitmap]::new(32, 32)
    $graphics = [System.Drawing.Graphics]::FromImage($icon)
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.DrawImage($bitmap, [System.Drawing.Rectangle]::new((32 - $width) / 2, (32 - $height) / 2, $width, $height))
    $graphics.Dispose()
    Save-Sprite $icon $path
}
Save-Scaled $throne 26 32 (Join-Path $ContentDir 'UI\UIBoneThrone.png')

# The sword points to the top left, like all that are swung
foreach ($file in @('Items\King''s Greatsword\KingsGreatsword.png', 40, 0.9), @('UI\UIKingsGreatsword.png', 32, 0.8)) {
    $path = Join-Path $ContentDir $file[0]
    [void](New-Item -ItemType Directory -Force (Split-Path $path))
    $sword = [System.Drawing.Bitmap]::new($file[1], $file[1])
    $grip = $file[1] - 9
    Add-Greatsword $sword @($grip, $grip) 225 (($grip - 2) * [Math]::Sqrt(2)) $file[2]
    Save-Sprite $sword $path
}

$helmet = @(
    '................',
    '.kk....kk....kk.',
    'kwgk..kwgk..kwgk',
    'kggk.kkggkk.kggk',
    'kggbkkggbbkkggbk',
    'kgggbbggggbbggbk',
    'kggkkggkkggkkgbk',
    'kbgkrrkkrrkkrrbk',
    'kbbbkkbbkkbbkkdk',
    'kddddddddddddddk',
    '.klhhllmmllmmsk.',
    '.klhkkkkkkkkmsk.',
    '.klmk......ksxk.',
    '.kmmk......ksxk.',
    '..kk........kk..',
    '................')
foreach ($file in @('Items\Crown of the Skeleton King\CrownOfTheSkeletonKing.png', 1), @('UI\UICrownOfTheSkeletonKing.png', 2)) {
    $path = Join-Path $ContentDir $file[0]
    [void](New-Item -ItemType Directory -Force (Split-Path $path))
    $rows = if ($file[1] -eq 2) { Get-Doubled $helmet } else { $helmet }
    $icon = [System.Drawing.Bitmap]::new(16 * $file[1], 16 * $file[1])
    Add-Rows $icon 0 0 $rows
    Save-Sprite $icon $path
}
