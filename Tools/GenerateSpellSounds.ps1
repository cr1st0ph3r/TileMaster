# Generates the sounds of the spells, one when each is cast and another when it hits: arcane chimes, fire roars and ice tinkles.
# They are short, because the spells are cast twice per second.
$ErrorActionPreference = 'Stop'
$rate = 22050
$tau = 2 * [Math]::PI

function New-Samples([double]$seconds) { , (New-Object 'double[]' ([int]($rate * $seconds))) }

# A tone that slides from one frequency to another, and dies out like a bell
function Add-Tone([double[]]$samples, [double]$start, [double]$from, [double]$to, [double]$length, [double]$volume, [double]$vibrato = 0) {
    $first = [int]($start * $rate)
    $count = [Math]::Min([int]($length * $rate), $samples.Length - $first)
    $phase = 0.0
    for ($i = 0; $i -lt $count; $i++) {
        $t = $i / $rate
        $frequency = $from * [Math]::Pow($to / $from, $t / $length) * (1 + $vibrato * [Math]::Sin($tau * 28 * $t))
        $phase += $tau * $frequency / $rate
        $envelope = [Math]::Min(1, $t / 0.006) * [Math]::Exp(-4 * $t / $length)
        $samples[$first + $i] += $volume * $envelope * ([Math]::Sin($phase) + 0.25 * [Math]::Sin(2 * $phase))
    }
}

# Noise that swells until $peak and then dies out. The cutoffs, from 0 to 1, are how sharp it is at first and at the end
function Add-Noise([double[]]$samples, [System.Random]$random, [double]$peak, [double]$fade, [double]$sharp, [double]$dull, [double]$volume, [bool]$onlyHigh = $false) {
    $low = 0.0
    for ($i = 0; $i -lt $samples.Length; $i++) {
        $t = $i / $rate
        $noise = $random.NextDouble() * 2 - 1
        $low += ($dull + ($sharp - $dull) * [Math]::Exp(-9 * $t)) * ($noise - $low)
        $envelope = if ($t -lt $peak) { $t / $peak } else { [Math]::Exp(-($t - $peak) / $fade) }
        $value = if ($onlyHigh) { $noise - $low } else { $low }
        $samples[$i] += $volume * $envelope * $value
    }
}

function Save-Sound([double[]]$samples, [string]$name) {
    $top = 0.0
    for ($i = 0; $i -lt $samples.Length; $i++) {
        # Silent at the end, or it clicks
        $samples[$i] *= [Math]::Min(1, ($samples.Length - 1 - $i) / 800)
        $top = [Math]::Max($top, [Math]::Abs($samples[$i]))
    }
    $path = Join-Path $PSScriptRoot "..\TileMaster\Content\Audio\$name.wav"
    $writer = New-Object System.IO.BinaryWriter([System.IO.File]::Create($path))
    try {
        $bytes = $samples.Length * 2
        $writer.Write([Text.Encoding]::ASCII.GetBytes('RIFF')); $writer.Write([int](36 + $bytes))
        $writer.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt ')); $writer.Write([int]16)
        $writer.Write([int16]1); $writer.Write([int16]1)                 # PCM, mono
        $writer.Write([int]$rate); $writer.Write([int]($rate * 2))
        $writer.Write([int16]2); $writer.Write([int16]16)
        $writer.Write([Text.Encoding]::ASCII.GetBytes('data')); $writer.Write([int]$bytes)
        foreach ($sample in $samples) { $writer.Write([int16][Math]::Round($sample / $top * 29000)) }
    }
    finally { $writer.Dispose() }
}

# Arcane: a chime that rises when it is cast, and falls apart when it hits
$samples = New-Samples 0.4
Add-Tone $samples 0.00 440 880 0.35 0.6 0.03
Add-Tone $samples 0.05 660 1320 0.35 0.4 0.03
Save-Sound $samples 'arcane_cast'

$samples = New-Samples 0.4
Add-Tone $samples 0.00 990 220 0.3 0.6 0.05
Add-Tone $samples 0.02 1480 420 0.35 0.35 0.05
Add-Noise $samples (New-Object System.Random 1) 0.003 0.03 0.5 0.1 0.5
Save-Sound $samples 'arcane_hit'

# Fire: a whoosh, and then a thump that crackles
$samples = New-Samples 0.45
Add-Noise $samples (New-Object System.Random 2) 0.07 0.1 0.35 0.05 1.6
Add-Tone $samples 0.00 170 70 0.4 0.35
Save-Sound $samples 'fire_cast'

$samples = New-Samples 0.5
Add-Noise $samples (New-Object System.Random 3) 0.004 0.09 0.5 0.04 1.4
Add-Tone $samples 0.00 150 45 0.35 0.7
$random = New-Object System.Random 4
for ($crackle = 0; $crackle -lt 14; $crackle++) {
    $first = [int]((0.04 + 0.34 * $random.NextDouble()) * $rate)
    $volume = 0.15 + 0.35 * $random.NextDouble()
    for ($i = 0; $i -lt 90; $i++) { $samples[$first + $i] += $volume * [Math]::Exp(-$i / 18) * ($random.NextDouble() * 2 - 1) }
}
Save-Sound $samples 'fire_hit'

# Ice: a cold breath with a glassy ring, and then splinters
$samples = New-Samples 0.4
Add-Noise $samples (New-Object System.Random 5) 0.05 0.07 0.6 0.4 0.4 $true
Add-Tone $samples 0.00 1568 1760 0.35 0.35
Add-Tone $samples 0.04 2349 2637 0.3 0.25
Save-Sound $samples 'ice_cast'

$samples = New-Samples 0.45
Add-Noise $samples (New-Object System.Random 6) 0.002 0.025 0.6 0.4 0.7 $true
$random = New-Object System.Random 7
for ($splinter = 0; $splinter -lt 9; $splinter++) {
    $frequency = 1700 + 2600 * $random.NextDouble()
    Add-Tone $samples (0.028 * $splinter * $random.NextDouble()) $frequency $frequency (0.1 + 0.15 * $random.NextDouble()) (0.15 + 0.2 * $random.NextDouble())
}
Save-Sound $samples 'ice_hit'
