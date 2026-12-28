# Generates the sprites of the raincoat zombie: the zombie ones with a yellow raincoat, its hood up, and rubber boots.
# Run GenerateZombieSprites.ps1 first if the zombie changes.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateRaincoatZombieSprites.ps1
param(
    [string]$ZombieDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Zombie'),
    [string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Raincoat Zombie'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ZombieDir = (Resolve-Path $ZombieDir).Path
$OutDir = (New-Item -ItemType Directory -Force $OutDir).FullName
$FrameWidth = 32

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 36 22 28       # outline
$colors['y'] = New-Color 172 116 24     # raincoat, from its shade to its light
$colors['Y'] = New-Color 222 170 36
$colors['H'] = New-Color 250 216 88
$colors['b'] = New-Color 92 58 26       # buttons
$colors['g'] = New-Color 60 84 46       # the face in the shade of the hood

# zombie color -> new color, for the clothes and the boots. The rest stays
$palette = @{
    '4C5A66' = $colors['Y']; '62727D' = $colors['H']; '37424C' = $colors['y']
    '5A4A3C' = $colors['y']; '6E5C4A' = $colors['Y']; '43372E' = $colors['y']
    '2B2522' = (New-Color 34 68 62); '3D3530' = (New-Color 50 98 86); '51473F' = (New-Color 92 150 130)
}

$parts = @(
    # The hood, open at the face
    @{ X = 6; Y = 1; Rows = @(
        '.......ooooooo.....',
        '.....ooYYYYYYYoo...',
        '....oYYHHHHHYYYYo..',
        '...oYYHHHYYYYYYYYo.',
        '..oYYHHYYYYYYYYYYYo',
        '.oYYHHYYYYYYYYYYYYo',
        '.oYYHYYYYYYyyyyyyyo',
        'oYYYYYYYYyyooooooo.',
        'oYYYYYYYyyogggggg..',
        'oYYYYYYyyog........',
        'oYYYYYYyyo.........',
        'oYYYYYYyyo.........',
        'oYYYYYYyyo.........',
        'oyYYYYYyyo.........',
        '.oyYYYYYyyo........',
        '..oyyYYYYyyoo......',
        '...oyyyyyyyyyyo....') },
    # The end of the coat, over the legs
    @{ X = 12; Y = 26; Rows = @(
        '.oYYYYYYyo.',
        '.oYYYbYYyo.',
        '.oYYYYYYyo.',
        'oYYYYYYYYyo',
        'oYYYYbYYYyo',
        'oYYYYYYYYyo',
        'oYYYYYYYYyo',
        'oyyyyyyyyyo',
        '.ooooooooo.') })

# $bobs: how far down the body is in each frame, as in GenerateZombieSprites.ps1
function Convert-Sprite([string]$source, [string]$target, [int[]]$bobs, [bool]$isHurt) {
    $sprite = [System.Drawing.Bitmap]::new((Join-Path $ZombieDir $source))
    for ($y = 0; $y -lt $sprite.Height; $y++) {
        for ($x = 0; $x -lt $sprite.Width; $x++) {
            $color = $sprite.GetPixel($x, $y)
            $key = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
            if ($color.A -gt 0 -and $palette.ContainsKey($key)) { $sprite.SetPixel($x, $y, $palette[$key]) }
        }
    }
    for ($frame = 0; $frame -lt $bobs.Count; $frame++) {
        foreach ($part in $parts) {
            for ($y = 0; $y -lt $part.Rows.Count; $y++) {
                for ($x = 0; $x -lt $part.Rows[$y].Length; $x++) {
                    $letter = [string]$part.Rows[$y][$x]
                    if ($letter -ne '.') { $sprite.SetPixel($frame * $FrameWidth + $part.X + $x, $part.Y + $y + $bobs[$frame], $colors[$letter]) }
                }
            }
        }
    }
    if ($isHurt) {
        # Reddened like the other zombies
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            for ($x = 0; $x -lt $sprite.Width; $x++) {
                $color = $sprite.GetPixel($x, $y)
                if ($color.A -gt 0) { $sprite.SetPixel($x, $y, (New-Color ([int]($color.R * 0.5 + 110)) ([int]($color.G * 0.55)) ([int]($color.B * 0.55)))) }
            }
        }
    }
    $sprite.Save((Join-Path $OutDir $target), [System.Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose()
}

Convert-Sprite 'Zombie.png' 'Raincoat Zombie.png' @(0) $false
Convert-Sprite 'Walk.png' 'Walk.png' @(1, 1, 0, 0, 1, 1, 0, 0) $false
Convert-Sprite 'Zombie.png' 'Damage.png' @(0) $true
