# Generates the icon of the broken armor debuff: the iron chestplate, split by a crack.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateBrokenArmorSprites.ps1
#
# UI\UIBrokenArmor.png    made from UI\UIIronChestplate.png, so run it again after redrawing that one
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

$Pixel = 2        # each pixel of the drawing is 2x2 in the icon
$Drop = 1         # how much lower the right half hangs, in pixels of the drawing
$edge = [System.Drawing.Color]::FromArgb(255, 34, 38, 58)

# The column of the crack in each row of the drawing, from the top
$crack = @(8, 8, 8, 8, 7, 6, 7, 8, 9, 8, 7, 6, 7, 8, 8, 8)

$source = [System.Drawing.Bitmap]::new((Join-Path $ContentDir 'UI\UIIronChestplate.png'))
$icon = [System.Drawing.Bitmap]::new($source.Width, $source.Height)
for ($y = 0; $y -lt $source.Height; $y++) {
    $column = $crack[[Math]::Floor($y / $Pixel)]
    for ($x = 0; $x -lt $source.Width; $x++) {
        $color = $source.GetPixel($x, $y)
        if ($color.A -eq 0) { continue }
        # The halves move apart by one pixel each, which leaves the crack open between them
        $isLeft = [Math]::Floor($x / $Pixel) -lt $column
        $distance = if ($isLeft) { $column - 1 - [Math]::Floor($x / $Pixel) } else { [Math]::Floor($x / $Pixel) - $column }
        if ($distance -eq 0) { $color = $edge }
        $newX = if ($isLeft) { $x - $Pixel } else { $x + $Pixel }
        $newY = if ($isLeft) { $y } else { $y + $Drop * $Pixel }
        if ($newX -ge 0 -and $newX -lt $icon.Width -and $newY -lt $icon.Height) { $icon.SetPixel($newX, $newY, $color) }
    }
}
$source.Dispose()
$icon.Save((Join-Path $ContentDir 'UI\UIBrokenArmor.png'))
$icon.Dispose()
