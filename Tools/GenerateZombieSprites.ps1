# Generates the zombie sprites from the player ones: the legs of the walk cycle under a body with both arms held out.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateZombieSprites.ps1
# Sprites face right, like every other mob. Tweak the colors in $palette.
param(
    [string]$PlayerDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Player'),
    [string]$OutDir = (Join-Path $PSScriptRoot '..\TileMaster\Content\Entities\Zombie'))

Add-Type -AssemblyName System.Drawing
$PlayerDir = (Resolve-Path $PlayerDir).Path
$OutDir = (New-Item -ItemType Directory -Force $OutDir).FullName

$FrameWidth = 32
$FrameHeight = 48
$WaistRow = 30   # rows from here down come from the walk cycle
$Outline = 'FF24161C'

# player color -> zombie color. '' removes the pixel
$palette = @{
    # hair
    '7A4526' = '3A3F35'; 'A8653A' = '4F5546'; '532C1E' = '292D28'
    # skin
    'EDB58A' = '7FA65A'; 'C98360' = '56783F'; 'FBD3A9' = '9CC072'
    # eyes
    'FFF6EA' = 'E8E3A0'; '2A2238' = 'B3261E'
    # scarf, now a torn collar
    'C93A3C' = '5A4A3C'; 'E8615A' = '6E5C4A'; '8F2436' = '43372E'
    # shirt
    '2C8A86' = '4C5A66'; '4BB8A6' = '62727D'; '1D5F69' = '37424C'
    # belt
    '6B3D22' = '37424C'; '92582E' = '4C5A66'; 'F2C14B' = '4C5A66'
    # trousers
    '363A5C' = '3B3226'; '4A5078' = '51452F'; '626A97' = '65573C'
    # boots
    '55301F' = '2B2522'; '7C4A2A' = '3D3530'; 'A86C3C' = '51473F'
}

function ConvertTo-Color([string]$hex) {
    if ($hex.Length -eq 6) { $hex = 'FF' + $hex }
    return [System.Drawing.Color]::FromArgb([Convert]::ToInt32($hex, 16))
}

function Get-ZombieColor([System.Drawing.Color]$color) {
    if ($color.A -eq 0) { return $color }
    $hex = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
    if ($palette.ContainsKey($hex)) { return ConvertTo-Color $palette[$hex] }
    return $color
}

function Set-Block($bitmap, [int]$x, [int]$y, [int]$width, [int]$height, [string]$hex) {
    $color = if ($hex) { ConvertTo-Color $hex } else { [System.Drawing.Color]::Transparent }
    for ($py = $y; $py -lt $y + $height; $py++) {
        for ($px = $x; $px -lt $x + $width; $px++) { $bitmap.SetPixel($px, $py, $color) }
    }
}

$idle = [System.Drawing.Bitmap]::new((Join-Path $PlayerDir 'player.png'))
$walk = [System.Drawing.Bitmap]::new((Join-Path $PlayerDir 'Walk.png'))

# The body above the waist, shared by every frame
$body = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
for ($y = 0; $y -lt $WaistRow; $y++) {
    for ($x = 0; $x -lt $FrameWidth; $x++) { $body.SetPixel($x, $y, (Get-ZombieColor $idle.GetPixel($x, $y))) }
}
Set-Block $body 0 17 9 13 ''            # loose end of the scarf
Set-Block $body 22 18 10 12 ''          # hanging front arm
Set-Block $body 9 26 4 4 ''             # hanging back hand
Set-Block $body 13 26 1 4 $Outline
Set-Block $body 21 19 1 11 $Outline
Set-Block $body 14 26 7 3 '4C5A66'      # covers the belt
Set-Block $body 16 27 2 2 '7FA65A'      # hole in the shirt
# far arm, then near arm: outline, sleeve and hand
Set-Block $body 20 18 10 4 $Outline
Set-Block $body 20 19 5 2 '37424C'
Set-Block $body 25 19 4 2 '56783F'
Set-Block $body 12 21 17 5 $Outline
Set-Block $body 12 22 9 3 '4C5A66'
Set-Block $body 12 22 9 1 '62727D'
Set-Block $body 21 22 7 3 '7FA65A'
Set-Block $body 21 24 7 1 '56783F'

# Draws one frame: the body moved down by $bob, then the legs taken from $legs
function Add-Frame($target, [int]$frame, $legs, [int]$legsFrame, [int]$bob) {
    $left = $frame * $FrameWidth
    for ($y = 0; $y -lt $FrameHeight; $y++) {
        for ($x = 0; $x -lt $FrameWidth; $x++) {
            if ($y -ge $WaistRow) {
                $color = $legs.GetPixel($legsFrame * $FrameWidth + $x, $y)
                $hex = '{0:X2}{1:X2}{2:X2}' -f $color.R, $color.G, $color.B
                # hands of the player that hang below the waist
                $isHand = ($hex -in 'EDB58A', 'C98360') -or ($y -lt $WaistRow + 3 -and $x -lt 12) -or ($y -lt $WaistRow + 2 -and $x -gt 22)
                if ($color.A -gt 0 -and -not $isHand) { $target.SetPixel($left + $x, $y, (Get-ZombieColor $color)) }
            }
            if ($y -ge $bob) {
                $color = $body.GetPixel($x, $y - $bob)
                if ($color.A -gt 0) { $target.SetPixel($left + $x, $y, $color) }
            }
        }
    }
}

$standing = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
Add-Frame $standing 0 $idle 0 0

$walking = [System.Drawing.Bitmap]::new($FrameWidth * 8, $FrameHeight)
$bobs = 1, 1, 0, 0, 1, 1, 0, 0
for ($frame = 0; $frame -lt 8; $frame++) { Add-Frame $walking $frame $walk $frame $bobs[$frame] }

# Shown for a moment after a hit: the standing frame, reddened
$hurt = [System.Drawing.Bitmap]::new($FrameWidth, $FrameHeight)
for ($y = 0; $y -lt $FrameHeight; $y++) {
    for ($x = 0; $x -lt $FrameWidth; $x++) {
        $color = $standing.GetPixel($x, $y)
        if ($color.A -gt 0) {
            $hurt.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(255, [int]($color.R * 0.5 + 110), [int]($color.G * 0.55), [int]($color.B * 0.55)))
        }
    }
}

$png = [System.Drawing.Imaging.ImageFormat]::Png
$standing.Save((Join-Path $OutDir 'Zombie.png'), $png)
$walking.Save((Join-Path $OutDir 'Walk.png'), $png)
$hurt.Save((Join-Path $OutDir 'Damage.png'), $png)
$idle, $walk, $body, $standing, $walking, $hurt | ForEach-Object { $_.Dispose() }
