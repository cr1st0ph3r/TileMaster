# Generates the sprites of the wiring: the pliers, the wire, the pressure plate, the lever, and the traps with what they shoot and drop.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\GenerateWiringSprites.ps1
#
# UIPliers.png, UIWire.png, UIPressurePlate.png, UIDartTrap.png, UIPiercingDartTrap.png, UIDart.png,
# UIBoulderTrap.png, UIExplosiveTrap.png, UIBoulder.png  the icons
# Pliers.png  the pliers in the hand, pointing to the top left like every tool
# Dart.png    the dart in flight, pointing to the right
# Lever.png, LeverUpright.png, LeverPulled.png  the lever in the world. Its icon is UILever.png
# SecretDoor.png, SecretDoorOpen.png  the brick of the dungeon, closed and pulled up into the ceiling. Run GenerateDungeonSprites.ps1 before
# Boulder.png the boulder that rolls
# atlas.png   gets a 73rd row with the traps and the plate; nothing else in it changes
param(
    [string]$ContentDir = (Join-Path $PSScriptRoot '..\TileMaster\Content'))

Add-Type -AssemblyName System.Drawing
$ContentDir = (Resolve-Path $ContentDir).Path
$Tile = 16
$Row = 72
$TrapColumn = 0
$PlateColumn = 1
$BoulderTrapColumn = 2
$ExplosiveTrapColumn = 3
$PiercingTrapColumn = 4
$DungeonBrickRow = 71

function New-Color([int]$r, [int]$g, [int]$b) { return [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }

# Each letter is a color, a dot is transparent. Case matters
$colors = [System.Collections.Generic.Dictionary[string, System.Drawing.Color]]::new()
$colors['o'] = New-Color 34 32 36       # outline
$colors['k'] = New-Color 20 19 22       # holes
$colors['d'] = New-Color 74 73 78       # stone
$colors['n'] = New-Color 104 103 107
$colors['h'] = New-Color 138 137 140
$colors['i'] = New-Color 120 126 136    # iron
$colors['I'] = New-Color 186 192 202
$colors['r'] = New-Color 150 42 38      # grips and feathers
$colors['R'] = New-Color 206 74 60
$colors['m'] = New-Color 184 92 56      # copper
$colors['l'] = New-Color 232 158 116
$colors['w'] = New-Color 128 82 48      # wood

# A hole at each side, because it shoots to all those that are open
$trap = @(
    'ddddddkkkkdddddd',
    'dhhhhhdkkdhhhhhd',
    'dhnnnndkkdnnnndd',
    'dhniinnddnniindd',
    'dhniInnnnnniIndd',
    'dhnnnnnddnnnnndd',
    'dddnnndiidnnnddd',
    'kkkdndiIIidndkkk',
    'kkkdndiiiidndkkk',
    'dddnnndiidnnnddd',
    'dhnnnnnddnnnnndd',
    'dhniinnnnnniindd',
    'dhniInnddnniIndd',
    'dhnnnndkkdnnnndd',
    'dddddddkkddddddd',
    'ddddddkkkkdddddd')

# The same, with copper instead of iron
$piercingTrap = $trap | ForEach-Object { $_ -creplace 'i', 'm' -creplace 'I', 'l' }

$plate = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '..hhhhhhhhhhhh..',
    '..nnnnnnnnnnnd..',
    '.dddddddddddddd.')

# A round stone that only rests on two pegs
$boulderTrap = @(
    'dddddddddddddddd',
    'dhhhhhhhhhhhhhhd',
    'dhnndddddddddndd',
    'dhndoooooooodndd',
    'dhdoohhhhnnoodnd',
    'dddohhhhnnnnoodd',
    'dhohhhhnnnnndodd',
    'dhohhnnnnnnndodd',
    'dhohnnnnnndddodd',
    'dhohnnnnnndddodd',
    'dhonnnnnndddoodd',
    'dddonnnndddoodkd',
    'dkkooddddddookkd',
    'kkkkooooooookkkk',
    'kiIkkkkkkkkkkIik',
    'dddkkkkkkkkkkddd')

# Sticks of explosive behind a grating
$explosiveTrap = @(
    'dddddddddddddddd',
    'dhhhhhhhhhhhhhhd',
    'dhnnnnnnnnnnnndd',
    'dhnoooooooooondd',
    'dhnoRroRroRrondd',
    'dhnoRroRroRrondd',
    'dhnoRroRroRrondd',
    'dhnowwowwowwondd',
    'dhnowwowwowwondd',
    'dhnoRroRroRrondd',
    'dhnoRroRroRrondd',
    'dhnoRroRroRrondd',
    'dhnoooooooooondd',
    'dhnnnnnnnnnnnndd',
    'dddddddddddddddd',
    'dddddddddddddddd')

# 26 pixels wide, lit from the top left, with some cracks
$boulder = 0..25 | ForEach-Object {
    $y = $_
    $line = ''
    for ($x = 0; $x -lt 26; $x++) {
        $far = [Math]::Sqrt([Math]::Pow($x - 12.5, 2) + [Math]::Pow($y - 12.5, 2))
        $lit = [Math]::Sqrt([Math]::Pow($x - 8, 2) + [Math]::Pow($y - 8, 2)) + (($x * 7 + $y * 5) % 4) * 0.7
        $isCrack = ($y -eq 15 - [Math]::Floor($x / 3) -and $x -gt 9 -and $x -lt 19) -or ($x -eq 10 + [Math]::Floor($y / 5) -and $y -gt 14 -and $y -lt 22)
        $line += if ($far -gt 13) { '.' } elseif ($far -gt 11.9) { 'o' } elseif ($isCrack) { 'd' } elseif ($lit -lt 7) { 'h' } elseif ($lit -lt 13) { 'n' } else { 'd' }
    }
    $line
}

# The lever on the floor, and at the left side of a block before and after it is pulled
$leverUpright = @(
    '................',
    '................',
    '................',
    '...Rr...........',
    '..RRrr..........',
    '...rrw..........',
    '....ww..........',
    '.....ww.........',
    '.....ww.........',
    '......ww........',
    '......ww........',
    '.......ww.......',
    '....ohhhhhho....',
    '....ohnnnndo....',
    '....onddddoo....',
    '....oooooooo....')

$lever = @(
    '................',
    '................',
    '...........R....',
    '..........rRR...',
    'oooo.....wrrr...',
    'onhh...wwwwr....',
    'odnh.wwww.......',
    'odnhwww.........',
    'odnhw...........',
    'odnh............',
    'oodh............',
    'oooo............',
    '................',
    '................',
    '................',
    '................')

$leverPulled = @(
    '................',
    '................',
    '................',
    '................',
    'oooo............',
    'oodh............',
    'odnh............',
    'odnhw...........',
    'odnhwww.........',
    'odnh.wwww.......',
    'onhh...wwwwr....',
    'oooo.....wrrr...',
    '..........rRR...',
    '...........R....',
    '................',
    '................')

# The outline of these is added around them
$plateIcon = @(
    '................',
    '................',
    '................',
    '................',
    '................',
    '................',
    '...hhhhhhhhhh...',
    '..hnnnnnnnnnnh..',
    '..hnnnnnnnnnnh..',
    '..nddddddddddn..',
    '.dddddddddddddd.',
    '.dddddddddddddd.',
    '................',
    '................',
    '................',
    '................')

$pliers = @(
    '................',
    '...II...........',
    '..Iii...........',
    '.II..i..........',
    '.Ii..Ii.........',
    '..i.Iii.........',
    '...iIiIi........',
    '....iiIIr.......',
    '......iIrRr.....',
    '......rr.rRr....',
    '......rRr.rRr...',
    '.......rRr.rR...',
    '........rRr.r...',
    '.........rRr....',
    '..........rr....',
    '................')

$wire = @(
    '................',
    '................',
    '.....mlmlml.....',
    '...mlm....mlm...',
    '..ml..mlml..ml..',
    '..lm.ml..lm.lm..',
    '..ml.lm..ml.ml..',
    '..lm..lmlm..lm..',
    '..mml......lmm..',
    '..lmmlmlmlmlml..',
    '...mlmmmmmmlm...',
    '.....mlmlml.ml..',
    '.............lm.',
    '..............m.',
    '................',
    '................')

$dartIcon = @(
    '................',
    '................',
    '..II............',
    '..IIi...........',
    '...iIw..........',
    '.....ww.........',
    '......ww........',
    '.......ww.......',
    '........ww......',
    '.........wwR....',
    '..........wrR...',
    '.........RrwrR..',
    '..........RrwrR.',
    '...........RrR..',
    '............R...',
    '................')

$dart = @(
    'Rr..........',
    '.rRr.....i..',
    'wwwwwwwwwIII',
    '.rRr.....i..',
    'Rr..........')

function Add-Outline([string[]]$rows) {
    return 0..($rows.Count - 1) | ForEach-Object {
        $y = $_
        $line = ''
        for ($x = 0; $x -lt $rows[$y].Length; $x++) {
            $letter = [string]$rows[$y][$x]
            $touches = ($x -gt 0 -and $rows[$y][$x - 1] -ne '.') -or ($x -lt $rows[$y].Length - 1 -and $rows[$y][$x + 1] -ne '.') -or
                ($y -gt 0 -and $rows[$y - 1][$x] -ne '.') -or ($y -lt $rows.Count - 1 -and $rows[$y + 1][$x] -ne '.')
            $line += if ($letter -eq '.' -and $touches) { 'o' } else { $letter }
        }
        $line
    }
}

function Set-Sprite($bitmap, [string[]]$rows, [int]$left, [int]$top, [int]$scale) {
    for ($y = 0; $y -lt $rows.Count * $scale; $y++) {
        for ($x = 0; $x -lt $rows[0].Length * $scale; $x++) {
            $letter = [string]$rows[[Math]::Floor($y / $scale)][[Math]::Floor($x / $scale)]
            $color = if ($letter -eq '.') { [System.Drawing.Color]::Transparent } else { $colors[$letter] }
            $bitmap.SetPixel($left + $x, $top + $y, $color)
        }
    }
}

function Save-Sprite([string[]]$rows, [int]$scale, [string]$path) {
    $bitmap = [System.Drawing.Bitmap]::new($scale * $rows[0].Length, $scale * $rows.Count)
    Set-Sprite $bitmap $rows 0 0 $scale
    $path = Join-Path $ContentDir $path
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $bitmap.Save($path)
    $bitmap.Dispose()
}

Save-Sprite (Add-Outline $pliers) 2 'UI\UIPliers.png'
Save-Sprite (Add-Outline $pliers) 1 'Items\Pliers\Pliers.png'
Save-Sprite (Add-Outline $wire) 2 'UI\UIWire.png'
Save-Sprite (Add-Outline $plateIcon) 2 'UI\UIPressurePlate.png'
Save-Sprite $trap 2 'UI\UIDartTrap.png'
Save-Sprite $piercingTrap 2 'UI\UIPiercingDartTrap.png'
Save-Sprite (Add-Outline $dartIcon) 2 'UI\UIDart.png'
Save-Sprite $boulderTrap 2 'UI\UIBoulderTrap.png'
Save-Sprite $explosiveTrap 2 'UI\UIExplosiveTrap.png'
Save-Sprite $boulder 1 'UI\UIBoulder.png'
Save-Sprite $boulder 1 'Items\Boulder\Boulder.png'
Save-Sprite (Add-Outline $leverUpright) 2 'UI\UILever.png'
Save-Sprite (Add-Outline $leverUpright) 1 'Items\Lever\LeverUpright.png'
Save-Sprite (Add-Outline $lever) 1 'Items\Lever\Lever.png'
Save-Sprite (Add-Outline $leverPulled) 1 'Items\Lever\LeverPulled.png'
Save-Sprite $dart 1 'Items\Dart\Dart.png'

$atlasPath = Join-Path $ContentDir 'atlas.png'
$bytes = [System.IO.File]::ReadAllBytes($atlasPath)  # a bitmap opened by path would lock the file
$atlas = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new($bytes))
$height = ($Row + 1) * $Tile
if ($atlas.Height -lt $height) {
    $taller = [System.Drawing.Bitmap]::new($atlas.Width, $height)
    for ($y = 0; $y -lt $atlas.Height; $y++) {
        for ($x = 0; $x -lt $atlas.Width; $x++) { $taller.SetPixel($x, $y, $atlas.GetPixel($x, $y)) }
    }
    $atlas.Dispose()
    $atlas = $taller
}
Set-Sprite $atlas $trap ($TrapColumn * $Tile) ($Row * $Tile) 1
Set-Sprite $atlas $piercingTrap ($PiercingTrapColumn * $Tile) ($Row * $Tile) 1
Set-Sprite $atlas $boulderTrap ($BoulderTrapColumn * $Tile) ($Row * $Tile) 1
Set-Sprite $atlas $explosiveTrap ($ExplosiveTrapColumn * $Tile) ($Row * $Tile) 1
Set-Sprite $atlas $plate ($PlateColumn * $Tile) ($Row * $Tile) 1

# The secret door is the whole brick of the dungeon, three times. Only its lower edge is seen while it is open
function Save-SecretDoor([int]$width, [int]$height, [int]$visible, [int]$scale, [string]$path) {
    $door = [System.Drawing.Bitmap]::new($width, $height)
    for ($y = 0; $y -lt $visible; $y++) {
        for ($x = 0; $x -lt $width; $x++) {
            $pixelY = [Math]::Floor($y / $scale) % $Tile
            $door.SetPixel($x, $y, $atlas.GetPixel([Math]::Floor($x / $scale) % $Tile, $DungeonBrickRow * $Tile + $pixelY))
        }
    }
    $path = Join-Path $ContentDir $path
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $door.Save($path)
    $door.Dispose()
}
Save-SecretDoor 16 48 48 1 'Items\Secret Door\SecretDoor.png'
Save-SecretDoor 16 48 4 1 'Items\Secret Door\SecretDoorOpen.png'
Save-SecretDoor 32 32 20 2 'UI\UISecretDoor.png'

$atlas.Save($atlasPath)
$atlas.Dispose()
