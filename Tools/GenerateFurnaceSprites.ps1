# Generates the furnace sprites and the stone brick tile.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateFurnaceSprites.ps1
#
# Furnace.png      the cold furnace, 2x3 tiles
# FurnaceFire.png  what glows while it works, one frame after another. Drawn over the furnace at full brightness
# atlas.png        gets the stone brick in the first cell of its 7th row; nothing else in it changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$ItemDir = (New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Furnace')).FullName

$Width = 32
$Height = 48
$Frames = 4
$Tile = 16
$BrickRow = 6

function New-Color([int]$r, [int]$g, [int]$b, [int]$a = 255) {
    return [System.Drawing.Color]::FromArgb($a, [Math]::Max(0, [Math]::Min(255, $r)), [Math]::Max(0, [Math]::Min(255, $g)), [Math]::Max(0, [Math]::Min(255, $b)))
}

# Always the same value for the same position, from 0 to 1
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}

# Bricks of 8x4 pixels, every other row shifted by half a brick
function Get-BrickColor([int]$x, [int]$y, [int]$base) {
    $row = [Math]::Floor($y / 4)
    $shifted = $x + 4 * ($row % 2)
    $inX = $shifted % 8
    $inY = $y % 4
    if ($inY -eq 3 -or $inX -eq 7) { $shade = $base - 48 }
    else {
        $brick = [Math]::Floor(($shifted % $Tile) / 8)
        $shade = $base + 14 * ((Get-Noise ($brick + 3) ($row % 4)) - 0.5) + 12 * ((Get-Noise $x $y) - 0.5)
        if ($inY -eq 0 -or $inX -eq 0) { $shade += 16 }
    }
    return New-Color $shade $shade ($shade + 3)
}

# Whether a pixel is in the arched opening
function Test-Mouth([int]$x, [int]$y) {
    if ($x -lt 8 -or $x -gt 23 -or $y -lt 28 -or $y -gt 42) { return $false }
    $inset = @(4, 2, 1, 1)
    if ($y -lt 32) { $i = $inset[$y - 28]; return $x -ge 8 + $i -and $x -le 23 - $i }
    return $true
}

function Test-Body([int]$x, [int]$y) {
    if ($y -ge 44) { return $true }                              # base
    if ($y -ge 18) { return $x -ge 2 -and $x -le 29 }            # body
    if ($y -ge 15) { return $true }                              # ledge
    if ($y -ge 11) { $i = 14 - $y; return $x -ge 4 + $i -and $x -le 27 - $i }
    if ($y -ge 3) { return $x -ge 9 -and $x -le 22 }             # chimney
    return $x -ge 7 -and $x -le 24                               # rim
}

# The two slits above the opening
function Test-Vent([int]$x, [int]$y) {
    return ($y -eq 22 -or $y -eq 23) -and (($x -ge 8 -and $x -le 13) -or ($x -ge 18 -and $x -le 23))
}

$furnace = [System.Drawing.Bitmap]::new($Width, $Height)
for ($y = 0; $y -lt $Height; $y++) {
    for ($x = 0; $x -lt $Width; $x++) {
        if (-not (Test-Body $x $y)) { continue }
        $edge = $x -eq 0 -or $y -eq 0 -or $x -eq $Width - 1 -or $y -eq $Height - 1 -or
            -not (Test-Body ($x - 1) $y) -or -not (Test-Body ($x + 1) $y) -or -not (Test-Body $x ($y - 1)) -or -not (Test-Body $x ($y + 1))
        $slab = $y -ge 44 -or ($y -ge 15 -and $y -lt 18) -or $y -lt 3
        if ($edge) { $color = New-Color 38 36 42 }
        elseif (Test-Mouth $x $y) {
            # Bars across the bottom of the dark opening
            if ($y -ge 40 -and $x % 3 -eq 0) { $color = New-Color 70 68 76 } else { $color = New-Color 24 20 24 }
        }
        elseif (Test-Vent $x $y) { $color = New-Color 30 26 30 }
        elseif ((Test-Mouth ($x - 1) $y) -or (Test-Mouth ($x + 1) $y) -or (Test-Mouth $x ($y + 1)) -or (Test-Mouth $x ($y - 1))) { $color = New-Color 62 60 68 }
        elseif ($slab) { $s = 128 + 14 * ((Get-Noise $x $y) - 0.5); $color = New-Color $s $s ($s + 4) }
        else { $color = Get-BrickColor $x $y 112 }
        $furnace.SetPixel($x, $y, $color)
    }
}
$furnace.Save((Join-Path $ItemDir 'Furnace.png'))

# Height of the flames in each column, from the left to the right of the opening
$flames = @(
    @(3, 5, 7, 6, 8, 10, 12, 10, 8, 9, 11, 9, 6, 7, 5, 3),
    @(4, 6, 5, 7, 10, 12, 10, 8, 10, 12, 9, 7, 8, 6, 4, 2),
    @(2, 4, 6, 8, 9, 8, 10, 12, 13, 10, 8, 9, 7, 5, 6, 4),
    @(3, 6, 8, 6, 7, 9, 11, 13, 10, 8, 9, 10, 8, 6, 4, 3))
$sparks = @(@(12, 31), @(19, 30), @(14, 29), @(17, 31))
$glow = @(120, 150, 175, 145)

$fire = [System.Drawing.Bitmap]::new($Width * $Frames, $Height)
for ($f = 0; $f -lt $Frames; $f++) {
    for ($y = 0; $y -lt $Height; $y++) {
        for ($x = 0; $x -lt $Width; $x++) {
            $color = $null
            if (Test-Mouth $x $y) {
                $flame = $flames[$f][$x - 8]
                $fromBottom = 42 - $y
                $part = $fromBottom / $flame
                if ($part -lt 0.3) { $color = New-Color 255 244 176 }
                elseif ($part -lt 0.6) { $color = New-Color 255 200 64 }
                elseif ($part -lt 0.85) { $color = New-Color 250 136 30 }
                elseif ($part -lt 1.1) { $color = New-Color 214 70 24 }
                else { $color = New-Color 110 30 16 200 }
                if ($x -eq $sparks[$f][0] -and $y -eq $sparks[$f][1]) { $color = New-Color 255 210 90 }
            }
            elseif (Test-Vent $x $y) { $color = New-Color 255 (90 + $glow[$f] / 3) 30 (80 + $glow[$f]) }
            elseif ((Test-Body $x $y) -and $y -lt 44 -and $y -ge 24) {
                # The stone around the opening is red hot, less so further away
                $dx = [Math]::Max(0, [Math]::Max(8 - $x, $x - 23))
                $dy = [Math]::Max(0, 29 - $y)
                $distance = [Math]::Sqrt($dx * $dx + $dy * $dy)
                $alpha = [int]($glow[$f] * (1 - $distance / 5))
                if ($alpha -gt 0) { $color = New-Color 255 96 24 $alpha }
            }
            if ($color) { $fire.SetPixel($f * $Width + $x, $y, $color) }
        }
    }
}
$fire.Save((Join-Path $ItemDir 'FurnaceFire.png'))

# Icon: the lower two tiles, burning
$icon = [System.Drawing.Bitmap]::new(32, 32)
$graphics = [System.Drawing.Graphics]::FromImage($icon)
$area = [System.Drawing.Rectangle]::new(0, 0, 32, 32)
$graphics.DrawImage($furnace, $area, 0, 16, 32, 32, [System.Drawing.GraphicsUnit]::Pixel)
$graphics.DrawImage($fire, $area, 0, 16, 32, 32, [System.Drawing.GraphicsUnit]::Pixel)
$graphics.Dispose()
$icon.Save((Join-Path $ContentDir 'UI\UIFurnace.png'))

# Stone brick: its icon (2x2 tiles) and its atlas cell
$brickIcon = [System.Drawing.Bitmap]::new(32, 32)
for ($y = 0; $y -lt 32; $y++) {
    for ($x = 0; $x -lt 32; $x++) { $brickIcon.SetPixel($x, $y, (Get-BrickColor ($x % $Tile) ($y % $Tile) 128)) }
}
$brickIcon.Save((Join-Path $ContentDir 'UI\UIStoneBrick.png'))

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$old = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$atlas = [System.Drawing.Bitmap]::new($old.Width, [Math]::Max($old.Height, ($BrickRow + 1) * $Tile))
for ($y = 0; $y -lt $old.Height; $y++) {
    for ($x = 0; $x -lt $old.Width; $x++) { $atlas.SetPixel($x, $y, $old.GetPixel($x, $y)) }
}
for ($y = 0; $y -lt $Tile; $y++) {
    for ($x = 0; $x -lt $Tile; $x++) { $atlas.SetPixel($x, $BrickRow * $Tile + $y, (Get-BrickColor $x $y 128)) }
}
$atlas.Save($atlasPath)
