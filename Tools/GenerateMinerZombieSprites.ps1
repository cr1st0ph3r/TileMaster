# Generates the sprites of the miner zombie: the zombie ones with a mining helmet on. Run GenerateZombieSprites.ps1 first if the zombie changes.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateMinerZombieSprites.ps1
param(
    [string]$ZombieDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Zombie'),
    [string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Miner Zombie'))

Add-Type -AssemblyName System.Drawing
$ZombieDir = (Resolve-Path $ZombieDir).Path
$OutDir = (New-Item -ItemType Directory -Force $OutDir).FullName
$FrameWidth = 32

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters. The same colors as the item, see GenerateMiningHelmetSprites.ps1
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 36 22 28       # outline
$colors['y'] = New-Color 190 124 30     # shell
$colors['Y'] = New-Color 232 172 48
$colors['H'] = New-Color 255 222 120
$colors['m'] = New-Color 122 130 150    # lamp
$colors['W'] = New-Color 255 255 255

# Covers all the hair above the brim
$HelmetX = 6
$helmet = @(
    '......oooooo........',
    '....ooYYYYYYoo......',
    '...oYHHYYYYYYyo.....',
    '..oYHHYYYYYYYyooo...',
    '..oYHYYYYYYYyommmo..',
    '.oYYYYYYYYYYyomWWWo.',
    '.oYYYYYYYYYyyomWWWo.',
    'oYYYYYYYYYYYYyommmoo',
    'oooooooooooooooooooo')

# $bobs: how far down the head is in each frame, as in GenerateZombieSprites.ps1
function Convert-Sprite([string]$source, [string]$target, [int[]]$bobs, [bool]$isHurt) {
    $sprite = [System.Drawing.Bitmap]::new((Join-Path $ZombieDir $source))
    for ($frame = 0; $frame -lt $bobs.Count; $frame++) {
        for ($y = 0; $y -lt $helmet.Count; $y++) {
            for ($x = 0; $x -lt $helmet[$y].Length; $x++) {
                $letter = [string]$helmet[$y][$x]
                if ($letter -eq '.') { continue }
                $color = $colors[$letter]
                # Reddened like the rest of the body
                if ($isHurt) { $color = New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)) }
                $sprite.SetPixel($frame * $FrameWidth + $HelmetX + $x, $y + $bobs[$frame], $color)
            }
        }
    }
    $sprite.Save((Join-Path $OutDir $target), [System.Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose()
}

Convert-Sprite 'Zombie.png' 'Miner Zombie.png' @(0) $false
Convert-Sprite 'Walk.png' 'Walk.png' @(1, 1, 0, 0, 1, 1, 0, 0) $false
Convert-Sprite 'Damage.png' 'Damage.png' @(0) $true
