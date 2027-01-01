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

$gettingToken = [IO.File]::ReadAllText((Join-Path $root 'docs\getting-token.md'))
$readmeText = [IO.File]::ReadAllText((Join-Path $root 'README.md'))
if (-not $readmeText.Contains('## 免责声明') -or -not $readmeText.Contains('没有隶属、合作、授权或背书关系')) { throw 'README 缺少免责声明。' }
if (-not $gettingToken.Contains('**免责声明**') -or -not $gettingToken.Contains('没有隶属、合作、授权或背书关系')) { throw '获取令牌指南缺少免责声明。' }
foreach ($needle in @(
    'https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest',
    '输入 `q`',
    'http://127.0.0.1:31415',
    '输入 `cn`',
    'TOKEN:',
    '2FA',
    '打开官方下载页')) {
    if (-not $gettingToken.Contains($needle)) { throw "获取令牌指南缺少关键步骤：$needle" }
}
if ($publicText.Contains('净控开源版') -or $publicText.Contains('原程序')) { throw '公开文档仍包含旧名称「净控开源版」或「原程序」。' }
if (-not $readmeText.Contains('## 更新')) { throw 'README 缺少「更新」小节。' }
if ($readmeText.Contains('净控开源版.exe')) { throw 'README 仍指向旧 exe 名。' }
if (-not $publicText.Contains('检查更新') -or -not $publicText.Contains('releases/latest')) { throw '公开文档缺少检查更新联网说明。' }
if ($rawExample.IndexOf('"autoCheck"', [StringComparison]::Ordinal) -lt 0) { throw 'config.example.json 缺少 update.autoCheck。' }
Write-Host '[PASS] documentation links, example config, token guide steps and privacy scan'
exit 0
