# Generates the sprites of all the bombs with their burning wick, their icons, and the explosions.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateBombSprites.ps1
#
# Items\<bomb>\<bomb>.png    6 frames of 16x16: two of sparks for a long wick, two for a medium one and two for a short one.
#                            The sparks are in a row of their own, below, because they glow in the dark
# UI\UI<bomb>.png            the icon, with the wick not lit
# Particles\Explosion.png    10 frames of 144x144: a flash, a ball of fire that breaks up, and smoke
# Particles\Explosion<what it creates>.png   the same in the colors of water, dirt and stone
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 20 20 30       # outline
$colors['i'] = New-Color 46 48 64       # iron, from dark to light
$colors['I'] = New-Color 72 76 98
$colors['L'] = New-Color 118 124 150
$colors['W'] = New-Color 214 220 236
$colors['w'] = New-Color 176 138 88     # wick
$colors['r'] = New-Color 236 84 28      # sparks
$colors['y'] = New-Color 255 186 48
$colors['Y'] = New-Color 255 246 190
$colors['g'] = New-Color 48 128 200     # gel
$colors['G'] = New-Color 122 196 246

# The middle of the ball is at (8, 10), see Bomb.BallCenter
$ball = @(
    '................',
    '................',
    '................',
    '................',
    '.......oo.......',
    '.....ooIIoo.....',
    '....oILLIIio....',
    '...oILWWLIiio...',
    '...oILWLIIiio...',
    '...oILLIIIiio...',
    '...oIIIIIiiio...',
    '...oiIIIiiiio...',
    '....oiiiiiio....',
    '.....ooiioo.....',
    '.......oo.......',
    '................')
$gel = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '.....gGGg.......',
    '....gG....g.....',
    '...gG.....Gg....',
    '...g.......g....',
    '..........gGg...',
    '...gGg.....g....',
    '...gGGg....gg...',
    '....gGGggGGg....',
    '.....gg.gGg.....',
    '..........g.....',
    '................')

# What is over the ball of the others, in their own colors and under the gel
$waves = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '....WW...WW.....',
    '...WLLWWWLLW....',
    '................',
    '......WW........',
    '.....WLLW.......',
    '................',
    '................')
$clods = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '.........o......',
    '......o.........',
    '................',
    '..........oo....',
    '.....oo.........',
    '................',
    '........o..o....',
    '.....L..........',
    '.........o......',
    '................',
    '................')
$cracks = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '.........o......',
    '........o.......',
    '........oo......',
    '..........o.....',
    '....o....oo.....',
    '.....oo.o.......',
    '.......o........',
    '.......oo.......',
    '................',
    '................',
    '................')

# The pixels of the wick, from the ball to its end
$wick = @(@(8, 3), @(9, 2), @(10, 2), @(11, 1), @(12, 1))
# The sparks around the end of the wick: a cross and a turned one
$sparks = @(
    @(@(0, 0, 'Y'), @(1, 0, 'y'), @(-1, 0, 'y'), @(0, 1, 'y'), @(0, -1, 'y'), @(2, 1, 'r')),
    @(@(0, 0, 'Y'), @(1, 1, 'y'), @(-1, -1, 'r'), @(1, -1, 'y'), @(-1, 1, 'r'), @(2, 0, 'r'), @(0, -2, 'r')))

function Set-Pixel($bitmap, [int]$left, [int]$x, [int]$y, [string]$letter, [int]$scale, [int]$top = 0) {
    # Nothing of a frame goes into the next one
    if ($x -lt 0 -or $x -ge $Tile -or $y -lt 0 -or $y -ge $Tile) { return }
    for ($dy = 0; $dy -lt $scale; $dy++) {
        for ($dx = 0; $dx -lt $scale; $dx++) { $bitmap.SetPixel($left + $x * $scale + $dx, $top + $y * $scale + $dy, $colors[$letter]) }
    }
}

function Add-Bomb($bitmap, [int]$left, [int]$wickLength, [int]$scale, $covers) {
    $layers = @(, $ball)
    foreach ($cover in $covers) { $layers += , $cover }
    foreach ($rows in $layers) {
        for ($y = 0; $y -lt $Tile; $y++) {
            if ($rows[$y].Length -ne $Tile) { throw "This row is not $Tile wide: $($rows[$y])" }
            for ($x = 0; $x -lt $Tile; $x++) {
                $letter = [string]$rows[$y][$x]
                if ($letter -cne '.') { Set-Pixel $bitmap $left $x $y $letter $scale }
            }
        }
    }
    for ($i = 0; $i -lt $wickLength; $i++) { Set-Pixel $bitmap $left $wick[$i][0] $wick[$i][1] 'w' $scale }
}

# The colors of the ball, from dark to light
$iron = @($colors['i'], $colors['I'], $colors['L'], $colors['W'])
$blue = @((New-Color 24 74 156), (New-Color 44 116 206), (New-Color 104 178 240), (New-Color 226 246 255))
$brown = @((New-Color 82 52 34), (New-Color 118 78 50), (New-Color 156 110 74), (New-Color 204 164 122))
$gray = @((New-Color 88 90 98), (New-Color 124 126 134), (New-Color 164 166 174), (New-Color 220 222 228))

foreach ($bomb in @(@('Bomb', 'Bomb', @(), $iron), @('Sticky Bomb', 'StickyBomb', @(, $gel), $iron), @('Water Bomb', 'WaterBomb', @(, $waves), $blue),
        @('Dirt Bomb', 'DirtBomb', @(, $clods), $brown), @('Stone Bomb', 'StoneBomb', @(, $cracks), $gray),
        @('Sticky Dirt Bomb', 'StickyDirtBomb', @($clods, $gel), $brown), @('Sticky Stone Bomb', 'StickyStoneBomb', @($cracks, $gel), $gray))) {
    $colors['i'], $colors['I'], $colors['L'], $colors['W'] = $bomb[3]
    $folder = (New-Item -ItemType Directory -Force (Join-Path $ContentDir "Items\$($bomb[0])")).FullName

    $sheet = [System.Drawing.Bitmap]::new(6 * $Tile, 2 * $Tile)
    $frame = 0
    foreach ($length in 5, 3, 1) {
        foreach ($spark in $sparks) {
            $left = $frame * $Tile
            Add-Bomb $sheet $left $length 1 $bomb[2]
            $end = $wick[$length - 1]
            foreach ($pixel in $spark) { Set-Pixel $sheet $left ($end[0] + $pixel[0]) ($end[1] + $pixel[1]) $pixel[2] 1 $Tile }
            $frame++
        }
    }
    $sheet.Save((Join-Path $folder "$($bomb[1]).png"))
    $sheet.Dispose()

    $icon = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
    Add-Bomb $icon 0 5 2 $bomb[2]
    $icon.Save((Join-Path $ContentDir "UI\UI$($bomb[1]).png"))
    $icon.Dispose()
}

# The explosion is made of puffs that fly out from the middle. Each goes from white to yellow, orange, red and smoke, later
# the closer it is to the middle, and shrinks away at the end. Drawn in pixels of 2x2, compiled because there are many
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;

public static class ExplosionPainter
{
    const int Pixel = 2;
    public static readonly Color[] Fire =
    {
        Color.FromArgb(255, 255, 252, 226), Color.FromArgb(255, 255, 226, 110), Color.FromArgb(255, 255, 160, 44),
        Color.FromArgb(255, 226, 82, 26), Color.FromArgb(255, 132, 44, 30), Color.FromArgb(230, 74, 64, 66),
        Color.FromArgb(180, 98, 92, 96), Color.FromArgb(110, 124, 120, 124)
    };

    // Fades out at the end, like the smoke of the fire
    public static Color[] CreateRamp(params int[] colors)
    {
        var alphas = new[] { 255, 255, 255, 255, 255, 230, 180, 110 };
        return Array.ConvertAll(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, i => Color.FromArgb(alphas[i], (colors[i] >> 16) & 255, (colors[i] >> 8) & 255, colors[i] & 255));
    }

    public static Bitmap Paint(int frames, int size, int seed, Color[] Ramp)
    {
        var random = new Random(seed);
        int cells = size / Pixel;
        const int Puffs = 46, Embers = 34;
        var angle = new double[Puffs + Embers];
        var reach = new double[Puffs + Embers];
        var radius = new double[Puffs + Embers];
        for (int i = 0; i < angle.Length; i++)
        {
            angle[i] = random.NextDouble() * 2 * Math.PI;
            bool ember = i >= Puffs;
            reach[i] = ember ? 0.6 + 0.36 * random.NextDouble() : 0.66 * Math.Sqrt(random.NextDouble());
            radius[i] = ember ? 0.018 + 0.016 * random.NextDouble() : 0.17 + 0.13 * random.NextDouble();
        }

        var sheet = new Bitmap(frames * size, size);
        for (int f = 0; f < frames; f++)
        {
            double time = (f + 0.6) / frames;
            double spread = 1 - Math.Pow(1 - Math.Min(1, time * 1.15), 3);
            for (int cy = 0; cy < cells; cy++)
            for (int cx = 0; cx < cells; cx++)
            {
                double x = (cx + 0.5) / cells * 2 - 1, y = (cy + 0.5) / cells * 2 - 1;
                // The hottest puff that covers the pixel
                double heat = double.MaxValue;
                for (int i = 0; i < angle.Length; i++)
                {
                    bool ember = i >= Puffs;
                    double px = Math.Cos(angle[i]) * reach[i] * spread, py = Math.Sin(angle[i]) * reach[i] * spread;
                    // Smoke rises, and embers fall
                    py += (ember ? 0.12 : -0.14) * time * time;
                    double grown = ember ? 1 - 0.8 * time : Math.Min(1, 0.55 + time * 2.5) * (time < 0.5 ? 1 : 1 - (time - 0.5) * 1.5);
                    double r = radius[i] * grown;
                    double d = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    if (d >= r) continue;
                    double age = ember ? time * 4.5 : time * (6.2 + 2.2 * reach[i]) + d / r * 1.3 - 0.6;
                    heat = Math.Min(heat, age);
                }
                // The flash at the start
                if (f == 0 && Math.Sqrt(x * x + y * y) < 0.42) heat = Math.Min(heat, 0);
                if (heat == double.MaxValue) continue;

                // The colors blend in a checkerboard
                int step = (int)Math.Floor(Math.Max(0, heat) + ((cx + cy) % 2 == 0 ? 0.25 : -0.05));
                if (step >= Ramp.Length) continue;
                var color = Ramp[Math.Max(0, step)];
                for (int dy = 0; dy < Pixel; dy++)
                    for (int dx = 0; dx < Pixel; dx++) sheet.SetPixel(f * size + cx * Pixel + dx, cy * Pixel + dy, color);
            }
        }
        return sheet;
    }
}
'@
$ramps = [ordered]@{
    Explosion      = [ExplosionPainter]::Fire
    ExplosionWater = [ExplosionPainter]::CreateRamp(@(0xF4FCFF, 0xC4E8FF, 0x84C4F6, 0x4C98E4, 0x2C74CC, 0x4C98E4, 0x84C4F6, 0xC4E8FF))
    ExplosionDirt  = [ExplosionPainter]::CreateRamp(@(0xF0DCB8, 0xCCA47A, 0x9C6E4A, 0x764E32, 0x523422, 0x6E5642, 0x8C745E, 0xA8947E))
    ExplosionStone = [ExplosionPainter]::CreateRamp(@(0xF4F4F8, 0xD0D2D8, 0xA4A6AE, 0x7C7E86, 0x585A62, 0x70727A, 0x90929A, 0xB0B2B8))
}
foreach ($name in $ramps.Keys) {
    $explosion = [ExplosionPainter]::Paint(10, 144, 7, $ramps[$name])
    $explosion.Save((Join-Path $ContentDir "Particles\$name.png"))
    $explosion.Dispose()
}
