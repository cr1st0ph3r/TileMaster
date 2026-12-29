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
        $file = if ($sprite -eq 'Slime') { $name } else { $sprite }
        $path = Join-Path $dir "$file.png"
        if (-not (Test-SameImage $result $path)) { $result.Save($path) }
        $result.Dispose()
        $source.Dispose()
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
