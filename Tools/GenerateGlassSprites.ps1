# Generates the sprites of the glass.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGlassSprites.ps1
#
# UIGlass.png  the icon
# atlas.png    gets the glass in the last column of the 9th row, next to the sand; nothing else in it changes
#
# The pane is see-through, with a brighter rim and two glints across it.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 8
$Column = 5
$last = $Tile - 1

function New-Color([int]$a, [int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb($a, $r, $g, $b) }

function Get-GlassColor([int]$x, [int]$y) {
    if ($x -eq 0 -or $y -eq 0) { return New-Color 210 214 240 246 }          # rim, lit from the top left
    if ($x -eq $last -or $y -eq $last) { return New-Color 210 140 186 202 }
    $diagonal = $x + $y
    $inGlint = $x -ge 2 -and $y -ge 2 -and $x -le 13 -and $y -le 13
    if ($inGlint -and ($diagonal -in 10, 11, 14)) { return New-Color 150 236 250 255 }
    return New-Color 60 176 220 234
}

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) { $atlas.SetPixel($Column * $Tile + $x, $Row * $Tile + $y, (Get-GlassColor $x $y)) }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

# The icon is the tile at double size, with an outline
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $isEdge = $x -eq 0 -or $y -eq 0 -or $x -eq 2 * $Tile - 1 -or $y -eq 2 * $Tile - 1
        $color = if ($isEdge) { New-Color 255 70 108 124 } else { Get-GlassColor ([Math]::Floor($x / 2)) ([Math]::Floor($y / 2)) }
        $icon.SetPixel($x, $y, $color)
    }
}
$icon.Save((Join-Path $ContentDir 'UI\UIGlass.png'))
$icon.Dispose()
