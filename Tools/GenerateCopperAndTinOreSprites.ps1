# Generates the sprites of the copper and the tin ore from those of the iron ore: the same nuggets in other colors.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCopperAndTinOreSprites.ps1
#
# UICopperOre.png, UITinOre.png  the icons
# atlas.png                      gets three variants of each block in the free cells of its 11th to 13th rows; nothing else
#                                in it changes. Run GenerateIronOreSprites.ps1 first if the iron ore is missing or changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$StoneRow = 3

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# The colors of the iron nuggets, from the outline to the glint, and those that take their place
$iron = @((New-Color 90 46 34), (New-Color 138 68 48), (New-Color 181 98 63), (New-Color 219 154 115), (New-Color 240 205 176)) | ForEach-Object { $_.ToArgb() }
$ores = @(
    # Green from the damp, with the copper showing where the light falls. In orange it would look like the iron ore
    @{ Name = 'CopperOre'; Cells = @(@(4, 10), @(5, 10), @(4, 11)); Transposed = $true
       Colors = @((New-Color 22 62 56), (New-Color 38 110 94), (New-Color 70 160 132), (New-Color 232 136 78), (New-Color 255 200 150)) },
    @{ Name = 'TinOre'; Cells = @(@(5, 11), @(4, 12), @(5, 12)); Transposed = $false
       Colors = @((New-Color 48 48 58), (New-Color 150 152 146), (New-Color 196 198 186), (New-Color 226 228 214), (New-Color 255 255 248)) })
$ironCells = @(@(5, 6), @(4, 7), @(5, 7))

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
foreach ($ore in $ores) {
    for ($i = 0; $i -lt $ironCells.Count; $i++) {
        for ($y = 0; $y -lt $Tile; $y++) {
            for ($x = 0; $x -lt $Tile; $x++) {
                # Transposed nuggets have another shape, but are still lit from the top left
                $fromX, $fromY = if ($ore.Transposed) { $y, $x } else { $x, $y }
                $source = $atlas.GetPixel($ironCells[$i][0] * $Tile + $fromX, $ironCells[$i][1] * $Tile + $fromY)
                $shade = [Array]::IndexOf($iron, $source.ToArgb())
                $color = if ($shade -ge 0) { $ore.Colors[$shade] } else { $atlas.GetPixel($x, $StoneRow * $Tile + $y) }
                $atlas.SetPixel($ore.Cells[$i][0] * $Tile + $x, $ore.Cells[$i][1] * $Tile + $y, $color)
            }
        }
    }

    # The icon is the first variant at double size, with an outline
    $last = $Tile - 1
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) {
            $tileX = [Math]::Floor($x / 2)
            $tileY = [Math]::Floor($y / 2)
            $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
            $color = if ($isEdge) { New-Color 44 40 42 } else { $atlas.GetPixel($ore.Cells[0][0] * $Tile + $tileX, $ore.Cells[0][1] * $Tile + $tileY) }
            $icon.SetPixel($x, $y, $color)
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\UI$($ore.Name).png"))
    $icon.Dispose()
}
$atlas.Save($atlasPath)
$atlas.Dispose()
