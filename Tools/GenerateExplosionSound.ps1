# Generates the sound of a bomb going off: a crack, a deep thump that falls, and the rumble of what comes down.
$ErrorActionPreference = 'Stop'
$rate = 22050
$samples = New-Object 'double[]' ([int]($rate * 1.6))
$random = New-Object System.Random 5

$low = 0.0
$lower = 0.0
$phase = 0.0
for ($i = 0; $i -lt $samples.Length; $i++) {
    $t = $i / $rate
    $noise = $random.NextDouble() * 2 - 1
    # The noise gets duller with time: first a crack, then a rumble
    $cutoff = 0.03 + 0.5 * [Math]::Exp(-14 * $t)
    $low += $cutoff * ($noise - $low)
    $lower += 0.03 * ($noise - $lower)
    $phase += 2 * [Math]::PI * (38 + 90 * [Math]::Exp(-11 * $t)) / $rate
    $attack = [Math]::Min(1, $t / 0.002)
    $value = 1.5 * $low * [Math]::Exp(-6 * $t) + 1.1 * [Math]::Sin($phase) * [Math]::Exp(-5 * $t) + 1.6 * $lower * [Math]::Exp(-2.6 * $t)
    # Pushed over the top, like something too loud, and silent at the end
    $samples[$i] = [Math]::Tanh(1.8 * $value) * $attack * [Math]::Min(1, ($samples.Length - $i) / 3000)
}

$peak = 0.0
foreach ($sample in $samples) { $peak = [Math]::Max($peak, [Math]::Abs($sample)) }

$path = Join-Path $PSScriptRoot '..\TileMaster\Content\Audio\explosion.wav'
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
