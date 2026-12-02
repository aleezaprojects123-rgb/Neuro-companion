# GenerateActivityVoice.ps1
# Creates the flower activity's spoken lines as WAV files, using the same Windows
# voice the Carl backend prefers (first David, George or male voice, normal rate).
# Re-run after editing Assets\Resources\FlowerActivity\voice_lines.json.

$ErrorActionPreference = 'Stop'

$assets = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$root = Join-Path $assets 'Resources\FlowerActivity'
$output = Join-Path $root 'Voice'
$manifest = Get-Content (Join-Path $root 'voice_lines.json') -Raw -Encoding UTF8 | ConvertFrom-Json
New-Item -ItemType Directory -Force $output | Out-Null

$voice = New-Object -ComObject SAPI.SpVoice
$voice.Rate = 0
foreach ($candidate in $voice.GetVoices()) {
    if ($candidate.GetDescription() -match '(?i)david|george|\bmale\b') {
        $voice.Voice = $candidate
        break
    }
}
Write-Output "Voice: $($voice.Voice.GetDescription())"

foreach ($line in $manifest.lines) {
    $path = Join-Path $output "$($line.name).wav"
    $stream = New-Object -ComObject SAPI.SpFileStream
    $stream.Format.Type = 22          # 22.05 kHz, 16-bit, mono
    $stream.Open($path, 3, $false)    # 3 = create for writing
    try {
        $voice.AudioOutputStream = $stream
        # "speak" (optional) is a phonetic version, e.g. "roe... roe..." for "Ro... Ro...".
        $spoken = if ($line.speak) { $line.speak } else { $line.text }
        # "rate" (optional): negative is slower, used for the calm, slow repeats.
        $voice.Rate = if ($null -ne $line.rate) { [int]$line.rate } else { 0 }
        [void]$voice.Speak($spoken)
    }
    finally {
        $stream.Close()
    }
    Write-Output ("{0}.wav  {1} bytes" -f $line.name, (Get-Item $path).Length)
}
