# Generates the sprites of the cactus sword from those of the sword: a ribbed green blade with spines, and a wooden guard.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCactusSwordSprites.ps1
#
# CactusSword.png    the one that is swung
# UICactusSword.png  the icon
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function New-Color($r, $g, $b) { [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }
$light = New-Color 122 186 88
$middle = New-Color 74 138 62
$dark = New-Color 50 102 50
$spine = New-Color 226 224 178

New-Item -ItemType Directory -Force (Join-Path $ContentDir 'Items\Cactus Sword') | Out-Null
$sprites = @{
    'Items\Steel Sword\SteelSword.png' = 'Items\Cactus Sword\CactusSword.png'
    'UI\UISteelSword.png' = 'UI\UICactusSword.png'
}
foreach ($source in $sprites.Keys) {
    $sword = [System.Drawing.Bitmap]::new((Join-Path $ContentDir $source))
    $cactus = [System.Drawing.Bitmap]::new($sword.Width, $sword.Height)
    for ($y = 0; $y -lt $sword.Height; $y++) {
        for ($x = 0; $x -lt $sword.Width; $x++) {
            $c = $sword.GetPixel($x, $y)
            $brightness = [Math]::Max($c.R, [Math]::Max($c.G, $c.B))
            $spread = $brightness - [Math]::Min($c.R, [Math]::Min($c.G, $c.B))
            if ($c.A -gt 0 -and $brightness -gt 90) {
                # The blade is gray, the guard yellow and the handle brown
                if ($spread -lt 60) {
                    $c = if (($x + $y) % 6 -eq 0 -and $x -ne $y) { $spine } elseif ($brightness -gt 215) { $light } elseif ($brightness -gt 170) { $middle } else { $dark }
                }
                elseif ($c.G -gt 0.6 * $c.R) { $c = New-Color ([int]($c.R * 0.66)) ([int]($c.G * 0.6)) $c.B }
            }
            $cactus.SetPixel($x, $y, $c)
        }
    }
    $cactus.Save((Join-Path $ContentDir $sprites[$source]))
    $cactus.Dispose()
    $sword.Dispose()
}
