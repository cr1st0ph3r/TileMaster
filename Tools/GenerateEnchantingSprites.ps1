# Generates the sprites of the enchanting table and the scrolls.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateEnchantingSprites.ps1
#
# EnchantingTable.png, UIEnchantingTable.png     a table with an open scroll and a floating crystal, 2x2 tiles
# UI\UIScrollOf<enchantment>.png                 an open scroll, with a rune in the color of the enchantment
# UI\UISlotScroll.png                            the outline of the empty slot for the scroll
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters. r and R are the rune, dark and light
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 58 38 30       # outline
$colors['p'] = New-Color 242 226 184    # paper
$colors['q'] = New-Color 214 190 140    # its shade
$colors['s'] = New-Color 170 138 92     # the rolls at its ends
$colors['W'] = New-Color 178 116 68     # wood, from light to dark
$colors['w'] = New-Color 146 92 52
$colors['d'] = New-Color 108 66 40
$colors['V'] = New-Color 132 74 168     # cloth
$colors['v'] = New-Color 92 46 124
$colors['y'] = New-Color 236 192 92     # gold
$colors['A'] = New-Color 246 220 255    # crystal, from light to dark
$colors['a'] = New-Color 202 130 246
$colors['b'] = New-Color 136 70 196

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $rows.Count * $scale; $y++) {
        $row = $rows[[Math]::Floor($y / $scale)]
        if ($row.Length -ne $rows[0].Length) { throw "This row is not as wide as the others: $row" }
        for ($x = 0; $x -lt $row.Length * $scale; $x++) {
            $letter = [string]$row[[Math]::Floor($x / $scale)]
            if ($letter -cne '.') { $bitmap.SetPixel($left + $x, $top + $y, $colors[$letter]) }
        }
    }
}

$scroll = @(
    '................',
    '.oooooooooooooo.',
    'osssssssssssssso',
    'oqqqqqqqqqqqqqqo',
    '.oooooooooooooo.',
    '..oppppppppppo..',
    '..oppppppppppo..',
    '..oppppppppppo..',
    '..oppppppppppo..',
    '..oppppppppppo..',
    '..oqppppppppqo..',
    '.oooooooooooooo.',
    'osssssssssssssso',
    'oqqqqqqqqqqqqqqo',
    '.oooooooooooooo.',
    '................')

# The runes are 8 x 6 and go on the paper
$scrolls = [ordered]@{
    Ward       = @{ Dark = (30, 70, 160);  Light = (70, 130, 226);  Rune = @('.RRRRRR.', '.RrrrrR.', '.RrrrrR.', '.RrrrrR.', '..RrrR..', '...RR...') }
    Thorns     = @{ Dark = (30, 92, 40);   Light = (66, 158, 66);   Rune = @('...R....', '.R.r..R.', '..rr.r..', '...rrr..', '.Rrr..R.', '...r....') }
    Swiftness  = @{ Dark = (8, 120, 112);  Light = (32, 180, 160);  Rune = @('RR..RR..', '.rR..rR.', '..rR..rR', '..rR..rR', '.rR..rR.', 'RR..RR..') }
    Leaping    = @{ Dark = (150, 30, 50);  Light = (224, 70, 84);   Rune = @('...RR...', '..RrrR..', '.RrrrrR.', '...rr...', '...rr...', '..RRRR..') }
    Cloudstep  = @{ Dark = (64, 112, 176); Light = (126, 186, 236); Rune = @('...RR...', '..RrrR..', '.Rr..rR.', '...RR...', '..RrrR..', '.Rr..rR.') }
    Thrift     = @{ Dark = (154, 78, 10);  Light = (230, 130, 32);  Rune = @('....RRR.', '.....rR.', '....r.R.', '...r....', '.Rr.....', '.RR.....') }
    Meditation = @{ Dark = (70, 90, 130);  Light = (112, 144, 190); Rune = @('..RRRR..', '.Rr..rR.', '.r.RR.r.', '.r.RR.r.', '.Rr..rR.', '..RRRR..') }
    Embers     = @{ Dark = (196, 40, 16);  Light = (250, 140, 24);  Rune = @('...r....', '...rr.r.', '..rrrrr.', '.rrRRrr.', '.rRRRRr.', '..rRRr..') }
    Siphon     = @{ Dark = (72, 24, 128);  Light = (150, 70, 220);  Rune = @('...RR...', '..RrrR..', '..RrrR..', '.RrrrrR.', '.RrrrrR.', '..RRRR..') }
    Wrath      = @{ Dark = (120, 16, 24);  Light = (206, 44, 48);   Rune = @('.....RRR', '....RrR.', '.R.RrR..', '..RrR...', '..rRR...', '.r...R..') }
    Vitality   = @{ Dark = (184, 34, 84);  Light = (246, 96, 140);  Rune = @('.RR..RR.', 'RRrRRrrR', 'RrrrrrrR', '.RrrrrR.', '..RrrR..', '...RR...') }
    Prospecting = @{ Dark = (116, 82, 20); Light = (214, 166, 44);  Rune = @('.RRRRR..', 'R....rR.', '....r.rR', '...r...R', '..r....R', '.r......') }
}
foreach ($name in $scrolls.Keys) {
    $colors['r'] = New-Color $scrolls[$name].Dark[0] $scrolls[$name].Dark[1] $scrolls[$name].Dark[2]
    $colors['R'] = New-Color $scrolls[$name].Light[0] $scrolls[$name].Light[1] $scrolls[$name].Light[2]
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    Set-Sprite $icon $scroll 0 0 2
    Set-Sprite $icon $scrolls[$name].Rune 8 10 2
    $icon.Save((Join-Path $ContentDir "UI\UIScrollOf$name.png"))
    $icon.Dispose()
}

# --- Outline of the empty slot: a scroll in the color of the other ones (see GenerateMiningHelmetSprites.ps1) ---
$slot = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
$edge = [System.Drawing.Color]::FromArgb(255, 98, 98, 98)
for ($y = 0; $y -lt $slot.Height; $y++) {
    for ($x = 0; $x -lt $slot.Width; $x++) {
        if ([string]$scroll[[Math]::Floor($y / 2)][[Math]::Floor($x / 2)] -cne '.') { $slot.SetPixel($x, $y, $edge) }
    }
}
$slot.Save((Join-Path $ContentDir 'UI\UISlotScroll.png'))
$slot.Dispose()

# --- Table ---
$table = @(
    '...............oo...............',
    '..............oAao..............',
    '.............oAAabo.............',
    '............oAAaaabo............',
    '............oAaaabbo............',
    '............oaaaabbo............',
    '.............oaabbo.............',
    '..............oabo..............',
    '...............oo...............',
    '................................',
    '......oooooooooooooooooooo......',
    '.....osqppppppppppppppppqso.....',
    '.....osqpbbpabpppbapbbppqso.....',
    '....osqpppppppppppppppppqqso....',
    '....osqppabbpbapabbpbappqqso....',
    '....oooooooooooooooooooooooo....',
    '.oooooooooooooooooooooooooooooo.',
    'oWWWVVVVVVVVVVVVVVVVVVVVVVVVWWWo',
    'owwwVVVVVVVVVVVVVVVVVVVVVVVVwwwo',
    'oooovvvvvvvvvvvvvvvvvvvvvvvvoooo',
    '..owvvvyvvvvvvvyyvvvvvvvyvvvwo..',
    '..owvvyyyvvvvvyaayvvvvvyyyvvwo..',
    '..owvvvyvvvvvvyaayvvvvvvyvvvwo..',
    '..owvvvvvvvvvvvyyvvvvvvvvvvvwo..',
    '..owyyyyyyyyyyyyyyyyyyyyyyyywo..',
    '..owooooooooooooooooooooooodwo..',
    '..owdo....................owdo..',
    '..owdo....................owdo..',
    '..owdo....................owdo..',
    '..owdo....................owdo..',
    '..oWwdo..................oWwdo..',
    '..ooooo..................ooooo..')
$bitmap = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
Set-Sprite $bitmap $table 0 0 1
$StationDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Enchanting Table')).FullName
$bitmap.Save((Join-Path $StationDir 'EnchantingTable.png'))
$bitmap.Save((Join-Path $ContentDir 'UI\UIEnchantingTable.png'))
$bitmap.Dispose()
