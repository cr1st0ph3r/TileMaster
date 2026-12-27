# Generates the sprites of the dirt and the stone, and puts them in the sprites that show them.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateDirtAndStoneSprites.ps1
#
# UIDirt.png, UIStone.png  the icons
# atlas.png                gets the four variants of the dirt and its slope, and the three of the stone. The dirt under the
#                          grass and the rock of the stalactites and the stalagmite are replaced too, but the blades of
#                          grass and the outlines stay. Nothing else in it changes
#
# Run GenerateIronOreSprites.ps1 and then GenerateCopperAndTinOreSprites.ps1 after it, as the ores copy the stone.
#
# Everything is placed at random, but always the same. What crosses a side of the tile is the same in all the variants, so
# that any of them can be next to any other without a seam.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$last = $Tile - 1

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# --- Dirt: packed earth with clods lit from the top left, and a few pebbles ---

$dirtColors = @{
    [char]'b' = New-Color 121 82 55     # body
    [char]'g' = New-Color 112 75 50     # grain
    [char]'d' = New-Color 98 64 43      # shaded
    [char]'k' = New-Color 78 50 35      # gap under a clod
    [char]'l' = New-Color 141 98 67     # lit
    [char]'h' = New-Color 163 118 82    # edge towards the light
    [char]'p' = New-Color 139 130 124   # pebble
    [char]'q' = New-Color 104 95 91     # its shaded side
}
# A dot leaves what is below
$clods = @(
    @('.hhl.', 'hlllb', 'lllbd', '.ddk.'),
    @('.hl.', 'hllb', 'lbbd', '.kk.'),
    @('hhl', 'lbd', '.k.'),
    @('.hll.', 'llbbd', '.dkk.'),
    @('hl', 'dk'))
$specks = @(@('dd.', '.kd'), @('dk'), @('d', 'k'), @('l'), @('ld'), @('kd.', '.d.'))
$pebbles = @(@('pq', 'qk'), @('pp', 'qk'))

function Get-Dirt([int]$seed) {
    $pixels = [char[]]::new($Tile * $Tile)
    $taken = [bool[]]::new($Tile * $Tile)
    $random = [System.Random]::new($seed)
    for ($i = 0; $i -lt $pixels.Count; $i++) { $pixels[$i] = if ($random.Next(100) -lt 24) { 'g' } else { 'b' } }

    # Returns whether there was room for it
    function Add-Stamp([string[]]$stamp, [int]$left, [int]$top) {
        $cells = @(for ($y = 0; $y -lt $stamp.Count; $y++) {
            for ($x = 0; $x -lt $stamp[$y].Length; $x++) {
                if ($stamp[$y][$x] -ne '.') { , @(((($top + $y) % $Tile) * $Tile + ($left + $x) % $Tile), $stamp[$y][$x]) }
            }
        })
        foreach ($cell in $cells) { if ($taken[$cell[0]]) { return $false } }
        foreach ($cell in $cells) { $pixels[$cell[0]] = $cell[1]; $taken[$cell[0]] = $true }
        return $true
    }

    # Those over the sides
    [void](Add-Stamp $clods[0] 13 2)
    [void](Add-Stamp $clods[3] 14 10)
    [void](Add-Stamp $clods[1] 3 14)
    [void](Add-Stamp $clods[2] 10 15)
    [void](Add-Stamp $specks[0] 15 7)
    [void](Add-Stamp $specks[1] 7 0)
    # and the rest inside
    foreach ($group in @(@($clods, 5), @($pebbles, 1), @($specks, 7))) {
        for ($i = 0; $i -lt $group[1]; $i++) {
            $stamp = $group[0][$random.Next($group[0].Count)]
            for ($try = 0; $try -lt 40; $try++) {
                $x = $random.Next(1, $Tile - $stamp[0].Length); $y = $random.Next(1, $Tile - $stamp.Count)
                if (Add-Stamp $stamp $x $y) { break }
            }
        }
    }
    return , [System.Drawing.Color[]]($pixels | ForEach-Object { $dirtColors[$_] })
}

# --- Stone: worn faces of rock, wider than high, with cracks where some of them meet ---

$faces = @(
    # Shaded side, body and lit side
    @((New-Color 109 106 108), (New-Color 121 118 119), (New-Color 134 131 131)),
    @((New-Color 114 111 112), (New-Color 127 124 124), (New-Color 142 139 138)),
    @((New-Color 104 101 104), (New-Color 115 112 114), (New-Color 128 125 126)))
$crack = New-Color 87 84 89
$StoneColumns = 3
$StoneRows = 3

function Get-Stone([int]$seed) {
    $shared = [System.Random]::new(38)
    $random = [System.Random]::new($seed)
    $width = $Tile / $StoneColumns
    $height = $Tile / $StoneRows
    $centers = for ($row = 0; $row -lt $StoneRows; $row++) {
        for ($column = 0; $column -lt $StoneColumns; $column++) {
            $jitterX = $shared.NextDouble(); $jitterY = $shared.NextDouble(); $tone = $shared.Next(3)
            if ($row -eq 1 -and $column -lt 2) { $jitterX = $random.NextDouble(); $jitterY = $random.NextDouble(); $tone = $random.Next(3) }
            $shift = if ($row % 2) { $width / 2 } else { 0 }
            , @((($column + $jitterX) * $width + $shift), (($row + $jitterY) * $height), $tone)
        }
    }

    # Each pixel belongs to the face with the nearest center, also across the sides of the tile
    $owner = [int[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $owner.Count; $i++) {
        $nearest = [double]::MaxValue
        for ($c = 0; $c -lt $centers.Count; $c++) {
            $dx = [Math]::Abs($i % $Tile + 0.5 - $centers[$c][0]) % $Tile
            $dy = [Math]::Abs([Math]::Floor($i / $Tile) + 0.5 - $centers[$c][1]) % $Tile
            $dx = [Math]::Min($dx, $Tile - $dx)
            $dy = 1.25 * [Math]::Min($dy, $Tile - $dy)
            $distance = $dx * $dx + $dy * $dy
            if ($distance -lt $nearest) { $nearest = $distance; $owner[$i] = $c }
        }
    }

    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $own = $owner[$y * $Tile + $x]
            $up = $owner[(($y + $last) % $Tile) * $Tile + $x]
            $left = $owner[$y * $Tile + ($x + $last) % $Tile]
            $down = $owner[(($y + 1) % $Tile) * $Tile + $x]
            $right = $owner[$y * $Tile + ($x + 1) % $Tile]
            $face = $faces[$centers[$own][2]]
            $isLow = $down -ne $own -or $right -ne $own
            $pixels[$y * $Tile + $x] =
                if ($down -ne $own -and ($own + $down) % 3 -eq 0) { $crack }
                elseif ($isLow) { $face[0] }
                elseif ($up -ne $own -or $left -ne $own) { $face[2] }
                else { $face[1] }
        }
    }

    # Chips in the faces, away from the sides
    for ($chip = 0; $chip -lt 5; $chip++) {
        $x = $random.Next(2, $last - 2); $y = $random.Next(2, $last - 1)
        $face = $faces[$centers[$owner[$y * $Tile + $x]][2]]
        $pixels[$y * $Tile + $x] = $face[0]
        if ($chip -lt 3) { $pixels[$y * $Tile + $x + 1] = $face[0] }
    }
    return , $pixels
}

# --- Output ---

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))

$dirts = 0..3 | ForEach-Object { , (Get-Dirt (311 + $_)) }
$stones = 0..2 | ForEach-Object { , (Get-Stone (331 + $_)) }
$dirt = $dirts[0]
$stone = $stones[0]

function Set-Cell([int]$column, [int]$row, $pixels) {
    for ($i = 0; $i -lt $pixels.Count; $i++) { $atlas.SetPixel($column * $Tile + $i % $Tile, $row * $Tile + [Math]::Floor($i / $Tile), $pixels[$i]) }
}
for ($i = 0; $i -lt 4; $i++) { Set-Cell $i 0 $dirts[$i] }
for ($i = 0; $i -lt 3; $i++) { Set-Cell $i 3 $stones[$i] }

$slope = for ($i = 0; $i -lt $dirt.Count; $i++) {
    $depth = $i % $Tile + [Math]::Floor($i / $Tile) - $last
    if ($depth -lt 0) { [System.Drawing.Color]::Transparent } elseif ($depth -eq 0) { $dirtColors[[char]'l'] } else { $dirt[$i] }
}
Set-Cell 4 0 $slope

# The dirt under the grass: whatever is not green. The nine tiles and the slope
$grassCells = @(@(5, 0), @(0, 1), @(1, 1), @(2, 1), @(3, 1), @(4, 1), @(5, 1), @(0, 2), @(1, 2), @(2, 2))
foreach ($cell in $grassCells) {
    for ($i = 0; $i -lt $dirt.Count; $i++) {
        $x = $cell[0] * $Tile + $i % $Tile
        $y = $cell[1] * $Tile + [Math]::Floor($i / $Tile)
        $old = $atlas.GetPixel($x, $y)
        if ($old.A -gt 0 -and $old.G -le $old.R) { $atlas.SetPixel($x, $y, $dirt[$i]) }
    }
}

# The stalactites and the stalagmite keep their shape, with a dark edge on the side away from the light
foreach ($cell in @(@(4, 2), @(5, 2), @(5, 4))) {
    for ($i = 0; $i -lt $stone.Count; $i++) {
        $inX = $i % $Tile
        $inY = [Math]::Floor($i / $Tile)
        $x = $cell[0] * $Tile + $inX
        $y = $cell[1] * $Tile + $inY
        if ($atlas.GetPixel($x, $y).A -eq 0) { continue }
        $isEdge = $inX -lt $last -and $atlas.GetPixel($x + 1, $y).A -eq 0
        $atlas.SetPixel($x, $y, $(if ($isEdge) { $crack } else { $stone[$i] }))
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

# The icons are the first variants at double size, with an outline
foreach ($block in @(@('UIDirt', $dirt, (New-Color 54 33 23)), @('UIStone', $stone, (New-Color 44 40 42)))) {
    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    for ($y = 0; $y -lt 2 * $Tile; $y++) {
        for ($x = 0; $x -lt 2 * $Tile; $x++) {
            $tileX = [Math]::Floor($x / 2)
            $tileY = [Math]::Floor($y / 2)
            $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
            $icon.SetPixel($x, $y, $(if ($isEdge) { $block[2] } else { $block[1][$tileY * $Tile + $tileX] }))
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\$($block[0]).png"))
    $icon.Dispose()
}
