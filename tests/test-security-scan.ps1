$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$allowedHex = @(
    '00112233445566778899aabbccddeeff',
    '0123456789abcdef0123456789abcdef',
    'ffffffffffffffffffffffffffffffff'
)
$textExtensions = @('.md','.json','.ps1','.cmd','.cs','.yml','.yaml','.txt','.svg')
$public = Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object {
    $_.FullName -notmatch '\\\.git\\|\\\.scratch\\|\\dist\\|\\bin\\|\\obj\\' -and
    $_.Extension -in $textExtensions
}

foreach ($file in $public) {
    $text = [IO.File]::ReadAllText($file.FullName)
    if ($text -match '(?i)[A-Z]:\\Users\\[^\\\s\r\n]+' -or $text -match '(?i)[A-Z]:/Users/[^/\s\r\n]+') {
        throw "personal user path found in $($file.FullName)"
    }
    if ($text -match 'ghp_[A-Za-z0-9]+|github_pat_[A-Za-z0-9_]+|AKIA[0-9A-Z]{16}|-----BEGIN (RSA |OPENSSH |EC )?PRIVATE KEY-----') {
        throw "credential-shaped secret found in $($file.FullName)"
    }
    foreach ($match in [regex]::Matches($text, '(?i)\b[0-9a-f]{32}\b')) {
        $value = $match.Value.ToLowerInvariant()
        if ($allowedHex -notcontains $value) { throw "unexpected 32-hex token-shaped value in $($file.FullName)" }
    }
}

$docFiles = $public | Where-Object { $_.FullName -notmatch '\\tests\\' -and $_.Extension -in '.md','.yml','.yaml' }
foreach ($file in $docFiles) {
    $text = [IO.File]::ReadAllText($file.FullName)
    foreach ($match in [regex]::Matches($text, '\b(?:\d{1,3}\.){3}\d{1,3}\b')) {
        $ip = $match.Value
        if ($ip -ne '127.0.0.1' -and $ip -notmatch '^192\.0\.2\.') {
            throw "non-placeholder IPv4 address $ip found in $($file.FullName)"
        }
    }
}
$sensitiveSources = @(
    'src\XiaomiCloudProtocol.cs',
    'src\XiaomiCloudTransport.cs',
    'src\XiaomiQrLogin.cs',
    'src\XiaomiCloudDirectory.cs',
    'src\XiaomiImportModels.cs',
    'src\XiaomiImportService.cs',
    'src\XiaomiImportForm.cs'
)
foreach ($relative in $sensitiveSources) {
    $path = Join-Path $root $relative
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "missing sensitive cloud source: $relative" }
    $text = [IO.File]::ReadAllText($path)
    if ($text -match 'AppLog\.|\bConsole\.Write|\bDebug\.Write|\bTrace\.Write') {
        throw "cloud import source must not write logs directly: $relative"
    }
}
Write-Host '[PASS] repository text privacy and secret-shape scan'
exit 0
