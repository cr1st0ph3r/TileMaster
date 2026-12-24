# Generates the sprites of the slime variants, by recoloring the blue slime.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSlimeSprites.ps1
#
# Reads Entities\Slime\{Slime,Walk,Damage}.png and writes the same three for each variant, to
# Entities\<Name>\{<Name>,Walk,Damage}.png. Damage.png is the red flash of a hit, the same for all. Run it again after changing the blue slime.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$EntitiesDir = Join-Path (Resolve-Path $ContentDir).Path 'Entities'

# Hue in degrees. Saturation and Light multiply those of the blue slime
$variants = @(
    @{ Name = 'Green Slime';  Hue = 115; Saturation = 0.75; Light = 0.9 },
    @{ Name = 'Red Slime';    Hue = 0;   Saturation = 0.85; Light = 0.95 },
    @{ Name = 'Purple Slime'; Hue = 280; Saturation = 0.8;  Light = 0.8 },
    @{ Name = 'Sand Slime';   Hue = 42;  Saturation = 0.6;  Light = 1.1 })

function Get-Channel([double]$p, [double]$q, [double]$t) {
    if ($t -lt 0) { $t += 1 }
    if ($t -gt 1) { $t -= 1 }
    if ($t -lt 1 / 6) { return $p + ($q - $p) * 6 * $t }
    if ($t -lt 1 / 2) { return $q }
    if ($t -lt 2 / 3) { return $p + ($q - $p) * (2 / 3 - $t) * 6 }
    return $p
}

function Convert-Pixel([System.Drawing.Color]$color, $variant) {
    # Grays, like the shine and the outline, have no hue to change
    $s = $color.GetSaturation() * $variant.Saturation
    # The shades of the blue slime differ in hue, not in lightness, so this uses how bright they look
    $l = (0.3 * $color.R + 0.59 * $color.G + 0.11 * $color.B) / 255
    if ($l -lt 0.9) { $l = (0.1 + 0.7 * $l) * $variant.Light }
    $h = $variant.Hue / 360
    $q = if ($l -lt 0.5) { $l * (1 + $s) } else { $l + $s - $l * $s }
    $p = 2 * $l - $q
    $r = [int](255 * (Get-Channel $p $q ($h + 1 / 3)))
    $g = [int](255 * (Get-Channel $p $q $h))
    $b = [int](255 * (Get-Channel $p $q ($h - 1 / 3)))
    return [System.Drawing.Color]::FromArgb($color.A, $r, $g, $b)
}

foreach ($variant in $variants) {
    $dir = Join-Path $EntitiesDir $variant.Name
    New-Item -ItemType Directory -Force $dir | Out-Null
    Copy-Item (Join-Path $EntitiesDir 'Slime\Damage.png') $dir -Force
    foreach ($sprite in 'Slime', 'Walk') {
        $source = [System.Drawing.Bitmap]::new((Join-Path $EntitiesDir "Slime\$sprite.png"))
        $result = [System.Drawing.Bitmap]::new($source.Width, $source.Height)
        for ($y = 0; $y -lt $source.Height; $y++) {
            for ($x = 0; $x -lt $source.Width; $x++) {
                $color = $source.GetPixel($x, $y)
                if ($color.A -gt 0) { $result.SetPixel($x, $y, (Convert-Pixel $color $variant)) }
            }
        }
        $file = if ($sprite -eq 'Slime') { $variant.Name } else { $sprite }
        $result.Save((Join-Path $dir "$file.png"))
        $result.Dispose()
        $source.Dispose()
    }
}
