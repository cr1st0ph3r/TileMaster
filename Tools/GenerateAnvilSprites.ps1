# Generates the sprites of the anvil.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateAnvilSprites.ps1
#
# Anvil.png    the anvil with its horn to the left, 2x1 tiles
# UIAnvil.png  the same picture, in the middle of a 32x32 icon
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Width = 32
$Height = 16

function New-Color([int]$r, [int]$g, [int]$b) {
    return [System.Drawing.Color]::FromArgb(255, $r, $g, $b)
}

# The same outline and metal as the tools on the crafting table
$outline = New-Color 44 28 28
$light = New-Color 206 210 220
$soft = New-Color 176 180 192
$metal = New-Color 146 150 164
$shadow = New-Color 120 123 137
$dark = New-Color 96 98 112
$deep = New-Color 74 74 88

# First and last column of each row
$rows = @(
    @(8, 31), @(0, 31), @(0, 31), @(1, 31), @(3, 31), @(5, 30), @(8, 27), @(11, 24),
    @(12, 23), @(12, 23), @(12, 23), @(10, 25), @(7, 28), @(5, 30), @(5, 30), @(5, 30))
$HornEnd = 8      # last column of the horn
$WaistTop = 7
$BaseTop = 12

function Test-Anvil([int]$x, [int]$y) {
    return $y -ge 0 -and $y -lt $Height -and $x -ge $rows[$y][0] -and $x -le $rows[$y][1]
}

$anvil = [System.Drawing.Bitmap]::new($Width, $Height)
for ($y = 0; $y -lt $Height; $y++) {
    for ($x = 0; $x -lt $Width; $x++) {
        if (-not (Test-Anvil $x $y)) { continue }
        $edge = -not (Test-Anvil ($x - 1) $y) -or -not (Test-Anvil ($x + 1) $y) -or -not (Test-Anvil $x ($y - 1)) -or -not (Test-Anvil $x ($y + 1))
        if ($edge) { $color = $outline }
        elseif ($y -lt $WaistTop -and $x -le $HornEnd) {
            # horn, round: light on top and dark below
            $color = @($null, $soft, $soft, $metal, $dark, $deep, $deep)[$y]
        }
        elseif ($y -lt $WaistTop) {
            # polished face on top of the body, which is darker to the right
            $color = @($null, $light, $soft, $metal, $metal, $shadow, $dark)[$y]
            if ($y -ge 2 -and $x -eq $HornEnd + 1) { $color = $dark }       # step between the horn and the face
            elseif ($y -ge 3 -and $x -ge 25) { $color = if ($y -eq 3) { $shadow } else { $dark } }
        }
        elseif ($y -lt $BaseTop) {
            # waist, in the shadow of the body
            if ($y -eq $WaistTop) { $color = $deep }
            elseif ($x -le 14) { $color = $metal }
            elseif ($x -le 18) { $color = $shadow }
            elseif ($x -le 20) { $color = $dark }
            else { $color = $deep }
        }
        elseif ($y -eq $BaseTop) { $color = if ($x -le 18) { $soft } else { $metal } }
        elseif ($y -eq $BaseTop + 1) { $color = if ($x -le 9) { $soft } elseif ($x -le 23) { $metal } else { $shadow } }
        else { $color = if ($x -le 23) { $dark } else { $deep } }
        $anvil.SetPixel($x, $y, $color)
    }
}
$anvil.Save((Join-Path $ContentDir 'Items\Anvil\Anvil.png'))

$icon = [System.Drawing.Bitmap]::new(32, 32)
for ($y = 0; $y -lt $Height; $y++) {
    for ($x = 0; $x -lt $Width; $x++) { $icon.SetPixel($x, $y + 8, $anvil.GetPixel($x, $y)) }
}
$icon.Save((Join-Path $ContentDir 'UI\UIAnvil.png'))
$icon.Dispose()
$anvil.Dispose()
