# Generates the sprites of the potions and of what they are made with.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GeneratePotionSprites.ps1
#
# UI\UIGlassBottle.png, UI\UI<potion>.png  round flasks for the common potions, square bottles for the uncommon and big flasks for the rare
# UI\UIHealingCooldown.png                 shown while no other healing potion can be drunk
# AlchemyTable.png, UIAlchemyTable.png     a table with a stone top and flasks, 2x2 tiles
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) {
    return [System.Drawing.Color]::FromArgb(255, [Math]::Max(0, [Math]::Min(255, $r)), [Math]::Max(0, [Math]::Min(255, $g)), [Math]::Max(0, [Math]::Min(255, $b)))
}

# Each letter is a color, a dot is transparent. Case matters. L, l and d are the liquid, from light to dark
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 34 38 58       # outline
$colors['k'] = New-Color 140 90 50      # cork
$colors['K'] = New-Color 186 132 80
$colors['g'] = New-Color 150 190 206    # glass
$colors['G'] = New-Color 214 238 246
$colors['W'] = New-Color 255 255 255
$colors['y'] = New-Color 200 142 40     # gold
$colors['Y'] = New-Color 255 214 96
$colors['x'] = New-Color 214 30 40      # cross of the cooldown

$round = @(
    '................',
    '......oooo......',
    '......oKko......',
    '.....oooooo.....',
    '......oGgo......',
    '......oGgo......',
    '.....oGgggo.....',
    '....oGLllldo....',
    '...oLLllllddo...',
    '...oLWllllddo...',
    '...oLWllllddo...',
    '...oLlllllddo...',
    '...ollllldddo...',
    '....ollldddo....',
    '.....oooooo.....',
    '................')
$square = @(
    '......oooo......',
    '......oKko......',
    '.....oooooo.....',
    '......oGgo......',
    '....oooGgooo....',
    '...oGGggggggo...',
    '...oLWllllldo...',
    '...oLWllllddo...',
    '...oLlllllddo...',
    '...oLlllllddo...',
    '...oLlllllddo...',
    '...ollllldddo...',
    '...ollllldddo...',
    '...ollldddddo...',
    '....oooooooo....',
    '................')
$big = @(
    '......oooo......',
    '......oKko......',
    '....yYYYyyyy....',
    '.....oYyyyo.....',
    '......oGgo......',
    '....ooGgggoo....',
    '..ooGGggggggoo..',
    '.oLWWlllllllddo.',
    '.oLWllllllllddo.',
    '.oLlllllllldddo.',
    '.ollllllllldddo.',
    '..ollllllldddo..',
    '...oolllllddo...',
    '.....oooooo.....',
    '................',
    '................')
$cross = @(
    '................',
    '..xx............',
    '..xxx...........',
    '...xxx..........',
    '....xxx.........',
    '.....xxx........',
    '......xxx.......',
    '.......xxx......',
    '........xxx.....',
    '.........xxx....',
    '..........xxx...',
    '...........xxx..',
    '............xxx.',
    '.............xx.',
    '................',
    '................')

# Bits of ore in the liquid of the square bottle
$ore = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '........Yy......',
    '........yy......',
    '.....Yy.........',
    '.....yy.........',
    '.........Yy.....',
    '......Y..yy.....',
    '................',
    '................',
    '................')

# Eyes that shine in the liquid of the square bottle
$eyes = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '.....Y...Y......',
    '.....YY.YY......',
    '................',
    '................',
    '................',
    '................',
    '................')

# A swirl in the liquid of the big flask
$swirl = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '.....GGGG.......',
    '....G....G......',
    '....G.GG.G......',
    '....G..G.G......',
    '.....GG..G......',
    '........G.......',
    '................',
    '................',
    '................')

# A little house in the liquid of the big flask
$house = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '.......WW.......',
    '......WWWW......',
    '.....WWWWWW.....',
    '......WWWW......',
    '......WooW......',
    '......WooW......',
    '................',
    '................',
    '................',
    '................')

# A grin full of teeth and two slanted eyes in the liquid of the big flask
$grin = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '...Y......Y.....',
    '...YY....YY.....',
    '....YY..YY......',
    '................',
    '...Y.Y.Y.YY.....',
    '....YYYYYY......',
    '................',
    '................',
    '................')

function Set-Liquid([System.Drawing.Color]$light, [System.Drawing.Color]$middle, [System.Drawing.Color]$dark) {
    $colors['L'] = $light; $colors['l'] = $middle; $colors['d'] = $dark
}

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

function Save-Icon([string]$name, [object[]]$layers) {
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    foreach ($layer in $layers) { Set-Sprite $icon $layer 0 0 2 }
    $icon.Save((Join-Path $ContentDir "UI\UI$name.png"))
    $icon.Dispose()
}

Set-Liquid (New-Color 214 238 246) (New-Color 172 208 222) (New-Color 124 166 186)
Save-Icon 'GlassBottle' @(, $round)
Set-Liquid (New-Color 255 132 120) (New-Color 220 40 52) (New-Color 146 18 44)
Save-Icon 'HealingPotion' @(, $round)
Save-Icon 'GreaterHealingPotion' @(, $big)
Set-Liquid (New-Color 132 190 255) (New-Color 44 98 226) (New-Color 24 48 150)
Save-Icon 'ManaPotion' @(, $round)
Set-Liquid (New-Color 190 246 120) (New-Color 86 194 70) (New-Color 34 124 62)
Save-Icon 'SwiftnessPotion' @(, $round)
Set-Liquid (New-Color 176 188 210) (New-Color 108 120 150) (New-Color 66 74 104)
Save-Icon 'IronskinPotion' @(, $square)
Set-Liquid (New-Color 255 255 236) (New-Color 250 240 150) (New-Color 214 190 84)
Save-Icon 'GlowPotion' @(, $square)
Set-Liquid (New-Color 206 176 255) (New-Color 140 90 214) (New-Color 86 48 150)
Save-Icon 'SpelunkerPotion' @($square, $ore)
Set-Liquid (New-Color 196 72 72) (New-Color 122 26 40) (New-Color 70 14 32)
Save-Icon 'HunterPotion' @($square, $eyes)
Set-Liquid (New-Color 255 214 96) (New-Color 250 120 30) (New-Color 186 52 20)
Save-Icon 'LavaWardPotion' @(, $big)
Set-Liquid (New-Color 150 214 255) (New-Color 108 84 232) (New-Color 62 34 156)
Save-Icon 'WanderlustPotion' @($big, $swirl)
Set-Liquid (New-Color 255 226 130) (New-Color 236 164 50) (New-Color 172 98 26)
Save-Icon 'PotionOfReturn' @($big, $house)
Set-Liquid (New-Color 176 60 92) (New-Color 92 22 62) (New-Color 46 10 40)
Save-Icon 'NightmarePotion' @($big, $grin)
# Those made from fish
Set-Liquid (New-Color 176 236 214) (New-Color 62 164 142) (New-Color 26 98 96)
Save-Icon 'AnglerPotion' @(, $square)
Set-Liquid (New-Color 250 226 164) (New-Color 206 158 84) (New-Color 146 98 46)
Save-Icon 'ThornsPotion' @(, $square)
Set-Liquid (New-Color 255 222 226) (New-Color 232 164 180) (New-Color 176 104 132)
Save-Icon 'CalmPotion' @(, $square)
Set-Liquid (New-Color 236 228 255) (New-Color 176 150 250) (New-Color 112 88 206)
Save-Icon 'ClarityPotion' @(, $big)
Set-Liquid (New-Color 176 160 164) (New-Color 134 116 122) (New-Color 92 78 86)
Save-Icon 'HealingCooldown' @($round, $cross)

# --- Alchemy table ---

$Size = 32
$TopY = 14        # table top
$TopBottom = 19
$outline = New-Color 44 28 28

# Always the same value for the same position, from 0 to 1
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}

function Test-Table([int]$x, [int]$y) {
    if ($x -lt 0 -or $x -ge $Size -or $y -lt $TopY -or $y -ge $Size) { return $false }
    if ($y -le $TopBottom) { return $true }
    if (($x -ge 2 -and $x -le 7) -or ($x -ge 24 -and $x -le 29)) { return $true }     # legs
    return $x -gt 7 -and $x -lt 24 -and $y -ge 25 -and $y -le 28                       # shelf between them
}

$table = [System.Drawing.Bitmap]::new($Size, $Size)
for ($y = 0; $y -lt $Size; $y++) {
    for ($x = 0; $x -lt $Size; $x++) {
        if (-not (Test-Table $x $y)) { continue }
        $edge = -not (Test-Table ($x - 1) $y) -or -not (Test-Table ($x + 1) $y) -or -not (Test-Table $x ($y - 1)) -or -not (Test-Table $x ($y + 1))
        if ($edge) { $color = $outline }
        elseif ($y -le $TopBottom) {
            $shade = @(46, 24, 0, -20)[$y - $TopY - 1] + 20 * ((Get-Noise ([Math]::Floor($x / 2)) $y) - 0.5)
            $color = New-Color (128 + $shade) (132 + $shade) (146 + $shade)
        }
        else {
            # The same wood as the crafting table
            $shade = if ($x -le 7) { @(10, 0, -14, -28)[$x - 3] } elseif ($x -ge 24) { @(10, 0, -14, -28)[$x - 25] } else { -26 }
            if ($y -le $TopBottom + 2) { $shade -= 28 }
            $shade += 14 * ((Get-Noise $x ([Math]::Floor($y / 3))) - 0.5)
            $color = New-Color (150 + $shade) (94 + $shade * 0.8) (52 + $shade * 0.55)
        }
        $table.SetPixel($x, $y, $color)
    }
}
Set-Liquid (New-Color 176 246 170) (New-Color 70 190 110) (New-Color 28 120 84)
Set-Sprite $table @(
    '....oooo....',
    '....oGgo....',
    '....oGgo....',
    '....oGgo....',
    '...oGgggo...',
    '..oGgggggo..',
    '.oGWgggggdo.',
    '.oLWllllddo.',
    '.oLlllllddo.',
    '.ollllldddo.',
    '..ollldddo..',
    '...oooooo...') 1 3 1
Set-Liquid (New-Color 255 132 120) (New-Color 220 40 52) (New-Color 146 18 44)
Set-Sprite $table @(
    '..oooo..',
    '..oKko..',
    '..oGgo..',
    '.oGgggo.',
    'oLWllldo',
    'oLlllddo',
    'ollldddo',
    '.oooooo.') 13 7 1
Set-Liquid (New-Color 206 176 255) (New-Color 140 90 214) (New-Color 86 48 150)
Set-Sprite $table @(
    '.oooo.',
    '.oKko.',
    '.oGgo.',
    'oGgggo',
    'oLlldo',
    'oLlldo',
    'oLlldo',
    'ollddo',
    'ollddo',
    'oooooo') 23 5 1
$TableDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Alchemy Table')).FullName
$table.Save((Join-Path $TableDir 'AlchemyTable.png'))
$table.Save((Join-Path $ContentDir 'UI\UIAlchemyTable.png'))
$table.Dispose()
