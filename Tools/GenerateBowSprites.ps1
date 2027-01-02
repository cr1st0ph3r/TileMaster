# Generates the sprites of the bows and their arrows.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateBowSprites.ps1
#
# WoodenBow.png, UIWoodenBow.png       the wooden bow (the same picture)
# VoidBow.png, UIVoidBow.png           the void bow (the same picture)
# UIIceBow.png, IceArrow.png           the ice bow, and the arrow it makes, which is no item of its own
# WoodenArrow.png, FireArrow.png, VoidArrow.png   the arrows in flight. They point right, the game turns them to where they fly
# UIWoodenArrow.png, UIFireArrow.png, UIVoidArrow.png   the icons of the arrows
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = [System.Drawing.Color]::FromArgb(255, 58, 34, 20)     # wood, outline
$colors['m'] = [System.Drawing.Color]::FromArgb(255, 140, 88, 46)    # wood
$colors['l'] = [System.Drawing.Color]::FromArgb(255, 190, 132, 76)   # wood, light
$colors['g'] = [System.Drawing.Color]::FromArgb(255, 92, 46, 38)     # leather of the grip
$colors['s'] = [System.Drawing.Color]::FromArgb(255, 222, 216, 200)  # string
$colors['k'] = [System.Drawing.Color]::FromArgb(255, 62, 64, 74)     # stone head, outline
$colors['h'] = [System.Drawing.Color]::FromArgb(255, 168, 172, 184)  # stone head
$colors['f'] = [System.Drawing.Color]::FromArgb(255, 236, 232, 224)  # feathers
$colors['d'] = [System.Drawing.Color]::FromArgb(255, 164, 156, 150)  # feathers, shade
$colors['R'] = [System.Drawing.Color]::FromArgb(255, 200, 52, 20)    # fire, outside
$colors['O'] = [System.Drawing.Color]::FromArgb(255, 248, 132, 28)   # fire
$colors['Y'] = [System.Drawing.Color]::FromArgb(255, 255, 224, 104)  # fire, inside
# The void bow and arrow are the wooden ones in these colors
$voidColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$voidColors['o'] = [System.Drawing.Color]::FromArgb(255, 16, 8, 28)
$voidColors['m'] = [System.Drawing.Color]::FromArgb(255, 48, 32, 72)
$voidColors['l'] = [System.Drawing.Color]::FromArgb(255, 86, 60, 124)
$voidColors['g'] = [System.Drawing.Color]::FromArgb(255, 122, 66, 200)
$voidColors['s'] = [System.Drawing.Color]::FromArgb(255, 200, 160, 250)
$voidColors['k'] = [System.Drawing.Color]::FromArgb(255, 56, 24, 96)
$voidColors['h'] = [System.Drawing.Color]::FromArgb(255, 178, 122, 246)
$voidColors['f'] = [System.Drawing.Color]::FromArgb(255, 116, 82, 164)
$voidColors['d'] = [System.Drawing.Color]::FromArgb(255, 66, 44, 100)

# And these are for the ice bow and its arrow
$iceColors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$iceColors['o'] = [System.Drawing.Color]::FromArgb(255, 22, 54, 96)
$iceColors['m'] = [System.Drawing.Color]::FromArgb(255, 84, 160, 216)
$iceColors['l'] = [System.Drawing.Color]::FromArgb(255, 176, 226, 252)
$iceColors['g'] = [System.Drawing.Color]::FromArgb(255, 236, 246, 255)
$iceColors['s'] = [System.Drawing.Color]::FromArgb(255, 214, 240, 255)
$iceColors['k'] = [System.Drawing.Color]::FromArgb(255, 40, 98, 164)
$iceColors['h'] = [System.Drawing.Color]::FromArgb(255, 226, 246, 255)
$iceColors['f'] = [System.Drawing.Color]::FromArgb(255, 196, 232, 252)
$iceColors['d'] = [System.Drawing.Color]::FromArgb(255, 118, 176, 222)

$bow = @(
    '................',
    '..ooooo.........',
    '.olllmmoo.......',
    '.oosollmmoo.....',
    '...s..ooggoo....',
    '....s...oggoo...',
    '.....s...oggo...',
    '......s...ogmo..',
    '.......s...omo..',
    '........s..olmo.',
    '.........s..lmo.',
    '..........s.olo.',
    '...........sslo.',
    '............olo.',
    '............oo..',
    '................')

$arrow = @(
    'ff..........k...',
    'dff.........hk..',
    '.lmmmmmmmmmmhhhk',
    'dff.........hk..',
    'ff..........k...')

$fireArrow = @(
    '........R..R....',
    'ff.....R.ROOR...',
    'dff...R.ROOYOR..',
    '.lmmmmmmOYYYYYOR',
    'dff....R.OOYOR..',
    'ff......R.OOR...',
    '.........RR.....')

$arrowIcon = @(
    '................',
    '..........kkkkk.',
    '...........khhk.',
    '..........ohhhk.',
    '.........omhhhk.',
    '........omlo.kk.',
    '.......omlo...k.',
    '......omlo......',
    '.....omlo.......',
    '..ffomlo........',
    '.fffmlo.........',
    '.ffdlodf........',
    '.fddddff........',
    '..d.dfff........',
    '....dff.........',
    '................')

$fireArrowIcon = @(
    '.......R...R....',
    '........R.RORRR.',
    '......R..ROOOOR.',
    '........ROOYYOR.',
    '.......RROYYYOR.',
    '.......ROYYYOOR.',
    '.......ROYYOORR.',
    '......omOOOOR...',
    '.....omloRRR..R.',
    '..ffomlo....R...',
    '.fffmlo.........',
    '.ffdlodf........',
    '.fddddff........',
    '..d.dfff........',
    '....dff.........',
    '................')

function Save-Sprite([string[]]$rows, [int]$scale, [string[]]$paths, $colors = $script:colors) {
    $bitmap = [System.Drawing.Bitmap]::new($scale * $rows[0].Length, $scale * $rows.Count)
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letter]) }
        }
    }
    foreach ($path in $paths) {
        $file = Join-Path $ContentDir $path
        New-Item -ItemType Directory -Force (Split-Path $file) | Out-Null
        $bitmap.Save($file)
    }
    $bitmap.Dispose()
}

Save-Sprite $bow 2 'Items\Wooden Bow\WoodenBow.png', 'UI\UIWoodenBow.png'
Save-Sprite $bow 2 'Items\Void Bow\VoidBow.png', 'UI\UIVoidBow.png' $voidColors
Save-Sprite $bow 2 'UI\UIIceBow.png' $iceColors
Save-Sprite $arrow 1 'Items\Ice Bow\IceArrow.png' $iceColors
Save-Sprite $arrow 1 'Items\Wooden Arrow\WoodenArrow.png'
Save-Sprite $fireArrow 1 'Items\Fire Arrow\FireArrow.png'
Save-Sprite $arrow 1 'Items\Void Arrow\VoidArrow.png' $voidColors
Save-Sprite $arrowIcon 2 'UI\UIWoodenArrow.png'
Save-Sprite $arrowIcon 2 'UI\UIVoidArrow.png' $voidColors
Save-Sprite $fireArrowIcon 2 'UI\UIFireArrow.png'
