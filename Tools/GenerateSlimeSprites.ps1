# Generates the sprites of the slime variants, by swapping the colors of the blue slime, and the giant slime, which is the green one enlarged.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSlimeSprites.ps1
#
# Reads Entities\Slime\{Slime,Walk,Damage}.png and writes the same three for each variant, to
# Entities\<Name>\{<Name>,Walk,Damage}.png. Damage.png is the red flash of a hit, the same for all. Run it again after changing the blue slime.
# Sprites that already look right are not written again.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$EntitiesDir = Join-Path (Resolve-Path $ContentDir).Path 'Entities'

# The colors of the blue slime, and what each variant has in their place, in the same order:
#            outline   dark      shade     body      light     rim       shine
$blue =      '12307a', '1a5fc4', '1f86e0', '22aef0', '62d8fa', '7eeaf6', 'f4ffff'
$variants = [ordered]@{
    'Green Slime'  = '123f1c', '1f7429', '2a9a30', '40c238', '86e45a', 'b4f07a', 'f8ffe8'
    'Red Slime'    = '4a0c18', '8e1620', 'b81f24', 'dc3430', 'f8705a', 'ff9a70', 'fff2ea'
    'Purple Slime' = '2a0f4a', '521a86', '6c25a6', '8a37c8', 'b66cea', 'd696fa', 'fbf0ff'
    'Sand Slime'   = '4c3414', '8a6428', 'ac8438', 'ccaa5a', 'e8cf88', 'f6e4a8', 'fffbea'
    'Ice Slime'    = '177087', '1fa5c7', '3bbedf', '5cd2f0', 'a7e9fa', 'caf0fa', 'f9feff'
    'Fungal Slime' = '0c2f3a', '12625e', '1a8a76', '34bd94', '86eabc', 'bcffd8', 'f6fff4'
    'Void Slime'   = '0a0614', '1c1030', '2a1a46', '3c2662', '5e3c94', '9a5ee0', 'f2dcff'
    'Quartz Slime' = '4a4270', '8a80b4', 'aaa2d0', 'ccc6e8', 'e8e2f8', 'f6d8f4', 'ffffff'
    'Moss Slime'   = '24400a', '4a7c10', '66a018', '8ccc26', 'b8ec52', 'd8fa84', 'fbffe4'
    'Lava Slime'   = '3a0e0a', '9c2410', 'cc3c10', 'f0641a', 'ffa03a', 'ffd05e', 'fffbd8'
}

function Test-SameImage([System.Drawing.Bitmap]$image, [string]$path) {
    if (-not (Test-Path $path)) { return $false }
    $other = [System.Drawing.Bitmap]::new($path)
    try {
        if ($image.Size -ne $other.Size) { return $false }
        for ($y = 0; $y -lt $image.Height; $y++) {
            for ($x = 0; $x -lt $image.Width; $x++) {
                if ($image.GetPixel($x, $y) -ne $other.GetPixel($x, $y)) { return $false }
            }
        }
        return $true
    }
    finally { $other.Dispose() }
}

# Moss over the top of each frame of the moss slime, with a tuft of grass and a flower. The frames get taller, or there would be no room
$TuftRoom = 7
$Frames = 4
$moss = '1c3c16', '2c6420', '46902c', '70bc40' | ForEach-Object { [System.Drawing.Color]::FromArgb(255, [System.Drawing.Color]::FromArgb([Convert]::ToInt32($_, 16))) }
function Add-Moss([System.Drawing.Bitmap]$source, [int]$frames, [bool]$isHurt) {
    $result = [System.Drawing.Bitmap]::new($source.Width, $source.Height + $TuftRoom)
    for ($y = 0; $y -lt $source.Height; $y++) {
        for ($x = 0; $x -lt $source.Width; $x++) { $result.SetPixel($x, $y + $TuftRoom, $source.GetPixel($x, $y)) }
    }
    function Set-Moss([int]$x, [int]$y, $color) {
        if ($isHurt) { $color = [System.Drawing.Color]::FromArgb(255, [int]($color.R * 0.5 + 110), [int]($color.G * 0.55), [int]($color.B * 0.55)) }
        if ($y -ge 0) { $result.SetPixel($x, $y, $color) }
    }
    $width = $source.Width / $frames
    for ($frame = 0; $frame -lt $frames; $frame++) {
        for ($column = 5; $column -le 22; $column++) {
            $x = $frame * $width + $column
            $top = 0
            while ($top -lt $result.Height -and $result.GetPixel($x, $top).A -eq 0) { $top++ }
            if ($top -ge $result.Height - 10) { continue }
            # Ragged at the lower edge
            $depth = 2 + ($column * 5) % 3
            for ($i = 0; $i -lt $depth; $i++) { Set-Moss $x ($top + $i) $moss[$(if ($i -eq 0) { 1 } elseif ($i -eq $depth - 1) { 2 } else { 3 })] }
            # Blades: none at the sides, the highest in the middle
            $height = (0, 2, 5, 3, 6, 4, 7, 3, 5, 2, 4, 0)[[Math]::Min(11, [Math]::Max(0, $column - 8))]
            for ($i = 1; $i -le $height; $i++) { Set-Moss $x ($top - $i) $moss[$(if ($i -eq $height) { 3 } elseif ($column % 2) { 1 } else { 2 })] }
            if ($column -eq 16) {
                $white = [System.Drawing.Color]::FromArgb(255, 250, 244, 226)
                foreach ($petal in @(-1, 0), @(1, 0), @(0, -1), @(0, 1)) { Set-Moss ($x + $petal[0]) ($top - 4 + $petal[1]) $white }
                Set-Moss $x ($top - 4) ([System.Drawing.Color]::FromArgb(255, 246, 190, 60))
            }
        }
    }
    return $result
}

foreach ($name in $variants.Keys) {
    $palette = @{}
    for ($i = 0; $i -lt $blue.Count; $i++) { $palette[$blue[$i]] = [Convert]::ToInt32($variants[$name][$i], 16) }

    $dir = Join-Path $EntitiesDir $name
    New-Item -ItemType Directory -Force $dir | Out-Null
    Copy-Item (Join-Path $EntitiesDir 'Slime\Damage.png') $dir -Force
    foreach ($sprite in 'Slime', 'Walk') {
        $source = [System.Drawing.Bitmap]::new((Join-Path $EntitiesDir "Slime\$sprite.png"))
        $result = [System.Drawing.Bitmap]::new($source.Width, $source.Height)
        for ($y = 0; $y -lt $source.Height; $y++) {
            for ($x = 0; $x -lt $source.Width; $x++) {
                $color = $source.GetPixel($x, $y)
                if ($color.A -eq 0) { continue }
                $key = '{0:x2}{1:x2}{2:x2}' -f $color.R, $color.G, $color.B
                if (-not $palette.ContainsKey($key)) { throw "$sprite.png has the color $key at $x, $y, which is not in the palette. Add it to `$blue and to each variant." }
                $result.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($color.A, [System.Drawing.Color]::FromArgb($palette[$key])))
            }
        }
        if ($name -eq 'Moss Slime') {
            $plain = $result
            $result = Add-Moss $plain $Frames $false
            $plain.Dispose()
        }
        $file = if ($sprite -eq 'Slime') { $name } else { $sprite }
        $path = Join-Path $dir "$file.png"
        if (-not (Test-SameImage $result $path)) { $result.Save($path) }
        $result.Dispose()
        $source.Dispose()
    }
    if ($name -eq 'Moss Slime') {
        $source = [System.Drawing.Bitmap]::new((Join-Path $EntitiesDir 'Slime\Damage.png'))
        $result = Add-Moss $source 1 $true
        $source.Dispose()
        $result.Save((Join-Path $dir 'Damage.png'))
        $result.Dispose()
    }
}

# The giant slime: each pixel of the green one becomes a square
$scale = 4
$dir = Join-Path $EntitiesDir 'Giant Slime'
New-Item -ItemType Directory -Force $dir | Out-Null
foreach ($sprite in 'Green Slime', 'Walk', 'Damage') {
    $source = [System.Drawing.Bitmap]::new((Join-Path $EntitiesDir "Green Slime\$sprite.png"))
    $result = [System.Drawing.Bitmap]::new($source.Width * $scale, $source.Height * $scale)
    for ($y = 0; $y -lt $result.Height; $y++) {
        for ($x = 0; $x -lt $result.Width; $x++) {
            $result.SetPixel($x, $y, $source.GetPixel([Math]::Floor($x / $scale), [Math]::Floor($y / $scale)))
        }
    }
    $file = if ($sprite -eq 'Green Slime') { 'Giant Slime' } else { $sprite }
    $path = Join-Path $dir "$file.png"
    if (-not (Test-SameImage $result $path)) { $result.Save($path) }
    $result.Dispose()
    $source.Dispose()
}
