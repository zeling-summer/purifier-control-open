$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root '净控.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'build for package test failed' }
}
$program = Get-Content -Raw -LiteralPath (Join-Path $root 'src\Program.cs')
$versionMatch = [regex]::Match($program, 'public\s+const\s+string\s+Version\s*=\s*"([^"]+)"')
if (-not $versionMatch.Success) { throw 'version not found' }
$version = $versionMatch.Groups[1].Value
$tempDist = Join-Path $env:TEMP ('PurifierControlOpenPackageTest-' + [Guid]::NewGuid().ToString('N'))
try {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'package-release.ps1') -Version $version -OutputDir $tempDist
    if ($LASTEXITCODE -ne 0) { throw 'package-release failed' }
    $zipPath = Join-Path $tempDist ("purifier-control-open-$version-win.zip")
    if (-not (Test-Path -LiteralPath $zipPath -PathType Leaf)) { throw 'release ZIP missing' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $entries = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\', '/') })
        foreach ($required in @('净控.exe', 'icons/purifier-control-open.ico', 'install.ps1', 'install.cmd', 'uninstall.ps1', 'uninstall.cmd', 'README.md', 'LICENSE', 'config.example.json', 'docs/quick-start.md', 'docs/supported-devices.md', 'docs/troubleshooting.md', 'docs/getting-token.md', 'docs/connection-guide.md', 'docs/privacy.md', 'docs/THIRD_PARTY_NOTICES.md', 'docs/images/main-window.png', 'docs/images/xiaomi-import-qr.png', 'docs/images/xiaomi-import-devices.png', 'docs/images/manual-connection.png', 'docs/images/connection-wizard.png', 'docs/images/connection-wizard-error.png', 'docs/images/connection-guide.png', 'docs/images/settings-connection.png', 'docs/images/settings-advanced.png')) {
            if ($entries -notcontains $required) { throw "release ZIP missing $required" }
        }
        foreach ($entry in $entries) {
            if ($entry -match '^README\.[A-Za-z-]+\.md$') { throw "release ZIP contains an English README: $entry" }
            if ($entry -match '^(docs/agents/|src/|tests/|\.scratch/)|(^|/)config\.json$|(^|/)credentials\.dat$|\.log$|\.cs$|\.pdb$') { throw "release ZIP contains forbidden entry: $entry" }
            if ($entry -match '\.exe$' -and $entry -ne '净控.exe') { throw "release ZIP contains extra exe: $entry" }
        }
        foreach ($zipEntry in $archive.Entries) {
            if ($zipEntry.Length -eq 0 -or $zipEntry.FullName -match '\.(exe|ico|png|jpg)$') { continue }
            $reader = New-Object IO.StreamReader($zipEntry.Open(), [Text.Encoding]::UTF8)
            try { $content = $reader.ReadToEnd() } finally { $reader.Dispose() }
            if ($content -match '(?i)[A-Z]:\\Users\\[^\\\s\r\n]+' -or $content -match '(?i)[A-Z]:/Users/[^/\s\r\n]+') { throw "release ZIP text contains a personal path: $($zipEntry.FullName)" }
            if ($content -match 'ghp_[A-Za-z0-9]+|github_pat_[A-Za-z0-9_]+|AKIA[0-9A-Z]{16}|-----BEGIN (RSA |OPENSSH |EC )?PRIVATE KEY-----') { throw "release ZIP text contains a secret-shaped value: $($zipEntry.FullName)" }
            if ($content -match '(?i)\b[0-9a-f]{32}\b') { throw "release ZIP text contains a token-shaped value: $($zipEntry.FullName)" }
            foreach ($ipMatch in [regex]::Matches($content, '\b(?:\d{1,3}\.){3}\d{1,3}\b')) {
                if ($ipMatch.Value -ne '127.0.0.1' -and $ipMatch.Value -notmatch '^192\.0\.2\.') { throw "release ZIP text contains non-placeholder IPv4 $($ipMatch.Value): $($zipEntry.FullName)" }
            }
        }
        Write-Host ('[PASS] release ZIP contents: ' + $entries.Count + ' entries, no source/tests/private docs/user data')
    } finally { $archive.Dispose() }
} finally {
    $tempRoot = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\') + '\'
    $full = [IO.Path]::GetFullPath($tempDist)
    if ($full.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $full).StartsWith('PurifierControlOpenPackageTest-')) {
        try { [IO.Directory]::Delete($full, $true) } catch { }
    }
}
