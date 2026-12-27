# Generates the sprites of the plants that are collected for their products.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GeneratePlantSprites.ps1
#
# UI\UI<plant>.png        the product of each plant, and UI\UI<plant>Seed.png its seeds
# atlas.png               gets the grown plants (1 to 3, 16) and their sprouts (4 and 5, 16, and 0, 17); nothing else in it changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 104 52 16      # sunpetal: outline
$colors['r'] = New-Color 226 120 22     # petals
$colors['y'] = New-Color 250 178 34
$colors['Y'] = New-Color 255 226 96
$colors['k'] = New-Color 78 42 24       # heart
$colors['K'] = New-Color 128 76 38
$colors['g'] = New-Color 30 92 34       # leaves
$colors['G'] = New-Color 62 150 48
$colors['L'] = New-Color 128 206 82
$colors['n'] = New-Color 62 64 104      # paleroot: outline
$colors['p'] = New-Color 144 152 204    # bulbs
$colors['P'] = New-Color 200 208 240
$colors['W'] = New-Color 250 252 255
$colors['s'] = New-Color 106 110 130    # stem and roots
$colors['S'] = New-Color 164 168 184
$colors['m'] = New-Color 88 14 56       # emberbloom: outline
$colors['e'] = New-Color 206 34 104     # petals
$colors['E'] = New-Color 255 98 64
$colors['F'] = New-Color 255 190 84
$colors['H'] = New-Color 255 246 190    # heart
$colors['t'] = New-Color 74 30 70       # stem
$colors['T'] = New-Color 132 58 112

$plants = [ordered]@{
    Sunpetal = @{
        Grown = @(
            '.....oooooo.....',
            '...ooYYyyYYoo...',
            '..oYYyyyyyyYYo..',
            '.oYyyrkkkkryyYo.',
            '.oYyrkKKkkkryYo.',
            '.oyyrkKkkkkryyo.',
            '.oyyrkkkkkkryyo.',
            '.oryyrkkkkryyro.',
            '..orryyyyyyrro..',
            '...oorryyrroo...',
            '.....oogGoo.....',
            '..gg...gG...gg..',
            '.gGLgg.gG.ggLGg.',
            '..gGLLggGgLLGg..',
            '...ggGGgGGGgg...',
            '......ggGg......')
        Sprout = @(
            '', '', '', '', '', '', '', '',
            '.......oo.......',
            '......oYyo......',
            '......oyro......',
            '.......gG.......',
            '....gg.gG.gg....',
            '...gGLggGgLGg...',
            '....ggGgGGgg....',
            '.......gG.......')
        Product = @(
            '................',
            '......oooo......',
            '...ooooYYoooo...',
            '..oYYoyYYyoYYo..',
            '..oYyyoyyoyyYo..',
            '..ooyyrkkryyoo..',
            '.ooooykKkkyoooo.',
            '.oYYykKKkkkyYYo.',
            '.oYyykKkkkkyyYo.',
            '.ooooykkkkyoooo.',
            '..ooyyrkkryyoo..',
            '..oYyyoyyoyyYo..',
            '..oYYoyYYyoYYo..',
            '...ooooYYoooo...',
            '......oooo......',
            '................')
        Seed = @(
            '', '', '',
            '.......oo.......',
            '......oYyo......',
            '.....oYyyko.....',
            '.....oykyko.....',
            '..oo.oykyko.....',
            '.oYyooykyro.oo..',
            'oYykyoorroooYyo.',
            'oykykro..ooYykyo',
            'oykykro..oyykyro',
            '.orkro...oykyro.',
            '..ooo.....oooo..')
    }
    Paleroot = @{
        Grown = @(
            '......nnnn......',
            '.....nPPPpn.....',
            '....nPWWPPpn....',
            '....nPWWPPpn....',
            '....npPPPppn....',
            '.nnn.nppppn.....',
            'nPPpn.nnnn......',
            'nPWPpn.sS..nnn..',
            'npPPpn.sS.nPPpn.',
            '.nppnn.sSnPWPPpn',
            '..nnss.sSnpPPppn',
            '...sSs.sS.npppn.',
            '....sSssS..nss..',
            '.....ssSSssSs...',
            '....ssSsSSss....',
            '..sss.sS.s.sss..')
        Sprout = @(
            '', '', '', '', '', '', '', '', '',
            '......nnn.......',
            '.....nPWpn......',
            '.....npPpn.nn...',
            '......nnn.nPpn..',
            '.......sS.nppn..',
            '......ssSsSsn...',
            '....ss.sS..ss...')
        Product = @(
            '................',
            '........nnnn....',
            '......nnPPPpnn..',
            '.....nPPWWPPPpn.',
            '....nPPWWWPPPpn.',
            '....nPWWPPPPppn.',
            '....nPWPPPPPppn.',
            '....npPPPPPpppn.',
            '.....npPPpppnn..',
            '....nSnppppn....',
            '...nSsnnnnn.....',
            '..nSsnnSn.......',
            '.nSsn.nsn.......',
            '.nsn...nsn......',
            'nsn.....nn......',
            '.n..............')
        Seed = @(
            '', '', '',
            '.....nnnn.......',
            '....nPWPpn......',
            '....nWPPpn......',
            '....nPPppn.nnn..',
            '.....npppnnPWpn.',
            '..nnn.nnnnnWPpn.',
            '.nPWpn...nnPppn.',
            '.nWPpn....nppn..',
            '.nPppn.....nn...',
            '..nnn...........')
    }
    Emberbloom = @{
        Grown = @(
            '.......mm.......',
            '......mEem......',
            '..mm.mEFEem.mm..',
            '.mEemmEFFemmeEm.',
            '.mEFemEFFemeFEm.',
            '..mEFeEHFeeFEm..',
            '..meFFEHHEFFem..',
            '...meFFHHFFem...',
            '.mm.meFHHFem.mm.',
            'mEEmmmeFFemmmEEm',
            '.meEEemeememEem.',
            '..mmmm.tT.mmmm..',
            '..tt...tT...tt..',
            '.tTTtt.tT.ttTTt.',
            '..tttTttTtTttt..',
            '......ttTt......')
        Sprout = @(
            '', '', '', '', '', '', '', '',
            '.......mm.......',
            '......mFem......',
            '......mEem......',
            '.......tT.......',
            '...tt..tT..tt...',
            '..tTTt.tT.tTTt..',
            '...tttttTtttt...',
            '.......tT.......')
        Product = @(
            '.......mm.......',
            '......mEem......',
            '.....mEFFem.....',
            '..mm.mEFFem.mm..',
            '.mEEmmEHFemmEEm.',
            '.mEFEeEHFeeEFEm.',
            '..mEFFeHHeFFEm..',
            '..meFHFHHFHFem..',
            '...meFHHHHFem...',
            '..mmeeFHHFeemm..',
            '.mEEFFFHHFFFEEm.',
            '.meEEEeFFeEEEem.',
            '..mmmmmeemmmmm..',
            '......mTtm......',
            '.......tTm......',
            '........m.......')
        Seed = @(
            '', '', '',
            '........mm......',
            '.......mFem.....',
            '......mFEem.....',
            '..mm..mEEem.....',
            '.mFem.meeem.mm..',
            '.mFEem.mmm.mFem.',
            '.mEEem....mFEem.',
            '..meem....mEEem.',
            '...mm.....meem..',
            '...........mm...')
    }
}

# $rows: those missing at the end or empty are transparent
function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    foreach ($row in $rows) { if ($row.Length -ne 0 -and $row.Length -ne $Tile) { throw "This row is not $Tile wide: $row" } }
    if ($rows.Count -gt $Tile) { throw "There are $($rows.Count) rows" }
    for ($y = 0; $y -lt $Tile * $scale; $y++) {
        $row = $rows[[Math]::Floor($y / $scale)]
        for ($x = 0; $x -lt $Tile * $scale; $x++) {
            $letter = if ($row) { [string]$row[[Math]::Floor($x / $scale)] } else { '.' }
            $color = if ($letter -ceq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

# The icons
foreach ($name in $plants.Keys) {
    foreach ($icon in @{ File = "UI$name.png"; Rows = $plants[$name].Product }, @{ File = "UI${name}Seed.png"; Rows = $plants[$name].Seed }) {
        $sprite = [System.Drawing.Bitmap]::new(2 * $Tile, 2 * $Tile)
        Set-Sprite $sprite $icon.Rows 0 0 2
        $sprite.Save((Join-Path $ContentDir "UI\$($icon.File)"))
        $sprite.Dispose()
    }
}

# The atlas
$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = 18 * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
Set-Sprite $atlas $plants.Sunpetal.Grown $Tile (16 * $Tile) 1
Set-Sprite $atlas $plants.Paleroot.Grown (2 * $Tile) (16 * $Tile) 1
Set-Sprite $atlas $plants.Emberbloom.Grown (3 * $Tile) (16 * $Tile) 1
Set-Sprite $atlas $plants.Sunpetal.Sprout (4 * $Tile) (16 * $Tile) 1
Set-Sprite $atlas $plants.Paleroot.Sprout (5 * $Tile) (16 * $Tile) 1
Set-Sprite $atlas $plants.Emberbloom.Sprout 0 (17 * $Tile) 1
$atlas.Save($atlasPath)
$atlas.Dispose()
