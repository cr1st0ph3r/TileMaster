# Generates the short fanfare heard when the player reaches a new age: a rising arpeggio of C major that ends in its chord.
$ErrorActionPreference = 'Stop'
$rate = 22050
$samples = New-Object 'double[]' ([int]($rate * 2.2))

function Add-Note([double]$start, [double]$frequency, [double]$length, [double]$volume) {
    $first = [int]($start * $rate)
    $count = [int]($length * $rate)
    $step = 2 * [Math]::PI * $frequency / $rate
    for ($i = 0; $i -lt $count -and $first + $i -lt $samples.Length; $i++) {
        $t = $i / $rate
        # A quick attack, then it dies out like a bell
        $envelope = [Math]::Min(1, $t / 0.008) * [Math]::Exp(-4 * $t / $length) * [Math]::Min(1, ($count - $i) / 500)
        $wave = [Math]::Sin($step * $i) + 0.35 * [Math]::Sin(2 * $step * $i) + 0.15 * [Math]::Sin(3 * $step * $i)
        $samples[$first + $i] += $volume * $envelope * $wave
    }
}

Add-Note 0.00 523.25 0.6 0.5
Add-Note 0.14 659.25 0.6 0.5
Add-Note 0.28 783.99 0.6 0.5
foreach ($frequency in 523.25, 659.25, 783.99, 1046.50) { Add-Note 0.42 $frequency 1.7 0.4 }

$peak = 0.0
foreach ($sample in $samples) { $peak = [Math]::Max($peak, [Math]::Abs($sample)) }

$path = Join-Path $PSScriptRoot '..\TileMaster\Content\Audio\age_reached.wav'
$writer = New-Object System.IO.BinaryWriter([System.IO.File]::Create($path))
try {
    $bytes = $samples.Length * 2
    $writer.Write([Text.Encoding]::ASCII.GetBytes('RIFF')); $writer.Write([int](36 + $bytes))
    $writer.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt ')); $writer.Write([int]16)
    $writer.Write([int16]1); $writer.Write([int16]1)                 # PCM, mono
    $writer.Write([int]$rate); $writer.Write([int]($rate * 2))
    $writer.Write([int16]2); $writer.Write([int16]16)
    $writer.Write([Text.Encoding]::ASCII.GetBytes('data')); $writer.Write([int]$bytes)
    foreach ($sample in $samples) { $writer.Write([int16][Math]::Round($sample / $peak * 29000)) }
}
finally { $writer.Dispose() }
