# Generates the sprites of the wooden door and its icon.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateWoodenDoorSprites.ps1
#
# WoodenDoor.png      closed, 1x3 tiles
# WoodenDoorOpen.png  open: only the edge of the door is seen, at the left of the doorway
# UIWoodenDoor.png    the closed door, smaller
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function New-Color([int]$r, [int]$g, [int]$b) {
    return [System.Drawing.Color]::FromArgb(255, [Math]::Max(0, [Math]::Min(255, $r)), [Math]::Max(0, [Math]::Min(255, $g)), [Math]::Max(0, [Math]::Min(255, $b)))
}

# Always the same value for the same position, from 0 to 1
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}

# The same wood as the chest and the crafting table
function Get-WoodColor([double]$shade) {
    return New-Color (150 + $shade) (94 + $shade * 0.8) (52 + $shade * 0.55)
}

$outline = New-Color 44 28 28
$iron = New-Color 146 150 164
$darkIron = New-Color 96 98 112
$brass = New-Color 226 184 84

# Draws a door in an area of a bitmap: upright planks held by two iron bands
function Add-Door($bitmap, [int]$left, [int]$top, [int]$width, [int]$height, [bool]$isOpen) {
    $bands = @([int]($height * 0.17), [int]($height * 0.79))
    $plank = [Math]::Max(3, [int](($width - 2) / 3))
    for ($y = 0; $y -lt $height; $y++) {
        for ($x = 0; $x -lt $width; $x++) {
            $edge = $x -eq 0 -or $x -eq $width - 1 -or $y -eq 0 -or $y -eq $height - 1
            $band = $bands | Where-Object { $y -ge $_ -and $y -le $_ + 1 }
            if ($edge) { $color = $outline }
            elseif ($band) { $color = if ($y -eq $band) { $iron } else { $darkIron } }
            else {
                # light from the left, with grain along the planks
                $shade = 16 - 2 * $x + 26 * ((Get-Noise $x ([Math]::Floor($y / 5))) - 0.5)
                if (-not $isOpen -and $x % ($plank + 1) -eq 0) { $shade = -52 }     # gap between planks
                if ($y -eq 1) { $shade += 22 }
                $color = Get-WoodColor $shade
            }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
    if (-not $isOpen) {
        # knob
        $knobY = $top + [int]($height * 0.52)
        $knobX = $left + $width - 4
        foreach ($offset in 0, 1) {
            $bitmap.SetPixel($knobX, $knobY + $offset, $brass)
            $bitmap.SetPixel($knobX + 1, $knobY + $offset, $brass)
            $bitmap.SetPixel($knobX + $offset, $knobY + 2, $outline)
        }
    }
}

function Save-Sprite($bitmap, [string]$path) {
    $bitmap.Save((Join-Path $ContentDir $path))
    $bitmap.Dispose()
}

$closed = [System.Drawing.Bitmap]::new(16, 48)
Add-Door $closed 0 0 16 48 $false
Save-Sprite $closed 'Items\Wooden Door\WoodenDoor.png'

$open = [System.Drawing.Bitmap]::new(16, 48)
Add-Door $open 0 0 5 48 $true
Save-Sprite $open 'Items\Wooden Door\WoodenDoorOpen.png'

$icon = [System.Drawing.Bitmap]::new(32, 32)
Add-Door $icon 9 1 14 30 $false
Save-Sprite $icon 'UI\UIWoodenDoor.png'
