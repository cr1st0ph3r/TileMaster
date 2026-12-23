# Generates the chest sprite and its icon.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateChestSprites.ps1
#
# Chest.png    the closed chest, 2x2 tiles
# UIChest.png  its icon, the same picture
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

$Size = 32
$LidTop = 5
$RimTop = 15      # iron rim where the lid meets the body
$RimBottom = 17

function New-Color([int]$r, [int]$g, [int]$b) {
    return [System.Drawing.Color]::FromArgb(255, [Math]::Max(0, [Math]::Min(255, $r)), [Math]::Max(0, [Math]::Min(255, $g)), [Math]::Max(0, [Math]::Min(255, $b)))
}

# Always the same value for the same position, from 0 to 1
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}

# How far the rounded lid is drawn in at each row, from its top
$lidInset = @(6, 4, 3, 2, 1, 1)

function Test-Chest([int]$x, [int]$y) {
    if ($y -lt $LidTop -or $y -ge $Size) { return $false }
    $inset = 0
    if ($y -lt $LidTop + $lidInset.Count) { $inset = $lidInset[$y - $LidTop] }
    elseif ($y -gt $RimBottom -and $y -lt 29) { $inset = 1 }     # body, narrower than the lid and the base
    return $x -ge $inset -and $x -lt $Size - $inset
}

# The two iron straps that go around the chest
function Test-Strap([int]$x) {
    return ($x -ge 5 -and $x -le 8) -or ($x -ge 23 -and $x -le 26)
}

# Light comes from above: the lid gets darker as it curves down, the body is darkest under the rim
function Get-Light([int]$y) {
    if ($y -lt $RimTop) { return 30 - 5 * ($y - $LidTop - 1) }
    if ($y -eq $RimBottom + 1) { return -34 }
    if ($y -eq $RimBottom + 2) { return -16 }
    return -4
}

# Planks lying on their side, 4 pixels high, with grain along them
function Get-WoodColor([int]$x, [int]$y) {
    if ($y -lt $RimTop) { $fromTop = $y - $LidTop - 2 } else { $fromTop = $y - $RimBottom - 1 }
    $plank = [Math]::Floor($fromTop / 4)
    $inY = (($fromTop % 4) + 4) % 4
    $shade = (Get-Light $y) + 12 * ((Get-Noise ($plank + 5) $y) - 0.5) + 16 * ((Get-Noise ([Math]::Floor($x / 4)) $y) - 0.5)
    if ($inY -eq 3) { $shade -= 38 }
    elseif ($inY -eq 0) { $shade += 14 }
    return New-Color (150 + $shade) (94 + $shade * 0.8) (52 + $shade * 0.55)
}

function Get-IronColor([double]$shade) {
    return New-Color (112 + $shade) (114 + $shade) (124 + $shade)
}

# Brass lock plate. Each letter is a color, a dot leaves the chest as it is
$lockColors = @{
    'o' = (New-Color 58 36 26); 'h' = (New-Color 255 232 142); 'b' = (New-Color 228 174 66)
    'd' = (New-Color 168 112 40); 'k' = (New-Color 36 24 26)
}
$lock = @(
    'oooooooo',
    'ohhhhhbo',
    'ohbbbbdo',
    'ohbkkbdo',
    'ohbkkbdo',
    'obbkkbdo',
    'obbbbbdo',
    'oodddddo',
    '.oooooo.')
$lockX = 12
$lockY = 13

$outline = New-Color 44 28 28
$rivets = @(9, 21, 26)

$chest = [System.Drawing.Bitmap]::new($Size, $Size)
for ($y = 0; $y -lt $Size; $y++) {
    for ($x = 0; $x -lt $Size; $x++) {
        if (-not (Test-Chest $x $y)) { continue }
        $edge = -not (Test-Chest ($x - 1) $y) -or -not (Test-Chest ($x + 1) $y) -or -not (Test-Chest $x ($y - 1)) -or -not (Test-Chest $x ($y + 1))
        $left = if ($x -lt 16) { $x - 5 } else { $x - 23 }       # column within the strap
        if ($edge) { $color = $outline }
        elseif ($y -eq $RimTop) { $color = Get-IronColor 34 }
        elseif ($y -eq $RimTop + 1) { $color = Get-IronColor -14 }
        elseif ($y -eq $RimBottom) { $color = $outline }
        elseif (Test-Strap $x) {
            $shade = (Get-Light $y) * 0.8 + @(22, 6, -4, -40)[$left]
            if ($rivets -contains $y -and $left -eq 1) { $shade += 62 }
            elseif ($rivets -contains ($y - 1) -and $left -eq 1) { $shade -= 34 }
            $color = Get-IronColor $shade
        }
        elseif ($y -ge 29) { $color = New-Color 104 62 38 }      # base board
        else { $color = Get-WoodColor $x $y }

        $lx = $x - $lockX
        $ly = $y - $lockY
        if ($lx -ge 0 -and $lx -lt 8 -and $ly -ge 0 -and $ly -lt $lock.Count) {
            $letter = [string]$lock[$ly][$lx]
            if ($letter -ne '.') { $color = $lockColors[$letter] }
        }
        $chest.SetPixel($x, $y, $color)
    }
}
$chest.Save((Join-Path $ContentDir 'Items\Chest\Chest.png'))
$chest.Save((Join-Path $ContentDir 'UI\UIChest.png'))
$chest.Dispose()
