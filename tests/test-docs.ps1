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
$privacyText = [IO.File]::ReadAllText((Join-Path $root 'docs\privacy.md'))
$guideText = [IO.File]::ReadAllText((Join-Path $root 'docs\connection-guide.md'))
$noticesPath = Join-Path $root 'docs\THIRD_PARTY_NOTICES.md'
$adrPath = Join-Path $root 'docs\adr\0001-one-time-xiaomi-account-import.md'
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
if (-not $readmeText.Contains('扫码连接净化器') -or -not $readmeText.Contains('使用设备令牌手动连接') -or -not $readmeText.Contains('账号会话') -or -not $readmeText.Contains('不提供云端控制')) { throw 'README 缺少扫码优先连接边界说明。' }
if (-not $gettingToken.Contains('首选：默认使用米家账号扫码连接')) { throw '获取令牌指南缺少默认扫码连接首选路径。' }
if (-not $guideText.Contains('默认方式：米家账号扫码连接') -or -not $guideText.Contains('次要方式：使用设备令牌手动连接')) { throw '连接指南缺少扫码默认与手动次要两种路径。' }
foreach ($needle in @('account.xiaomi.com', 'sts.api.mijia.tech', 'core.api.mijia.tech', '只在', '不保存', '不提供云端控制')) {
    if (-not $privacyText.Contains($needle)) { throw "隐私说明缺少扫码导入边界：$needle" }
}
foreach ($forbidden in @('不提供在线账号登录或二维码授权界面', '没有二维码登录', '不提供从账号提取令牌', '不登录或保存小米账号', '本项目不登录账号，也不自动提取')) {
    if ($publicText.Contains($forbidden)) { throw "公开文档仍包含与内置扫码导入冲突的表述：$forbidden" }
}
if (-not (Test-Path -LiteralPath $noticesPath -PathType Leaf)) { throw '缺少 docs\THIRD_PARTY_NOTICES.md。' }
$noticesText = [IO.File]::ReadAllText($noticesPath)
if (-not $noticesText.Contains('Mijia Desktop') -or -not $noticesText.Contains('Xiaomi Cloud Tokens Extractor') -or -not $noticesText.Contains('MIT License')) { throw '第三方声明缺少 MIT 参考项目说明。' }
if (-not (Test-Path -LiteralPath $adrPath -PathType Leaf)) { throw '缺少扫码导入 ADR。' }
$adrText = [IO.File]::ReadAllText($adrPath)
if (-not $adrText.Contains('一次性米家账号扫码导入') -or -not $adrText.Contains('不提供云端控制')) { throw 'ADR 缺少一次性扫码导入决策。' }
$adr2Path = Join-Path $root 'docs\adr\0002-scan-first-connection.md'
if (-not (Test-Path -LiteralPath $adr2Path -PathType Leaf)) { throw '缺少扫码优先连接 ADR。' }
$adr2Text = [IO.File]::ReadAllText($adr2Path)
if (-not $adr2Text.Contains('扫码优先、令牌手动') -or -not $adr2Text.Contains('默认扫码模式')) { throw 'ADR 0002 缺少扫码优先决策。' }
Write-Host '[PASS] documentation links, example config, token guide steps and privacy scan'
exit 0
