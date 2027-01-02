# Generates the sprites of the furniture of the houses, and its icons.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateFurnitureSprites.ps1
#
# Items\<name>\<texture>.png  the placed piece
# UI\UI<texture>.png          the same, made to fit
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

$outline = New-Color 44 28 28
# The tones of the common wood, from the darkest to the lightest
$gap = New-Color 92 58 34
$dark = New-Color 128 80 44
$wood = New-Color 158 102 56
$light = New-Color 192 134 78
$brass = New-Color 226 184 84
$darkBrass = New-Color 166 122 50
$paper = New-Color 236 226 200
$white = New-Color 244 242 236
$leaf = New-Color 72 146 52
$darkLeaf = New-Color 40 96 40
# Covers of the books: each with its shadow
$covers = @(
    @((New-Color 168 52 48), (New-Color 112 32 36)),
    @((New-Color 58 96 168), (New-Color 36 60 112)),
    @((New-Color 66 132 74), (New-Color 38 86 52)),
    @((New-Color 146 82 156), (New-Color 94 50 108)),
    @((New-Color 204 158 72), (New-Color 146 104 42)),
    @((New-Color 92 140 150), (New-Color 56 92 104)))

function Set-Area($bitmap, [int]$left, [int]$top, [int]$width, [int]$height, $color) {
    for ($y = $top; $y -lt $top + $height; $y++) { for ($x = $left; $x -lt $left + $width; $x++) { $bitmap.SetPixel($x, $y, $color) } }
}

# A piece of wood with an outline, lit from above and from the left
function Set-Box($bitmap, [int]$left, [int]$top, [int]$width, [int]$height, $fill = $wood, $shine = $light, $shade = $dark) {
    Set-Area $bitmap $left $top $width $height $outline
    Set-Area $bitmap ($left + 1) ($top + 1) ($width - 2) ($height - 2) $fill
    if ($height -gt 3) { Set-Area $bitmap ($left + 1) ($top + $height - 2) ($width - 2) 1 $shade }
    if ($width -gt 3) { Set-Area $bitmap ($left + $width - 2) ($top + 1) 1 ($height - 2) $shade }
    Set-Area $bitmap ($left + 1) ($top + 1) ($width - 2) 1 $shine
    if ($width -gt 3) { Set-Area $bitmap ($left + 1) ($top + 1) 1 ($height - 2) $shine }
}

# A row of books on a shelf. The numbers are always the same for the same seed
function Add-Books($bitmap, [int]$left, [int]$right, [int]$bottom, [int]$tallest, [int]$seed) {
    $random = [Random]::new($seed)
    $x = $left
    $last = -1
    while ($x -le $right - 2) {
        $width = [Math]::Min($random.Next(3, 5), $right - $x + 1)
        if ($random.Next(8) -eq 0) { $x += 2; continue }     # someone took one
        do { $cover = $random.Next($covers.Count) } while ($cover -eq $last)
        $last = $cover
        $height = $tallest - $random.Next(3)
        Set-Area $bitmap $x ($bottom - $height + 1) ($width - 1) $height $covers[$cover][0]
        Set-Area $bitmap ($x + $width - 1) ($bottom - $height + 1) 1 $height $covers[$cover][1]
        Set-Area $bitmap $x ($bottom - $height + 3) ($width - 1) 1 $paper
        $x += $width
    }
}

function Add-Flower($bitmap, [int]$x, [int]$y, $petal, $middle) {
    Set-Area $bitmap ($x - 1) $y 3 1 $petal
    Set-Area $bitmap $x ($y - 1) 1 3 $petal
    $bitmap.SetPixel($x, $y, $middle)
}

function New-Sprite([int]$columns, [int]$rows) { return [System.Drawing.Bitmap]::new($columns * 16, $rows * 16) }

function Save-Sprite($bitmap, [string]$item, [string]$texture) {
    $folder = Join-Path $ContentDir "Items\$item"
    New-Item -ItemType Directory -Force $folder | Out-Null
    $bitmap.Save((Join-Path $folder "$texture.png"))

    $icon = [System.Drawing.Bitmap]::new(32, 32)
    $graphics = [System.Drawing.Graphics]::FromImage($icon)
    $graphics.PixelOffsetMode = 'Half'
    $scale = 32 / [Math]::Max($bitmap.Width, $bitmap.Height)
    $graphics.InterpolationMode = if ($scale -lt 1) { 'HighQualityBicubic' } else { 'NearestNeighbor' }
    $width = [int]($bitmap.Width * $scale)
    $height = [int]($bitmap.Height * $scale)
    $graphics.DrawImage($bitmap, [System.Drawing.Rectangle]::new([int]((32 - $width) / 2), [int]((32 - $height) / 2), $width, $height))
    $graphics.Dispose()
    $icon.Save((Join-Path $ContentDir "UI\UI$texture.png"))
    $icon.Dispose()
    $bitmap.Dispose()
}

# Table: a mug and an open book on it
$table = New-Sprite 3 2
foreach ($left in 5, 38) { Set-Box $table $left 15 5 17 }
Set-Box $table 8 22 32 4 $dark $wood $gap
Set-Box $table 1 11 46 6
Set-Area $table 14 14 6 1 $dark
Set-Area $table 29 14 9 1 $dark
Set-Area $table 20 9 10 2 $outline
Set-Area $table 21 8 4 2 $paper
Set-Area $table 26 8 4 2 $paper
Set-Area $table 25 9 1 2 $covers[0][0]
Set-Box $table 35 5 6 7 (New-Color 150 154 166) (New-Color 196 200 210) (New-Color 104 108 122)
Set-Area $table 41 7 2 1 $outline
Set-Area $table 42 8 1 2 $outline
Set-Area $table 41 9 1 1 $outline
Save-Sprite $table 'Wooden Table' 'WoodenTable'

# Chair: it looks to the right
$chair = New-Sprite 1 2
Set-Box $chair 2 2 4 30
Set-Box $chair 11 20 4 12
Set-Box $chair 2 17 13 5
Set-Box $chair 5 25 7 3 $dark $wood $gap
Set-Area $chair 2 2 1 1 ([System.Drawing.Color]::Transparent)
Save-Sprite $chair 'Wooden Chair' 'WoodenChair'

$bookcase = New-Sprite 2 3
Set-Box $bookcase 1 1 30 47
Set-Area $bookcase 4 5 24 40 $gap
$seed = 3
foreach ($shelf in 15, 27, 39) {
    Set-Area $bookcase 4 ($shelf - 10) 24 2 $outline
    Add-Books $bookcase 5 27 $shelf 9 ($seed++)
    Set-Area $bookcase 4 ($shelf + 1) 24 1 $light
    Set-Area $bookcase 4 ($shelf + 2) 24 1 $dark
}
Set-Area $bookcase 4 42 24 4 $wood
Set-Area $bookcase 4 42 24 1 $dark
Set-Area $bookcase 0 0 32 1 $outline
Set-Area $bookcase 0 1 32 2 $light
Set-Area $bookcase 0 3 32 1 $outline
Set-Area $bookcase 0 1 1 2 $outline
Set-Area $bookcase 31 1 1 2 $outline
Save-Sprite $bookcase 'Bookcase' 'Bookcase'

$bed = New-Sprite 3 2
$blanket = New-Color 164 50 54
$blanketLight = New-Color 198 80 76
$blanketDark = New-Color 112 32 42
Set-Box $bed 1 7 5 25
Set-Box $bed 42 14 5 18
Set-Box $bed 5 23 38 5
Set-Box $bed 5 15 38 9 $white $white (New-Color 200 198 200)
Set-Box $bed 6 12 11 6 $white $white (New-Color 206 206 214)
Set-Area $bed 17 14 26 1 $outline
Set-Area $bed 17 15 25 8 $blanket
Set-Area $bed 17 15 25 1 $blanketLight
Set-Area $bed 17 22 25 1 $blanketDark
Set-Area $bed 17 15 3 8 $paper
foreach ($x in 25, 32, 39) { Set-Area $bed $x 17 1 5 $blanketDark }
Save-Sprite $bed 'Bed' 'Bed'

$pot = New-Sprite 1 2
Set-Area $pot 7 10 1 12 $darkLeaf
Set-Area $pot 4 13 1 5 $darkLeaf
Set-Area $pot 5 17 2 2 $darkLeaf
Set-Area $pot 11 12 1 5 $leaf
Set-Area $pot 9 16 2 2 $leaf
Set-Area $pot 3 18 3 2 $leaf
Set-Area $pot 9 19 4 2 $leaf
Set-Area $pot 5 20 6 2 $darkLeaf
Add-Flower $pot 7 8 (New-Color 222 70 92) $brass
Add-Flower $pot 4 12 (New-Color 236 128 160) $brass
Add-Flower $pot 11 11 (New-Color 222 70 92) $brass
$clay = New-Color 178 92 62
Set-Box $pot 3 22 11 4 $clay (New-Color 212 128 92) (New-Color 128 60 44)
Set-Box $pot 4 25 9 7 $clay (New-Color 212 128 92) (New-Color 128 60 44)
Save-Sprite $pot 'Potted Flower' 'PottedFlower'

$clock = New-Sprite 1 3
Set-Box $clock 3 14 10 27
Set-Area $clock 5 18 6 20 $outline
Set-Area $clock 6 19 4 18 (New-Color 62 42 38)
Set-Area $clock 7 19 1 13 $darkBrass
Set-Area $clock 6 31 4 4 $brass
Set-Area $clock 9 31 1 4 $darkBrass
Set-Box $clock 1 2 14 14
Set-Area $clock 4 5 8 8 $outline
Set-Area $clock 5 5 6 8 $paper
Set-Area $clock 4 6 8 6 $paper
Set-Area $clock 7 6 1 4 $outline
Set-Area $clock 8 9 2 1 $outline
Set-Area $clock 4 0 8 3 $outline
Set-Area $clock 5 1 6 2 $light
Set-Box $clock 1 40 14 8
Save-Sprite $clock 'Grandfather Clock' 'GrandfatherClock'

# Fence: both sides match, to put as many in a row as needed
$fence = New-Sprite 1 1
foreach ($rail in 6, 11) {
    Set-Area $fence 0 $rail 16 3 $outline
    Set-Area $fence 0 ($rail + 1) 16 1 $dark
}
foreach ($left in 1, 9) {
    Set-Box $fence $left 2 6 14
    Set-Area $fence $left 2 1 1 ([System.Drawing.Color]::Transparent)
    Set-Area $fence ($left + 5) 2 1 1 ([System.Drawing.Color]::Transparent)
    Set-Area $fence ($left + 1) 1 4 1 $outline
}
Save-Sprite $fence 'Wooden Fence' 'WoodenFence'

$shelf = New-Sprite 2 1
Add-Books $shelf 2 15 10 9 12
Set-Area $shelf 20 3 3 1 $outline
Set-Area $shelf 20 4 3 2 (New-Color 190 222 236)
Set-Area $shelf 18 6 7 5 $outline
Set-Area $shelf 19 6 5 4 (New-Color 88 150 214)
Set-Area $shelf 19 6 2 1 (New-Color 190 222 236)
Set-Area $shelf 27 7 3 4 $covers[4][1]
Set-Area $shelf 27 7 2 4 $brass
Set-Box $shelf 0 11 32 4
foreach ($x in 4, 26) { Set-Area $shelf $x 14 2 2 $outline }
Save-Sprite $shelf 'Wall Shelf' 'WallShelf'

# Painting: a lake between hills at dusk
$painting = New-Sprite 2 2
Set-Box $painting 1 4 30 24 $brass (New-Color 250 220 130) $darkBrass
Set-Area $painting 4 7 24 18 $outline
Set-Area $painting 5 8 22 7 (New-Color 238 170 110)
Set-Area $painting 5 8 22 3 (New-Color 126 140 190)
Set-Area $painting 18 11 4 4 (New-Color 252 236 170)
for ($x = 5; $x -lt 27; $x++) {
    $hill = [int](3 + 2.4 * [Math]::Sin($x / 3.2))
    Set-Area $painting $x (17 - $hill) 1 $hill (New-Color 66 104 92)
}
Set-Area $painting 5 17 22 7 (New-Color 74 122 160)
Set-Area $painting 16 18 7 1 (New-Color 238 190 130)
Set-Area $painting 18 20 4 1 (New-Color 238 190 130)
Set-Area $painting 5 21 8 3 (New-Color 52 92 56)
Set-Area $painting 8 14 1 8 $outline
Set-Area $painting 7 12 3 5 (New-Color 40 78 52)
Save-Sprite $painting 'Painting' 'Painting'
