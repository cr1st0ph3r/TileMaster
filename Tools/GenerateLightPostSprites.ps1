# Generates the sprites of the light posts: an iron post with three lamps, and glass or gemstones in them.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateLightPostSprites.ps1
#
# Items\Light Post\<name>.png  the placed post, 3x6 tiles
# UI\UI<name>.png              the icon, a small one
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$ItemDir = Join-Path $ContentDir 'Items\Light Post'
New-Item -ItemType Directory -Force $ItemDir | Out-Null
$Width = 48
$Height = 96

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters. g, w and W are the light, from the edge to the middle
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 24 26 34       # outline
$colors['m'] = New-Color 46 50 62       # iron
$colors['M'] = New-Color 74 80 96
$colors['H'] = New-Color 126 134 152

$lamp = @(
    '......o......',
    '.....oHo.....',
    '......o......',
    '....ooooo....',
    '...oHMMmmo...',
    '..oHMMMmmmo..',
    '.oHMMMMmmmmo.',
    'ooooooooooooo',
    '.oMgwWWWwgmo.',
    '.oMwWWWWWwmo.',
    '.oMwWWWWWwmo.',
    '.oMwWWWWWwmo.',
    '..oMwWWWwmo..',
    '..oMwWWWwmo..',
    '..oMgwWwgmo..',
    '...oMgwgmo...',
    '...ooooooo...',
    '....oHMmo....',
    '....oHMmo....')
$smallPost = @(
    '......ooo.......',
    '.....oHMmo......',
    '.....owWwo......',
    '.ooo.owWwo.ooo..',
    'oHMmo.ooo.oHMmo.',
    'owWwo.oMo.owWwo.',
    'owWwo.oMo.owWwo.',
    '.ooo..oMo..ooo..',
    '.oMo..oMo..oMo..',
    '.oHMMMMMMMMMmo..',
    '..ooooHMmoooo...',
    '......oMo.......',
    '......oMo.......',
    '......oMo.......',
    '.....oHMmo......',
    '....ooooooo.....')

$posts = [ordered]@{
    LightPost      = @((158, 190, 222), (214, 232, 248), (255, 255, 255))
    GreenLightPost = @((48, 186, 84), (110, 232, 130), (206, 255, 210))
    RedLightPost   = @((216, 40, 56), (255, 104, 108), (255, 208, 204))
    BlueLightPost  = @((52, 110, 220), (104, 168, 255), (206, 230, 255))
}

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $rows.Count * $scale; $y++) {
        $row = $rows[[Math]::Floor($y / $scale)]
        if ($row.Length -ne $rows[0].Length) { throw "This row is not as wide as the others: $row" }
        for ($x = 0; $x -lt $row.Length * $scale; $x++) {
            $letter = [string]$row[[Math]::Floor($x / $scale)]
            if ($letter -cne '.') { $bitmap.SetPixel($left + $x, $top + $y, $colors[$letter]) }
        }
    }
}

# An upright piece of iron, lit from the left. Both ends are included
function Set-Bar($bitmap, [int]$left, [int]$right, [int]$top, [int]$bottom) {
    for ($x = $left; $x -le $right; $x++) {
        $part = ($x - $left) / ($right - $left)
        $letter = if ($x -eq $left -or $x -eq $right) { 'o' } elseif ($part -lt 0.4) { 'H' } elseif ($part -lt 0.7) { 'M' } else { 'm' }
        for ($y = $top; $y -le $bottom; $y++) { $bitmap.SetPixel($x, $y, $colors[$letter]) }
    }
}

# A wider piece around the post, with an outline above and below
function Set-Ring($bitmap, [int]$left, [int]$right, [int]$top, [int]$bottom) {
    Set-Bar $bitmap $left $right $top $bottom
    for ($x = $left; $x -le $right; $x++) {
        $bitmap.SetPixel($x, $top, $colors['o'])
        $bitmap.SetPixel($x, $bottom, $colors['o'])
    }
}

$Middle = 23      # column of the post
$Reach = 17       # from there to the lamps at the sides
$SideTop = 9      # where these start
$ArmTop = 32

foreach ($name in $posts.Keys) {
    $glass = $posts[$name]
    $colors['g'] = New-Color $glass[0][0] $glass[0][1] $glass[0][2]
    $colors['w'] = New-Color $glass[1][0] $glass[1][1] $glass[1][2]
    $colors['W'] = New-Color $glass[2][0] $glass[2][1] $glass[2][2]

    $post = [System.Drawing.Bitmap]::new($Width, $Height)
    # The arms, which turn up at their ends to hold the lamps
    for ($x = $Middle - $Reach; $x -le $Middle + $Reach; $x++) {
        $inset = [Math]::Max(0, 3 - ($Reach - [Math]::Abs($x - $Middle)))   # rounds the corners
        $letters = 'o', 'H', 'M', 'm', 'o'
        for ($i = 0; $i -lt 5; $i++) { $post.SetPixel($x, $ArmTop + $i - $inset, $colors[$letters[$i]]) }
    }
    foreach ($side in -1, 1) {
        $center = $Middle + $side * $Reach
        Set-Bar $post ($center - 2) ($center + 2) ($SideTop + $lamp.Count) ($ArmTop - 1)
        Set-Sprite $post $lamp ($center - 6) $SideTop 1
    }

    Set-Bar $post ($Middle - 2) ($Middle + 2) $lamp.Count 67
    Set-Sprite $post $lamp ($Middle - 6) 0 1
    Set-Ring $post ($Middle - 4) ($Middle + 4) 30 38
    Set-Bar $post ($Middle - 3) ($Middle + 3) 66 89
    Set-Ring $post ($Middle - 4) ($Middle + 4) 64 67
    Set-Ring $post ($Middle - 5) ($Middle + 5) 86 90
    Set-Ring $post ($Middle - 7) ($Middle + 7) 90 95
    $post.Save((Join-Path $ItemDir "$name.png"))
    $post.Dispose()

    $icon = [System.Drawing.Bitmap]::new(32, 32)
    Set-Sprite $icon $smallPost 0 0 2
    $icon.Save((Join-Path $ContentDir "UI\UI$name.png"))
    $icon.Dispose()
}
