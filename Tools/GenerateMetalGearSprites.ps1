# Generates the sprites of what is made of metal: the armor, swords and pickaxes of iron, copper, bronze and the metal of the void, and the ingots of copper, tin, bronze and the void.
# Also those of the wooden armor and sword, which are the same in the colors of wood, and of the cactus armor, which has spines too.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateMetalGearSprites.ps1
#
# Items\<name>\<file>.png  the item
# UI\UI<file>.png          its icon
#
# The armor is drawn here. The rest are the iron ingot, the sword and the pickaxe in other colors.
# To add a metal, add its colors to $metals and what is made of it at the end.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# From the darkest: outline, shade, middle, light and shine, and the leather of the straps
$metals = @{
    Iron   = @((New-Color 36 38 48), (New-Color 84 90 106), (New-Color 122 130 148), (New-Color 176 184 200), (New-Color 232 238 246), (New-Color 122 78 48))
    # For the tools: the plain sword and pickaxe are gray already, so these are darker to tell them apart
    DarkIron = @((New-Color 30 32 44), (New-Color 54 60 80), (New-Color 84 94 118), (New-Color 124 136 164), (New-Color 204 214 234), (New-Color 122 78 48))
    Copper = @((New-Color 58 26 22), (New-Color 134 62 40), (New-Color 184 92 56), (New-Color 224 138 92), (New-Color 255 206 168), (New-Color 84 54 42))
    Tin    = @((New-Color 56 56 60), (New-Color 134 136 130), (New-Color 178 180 170), (New-Color 214 216 204), (New-Color 252 252 244), (New-Color 122 78 48))
    Bronze = @((New-Color 50 38 20), (New-Color 112 82 34), (New-Color 156 120 50), (New-Color 202 166 82), (New-Color 246 224 152), (New-Color 104 48 40))
    Void   = @((New-Color 40 12 48), (New-Color 112 30 108), (New-Color 168 48 154), (New-Color 226 96 208), (New-Color 255 204 250), (New-Color 46 38 62))
    # For the gear of the void: nearly black, with a glint of its ore. The ingot is brighter
    DarkVoid = @((New-Color 16 8 26), (New-Color 42 24 62), (New-Color 68 38 98), (New-Color 108 60 148), (New-Color 244 120 224), (New-Color 168 48 154))
    # Not a metal, but drawn the same way. The straps are of rope
    Wood   = @((New-Color 48 30 18), (New-Color 98 64 36), (New-Color 134 92 54), (New-Color 170 122 76), (New-Color 204 160 108), (New-Color 206 186 138))
    # The greens of the cactus sword. The shine is the color of the spines
    Cactus = @((New-Color 24 52 30), (New-Color 50 102 50), (New-Color 74 138 62), (New-Color 122 186 88), (New-Color 226 224 178), (New-Color 206 186 138))
}

# In the drawings each letter is one of those colors, a dot is transparent
$letters = 'odnlwb'

$pieces = [ordered]@{
    'Helmet' = @(
        '................',
        '................',
        '.....oooooo.....',
        '...oolllllnoo...',
        '..olwwlllllnno..',
        '..olwllllllnno..',
        '.olwlllllllnndo.',
        '.ollllllllnnndo.',
        '.oddddddddddddo.',
        '.olnoooooooondo.',
        '.olno......ondo.',
        '.olno......ondo.',
        '.olnno....onndo.',
        '..onno....onno..',
        '...oo......oo...',
        '................')
    'Chestplate' = @(
        '................',
        '..ooo......ooo..',
        '.olwloo..oolndo.',
        'olwllnloolnnnddo',
        'ollllllnnnnnnddo',
        'ollolwlllnnnoddo',
        '.oooollllnnnooo.',
        '...ollwllnndo...',
        '...ollllnnndo...',
        '...oddddddddo...',
        '...ollllnnndo...',
        '...obbbbbbbbo...',
        '...ollllnnndo...',
        '....oooooooo....',
        '................',
        '................')
    'Leggings' = @(
        '................',
        '...oooooooooo...',
        '...obbbbbbbbo...',
        '...olwllnnndo...',
        '...ollllnnndo...',
        '...olllonnndo...',
        '...ollnoonndo...',
        '...ollno.onndo..',
        '...odddo.odddo..',
        '...olwno.olndo..',
        '...ollno.olndo..',
        '...ollno.olndo..',
        '...ollno.olndo..',
        '...odddo.odddo..',
        '...ooooo.ooooo..',
        '................')
    'Boots' = @(
        '................',
        '................',
        '.ooooo..ooooo...',
        '.obbbo..obbbo...',
        '.olwno..olwno...',
        '.ollno..ollno...',
        '.ollno..ollno...',
        '.odddo..odddo...',
        '.ollnoo.ollnoo..',
        '.olllnnoolllnno.',
        '.ollllndollllndo',
        '.oddddddoddddddo',
        '.ooooooooooooooo',
        '................',
        '................',
        '................')
    'Gloves' = @(
        '................',
        '.....oooooo.....',
        '....owolonlo....',
        '....olololno....',
        '....olololno.oo.',
        '....olololnoolo.',
        '....odododdoolno',
        '....olwlllnolno.',
        '....olllllnnndo.',
        '....ollllnnndo..',
        '.....ollnnndo...',
        '.....obbbbbbo...',
        '....olwllnnndo..',
        '....olllnnnndo..',
        '....oooooooooo..',
        '................')
}
foreach ($name in $pieces.Keys) {
    if ($pieces[$name].Count -ne $Tile -or ($pieces[$name] | Where-Object { $_.Length -ne $Tile })) { throw "The drawing of $name is not $Tile x $Tile" }
}

function Save-Sprite([string[]]$rows, [int]$scale, $colors, [string]$path) {
    $bitmap = [System.Drawing.Bitmap]::new($Tile * $scale, $Tile * $scale)
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            if ($letter -ne '.') { $bitmap.SetPixel($x, $y, $colors[$letters.IndexOf($letter)]) }
        }
    }
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

# Puts spines all over a drawing, in the color of the shine, but not on its outline, shade or straps
function Add-Spines([string[]]$rows) {
    for ($y = 0; $y -lt $rows.Count; $y++) {
        $row = $rows[$y].Replace('w', 'l').ToCharArray()
        for ($x = 0; $x -lt $row.Length; $x++) {
            if (($x + 2 * $y) % 5 -eq 0 -and 'ln'.Contains([string]$row[$x])) { $row[$x] = 'w' }
        }
        [string]::new($row)
    }
}

function Get-ItemPath([string]$name) {
    $dir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir "Items\$name")).FullName
    return Join-Path $dir "$($name.Replace(' ', '')).png"
}
function Get-IconPath([string]$name) { return Join-Path $ContentDir "UI\UI$($name.Replace(' ', '')).png" }

function Save-Armor([string]$metal, [string]$prefix = $metal, [string[]]$made = $pieces.Keys) {
    foreach ($piece in $made) {
        $rows = if ($metal -eq 'Cactus') { Add-Spines $pieces[$piece] } else { $pieces[$piece] }
        Save-Sprite $rows 1 $metals[$metal] (Get-ItemPath "$prefix $piece")
        Save-Sprite $rows 2 $metals[$metal] (Get-IconPath "$prefix $piece")
    }
}

# Copies a sprite with its gray parts, which are the metal, in the colors of another one. Handles and guards stay
function Convert-Metal([string]$source, [string]$metal, [string]$target) {
    $bitmap = [System.Drawing.Bitmap]::new($source)
    $result = [System.Drawing.Bitmap]::new($bitmap.Width, $bitmap.Height)
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        for ($x = 0; $x -lt $bitmap.Width; $x++) {
            $c = $bitmap.GetPixel($x, $y)
            $brightness = [Math]::Max($c.R, [Math]::Max($c.G, $c.B))
            $spread = $brightness - [Math]::Min($c.R, [Math]::Min($c.G, $c.B))
            if ($c.A -gt 0 -and $brightness -gt 95 -and $spread -lt 45) {
                $shade = if ($brightness -gt 235) { 4 } elseif ($brightness -gt 195) { 3 } elseif ($brightness -gt 145) { 2 } else { 1 }
                $new = $metals[$metal][$shade]
                $c = [System.Drawing.Color]::FromArgb($c.A, $new.R, $new.G, $new.B)
            }
            # Nothing of the wooden sword is of gold
            elseif ($metal -eq 'Wood' -and $c.A -gt 0 -and $brightness -gt 95 -and $c.G -gt 0.6 * $c.R) {
                $c = if ($brightness -gt 215) { $metals.Wood[5] } else { $metals.Wood[2] }
            }
            $result.SetPixel($x, $y, $c)
        }
    }
    $result.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)
    $result.Dispose()
    $bitmap.Dispose()
}

function Save-Recolored([string]$original, [string]$metal, [string]$name) {
    Convert-Metal (Get-ItemPath $original) $metal (Get-ItemPath $name)
    Convert-Metal (Get-IconPath $original) $metal (Get-IconPath $name)
}

foreach ($metal in 'Iron', 'Copper', 'Bronze') { Save-Armor $metal }
Save-Armor 'DarkVoid' 'Void'
Save-Armor 'Wood' 'Wooden' @('Helmet', 'Chestplate', 'Leggings')
Save-Armor 'Cactus' 'Cactus' @('Helmet', 'Chestplate', 'Leggings', 'Boots')
Save-Recolored 'Steel Sword' 'Wood' 'Wooden Sword'
foreach ($metal in 'Copper', 'Tin', 'Bronze', 'Void') { Save-Recolored 'Iron Ingot' $metal "$metal Ingot" }
foreach ($metal in 'Iron', 'Copper', 'Bronze', 'Void') {
    $colors = if ($metal -in 'Iron', 'Void') { "Dark$metal" } else { $metal }
    Save-Recolored 'Steel Sword' $colors "$metal Sword"
    Save-Recolored 'Pickaxe' $colors "$metal Pickaxe"
}
