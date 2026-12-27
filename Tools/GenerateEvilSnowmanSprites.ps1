# Generates the sprites of the evil snowman, of the snowball it throws, and the icon of the frozen core it leaves.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateEvilSnowmanSprites.ps1
# Sprites face right, like every other mob.
#
# Evil Snowman.png  standing
# Walk.png          4 frames, swaying from side to side
# Throw.png         the arm up with a snowball
# Damage.png        standing, reddened
# Snowball.png      what it throws
# UIFrozenCore.png  the icon
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$OutDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Entities\Evil Snowman')).FullName
$FrameWidth = 32
$FrameHeight = 48

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters. Close to those of the snow and the ice, see GenerateTundraSprites.ps1
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 28 40 66       # outline
$colors['d'] = New-Color 128 156 196    # snow, from dark to light
$colors['s'] = New-Color 176 200 226
$colors['S'] = New-Color 226 236 247
$colors['W'] = New-Color 255 255 255
$colors['k'] = New-Color 22 20 32       # coal
$colors['r'] = New-Color 255 64 40      # eyes
$colors['y'] = New-Color 255 206 92
$colors['c'] = New-Color 232 122 36     # carrot
$colors['C'] = New-Color 172 76 24
$colors['b'] = New-Color 104 66 40      # sticks
$colors['B'] = New-Color 62 38 28
$colors['n'] = New-Color 34 78 158      # ice
$colors['i'] = New-Color 64 140 216
$colors['I'] = New-Color 136 210 248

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

# A ball of snow with the light from the upper left
function Add-Ball($bitmap, [double]$centerX, [double]$centerY, [double]$radiusX, [double]$radiusY) {
    for ($y = [int][Math]::Floor($centerY - $radiusY); $y -le $centerY + $radiusY; $y++) {
        for ($x = [int][Math]::Floor($centerX - $radiusX); $x -le $centerX + $radiusX; $x++) {
            $dx = ($x - $centerX) / $radiusX
            $dy = ($y - $centerY) / $radiusY
            $distance = [Math]::Sqrt($dx * $dx + $dy * $dy)
            if ($distance -gt 1) { continue }
            $edge = 1 - 1.15 / [Math]::Min($radiusX, $radiusY)
            $light = -0.55 * $dx - 0.75 * $dy
            $letter = if ($distance -gt $edge) { 'o' } elseif ($light -gt 0.3) { 'W' } elseif ($light -gt -0.15) { 'S' } elseif ($light -gt -0.5) { 's' } else { 'd' }
            Set-Letter $bitmap $x $y $letter
        }
    }
}

# $sway: how far the head leans to a side, and the body half of it. $bob: how far down they are
function New-Snowman([int]$sway, [int]$bob, [bool]$isThrowing) {
    $bitmap = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
    $body = [int][Math]::Truncate($sway / 2)

    # The far arm, behind the body
    if (-not $isThrowing) {
        Add-Rows $bitmap (21 + $body) (17 + $bob) @(
            '.......b.b',
            '.......bb.',
            '.....bbBb.',
            '...bbBB..b',
            'bbbBB.....',
            'BBB.......')
    }

    Add-Ball $bitmap 15.5 37.5 10.6 10.4
    Add-Ball $bitmap (15.5 + $body) (24.5 + $bob) 8.4 7.6
    Add-Ball $bitmap (15.5 + $sway) (12.5 + $bob) 7.4 7.2

    # Buttons of coal, and a crack where the cold shines
    Add-Rows $bitmap (18 + $body) (21 + $bob) @('kk', 'kk', '..', '..', 'kk', 'kk')
    Add-Rows $bitmap 11 34 @(
        'n....',
        'in...',
        '.In..',
        '.iIn.',
        '..In.',
        '..in.',
        '...n.')

    # Spikes of ice on the head
    Add-Rows $bitmap (8 + $sway) (0 + $bob) @(
        '......o........',
        '.....oIo...o...',
        '..o..oIo..oIo..',
        '.oIo.oIio.oIo..',
        '.oIiooIioooIio.',
        '..oIioIiioIio..',
        '..oiinIinniio..')

    # The face: angry brows, burning eyes, a crooked carrot and teeth
    Add-Rows $bitmap (12 + $sway) (8 + $bob) @(
        'kk......',
        '.kkk..kk',
        '.kry.kry',
        '.krr.krr')
    Add-Rows $bitmap (18 + $sway) (11 + $bob) @(
        '.oooo....',
        'occccooo.',
        'oCCccccco',
        '.oCCCooo.',
        '..ooo....')
    Add-Rows $bitmap (12 + $sway) (15 + $bob) @(
        'k.......',
        'kkWkWkk.',
        '.kkkkkWk',
        '..WkWkk.')

    # The near arm
    if ($isThrowing) {
        Add-Rows $bitmap (2 + $body) (6 + $bob) @(
            '..oooo..',
            '.oWWSSo.',
            'oWWSSSso',
            'oWSSSsso',
            'oSSSssdo',
            '.osssdo.',
            'b.oooob.',
            'Bb.bbB..',
            '.BbbB...',
            '..bB....',
            '..bB....',
            '..bB....',
            '..bbB...',
            '...bB...',
            '...bbB..',
            '....bbBB',
            '.....bbb')
    }
    else {
        Add-Rows $bitmap (0 + $body) (23 + $bob) @(
            '.......bbb',
            '.....bbBBB',
            '...bbBB...',
            '.bbBB.....',
            'bBbB......',
            'B.b.......',
            '..B.......')
    }
    return $bitmap
}

function Save-Sprite($bitmap, [string]$path) {
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

$standing = New-Snowman 0 0 $false

# Shown for a moment after a hit, reddened like the zombie
$hurt = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
for ($y = 0; $y -lt $FrameHeight; $y++) {
    for ($x = 0; $x -lt $FrameWidth; $x++) {
        $color = $standing.GetPixel($x, $y)
        if ($color.A -gt 0) { $hurt.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
    }
}
Save-Sprite $hurt (Join-Path $OutDir 'Damage.png')
Save-Sprite $standing (Join-Path $OutDir 'Evil Snowman.png')
Save-Sprite (New-Snowman 0 0 $true) (Join-Path $OutDir 'Throw.png')

$walk = [System.Drawing.Bitmap]::new($FrameWidth * 4, $FrameHeight)
$sways = -2, 0, 2, 0
$bobs = 1, 0, 1, 0
for ($frame = 0; $frame -lt 4; $frame++) {
    $step = New-Snowman $sways[$frame] $bobs[$frame] $false
    for ($y = 0; $y -lt $FrameHeight; $y++) {
        for ($x = 0; $x -lt $FrameWidth; $x++) { $walk.SetPixel($frame * $FrameWidth + $x, $y, $step.GetPixel($x, $y)) }
    }
    $step.Dispose()
}
Save-Sprite $walk (Join-Path $OutDir 'Walk.png')

$snowball = [System.Drawing.Bitmap]::new(8, 8)
Add-Rows $snowball 0 0 @(
    '..oooo..',
    '.oWWSSo.',
    'oWWSSSso',
    'oWSSSsso',
    'oSSSssdo',
    'oSsssddo',
    '.osdddo.',
    '..oooo..')
Save-Sprite $snowball (Join-Path $OutDir 'Snowball.png')

# A crystal with a light inside, twice as big as it is drawn here
$core = @(
    '.......oo.......',
    '......oIIo......',
    '..oo..oIio..oo..',
    '..oIooIiinooIo..',
    '...oIIiiiiiio...',
    '...oIiIIIIiio...',
    '..oIiIWWWIino...',
    '.oIIiIWyWWIiino.',
    '.oiiiIWWyWIinno.',
    '...oiIWWWWIino..',
    '...oiiIIIIiio...',
    '...oiiiiiinno...',
    '..oioonIinooio..',
    '..oo..oino..oo..',
    '......onno......',
    '.......oo.......')
$icon = [System.Drawing.Bitmap]::new(32, 32)
for ($y = 0; $y -lt 32; $y++) {
    for ($x = 0; $x -lt 32; $x++) {
        $letter = [string]$core[[Math]::Floor($y / 2)][[Math]::Floor($x / 2)]
        if ($letter -ne '.') { Set-Letter $icon $x $y $letter }
    }
}
Save-Sprite $icon (Join-Path $ContentDir 'UI\UIFrozenCore.png')
