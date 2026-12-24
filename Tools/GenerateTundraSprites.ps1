# Generates the sprites of the tundra forest: snow and ice.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateTundraSprites.ps1
#
# UISnow.png, UIIce.png  the icons
# atlas.png              gets the 12th and 13th rows, which are added if missing; nothing else in it changes:
#                        three variants of the snow and its slope; below them, three variants of the ice
#
# Everything is placed at random, but always the same. The snow has no direction, so one slope is enough for the
# four rotations. The game draws the snowy pines when it starts (TreeAutotile).
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 11
$SlopeColumn = 3
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

function Get-Snow([int]$seed) {
    $random = [System.Random]::new($seed)
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $pixels.Count; $i++) {
        $roll = $random.Next(100)
        $pixels[$i] = if ($roll -lt 22) { New-Color 250 253 255 } elseif ($roll -lt 38) { New-Color 218 229 242 } elseif ($roll -lt 42) { New-Color 199 214 233 } else { New-Color 235 242 249 }
    }
    return ,$pixels
}

# Ice is smooth, with slanted glints and a few cracks; both wrap around the tile
function Get-Ice([int]$seed) {
    $random = [System.Random]::new($seed)
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $pixels.Count; $i++) {
        $pixels[$i] = if ($random.Next(100) -lt 14) { New-Color 128 184 222 } else { New-Color 140 195 230 }
    }
    for ($glint = 0; $glint -lt 9; $glint++) {
        $x = $random.Next($Tile); $y = $random.Next($Tile); $length = $random.Next(2, 7)
        $color = if ($glint -lt 3) { New-Color 206 234 249 } else { New-Color 168 214 240 }
        for ($i = 0; $i -lt $length; $i++) { $pixels[(($y + $i) % $Tile) * $Tile + ($x - $i + $Tile) % $Tile] = $color }
    }
    for ($crack = 0; $crack -lt 2; $crack++) {
        $x = $random.Next($Tile); $y = $random.Next($Tile)
        for ($i = 0; $i -lt 6; $i++) {
            $pixels[$y * $Tile + $x] = New-Color 98 156 202
            $x = ($x + 1) % $Tile
            if ($random.Next(2) -eq 0) { $y = ($y + 1) % $Tile }
        }
    }
    return ,$pixels
}

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($Row + 2) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}

$top = $Row * $Tile
for ($variant = 0; $variant -lt 3; $variant++) {
    $snow = Get-Snow (131 + $variant)
    $ice = Get-Ice (171 + $variant)
    for ($i = 0; $i -lt $snow.Count; $i++) {
        $x = $variant * $Tile + $i % $Tile
        $y = $top + [Math]::Floor($i / $Tile)
        $atlas.SetPixel($x, $y, $snow[$i])
        $atlas.SetPixel($x, $y + $Tile, $ice[$i])
    }
}
$snow = Get-Snow 131
$ice = Get-Ice 171
for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) {
        $depth = $x + $y - $last
        $color = if ($depth -lt 0) { [System.Drawing.Color]::Transparent } elseif ($depth -eq 0) { New-Color 255 255 255 } else { $snow[$y * $Tile + $x] }
        $atlas.SetPixel($SlopeColumn * $Tile + $x, $top + $y, $color)
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

# The icons are the first variant at double size, with an outline
foreach ($block in @{ Name = 'UISnow'; Pixels = $snow; Edge = (New-Color 120 142 172) }, @{ Name = 'UIIce'; Pixels = $ice; Edge = (New-Color 48 92 138) }) {
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) {
            $tileX = [Math]::Floor($x / 2)
            $tileY = [Math]::Floor($y / 2)
            $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
            $color = if ($isEdge) { $block.Edge } else { $block.Pixels[$tileY * $Tile + $tileX] }
            $icon.SetPixel($x, $y, $color)
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\$($block.Name).png"))
    $icon.Dispose()
}
