# GenerateParrotVoice.ps1
# Creates the parrot's greeting "Hello Professor Hassan!" as a WAV file.
# "Hassan" is spelled out phonetically (huh-SUN, short vowels) so it is not stretched.
# The parrot sound itself (squawky, nasal) comes from audio filters on the parrot in Unity.

$ErrorActionPreference = 'Stop'

$assets = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$output = Join-Path $assets 'Resources\Birds\Voice'
New-Item -ItemType Directory -Force $output | Out-Null

# Remove the earlier greetings, which are no longer used.
foreach ($old in 'parrot_hello_fatima', 'parrot_hello_aleeza', 'parrot_hello_hassan') {
    foreach ($ext in '.wav', '.wav.meta') {
        $f = Join-Path $output ($old + $ext)
        if (Test-Path $f) { Remove-Item $f }
    }
}

$voice = New-Object -ComObject SAPI.SpVoice
foreach ($candidate in $voice.GetVoices()) {
    if ($candidate.GetDescription() -match '(?i)zira|female') { $voice.Voice = $candidate; break }
}
Write-Output "Voice: $($voice.Voice.GetDescription())"

$SpeakIsXml = 8
$path = Join-Path $output 'parrot_hello_professor_hassan.wav'
$stream = New-Object -ComObject SAPI.SpFileStream
$stream.Format.Type = 22          # 22.05 kHz, 16-bit, mono
$stream.Open($path, 3, $false)
try {
    $voice.AudioOutputStream = $stream
    # "Hassan": h + short "uh" + s + stressed short "uh" + n
    $xml = "<rate absspeed='1'>Hello! Professor <pron sym='h ah s ah 1 n'/>!</rate>"
    [void]$voice.Speak($xml, $SpeakIsXml)
}
finally {
    $stream.Close()
}
Write-Output ("parrot_hello_professor_hassan.wav  {0} bytes" -f (Get-Item $path).Length)
