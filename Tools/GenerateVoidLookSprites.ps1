# Generates what the complete void armor adds to the player: the edge around the body and the eyes. Both are found from the sprites of the player, so run it again after changing those.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateVoidLookSprites.ps1
#
# Entities\Player\<pose>VoidEdge.png, <pose>VoidEyes.png    the same size and frames as the pose, drawn behind and over it (VoidLook)
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$folder = Join-Path (Resolve-Path $ContentDir).Path 'Entities\Player'

$frameWidth = 32
$inner = [System.Drawing.Color]::FromArgb(255, 160, 74, 236)
$outer = [System.Drawing.Color]::FromArgb(90, 112, 44, 190)
$eyeLight = [System.Drawing.Color]::FromArgb(255, 250, 190, 255)
$eyeDark = [System.Drawing.Color]::FromArgb(255, 196, 70, 255)

foreach ($pose in 'Player', 'Walk', 'Jump', 'Fall') {
    $sprite = New-Object System.Drawing.Bitmap (Join-Path $folder "$pose.png")
    $edge = New-Object System.Drawing.Bitmap $sprite.Width, $sprite.Height
    $eyes = New-Object System.Drawing.Bitmap $sprite.Width, $sprite.Height
    for ($x = 0; $x -lt $sprite.Width; $x++) {
        $left = $x - $x % $frameWidth
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            $color = $sprite.GetPixel($x, $y)
            if ($color.A -gt 0) {
                # The white of an eye, with the pupil to its right. Nothing else on the player is as bright
                if ($color.R -ge 240 -and $color.G -ge 240 -and $color.B -ge 220) {
                    $eyes.SetPixel($x, $y, $eyeLight)
                    $eyes.SetPixel($x + 1, $y, $eyeDark)
                }
                continue
            }
            # How many steps away the body is, within the same frame
            $nearest = 3
            for ($dx = -2; $dx -le 2; $dx++) {
                for ($dy = -2; $dy -le 2; $dy++) {
                    $steps = [Math]::Abs($dx) + [Math]::Abs($dy)
                    $px = $x + $dx; $py = $y + $dy
                    if ($steps -ge $nearest -or $px -lt $left -or $px -ge $left + $frameWidth -or $py -lt 0 -or $py -ge $sprite.Height) { continue }
                    if ($sprite.GetPixel($px, $py).A -gt 0) { $nearest = $steps }
                }
            }
            if ($nearest -eq 1) { $edge.SetPixel($x, $y, $inner) } elseif ($nearest -eq 2) { $edge.SetPixel($x, $y, $outer) }
        }
    }
    $edge.Save((Join-Path $folder "${pose}VoidEdge.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $eyes.Save((Join-Path $folder "${pose}VoidEyes.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose(); $edge.Dispose(); $eyes.Dispose()
}
