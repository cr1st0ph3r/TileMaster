# Generates the sprites of the wooden blocks, one for each kind of wood, and the logs of the woods that aren't the common one.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateWoodenBlockSprites.ps1
#
# UIWoodenBlock.png, UI<Wood>WoodBlock.png   the icons
# <Wood> Wood\<Wood>Wood.png, UI<Wood>Wood.png  the logs, which are those of Wood.png in other colors
# atlas.png  gets the common block in the fourth cell of its 7th row, and its four slopes in the 8th row. Each of the
#            other woods has a row from the 19th on, the void wood the 47th the quartz wood the 68th and the ash wood the 71st, with the block and then its slopes. Rows are added if missing;
#            nothing else in it changes
#
# The game turns slopes clockwise once per rotation when it draws them. They are saved turned the other way,
# so that the planks end up horizontal and in line with the blocks around.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# From the darkest to the lightest color of each wood: gaps between planks, and three tones of the planks. The common
# wood has the same colors as the wooden platform. Block and Slope are the column and row of the block and its first slope
$woods = @(
    @{ Name = '';       Block = @(3, 6);  Slope = @(0, 7);  Tones = @((New-Color 104 66 38), (New-Color 146 92 50), (New-Color 176 116 64), (New-Color 208 150 90)) },
    @{ Name = 'Boreal'; Block = @(0, 18); Slope = @(1, 18); Tones = @((New-Color 44 30 28), (New-Color 72 50 42), (New-Color 92 66 54), (New-Color 118 88 72)) },
    @{ Name = 'Palm';   Block = @(0, 19); Slope = @(1, 19); Tones = @((New-Color 132 90 46), (New-Color 184 136 78), (New-Color 208 162 100), (New-Color 230 192 130)) },
    @{ Name = 'Ipe';    Block = @(0, 20); Slope = @(1, 20); Tones = @((New-Color 164 134 94), (New-Color 214 188 144), (New-Color 232 210 170), (New-Color 248 233 202)) },
    @{ Name = 'Void';   Block = @(0, 46); Slope = @(1, 46); Tones = @((New-Color 18 12 28), (New-Color 44 34 62), (New-Color 62 48 86), (New-Color 90 72 122)) },
    @{ Name = 'Quartz'; Block = @(0, 67); Slope = @(1, 67); Tones = @((New-Color 116 112 150), (New-Color 164 160 194), (New-Color 190 187 216), (New-Color 224 222 242)) },
    @{ Name = 'Ash';    Block = @(0, 70); Slope = @(1, 70); Tones = @((New-Color 50 42 42), (New-Color 94 84 82), (New-Color 118 107 103), (New-Color 150 138 131)) })

# Each letter is a color, a dot is transparent. Case matters. d, n, N and h are the tones of the wood
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 44 28 28       # outline of the icon

# Four rows of planks with staggered ends. All sides match, to repeat it without a seam
$block = @(
    'hhhhhhhhhhhdhhhh',
    'NNNnnNNNNNNdNNNN',
    'nNNNNNNnnNndNNnn',
    'dddddddddddddddd',
    'hhhdhhhhhhhhhhhh',
    'NNNdNNNNnnnNNNNN',
    'NnndNnNNNNNNNnNN',
    'dddddddddddddddd',
    'hhhhhhhhhdhhhhhh',
    'NNnnNNNNNdNNNnnN',
    'NNNNNnnNndNNNNNN',
    'dddddddddddddddd',
    'hhhhhdhhhhhhhhhh',
    'NnNNNdNNNNnnnNNN',
    'NNNnndNnNNNNNNnN',
    'dddddddddddddddd')

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

# The slope as it is seen: 0 is /, 1 is \, 2 and 3 are the same upside down. A dark trim runs along the cut
function Get-Slope([int]$rotation) {
    $last = $Tile - 1
    for ($y = 0; $y -lt $Tile; $y++) {
        $row = ''
        for ($x = 0; $x -lt $Tile; $x++) {
            $depth = switch ($rotation) { 0 { $x + $y - $last } 1 { $y - $x } 2 { $last - $x - $y } 3 { $x - $y } }
            $row += if ($depth -lt 0) { '.' } elseif ($depth -eq 0) { 'd' } else { $block[$y][$x] }
        }
        $row
    }
}

function Get-TurnedCounterclockwise([string[]]$rows) {
    for ($y = 0; $y -lt $Tile; $y++) {
        -join (0..($Tile - 1) | ForEach-Object { $rows[$_][$Tile - 1 - $y] })
    }
}

# The logs of the common wood in the colors of another one. The outline stays as it is
function Save-Logs($wood) {
    $logs = [System.Drawing.Bitmap]::new((Join-Path $ContentDir 'Items\Wood\Wood.png'))
    $result = [System.Drawing.Bitmap]::new($logs.Width, $logs.Height)
    for ($y = 0; $y -lt $logs.Height; $y++) {
        for ($x = 0; $x -lt $logs.Width; $x++) {
            $pixel = $logs.GetPixel($x, $y)
            if ($pixel.A -gt 0 -and $pixel.R -gt $colors['o'].R) {
                # Its reds go from 85 in the bark to 200 in the cut
                $tone = [Math]::Max(0, [Math]::Min(2.999, ($pixel.R - 85) / 115 * 3))
                $from = $wood.Tones[[Math]::Floor($tone)]
                $to = $wood.Tones[[Math]::Floor($tone) + 1]
                $part = $tone - [Math]::Floor($tone)
                $pixel = New-Color ($from.R + ($to.R - $from.R) * $part) ($from.G + ($to.G - $from.G) * $part) ($from.B + ($to.B - $from.B) * $part)
            }
            $result.SetPixel($x, $y, $pixel)
        }
    }
    $folder = Join-Path $ContentDir "Items\$($wood.Name) Wood"
    [void](New-Item -ItemType Directory -Force $folder)
    $result.Save((Join-Path $folder "$($wood.Name)Wood.png"))
    $result.Save((Join-Path $ContentDir "UI\UI$($wood.Name)Wood.png"))
    $result.Dispose()
    $logs.Dispose()
}

# The icon is the block with an outline
$icon = for ($y = 0; $y -lt $Tile; $y++) {
    if ($y -eq 0 -or $y -eq $Tile - 1) { 'o' * $Tile } else { 'o' + $block[$y].Substring(1, $Tile - 2) + 'o' }
}

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($woods[-1].Block[1] + 1) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}

foreach ($wood in $woods) {
    $colors['d'], $colors['n'], $colors['N'], $colors['h'] = $wood.Tones

    $iconBitmap = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    Set-Sprite $iconBitmap $icon 0 0 2
    $iconName = if ($wood.Name) { "UI$($wood.Name)WoodBlock.png" } else { 'UIWoodenBlock.png' }
    $iconBitmap.Save((Join-Path $ContentDir "UI\$iconName"))
    $iconBitmap.Dispose()
    if ($wood.Name) { Save-Logs $wood }

    Set-Sprite $atlas $block ($wood.Block[0] * $Tile) ($wood.Block[1] * $Tile) 1
    for ($rotation = 0; $rotation -lt 4; $rotation++) {
        $slope = Get-Slope $rotation
        for ($i = 0; $i -lt $rotation; $i++) { $slope = Get-TurnedCounterclockwise $slope }
        Set-Sprite $atlas $slope (($wood.Slope[0] + $rotation) * $Tile) ($wood.Slope[1] * $Tile) 1
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()
