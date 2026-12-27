# Generates the sprites of the granite from those of the stone: the same faces of rock in pink, with grains of quartz and mica.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGraniteSprites.ps1
#
# UIGranite.png  the icon
# Granite.png    the first variant
# atlas.png      gets the three variants of the block, in its 3rd row and in the free cells of its 10th, and the three
#                stalactites and three stalagmites in its 22nd row, which is added if missing; nothing else in it changes.
#                Run GenerateDirtAndStoneSprites.ps1 first if the stone changes
#
# With the faces in the same places, those of the two rocks fit together where they meet (see BlendAutotile). The grains
# are placed at random, but always the same.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$last = $Tile - 1
$StoneRow = 3

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# The colors of the stone in GenerateDirtAndStoneSprites.ps1, and those that take their place
$colors = [System.Collections.Generic.Dictionary[int, System.Drawing.Color]]::new()
# Shaded side, body and lit side of each kind of face
$colors[(New-Color 109 106 108).ToArgb()] = New-Color 138 90 84
$colors[(New-Color 121 118 119).ToArgb()] = New-Color 155 104 96
$colors[(New-Color 134 131 131).ToArgb()] = New-Color 174 122 112
$colors[(New-Color 114 111 112).ToArgb()] = New-Color 147 97 90
$colors[(New-Color 127 124 124).ToArgb()] = New-Color 166 114 104
$colors[(New-Color 142 139 138).ToArgb()] = New-Color 187 135 123
$colors[(New-Color 104 101 104).ToArgb()] = New-Color 128 82 79
$colors[(New-Color 115 112 114).ToArgb()] = New-Color 143 94 88
$colors[(New-Color 128 125 126).ToArgb()] = New-Color 160 110 102
$colors[(New-Color 87 84 89).ToArgb()] = New-Color 101 63 65  # cracks
# Those that only the stalactites and the stalagmites have, from the lightest to the darkest, and then those behind
$colors[(New-Color 160 157 155).ToArgb()] = New-Color 204 154 141
$colors[(New-Color 125 122 123).ToArgb()] = New-Color 165 113 103
$colors[(New-Color 106 103 106).ToArgb()] = New-Color 133 86 82
$colors[(New-Color 76 73 79).ToArgb()] = New-Color 88 54 56
$colors[(New-Color 118 115 117).ToArgb()] = New-Color 150 100 93
$colors[(New-Color 107 104 107).ToArgb()] = New-Color 137 90 85
$colors[(New-Color 94 91 95).ToArgb()] = New-Color 117 75 74
$colors[(New-Color 70 67 73).ToArgb()] = New-Color 80 49 51
$quartz = New-Color 192 150 139
$mica = New-Color 108 69 71

# A cell of the atlas in the colors of the granite
function Get-Recolored($atlas, [int]$column, [int]$row) {
    for ($i = 0; $i -lt $Tile * $Tile; $i++) {
        $color = $atlas.GetPixel($column * $Tile + $i % $Tile, $row * $Tile + [Math]::Floor($i / $Tile))
        if ($color.A -eq 0) { [System.Drawing.Color]::Transparent; continue }
        if (-not $colors.ContainsKey($color.ToArgb())) { throw 'The stone has a color without a match here. Add it to $colors' }
        $colors[$color.ToArgb()]
    }
}

function Get-Granite($atlas, [int]$variant) {
    $pixels = Get-Recolored $atlas $variant $StoneRow
    $random = [System.Random]::new(211 + $variant)
    for ($grain = 0; $grain -lt 9; $grain++) {
        $i = $random.Next($Tile) * $Tile + $random.Next($Tile)
        $pixels[$i] = if ($grain -lt 5) { $quartz } else { $mica }
    }
    return , $pixels
}

# Column and row in the atlas of each variant
$cells = @(@(3, 2), @(4, 9), @(5, 9))
# and of the stalactites and stalagmites of stone. Those of granite are in the same order
$spikeCells = @(@(4, 2), @(5, 2), @(1, 17), @(5, 4), @(2, 17), @(3, 17))
$SpikeRow = 21

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($SpikeRow + 1) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
$variants = 0..2 | ForEach-Object { , (Get-Granite $atlas $_) }
for ($variant = 0; $variant -lt $cells.Count; $variant++) {
    for ($i = 0; $i -lt $Tile * $Tile; $i++) {
        $atlas.SetPixel($cells[$variant][0] * $Tile + $i % $Tile, $cells[$variant][1] * $Tile + [Math]::Floor($i / $Tile), $variants[$variant][$i])
    }
}
for ($spike = 0; $spike -lt $spikeCells.Count; $spike++) {
    $pixels = Get-Recolored $atlas $spikeCells[$spike][0] $spikeCells[$spike][1]
    for ($i = 0; $i -lt $pixels.Count; $i++) {
        $atlas.SetPixel($spike * $Tile + $i % $Tile, $SpikeRow * $Tile + [Math]::Floor($i / $Tile), $pixels[$i])
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

$granite = $variants[0]
$sprite = [System.Drawing.Bitmap]::new($Tile, $Tile)
for ($i = 0; $i -lt $granite.Count; $i++) { $sprite.SetPixel($i % $Tile, [Math]::Floor($i / $Tile), $granite[$i]) }
$sprite.Save((Join-Path $ContentDir 'Tiles\Granite\Granite.png'))
$sprite.Dispose()

# The icon is the first variant at double size, with an outline
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $tileX = [Math]::Floor($x / 2)
        $tileY = [Math]::Floor($y / 2)
        $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
        $color = if ($isEdge) { New-Color 66 40 40 } else { $granite[$tileY * $Tile + $tileX] }
        $icon.SetPixel($x, $y, $color)
    }
}
$icon.Save((Join-Path $ContentDir 'UI\UIGranite.png'))
$icon.Dispose()
