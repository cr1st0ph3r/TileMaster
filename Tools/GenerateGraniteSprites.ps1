# Generates the sprites of the granite: interlocked crystals of pink feldspar and gray quartz, with specks of black mica.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateGraniteSprites.ps1
#
# UIGranite.png  the icon
# Granite.png    the first variant
# atlas.png      gets the three variants of the block, in its 3rd row and in the free cells of its 10th; nothing else in
#                it changes
#
# Everything is placed at random, but always the same. The crystals wrap around the tile, so that it repeats without a
# seam, and the quartz has the grays of the stone, which the granite is found in.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Grid = 5  # crystals along each side

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Shaded side, body and lit side of each kind of crystal
$rose = @((New-Color 150 94 85), (New-Color 172 111 101), (New-Color 189 129 117))
$pale = @((New-Color 168 109 99), (New-Color 187 128 116), (New-Color 208 154 141))
$deep = @((New-Color 131 79 73), (New-Color 152 95 87), (New-Color 168 109 99))
$quartz = @((New-Color 116 110 110), (New-Color 136 130 129), (New-Color 156 149 147))
$mica = New-Color 70 52 55
$quartzCount = 5  # per tile
$quartzGap = 5    # pixels between their centers, at least

function Get-Granite([int]$seed) {
    $random = [System.Random]::new($seed)
    $size = $Tile / $Grid
    $centers = for ($i = 0; $i -lt $Grid * $Grid; $i++) {
        , @((($i % $Grid) * $size + $random.NextDouble() * $size), ([Math]::Floor($i / $Grid) * $size + $random.NextDouble() * $size))
    }
    function Get-Distance([double]$x, [double]$y, [double[]]$center) {
        $dx = [Math]::Abs($x - $center[0])
        $dy = [Math]::Abs($y - $center[1])
        $dx = [Math]::Min($dx, $Tile - $dx)
        $dy = [Math]::Min($dy, $Tile - $dy)
        return [Math]::Sqrt($dx * $dx + $dy * $dy)
    }

    # The quartz is spread out, or the clumps would show a pattern where the tile repeats
    $quartzCenters = @()
    $kinds = foreach ($center in $centers) {
        $isFree = -not ($quartzCenters | Where-Object { (Get-Distance $center[0] $center[1] $_) -lt $quartzGap })
        $roll = $random.Next(100)
        if ($quartzCenters.Count -lt $quartzCount -and $isFree -and $roll -lt 50) { $quartzCenters += , $center; , $quartz }
        elseif ($roll % 10 -lt 5) { , $rose }
        elseif ($roll % 10 -lt 8) { , $pale }
        else { , $deep }
    }

    # Each pixel belongs to the crystal with the nearest center, also across the sides of the tile
    $owner = [int[]]::new($Tile * $Tile)
    for ($i = 0; $i -lt $owner.Count; $i++) {
        $nearest = [double]::MaxValue
        for ($c = 0; $c -lt $centers.Count; $c++) {
            $distance = Get-Distance ($i % $Tile + 0.5) ([Math]::Floor($i / $Tile) + 0.5) $centers[$c]
            if ($distance -lt $nearest) { $nearest = $distance; $owner[$i] = $c }
        }
    }

    # The light comes from the top left
    $pixels = [System.Drawing.Color[]]::new($Tile * $Tile)
    for ($y = 0; $y -lt $Tile; $y++) {
        for ($x = 0; $x -lt $Tile; $x++) {
            $own = $owner[$y * $Tile + $x]
            $up = $owner[(($y + $Tile - 1) % $Tile) * $Tile + $x]
            $left = $owner[$y * $Tile + ($x + $Tile - 1) % $Tile]
            $down = $owner[(($y + 1) % $Tile) * $Tile + $x]
            $right = $owner[$y * $Tile + ($x + 1) % $Tile]
            $shade = if ($down -ne $own -or $right -ne $own) { 0 } elseif ($up -ne $own -or $left -ne $own) { 2 } else { 1 }
            $pixels[$y * $Tile + $x] = $kinds[$own][$shade]
        }
    }

    # Mica sits between the crystals, in specks of one or two pixels
    for ($speck = 0; $speck -lt 7; $speck++) {
        do { $x = $random.Next($Tile); $y = $random.Next($Tile) }
        while ($owner[$y * $Tile + $x] -eq $owner[(($y + 1) % $Tile) * $Tile + $x])
        $length = $random.Next(1, 3)
        for ($i = 0; $i -lt $length; $i++) {
            $pixels[$y * $Tile + $x] = $mica
            if ($random.Next(2) -eq 0) { $x = ($x + 1) % $Tile } else { $y = ($y + 1) % $Tile }
        }
    }
    return , $pixels
}

# Column and row in the atlas of each variant
$cells = @(@(3, 2), @(4, 9), @(5, 9))

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
for ($variant = 0; $variant -lt $cells.Count; $variant++) {
    $granite = Get-Granite (211 + $variant)
    for ($i = 0; $i -lt $granite.Count; $i++) {
        $atlas.SetPixel($cells[$variant][0] * $Tile + $i % $Tile, $cells[$variant][1] * $Tile + [Math]::Floor($i / $Tile), $granite[$i])
    }
}
$atlas.Save($atlasPath)
$atlas.Dispose()

$granite = Get-Granite 211
$sprite = [System.Drawing.Bitmap]::new($Tile, $Tile)
for ($i = 0; $i -lt $granite.Count; $i++) { $sprite.SetPixel($i % $Tile, [Math]::Floor($i / $Tile), $granite[$i]) }
$sprite.Save((Join-Path $ContentDir 'Tiles\Granite\Granite.png'))
$sprite.Dispose()

# The icon is the first variant at double size, with an outline
$last = $Tile - 1
$icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
for ($y = 0; $y -lt 2 * $Tile; $y++) {
    for ($x = 0; $x -lt 2 * $Tile; $x++) {
        $tileX = [Math]::Floor($x / 2)
        $tileY = [Math]::Floor($y / 2)
        $isEdge = $tileX -eq 0 -or $tileY -eq 0 -or $tileX -eq $last -or $tileY -eq $last
        $color = if ($isEdge) { New-Color 66 40 40 } else { $granite[$tileY * $Tile + $tileX] }
        $icon.SetPixel($x, $y, $color)
    }
}
$icon.Save((Join-Path $ContentDir 'UI\UIGranite.png'))
$icon.Dispose()
