# Generates the sprites of the wooden bow and its arrows.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateBowSprites.ps1
#
# WoodenBow.png, UIWoodenBow.png       the bow (the same picture)
# WoodenArrow.png, FireArrow.png       the arrows in flight. They point right, the game turns them to where they fly
# UIWoodenArrow.png, UIFireArrow.png   the icons of the arrows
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

function Save-Sprite([string[]]$rows, [int]$scale, [string[]]$paths) {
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
Save-Sprite $arrow 1 'Items\Wooden Arrow\WoodenArrow.png'
Save-Sprite $fireArrow 1 'Items\Fire Arrow\FireArrow.png'
Save-Sprite $arrowIcon 2 'UI\UIWoodenArrow.png'
Save-Sprite $fireArrowIcon 2 'UI\UIFireArrow.png'
