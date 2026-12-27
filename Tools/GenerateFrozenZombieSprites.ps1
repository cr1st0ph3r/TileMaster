# Generates the sprites of the frozen zombie: the zombie ones turned blue by the cold, with snow on the head and shoulder and icicles under the arms.
# Run GenerateZombieSprites.ps1 first if the zombie changes.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateFrozenZombieSprites.ps1
param(
    [string]$ZombieDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Zombie'),
    [string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Frozen Zombie'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ZombieDir = (Resolve-Path $ZombieDir).Path
$OutDir = (New-Item -ItemType Directory -Force $OutDir).FullName
$FrameWidth = 32

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters. Close to those of the snow and the ice, see GenerateTundraSprites.ps1
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 28 40 66       # outline
$colors['s'] = New-Color 176 200 226    # snow
$colors['S'] = New-Color 226 236 247
$colors['W'] = New-Color 255 255 255
$colors['i'] = New-Color 104 168 214    # ice
$colors['I'] = New-Color 190 228 248

# zombie color -> frozen color, for the skin, the eyes, the hair and the clothes. The rest stays
$palette = @{
    '7FA65A' = (New-Color 112 162 204); '56783F' = (New-Color 72 114 164); '9CC072' = (New-Color 166 208 234)
    'B3261E' = (New-Color 40 236 255)
    '3A3F35' = (New-Color 74 98 134); '4F5546' = (New-Color 110 140 176); '292D28' = (New-Color 48 64 96)
    '4C5A66' = (New-Color 78 84 112); '62727D' = (New-Color 116 128 158); '37424C' = (New-Color 52 56 82)
}

# The snow covers all the hair, as the helmet of the miner does
$parts = @(
    @{ X = 5; Y = 0; Rows = @(
        '.......ooooooo.......',
        '....oooSWWWWSSoo.....',
        '...oSWWWWWWWWWSSo....',
        '..oSWWWWWWSWWWWSSo...',
        '.osSWWSWWWWWWWSWSso..',
        '.osSSWWWWWSWWWWSSSso.',
        'osSSSSWSSWWWSSWSSSso.',
        'osssSSsssSSsssSSssso.',
        '.oiIooiiooiIooiiooo..',
        '..oIo.oo..oIo.oo.....',
        '...o.......o.........') },
    # On the shoulder
    @{ X = 11; Y = 20; Rows = @(
        '.oSWSo.',
        'oSWWWSs',
        '.sSsSs.') },
    # Under the near arm
    @{ X = 13; Y = 26; Rows = @(
        'iIi.iI.iIi.iI',
        '.Ii.I...I..I.',
        '.I......I....') })

# $bobs: how far down the body is in each frame, as in GenerateZombieSprites.ps1
function Convert-Sprite([string]$source, [string]$target, [int[]]$bobs, [bool]$isHurt) {
    $sprite = [System.Drawing.Bitmap]::new((Join-Path $ZombieDir $source))
    if (-not $isHurt) {
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            for ($x = 0; $x -lt $sprite.Width; $x++) {
                $color = $sprite.GetPixel($x, $y)
                $key = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
                if ($color.A -gt 0 -and $palette.ContainsKey($key)) { $sprite.SetPixel($x, $y, $palette[$key]) }
            }
        }
    }
    for ($frame = 0; $frame -lt $bobs.Count; $frame++) {
        foreach ($part in $parts) {
            for ($y = 0; $y -lt $part.Rows.Count; $y++) {
                for ($x = 0; $x -lt $part.Rows[$y].Length; $x++) {
                    $letter = [string]$part.Rows[$y][$x]
                    if ($letter -eq '.') { continue }
                    $color = $colors[$letter]
                    # Reddened like the rest of the body
                    if ($isHurt) { $color = New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)) }
                    $sprite.SetPixel($frame * $FrameWidth + $part.X + $x, $part.Y + $y + $bobs[$frame], $color)
                }
            }
        }
    }
    $sprite.Save((Join-Path $OutDir $target), [System.Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose()
}

Convert-Sprite 'Zombie.png' 'Frozen Zombie.png' @(0) $false
Convert-Sprite 'Walk.png' 'Walk.png' @(1, 1, 0, 0, 1, 1, 0, 0) $false
Convert-Sprite 'Damage.png' 'Damage.png' @(0) $true
