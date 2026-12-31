$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$docs = @(Get-ChildItem -LiteralPath $root -Filter '*.md' -File -Recurse | Where-Object { $_.FullName -notmatch '\\\.git\\|\\\.scratch\\' })
$broken = @()
foreach ($file in $docs) {
    $text = [IO.File]::ReadAllText($file.FullName)
    $matches = [regex]::Matches($text, '!?\[[^\]]*\]\(([^)]+)\)')
    foreach ($m in $matches) {
        $target = $m.Groups[1].Value.Trim()
        if ($target -match '^(https?://|mailto:|#)') { continue }
        $target = ($target -split '#')[0]
        if ([string]::IsNullOrWhiteSpace($target)) { continue }
        $candidate = [IO.Path]::GetFullPath((Join-Path $file.DirectoryName $target))
        if (-not (Test-Path -LiteralPath $candidate)) { $broken += "$($file.Name) -> $target" }
    }
}
if ($broken.Count -gt 0) { throw ("本地 Markdown 链接失效：" + ($broken -join '; ')) }

$example = Get-Content -Raw -LiteralPath (Join-Path $root 'config.example.json') | ConvertFrom-Json
if ($null -eq $example) { throw 'config.example.json 为空或无效。' }
$rawExample = Get-Content -Raw -LiteralPath (Join-Path $root 'config.example.json')
if ($rawExample -match '(?i)"token"\s*:|"device"\s*:\s*\{|"ip"\s*:') { throw 'config.example.json 不应包含连接信息。' }

$publicText = ($docs | ForEach-Object { [IO.File]::ReadAllText($_.FullName) }) -join "`n"
if ($publicText -match '[A-Za-z]:\\Users\\' -or $publicText -match '/Users/') { throw '公开文档包含本机用户目录。' }
Write-Host '[PASS] documentation links, example config and privacy scan'
exit 0
