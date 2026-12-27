# Generates the sprites of the cobweb.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCobwebSprites.ps1
#
# UICobweb.png  the icon
# atlas.png     gets the three variants in its 23rd row, which is added if missing; nothing else in it changes
#
# The threads leave each tile at the same places in all the variants, so webs next to each other join into a bigger one.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 22

$spokeColor = [System.Drawing.Color]::FromArgb(235, 226, 228, 234)
$ringColor = [System.Drawing.Color]::FromArgb(165, 190, 194, 206)
$iconSpokeColor = [System.Drawing.Color]::FromArgb(255, 240, 241, 246)
$iconRingColor = [System.Drawing.Color]::FromArgb(255, 184, 188, 202)

# Where the threads end, clockwise from the top left, and for each variant where they start and how far along them the rings are
$ends = @(@(0, 0), @(8, 0), @(15, 0), @(15, 8), @(15, 15), @(8, 15), @(0, 15), @(0, 8))
$variants = @(
    @{ Center = @(7, 7); Rings = @(0.5, 0.95) },
    @{ Center = @(8, 7); Rings = @(0.55, 1.0) },
    @{ Center = @(7, 8); Rings = @(0.6) })

function Set-Line($bitmap, [double]$x0, [double]$y0, [double]$x1, [double]$y1, $color) {
    $steps = [Math]::Max(1, [Math]::Ceiling([Math]::Max([Math]::Abs($x1 - $x0), [Math]::Abs($y1 - $y0))))
    for ($i = 0; $i -le $steps; $i++) {
        $x = [int][Math]::Round($x0 + ($x1 - $x0) * $i / $steps)
        $y = [int][Math]::Round($y0 + ($y1 - $y0) * $i / $steps)
        $bitmap.SetPixel($x, $y, $color)
    }
}

function New-Web($variant, [int]$size, $ends, $spokeColor, $ringColor) {
    $web = [System.Drawing.Bitmap]::new($size, $size)
    $cx, $cy = $variant.Center
    foreach ($ring in $variant.Rings) {
        for ($i = 0; $i -lt $ends.Count; $i++) {
            $from = $ends[$i]
            $to = $ends[($i + 1) % $ends.Count]
            # The threads of the rings hang towards the center
            $x0 = $cx + ($from[0] - $cx) * $ring; $y0 = $cy + ($from[1] - $cy) * $ring
            $x1 = $cx + ($to[0] - $cx) * $ring; $y1 = $cy + ($to[1] - $cy) * $ring
            $mx = $cx + (($x0 + $x1) / 2 - $cx) * 0.8; $my = $cy + (($y0 + $y1) / 2 - $cy) * 0.8
            Set-Line $web $x0 $y0 $mx $my $ringColor
            Set-Line $web $mx $my $x1 $y1 $ringColor
        }
    }
    # Those to the corners are drawn last and are brighter
    foreach ($i in 1, 3, 5, 7) { Set-Line $web $cx $cy $ends[$i][0] $ends[$i][1] $ringColor }
    foreach ($i in 0, 2, 4, 6) { Set-Line $web $cx $cy $ends[$i][0] $ends[$i][1] $spokeColor }
    return $web
}

$webs = $variants | ForEach-Object { New-Web $_ $Tile $ends $spokeColor $ringColor }

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($Row + 1) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
for ($v = 0; $v -lt $webs.Count; $v++) {
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) { $atlas.SetPixel($v * $Tile + $x, $Row * $Tile + $y, $webs[$v].GetPixel($x, $y)) }
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

# The icon is a web of its own, with opaque threads and more rings, because it has twice the pixels
$iconEnds = @(@(2, 2), @(16, 0), @(29, 2), @(31, 16), @(29, 29), @(16, 31), @(2, 29), @(0, 16))
$icon = New-Web @{ Center = @(16, 16); Rings = @(0.3, 0.6, 0.9) } (2 * $Tile) $iconEnds $iconSpokeColor $iconRingColor
$icon.Save((Join-Path $ContentDir 'UI\UICobweb.png'))
$icon.Dispose()
$webs | ForEach-Object { $_.Dispose() }
