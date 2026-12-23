# Generates the texture of the lava.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateLavaSprites.ps1
#
# atlas.png  gets it in the fifth cell of its 7th row; nothing else in it changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Column = 4
$Row = 6

# From the darkest to the brightest
$colors = @(@(214, 70, 10), @(226, 84, 12), @(236, 100, 16), @(244, 120, 22), @(252, 146, 34))

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$turn = 2 * [Math]::PI / $Tile
for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) {
        # Whole waves in both directions, to repeat it without a seam
        $wave = [Math]::Sin($turn * $x + 1.3 * [Math]::Sin($turn * $y)) + [Math]::Sin($turn * $y + 1.3 * [Math]::Cos($turn * $x))
        $shade = [Math]::Min($colors.Count - 1, [Math]::Floor(($wave + 2) / 4 * $colors.Count))
        $color = $colors[$shade]
        $atlas.SetPixel($Column * $Tile + $x, $Row * $Tile + $y, [System.Drawing.Color]::FromArgb(255, $color[0], $color[1], $color[2]))
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()
