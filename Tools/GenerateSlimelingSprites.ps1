# Generates the sprites of the slimeling, the companion that the giant slime leaves, and the icons of the items around both.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateSlimelingSprites.ps1
#
# Entities\Slimeling\{Slimeling,Walk}.png  the blue slime at half its size, in pink. Run it again after changing the blue slime
# UI\UIRoyalJelly.png, UI\UIRoyalLure.png, UI\UIBottledSlime.png
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function New-Color([string]$hex, [int]$alpha = 255) {
    [System.Drawing.Color]::FromArgb($alpha, [Convert]::ToInt32($hex.Substring(0, 2), 16), [Convert]::ToInt32($hex.Substring(2, 2), 16), [Convert]::ToInt32($hex.Substring(4, 2), 16))
}

# The colors of the blue slime, as in GenerateSlimeSprites.ps1, and those of the slimeling in the same order:
#           outline   dark      shade     body      light     rim       shine
$blue =     '12307a', '1a5fc4', '1f86e0', '22aef0', '62d8fa', '7eeaf6', 'f4ffff'
$pink =     '5a1440', 'a02c74', 'c84490', 'ec68b0', 'fa9ed0', 'ffc4e2', 'fff4fa'
$palette = @{}
for ($i = 0; $i -lt $blue.Count; $i++) { $palette[$blue[$i]] = New-Color $pink[$i] }
$outline = New-Color $pink[0]

$dir = Join-Path $ContentDir 'Entities\Slimeling'
New-Item -ItemType Directory -Force $dir | Out-Null
foreach ($sprite in 'Slime', 'Walk') {
    $source = [System.Drawing.Bitmap]::new((Join-Path $ContentDir "Entities\Slime\$sprite.png"))
    $width = $source.Width / 2
    $height = $source.Height / 2
    $frameWidth = $width / 4
    $result = [System.Drawing.Bitmap]::new($width, $height)
    $isBody = New-Object 'bool[,]' $width, $height
    for ($y = 0; $y -lt $height; $y++) {
        for ($x = 0; $x -lt $width; $x++) {
            # Most of the four pixels decide
            $colors = foreach ($offset in @(1, 1), @(0, 1), @(1, 0), @(0, 0)) { $source.GetPixel($x * 2 + $offset[0], $y * 2 + $offset[1]) }
            $solid = @($colors | Where-Object { $_.A -gt 0 })
            if ($solid.Count -lt 2) { continue }
            $isBody[$x, $y] = $true
            # Not that of the outline, which is drawn below, or it would be twice as thick
            $inner = @($solid | ForEach-Object { '{0:x2}{1:x2}{2:x2}' -f $_.R, $_.G, $_.B } | Where-Object { $_ -ne $blue[0] })
            $key = if ($inner.Count) { ($inner | Group-Object | Sort-Object Count -Descending | Select-Object -First 1).Name } else { $blue[1] }
            if (-not $palette.ContainsKey($key)) { throw "$sprite.png has the color $key, which is not in the palette." }
            $result.SetPixel($x, $y, $palette[$key])
        }
    }
    for ($y = 0; $y -lt $height; $y++) {
        for ($x = 0; $x -lt $width; $x++) {
            if (-not $isBody[$x, $y]) { continue }
            $column = $x % $frameWidth
            $isEdge = $column -eq 0 -or $column -eq $frameWidth - 1 -or $y -eq 0 -or $y -eq $height - 1
            if ($isEdge -or -not ($isBody[($x - 1), $y] -and $isBody[($x + 1), $y] -and $isBody[$x, ($y - 1)] -and $isBody[$x, ($y + 1)])) { $result.SetPixel($x, $y, $outline) }
        }
    }
    # Its eyes again, which are lost at this size
    for ($frame = 0; $frame -lt 4; $frame++) {
        $middle = $frame * $frameWidth + $frameWidth / 2
        $top = 0
        while (-not $isBody[$middle, $top]) { $top++ }
        $eyes = [int][Math]::Floor(($top + $height) / 2)
        foreach ($x in ($middle), ($middle + 3)) {
            $result.SetPixel($x, $eyes, $outline)
            $result.SetPixel($x, $eyes - 1, $outline)
        }
    }
    $file = if ($sprite -eq 'Slime') { 'Slimeling' } else { $sprite }
    $result.Save((Join-Path $dir "$file.png"))
    $result.Dispose()
    $source.Dispose()
}

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color '5c3408'      # outline of the jelly
$colors['d'] = New-Color 'c07c14'      # its shade
$colors['y'] = New-Color 'f0b428'      # its body
$colors['l'] = New-Color 'ffdc6a'      # its light
$colors['w'] = New-Color 'fffbe0'      # shine
$colors['g'] = New-Color '123f1c'      # outline of the gel
$colors['n'] = New-Color '2a9a30'      # its shade
$colors['m'] = New-Color '40c238'      # its body
$colors['k'] = New-Color '86e45a'      # its light
$colors['r'] = New-Color 'c02838'      # ruby
$colors['G'] = New-Color '4a6478'      # outline of the glass
$colors['t'] = New-Color 'bcdcec' 110  # glass
$colors['c'] = New-Color '9a6a38'      # cork
$colors['C'] = New-Color '5e3c1c'      # its outline
$colors['P'] = New-Color $pink[0]      # the slimeling
$colors['p'] = New-Color $pink[2]
$colors['b'] = New-Color $pink[3]
$colors['B'] = New-Color $pink[4]

$icons = [ordered]@{
    'RoyalJelly' = @(
        '................',
        '................',
        '.......oo.......',
        '......olyo......',
        '......olyo......',
        '.....ollyyo.....',
        '....olllyyyo....',
        '...olwwlyyyyo...',
        '...olwlyyyyyo...',
        '..ollyyyyyyydo..',
        '..olyyyylyyydo..',
        '..olyyyyyyyydo..',
        '..oyyyyyyyyddo..',
        '...oddyyyyddo...',
        '....oooooooo....',
        '................')
    'RoyalLure' = @(
        '................',
        '..o....oo....o..',
        '.oyo..olyo..oyo.',
        '.olyo.olyo.olyo.',
        '.olyyolyyyoyydo.',
        '.olyyyyyyyyyydo.',
        '.olyrryywryyrdo.',
        '.oyyrryyrryyrdo.',
        '.oddddddddddddo.',
        '..gooooooooooog.',
        '.gkkmmmmmmmmmng.',
        '.gkwkmmmmkmmmng.',
        '.gkmmmmmmmmmnng.',
        '.gnmmnmmmnmmnng.',
        '..ggngggngggng..',
        '....g...g...g...')
    'BottledSlime' = @(
        '......CCCC......',
        '......CccC......',
        '.....GGGGGG.....',
        '......GttG......',
        '......GttG......',
        '.....GtttwG.....',
        '....GtttttwG....',
        '...GtttttttwG...',
        '..GtttPPPPttwG..',
        '..GttPBBbbPttG..',
        '..GtPBwbbbbPtG..',
        '..GtPBbPbbPpPG..',
        '..GtPbbPbbPpPG..',
        '..GtPpbbbbppPG..',
        '...GPPPPPPPPG...',
        '....GGGGGGGG....')
}
foreach ($name in $icons.Keys) {
    $icon = [System.Drawing.Bitmap]::new(32, 32)
    for ($y = 0; $y -lt 32; $y++) {
        $row = $icons[$name][[Math]::Floor($y / 2)]
        if ($row.Length -ne 16) { throw "This row is not 16 wide: $row" }
        for ($x = 0; $x -lt 32; $x++) {
            $letter = [string]$row[[Math]::Floor($x / 2)]
            if ($letter -cne '.') { $icon.SetPixel($x, $y, $colors[$letter]) }
        }
    }
    $icon.Save((Join-Path $ContentDir "UI\UI$name.png"))
    $icon.Dispose()
}
