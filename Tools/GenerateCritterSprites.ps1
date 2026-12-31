# Draws the critters that can be used as bait, besides the snails of GenerateSnailSprites.ps1.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateCritterSprites.ps1
#
# Entities\<name>\<name>.png   resting
# Entities\<name>\Walk.png     the frames of its movement, side by side
# UI\UI<name>.png              the icon of the caught one, twice as large
#
# To add a critter, add it to $critters with one of the shapes and its colors. They all look to the right.
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path

function Save-Sprite([System.Drawing.Bitmap]$bitmap, [string]$path) {
    $file = Join-Path $ContentDir $path
    New-Item -ItemType Directory -Force (Split-Path $file) | Out-Null
    $bitmap.Save($file)
    $bitmap.Dispose()
}

# Draws frames side by side. Each letter is a color, a dot is transparent. Case matters
function New-Drawing($frames, $colors) {
    $width = $frames[0][0].Length
    $height = $frames[0].Count
    $bitmap = [System.Drawing.Bitmap]::new($width * $frames.Count, $height)
    for ($f = 0; $f -lt $frames.Count; $f++) {
        if ($frames[$f].Count -ne $height) { throw "Frame $f is not $height high." }
        for ($y = 0; $y -lt $height; $y++) {
            $row = $frames[$f][$y]
            if ($row.Length -ne $width) { throw "Frame ${f}, row $y ('$row') is not $width wide." }
            for ($x = 0; $x -lt $width; $x++) {
                $letter = [string]$row[$x]
                if ($letter -eq '.') { continue }
                if (-not $colors.ContainsKey($letter)) { throw "There is no color '$letter'." }
                $bitmap.SetPixel($f * $width + $x, $y, $colors[$letter])
            }
        }
    }
    return $bitmap
}

#region Shapes
# Walk: the names of the frames of its movement. Letters: those of the colors of a critter, in the same order
$shapes = @{
    Worm    = @{
        Letters = 'odmhe'   # outline, dark, middle, light, eye
        Walk    = 'Rest', 'Long'
        Frames  = @{
            Rest = @(
                '....oooo......',
                '...ohhhmo.oo..',
                '..ohmddmmohho.',
                '.ohmdoodmmmeo.',
                '..ooo..oooooo.')
            Long = @(
                '..............',
                '..............',
                '.ooooooooooo..',
                'ohhmhhmhhmhho.',
                '.odddddddddmeo')
        }
    }
    Beetle  = @{
        Letters = 'odmhHe'  # outline and legs, shell: dark, middle, light, head, eye
        Walk    = 'Rest', 'Step'
        Frames  = @{
            Rest = @(
                '...ooooo....',
                '..ohhmmdo...',
                '.ohhmmdmdoo.',
                '.ohmmmdmdoHo',
                '.ommmddmdHeo',
                '..oooooooooo',
                '..o..o..o...',
                '.o...o...o..')
            Step = @(
                '...ooooo....',
                '..ohhmmdo...',
                '.ohhmmdmdoo.',
                '.ohmmmdmdoHo',
                '.ommmddmdHeo',
                '..oooooooooo',
                '...o.o.o....',
                '...o..o.o...')
        }
    }
    Hopper  = @{
        Letters = 'odmhe'   # outline, dark, middle, light, eye
        Walk    = 'Rest', 'Jump'
        Frames  = @{
            Rest = @(
                '............o.',
                '...oo......o..',
                '..omdo...ooo..',
                '..omoddoohhmo.',
                '.omoohhhmmheo.',
                '.omodmmmmmmmo.',
                'omodddddmmoo..',
                'omoooooooooo..',
                '.o....o...o...',
                '.oo...oo..oo..')
            Jump = @(
                '............o.',
                '...........o..',
                '.........ooo..',
                '......oohhhmo.',
                '...oohhhmmheo.',
                '..odmmmmmmmmo.',
                '.odddddommoo..',
                '.oooommoooo...',
                'oommoo..o..o..',
                'oo.......o..o.')
        }
    }
    Moth    = @{
        Letters = 'odmhk'   # outline of the wings, wings: dark, middle, light, body
        Walk    = 'Rest', 'Level', 'Down', 'Level'
        Frames  = @{
            Rest = @(
                '..ooo...ooo.',
                '.ohhmo.ohhmo',
                '.ohmdmoohmdo',
                '.ommdmoommdo',
                '..ommmommo.k',
                '...ommmmo.k.',
                '..kkkkkkkkk.',
                '...kkkkkkkk.',
                '............',
                '............',
                '............',
                '............')
            Level = @(
                '............',
                '............',
                '............',
                '............',
                '.oooo.oooo.k',
                'ohhmdoohmdk.',
                '.okkkkkkkkk.',
                '...kkkkkkkk.',
                '............',
                '............',
                '............',
                '............')
            Down = @(
                '............',
                '............',
                '............',
                '............',
                '...........k',
                '..........k.',
                '..kkkkkkkkk.',
                '..okkkkkkkk.',
                '.ohmmoohmo..',
                '.ohmdoohdo..',
                '..ohmo.oo...',
                '...oo.......')
        }
    }
    Firefly = @{
        Letters = 'odmhegGw' # outline, body: dark, middle, light, eye, tail: glow, shine, wings
        Walk    = 'Rest', 'Down'
        Frames  = @{
            Rest = @(
                '..www.....',
                '.wwwww....',
                '..wwwwoo..',
                '.ogommmho.',
                'oGGgdmmheo',
                'oGGgddmoo.',
                '.ooooooo..')
            Down = @(
                '..........',
                '..........',
                '.wwwwooo..',
                'wwwwwmmho.',
                'oGGgdmmheo',
                'oGGgddmoo.',
                '.ooooooo..')
        }
    }
}
#endregion

# Shape, and the colors of its letters
$critters = [ordered]@{
    'Worm'          = 'Worm', '6e2f38', 'a8525a', 'd47c7c', 'f2aaa0', '2a1420'
    'Grasshopper'   = 'Hopper', '244a1c', '3f7a28', '67ad38', 'a8dc5a', '1a1a24'
    'Butterfly'     = 'Moth', '7a2c10', '2f3f96', 'f08a24', 'ffd35a', '2c1c1c'
    'Firefly'       = 'Firefly', '20182a', '3a2c3c', '5c4450', 'b0543c', 'ffffff', 'b8e838', 'f8ffb0', 'd8ecf4'
    'Scarab'        = 'Beetle', '14283a', '1c5a78', '2a94a4', '7ce4d4', '3a4a6a', 'ffd76a'
    'Frost Moth'    = 'Moth', '4a78a8', '5c9cd0', 'b4dcf4', 'f4fcff', '46587a'
    'Cave Cricket'  = 'Hopper', '54443c', '8e7a68', 'bda890', 'e6d8c0', '54443c'
    'Fungus Beetle' = 'Beetle', '20283c', '2e7a5c', '3cb47c', 'a4f4b4', '5a4a62', 'e8ffe0'
    'Void Moth'     = 'Moth', '2a1048', 'e070ff', '5a2c94', '9a5cd8', '181022'
}

foreach ($name in $critters.Keys) {
    $shape = $shapes[$critters[$name][0]]
    if ($critters[$name].Count -ne $shape.Letters.Length + 1) { throw "$name needs $($shape.Letters.Length) colors." }
    # Not a hash table, which doesn't tell upper from lower case
    $colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
    for ($i = 0; $i -lt $shape.Letters.Length; $i++) {
        $letter = [string]$shape.Letters[$i]
        $color = [System.Drawing.Color]::FromArgb([Convert]::ToInt32($critters[$name][$i + 1], 16))
        # The wings of a firefly are see-through
        $colors[$letter] = [System.Drawing.Color]::FromArgb($(if ($letter -ceq 'w') { 150 } else { 255 }), $color)
    }

    $rest = New-Drawing (, $shape.Frames['Rest']) $colors
    $icon = [System.Drawing.Bitmap]::new(32, 32)
    # In the middle, without the empty rows below a moth
    $rows = @($shape.Frames['Rest'] | Where-Object { $_.Trim('.') }).Count
    $left = [Math]::Floor((32 - $rest.Width * 2) / 2)
    $top = [Math]::Floor((32 - $rows * 2) / 2)
    for ($y = 0; $y -lt $rows * 2; $y++) {
        for ($x = 0; $x -lt $rest.Width * 2; $x++) { $icon.SetPixel($left + $x, $top + $y, $rest.GetPixel([Math]::Floor($x / 2), [Math]::Floor($y / 2))) }
    }
    Save-Sprite $icon "UI\UI$($name.Replace(' ', '')).png"
    Save-Sprite $rest "Entities\$name\$name.png"
    Save-Sprite (New-Drawing @($shape.Walk | ForEach-Object { , $shape.Frames[$_] }) $colors) "Entities\$name\Walk.png"
}
