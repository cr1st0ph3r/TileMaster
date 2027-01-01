# Generates the sprites of the cave bat, of the fungal one: the same with other colors, a mushroom for a hat and spots on the wings,
# and of the void and lava ones and the familiar, the companion, which only have other colors. Also the icons of the bat fang and its whistle.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCaveBatSprites.ps1
# Sprites face right, like every other mob.
#
# <Name>.png    hanging from the ceiling, which is right above the sprite
# Walk.png      4 frames, flapping: wings up, level, down, level
# Damage.png    wings level, reddened
param(
    [string]$EntitiesDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$EntitiesDir = (Resolve-Path $EntitiesDir).Path
$FrameWidth = 32
$FrameHeight = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 30 22 34       # outline
$colors['b'] = New-Color 74 54 70       # fur, from dark to light
$colors['f'] = New-Color 108 80 94
$colors['F'] = New-Color 146 112 118
$colors['w'] = New-Color 88 52 72       # skin of the wings
$colors['W'] = New-Color 126 76 92
$colors['e'] = New-Color 255 206 92     # eyes
$colors['t'] = New-Color 240 236 226    # teeth

# Close to those of the other fungal mobs, see GenerateFungalSprites.ps1
$fungalColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$fungalColors['o'] = New-Color 14 36 46
$fungalColors['b'] = New-Color 58 62 66
$fungalColors['f'] = New-Color 84 104 102
$fungalColors['F'] = New-Color 124 158 146
$fungalColors['w'] = New-Color 18 78 78
$fungalColors['W'] = New-Color 34 118 106
$fungalColors['e'] = New-Color 200 255 130
$fungalColors['t'] = New-Color 240 236 226
$fungalColors['d'] = New-Color 16 84 78       # cap
$fungalColors['c'] = New-Color 36 158 134
$fungalColors['C'] = New-Color 104 218 170
$fungalColors['s'] = New-Color 214 255 222    # spots

# Close to those of the other void mobs, see GenerateVoidSprites.ps1
$voidColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$voidColors['o'] = New-Color 14 8 24
$voidColors['b'] = New-Color 32 22 48
$voidColors['f'] = New-Color 52 38 76
$voidColors['F'] = New-Color 84 64 116
$voidColors['w'] = New-Color 54 26 92
$voidColors['W'] = New-Color 92 50 146
$voidColors['e'] = New-Color 255 92 246
$voidColors['t'] = New-Color 240 226 255

# Close to those of the other lava mobs, see GenerateUnderworldSprites.ps1
$lavaColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$lavaColors['o'] = New-Color 28 14 14
$lavaColors['b'] = New-Color 54 38 38
$lavaColors['f'] = New-Color 82 58 54
$lavaColors['F'] = New-Color 134 72 48
$lavaColors['w'] = New-Color 190 62 20
$lavaColors['W'] = New-Color 255 150 48
$lavaColors['e'] = New-Color 255 236 120
$lavaColors['t'] = New-Color 255 244 220

# Bright, to tell the friend from the enemies
$familiarColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$familiarColors['o'] = New-Color 38 52 92
$familiarColors['b'] = New-Color 150 166 200
$familiarColors['f'] = New-Color 204 216 236
$familiarColors['F'] = New-Color 246 250 255
$familiarColors['w'] = New-Color 62 126 204
$familiarColors['W'] = New-Color 118 190 246
$familiarColors['e'] = New-Color 40 60 130
$familiarColors['t'] = New-Color 255 255 255

$roosting = @(
    '.............oo.oo..............',
    '.............ob.bo..............',
    '............oobbboo.............',
    '...........owobfbowo............',
    '...........oWwobowWo............',
    '..........owWwobowWwo...........',
    '..........owWwobowWwo...........',
    '..........owWwobowWwo...........',
    '..........owWwobowWwo...........',
    '..........owwwobowwwo...........',
    '...........owwobowwo............',
    '...........oowfbfwoo............',
    '............obeFebo.............',
    '............obfffbo.............',
    '............oboooboo............',
    '.............o...o..............')

$up = @(
    '...oo......................oo...',
    '..oWwo....................owWo..',
    '..oWWwo.....o....o.......owWWo..',
    '.owWWWwo....oo..oo......owWWWwo.',
    '.owWwWWwo...obooboo....owWWwWwo.',
    '.owWwWWWwoo.obffffbo.oowWWWwWwo.',
    '.owwowWwWWwoobffefeowwWWwWwowwo.',
    '..oo.owwwWWwbfffffFowWWwwwo.oo..',
    '......oowwwwbffftFtowwwwoo......',
    '........ooowbfFFFFbwooo.........',
    '...........obffFFfbo............',
    '............obfffbo.............',
    '.............obbbo..............',
    '.............o.o.o..............',
    '................................',
    '................................')

$level = @(
    '................................',
    '................................',
    '............o....o..............',
    '............oo..oo..............',
    '............obooboo.............',
    '..oooooooo..obffffbo..oooooooo..',
    '.owWWWWWWwooobffefeooowWWWWWWwo.',
    'owWWwWWWwWWwbfffffFbwWWwWWWwWWwo',
    'owWwwwWwwwWwbffftFtbwWwwwWwwwWwo',
    'owwo.owo.owwbfFFFFfbwwo.owo.owwo',
    '.oo...o...oobffFFffboo...o...oo.',
    '............obfffbo.............',
    '.............obbbo..............',
    '.............o.o.o..............',
    '................................',
    '................................')

$down = @(
    '................................',
    '............o....o..............',
    '............oo..oo..............',
    '............obooboo.............',
    '............obffffbo............',
    '.........oooobffefeoooo.........',
    '.......oowWWbfffffFbWWwoo.......',
    '......owWWWwbffftFtbwWWWwo......',
    '.....owWWwWwbfFFFFfbwWwWWwo.....',
    '....owWWwwWwobffFFbowWwwWWwo....',
    '....owWwo.owoobfffoowo.owWwo....',
    '...owWWo...oo.obbbo.oo..oWWwo...',
    '...owWwo.....o.o.o......owWwo...',
    '...owwo..................owwo...',
    '....oo....................oo....',
    '................................')

# The hat covers the ears
$hat = @(
    '...oooo...',
    '.ooCCsCoo.',
    'oCsCCCCcso',
    'oddcccdddo')
$hangingHat = @(
    'oddcccdddo',
    'oCsCCCsCco',
    '.oooooooo.')

# Puts the hat on a frame, and the spots on its wings
function Add-Fungi([string[]]$rows, [string[]]$hat, [int]$hatTop, [int[][]]$spots) {
    $result = $rows | ForEach-Object { , $_.ToCharArray() }
    for ($y = 0; $y -lt $hat.Count; $y++) {
        for ($x = 0; $x -lt $hat[$y].Length; $x++) {
            # Nothing of the ears shows beside it
            $result[$hatTop + $y][11 + $x] = if ($hat[$y][$x] -eq '.') { [char]'.' } else { $hat[$y][$x] }
        }
    }
    foreach ($spot in $spots) { $result[$spot[1]][$spot[0]] = [char]'s' }
    return $result | ForEach-Object { -join $_ }
}

function Add-Frame($bitmap, [int]$frame, [string[]]$rows, $colors, [bool]$isHurt) {
    if ($rows.Count -ne $FrameHeight) { throw "A frame has $($rows.Count) rows." }
    for ($y = 0; $y -lt $FrameHeight; $y++) {
        if ($rows[$y].Length -ne $FrameWidth) { throw "Row $y of frame $frame has $($rows[$y].Length) letters: $($rows[$y])" }
        for ($x = 0; $x -lt $FrameWidth; $x++) {
            $letter = [string]$rows[$y][$x]
            if ($letter -eq '.') { continue }
            $color = $colors[$letter]
            if ($isHurt) { $color = New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)) }
            $bitmap.SetPixel($frame * $FrameWidth + $x, $y, $color)
        }
    }
}

function Save-Sprite([string]$path, [object[]]$frames, $colors, [bool]$isHurt) {
    $bitmap = [System.Drawing.Bitmap]::new($FrameWidth * $frames.Count, $FrameHeight)
    for ($i = 0; $i -lt $frames.Count; $i++) { Add-Frame $bitmap $i $frames[$i] $colors $isHurt }
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

function Save-Bat([string]$name, $colors, $roosting, $up, $level, $down) {
    $folder = (New-Item -ItemType Directory -Force (Join-Path $EntitiesDir $name)).FullName
    Save-Sprite (Join-Path $folder "$name.png") @(, $roosting) $colors $false
    Save-Sprite (Join-Path $folder 'Walk.png') @($up, $level, $down, $level) $colors $false
    Save-Sprite (Join-Path $folder 'Damage.png') @(, $level) $colors $true
}

Save-Bat 'Cave Bat' $colors $roosting $up $level $down
Save-Bat 'Void Bat' $voidColors $roosting $up $level $down
Save-Bat 'Lava Bat' $lavaColors $roosting $up $level $down
Save-Bat 'Fungal Bat' $fungalColors `
    (Add-Fungi $roosting $hangingHat 13 @(@(12, 5), @(18, 8))) `
    (Add-Fungi $up $hat 1 @(@(3, 3), @(7, 6), @(26, 3), @(23, 6))) `
    (Add-Fungi $level $hat 1 @(@(3, 6), @(8, 7), @(27, 6), @(22, 7))) `
    (Add-Fungi $down $hat 0 @(@(6, 9), @(9, 7), @(25, 9), @(22, 7)))

# Nothing hurts it, so it has no Damage.png
$folder = (New-Item -ItemType Directory -Force (Join-Path $EntitiesDir 'Familiar')).FullName
Save-Sprite (Join-Path $folder 'Familiar.png') @(, $roosting) $familiarColors $false
Save-Sprite (Join-Path $folder 'Walk.png') @($up, $level, $down, $level) $familiarColors $false

$iconColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$iconColors['o'] = New-Color 70 52 44       # outline
$iconColors['d'] = New-Color 186 166 132    # bone, from dark to light
$iconColors['n'] = New-Color 232 218 186
$iconColors['l'] = New-Color 255 250 232
$iconColors['r'] = New-Color 176 52 60      # gum
$iconColors['i'] = New-Color 62 126 204     # blue ring of the whistle
$iconColors['I'] = New-Color 150 206 250
$iconColors['c'] = New-Color 150 106 62     # cord
$iconColors['h'] = New-Color 30 22 24       # hole
$icons = [ordered]@{
    'BatFang' = @(
        '................',
        '....oooooo......',
        '...orrrrrro.....',
        '...orrnnrrro....',
        '...olnnnnndo....',
        '...ollnnnndo....',
        '...ollnnnnddo...',
        '....olnnnnddo...',
        '....olnnnnddo...',
        '.....olnnnddo...',
        '.....olnnnddo...',
        '......olnndo....',
        '.......olndo....',
        '........oldo....',
        '.........oo.....',
        '................')
    'FangWhistle' = @(
        '.....cccc.......',
        '...cc....cc.....',
        '..c........c....',
        '..c.........c...',
        '..c.........c...',
        '...c.......c....',
        '...c..oooooc....',
        '....coIIIIIo....',
        '.....oiiiiio....',
        '.....olnnnndo...',
        '.....olnhhndo...',
        '......olhhndo...',
        '......olnnndo...',
        '.......olnndo...',
        '........olndo...',
        '.........ooo....')
}
foreach ($name in $icons.Keys) {
    $icon = [System.Drawing.Bitmap]::new(32, 32)
    for ($y = 0; $y -lt 32; $y++) {
        $row = $icons[$name][[Math]::Floor($y / 2)]
        if ($row.Length -ne 16) { throw "This row is not 16 wide: $row" }
        for ($x = 0; $x -lt 32; $x++) {
            $letter = [string]$row[[Math]::Floor($x / 2)]
            if ($letter -cne '.') { $icon.SetPixel($x, $y, $iconColors[$letter]) }
        }
    }
    $icon.Save((Join-Path $EntitiesDir "..\UI\UI$name.png"))
    $icon.Dispose()
}
