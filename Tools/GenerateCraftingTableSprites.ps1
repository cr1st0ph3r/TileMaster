# Generates the sprites of the crafting table and of wood, with their icons.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCraftingTableSprites.ps1
#
# CraftingTable.png, UICraftingTable.png  a workbench with a hammer and a saw, 2x2 tiles
# Wood.png, UIWood.png                    three stacked logs
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Size = 32

function New-Color([int]$r, [int]$g, [int]$b) {
    return [System.Drawing.Color]::FromArgb(255, [Math]::Max(0, [Math]::Min(255, $r)), [Math]::Max(0, [Math]::Min(255, $g)), [Math]::Max(0, [Math]::Min(255, $b)))
}

# Always the same value for the same position, from 0 to 1
function Get-Noise([int]$x, [int]$y) {
    $value = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453
    return $value - [Math]::Floor($value)
}

# The same wood as the chest
function Get-WoodColor([double]$shade) {
    return New-Color (150 + $shade) (94 + $shade * 0.8) (52 + $shade * 0.55)
}

function Save-Sprite($bitmap, [string]$itemPath, [string]$iconPath) {
    $bitmap.Save((Join-Path $ContentDir $itemPath))
    $bitmap.Save((Join-Path $ContentDir $iconPath))
    $bitmap.Dispose()
}

$outline = New-Color 44 28 28

# --- Crafting table ---

$TopY = 11        # table top
$TopBottom = 17

function Test-Table([int]$x, [int]$y) {
    if ($x -lt 0 -or $x -ge $Size -or $y -lt $TopY -or $y -ge $Size) { return $false }
    if ($y -le $TopBottom) { return $true }
    if (($x -ge 2 -and $x -le 7) -or ($x -ge 24 -and $x -le 29)) { return $true }     # legs
    return $x -gt 7 -and $x -lt 24 -and $y -ge 25 -and $y -le 28                       # board between them
}

# Tools. Each letter is a color, a dot leaves the picture as it is
$toolColors = @{
    'o' = $outline; 'l' = (New-Color 206 210 220); 'm' = (New-Color 146 150 164); 'd' = (New-Color 96 98 112)
    'w' = (New-Color 196 136 78); 'v' = (New-Color 146 92 50)
}
$tools = @(
    # hammer, standing on its head
    @{ X = 4; Y = 1; Rows = @(
        '..oooo..',
        '..owvo..',
        '..owvo..',
        '..owvo..',
        'oooooooo',
        'ollmmmdo',
        'olmmmmdo',
        'ommmmddo',
        'ommmdddo',
        'oooooooo') },
    # saw, lying on the table
    @{ X = 14; Y = 5; Rows = @(
        '...........ooo..',
        'ooooooooooowwwo.',
        'olllllllllowovo.',
        'ommmmmmmmmowvvo.',
        'dodododododoooo.') })

$table = [System.Drawing.Bitmap]::new($Size, $Size)
for ($y = 0; $y -lt $Size; $y++) {
    for ($x = 0; $x -lt $Size; $x++) {
        if (-not (Test-Table $x $y)) { continue }
        $edge = -not (Test-Table ($x - 1) $y) -or -not (Test-Table ($x + 1) $y) -or -not (Test-Table $x ($y - 1)) -or -not (Test-Table $x ($y + 1))
        $isLeg = $y -gt $TopBottom -and ($x -le 7 -or $x -ge 24)
        if ($edge) { $color = $outline }
        elseif ($y -le $TopBottom) {
            # light from above, with grain along the boards
            $shade = @(44, 28, 4, -12, -30)[$y - $TopY - 1] + 18 * ((Get-Noise ([Math]::Floor($x / 4)) $y) - 0.5)
            if ($x -eq 11 -or $x -eq 21) { $shade -= 34 }
            $color = Get-WoodColor $shade
        }
        elseif ($isLeg) {
            $column = if ($x -le 7) { $x - 3 } else { $x - 25 }
            $shade = @(10, 0, -14, -28)[$column] + 14 * ((Get-Noise $x ([Math]::Floor($y / 3))) - 0.5)
            if ($y -le $TopBottom + 2) { $shade -= 28 }     # shadow of the table top
            $color = Get-WoodColor $shade
        }
        else { $color = Get-WoodColor (-26 + 16 * ((Get-Noise ([Math]::Floor($x / 3)) $y) - 0.5)) }
        $table.SetPixel($x, $y, $color)
    }
}
foreach ($tool in $tools) {
    for ($row = 0; $row -lt $tool.Rows.Count; $row++) {
        for ($column = 0; $column -lt $tool.Rows[$row].Length; $column++) {
            $letter = [string]$tool.Rows[$row][$column]
            if ($letter -ne '.') { $table.SetPixel($tool.X + $column, $tool.Y + $row, $toolColors[$letter]) }
        }
    }
}
Save-Sprite $table 'Items\Crafting Table\CraftingTable.png' 'UI\UICraftingTable.png'

# --- Wood ---

$wood = [System.Drawing.Bitmap]::new($Size, $Size)
$radius = 7.6
# The ends of the logs, the one on top last
foreach ($center in @(@(8, 22.5), @(23, 22.5), @(15.5, 9.5))) {
    for ($y = 0; $y -lt $Size; $y++) {
        for ($x = 0; $x -lt $Size; $x++) {
            $dx = $x - $center[0]
            $dy = $y - $center[1]
            $distance = [Math]::Sqrt($dx * $dx + $dy * $dy)
            if ($distance -gt $radius) { continue }
            $light = -2.2 * ($dx + $dy)
            if ($distance -gt $radius - 1) { $color = $outline }
            elseif ($distance -gt $radius - 2.4) { $color = Get-WoodColor (-46 + $light) }      # bark
            else {
                $ring = if ([Math]::Floor($distance / 1.5) % 2 -eq 0) { 24 } else { 56 }
                $color = Get-WoodColor ($ring + $light + 10 * ((Get-Noise $x $y) - 0.5))
            }
            $wood.SetPixel($x, $y, $color)
        }
    }
}
Save-Sprite $wood 'Items\Wood\Wood.png' 'UI\UIWood.png'
