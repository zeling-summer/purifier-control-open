$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'ShortcutTestHelpers.ps1')
$sandbox = Join-Path $env:TEMP ('PurifierControlOpenInstallTests-' + [Guid]::NewGuid().ToString('N') + '-中文')
$source = Join-Path $sandbox '中文发布包'
$installRoot = Join-Path $sandbox 'Programs\PurifierControlOpen'
$userData = Join-Path $sandbox 'UserData\PurifierControlOpen'
$startMenu = Join-Path $sandbox 'StartMenu'
$desktop = Join-Path $sandbox 'Desktop'
$startup = Join-Path $sandbox 'Startup'
$appId = 'PurifierControlOpen.Desktop.1'
$appName = '净控'

function Invoke-ScriptChecked([string]$script, [string[]]$arguments) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $script @arguments
    if ($LASTEXITCODE -ne 0) { throw "script failed ($LASTEXITCODE): $script" }
}

function Invoke-ScriptExpectedFailure([string]$script, [string[]]$arguments) {
    $oldEap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $script @arguments 2>$null | Out-Null; $code = $LASTEXITCODE }
    finally { $ErrorActionPreference = $oldEap }
    if ($code -eq 0) { throw "script unexpectedly succeeded: $script" }
}
function New-StagedRelease([string]$exeText) {
    New-Item -ItemType Directory -Path (Join-Path $source 'icons') -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $root 'install.ps1') -Destination (Join-Path $source 'install.ps1') -Force
    Copy-Item -LiteralPath (Join-Path $root 'install.cmd') -Destination (Join-Path $source 'install.cmd') -Force
    Copy-Item -LiteralPath (Join-Path $root 'uninstall.ps1') -Destination (Join-Path $source 'uninstall.ps1') -Force
    Copy-Item -LiteralPath (Join-Path $root 'uninstall.cmd') -Destination (Join-Path $source 'uninstall.cmd') -Force
    Copy-Item -LiteralPath (Join-Path $root 'icons\purifier-control-open.ico') -Destination (Join-Path $source 'icons\purifier-control-open.ico') -Force
    [IO.File]::WriteAllText((Join-Path $source '净控.exe'), $exeText, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $source 'README.md'), "test readme $exeText", [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $source 'LICENSE'), 'test license', [Text.UTF8Encoding]::new($false))
    $sourceDocs = Join-Path $source 'docs'
    $sourceImages = Join-Path $source 'docs\images'
    New-Item -ItemType Directory -Path $sourceImages -Force | Out-Null
    foreach ($doc in @('connection-guide.md', 'getting-token.md', 'privacy.md', 'quick-start.md', 'supported-devices.md', 'troubleshooting.md', 'THIRD_PARTY_NOTICES.md')) {
        Copy-Item -LiteralPath (Join-Path $root ('docs\' + $doc)) -Destination (Join-Path $sourceDocs $doc) -Force
    }
    Copy-Item -Path (Join-Path $root 'docs\images\*.png') -Destination $sourceImages -Force
}

function New-ForeignShortcut([string]$destination) {
    $asciiDir = Join-Path $env:TEMP ('PurifierForeignLink-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $asciiDir -Force | Out-Null
    try {
        $tmp = Join-Path $asciiDir 'foreign.lnk'
        $wsh = New-Object -ComObject WScript.Shell
        $link = $wsh.CreateShortcut($tmp)
        $link.TargetPath = Join-Path $env:SystemRoot 'System32\notepad.exe'
        $link.Save()
        New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
        Copy-Item -LiteralPath $tmp -Destination $destination -Force
    } finally {
        Remove-Item -LiteralPath $asciiDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Assert-Shortcut([string]$path, [string]$expectedArguments, [string]$expectedDescription) {
    $info = Get-ShortcutInspection $path
    # GitHub runner 的 TEMP 是 8.3 短路径（RUNNER~1），Shell 链接会还原成长路径，比较前统一。
    $installRootLong = ConvertTo-LongPath $installRoot
    $expectedExe = Join-Path $installRootLong '净控.exe'
    $expectedIconPath = Join-Path $installRootLong 'icons\purifier-control-open.ico'
    if (-not [string]::Equals($info.Path, $expectedExe, [StringComparison]::OrdinalIgnoreCase)) { throw "shortcut target mismatch: $path => $($info.Path)" }
    if (-not [string]::Equals($info.IconPath, $expectedIconPath, [StringComparison]::OrdinalIgnoreCase) -or $info.IconIndex -ne 0) { throw "shortcut icon mismatch: $path => $($info.IconPath),$($info.IconIndex)" }
    if ($info.Arguments -ne $expectedArguments) { throw "shortcut arguments mismatch: $path => $($info.Arguments)" }
    if (-not [string]::Equals($info.WorkingDirectory, $installRootLong, [StringComparison]::OrdinalIgnoreCase)) { throw "shortcut working directory mismatch: $path => $($info.WorkingDirectory)" }
    if ($info.Description -ne $expectedDescription) { throw "shortcut description mismatch: $path => $($info.Description)" }
    if (-not [string]::Equals($info.AppUserModelId, $appId, [StringComparison]::Ordinal)) { throw "shortcut identity mismatch: $path => $($info.AppUserModelId)" }
    $expectedRelaunchIcon = $expectedIconPath + ',0'
    if (-not [string]::Equals($info.RelaunchIconResource, $expectedRelaunchIcon, [StringComparison]::OrdinalIgnoreCase)) { throw "shortcut relaunch icon mismatch: $path => $($info.RelaunchIconResource)" }
}

function Assert-NoShortcutResidue([string[]]$directories) {
    foreach ($dir in $directories) {
        foreach ($pattern in @('*.tmp.lnk', '*.bak')) {
            $residue = @(Get-ChildItem -LiteralPath $dir -Filter $pattern -Force -ErrorAction SilentlyContinue)
            if ($residue.Count -gt 0) { throw "shortcut operation left temporary files in $dir : $($residue[0].Name)" }
        }
    }
}
function Assert-NoWScriptShortcutUse([string]$relativePath) {
    $path = Join-Path $root $relativePath
    $text = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
    if ($text -match 'WScript\.Shell') { throw "shortcut code still depends on WScript.Shell: $relativePath" }
}

try {
    New-Item -ItemType Directory -Path $userData, $startMenu, $desktop, $startup -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $userData 'config.json'), '{"test":true}', [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $userData 'credentials.dat'), 'preserve-me', [Text.UTF8Encoding]::new($false))
    New-StagedRelease 'release-one'

    $common = @('-NoPrompt', '-InstallRoot', $installRoot, '-StartMenuRoot', $startMenu, '-DesktopRoot', $desktop, '-StartupRoot', $startup)
    Invoke-ScriptChecked (Join-Path $source 'install.ps1') ($common + @('-DesktopShortcut', '-Autostart'))

    $installedExe = Join-Path $installRoot '净控.exe'
    if (-not (Test-Path -LiteralPath $installedExe -PathType Leaf)) { throw 'installed exe missing' }
    if ((Get-Content -Raw -LiteralPath $installedExe) -ne 'release-one') { throw 'installed exe content mismatch' }
    if (-not (Test-Path -LiteralPath (Join-Path $installRoot 'uninstall.ps1') -PathType Leaf)) { throw 'installed uninstaller missing' }
    foreach ($doc in @('docs\getting-token.md', 'docs\connection-guide.md', 'docs\THIRD_PARTY_NOTICES.md', 'docs\images\connection-guide.png', 'docs\images\xiaomi-import-qr.png', 'docs\images\xiaomi-import-devices.png', 'docs\images\manual-connection.png')) {
        if (-not (Test-Path -LiteralPath (Join-Path $installRoot $doc) -PathType Leaf)) { throw "installed docs missing: $doc" }
    }
    $shortcutName = '净控.lnk'
    Assert-NoWScriptShortcutUse 'install.ps1'
    Assert-NoWScriptShortcutUse 'src\AppForms.cs'
    Assert-Shortcut (Join-Path $startMenu $shortcutName) '' $appName
    Assert-Shortcut (Join-Path $desktop $shortcutName) '' $appName
    Assert-Shortcut (Join-Path $startup $shortcutName) '-Hidden' ($appName + ' 开机自启')
    if (-not (Test-Path -LiteralPath (Join-Path $userData 'credentials.dat') -PathType Leaf)) { throw 'installer touched user data' }
    Assert-NoShortcutResidue @($startMenu, $desktop, $startup)

    New-StagedRelease 'release-two'
    Invoke-ScriptChecked (Join-Path $source 'install.ps1') $common
    if ((Get-Content -Raw -LiteralPath $installedExe) -ne 'release-two') { throw 'update did not replace exe' }
    if (-not (Test-Path -LiteralPath (Join-Path $desktop $shortcutName) -PathType Leaf)) { throw 'update removed desktop shortcut' }
    if (-not (Test-Path -LiteralPath (Join-Path $startup $shortcutName) -PathType Leaf)) { throw 'update removed startup shortcut' }
    Assert-Shortcut (Join-Path $startMenu $shortcutName) '' $appName
    Assert-NoShortcutResidue @($startMenu, $desktop, $startup)
    if ((Get-Content -Raw -LiteralPath (Join-Path $userData 'credentials.dat')) -ne 'preserve-me') { throw 'update touched user data' }

    $uninstallArgs = @('-NoPrompt', '-SandboxRoot', $sandbox, '-InstallRoot', $installRoot, '-UserDataRoot', $userData, '-StartMenuRoot', $startMenu, '-DesktopRoot', $desktop, '-StartupRoot', $startup)
    Invoke-ScriptChecked (Join-Path $installRoot 'uninstall.ps1') $uninstallArgs
    if (Test-Path -LiteralPath $installRoot) { throw 'default uninstall kept program directory' }
    if (Test-Path -LiteralPath (Join-Path $startMenu $shortcutName)) { throw 'default uninstall kept start menu shortcut' }
    if (Test-Path -LiteralPath (Join-Path $desktop $shortcutName)) { throw 'default uninstall kept desktop shortcut' }
    if (Test-Path -LiteralPath (Join-Path $startup $shortcutName)) { throw 'default uninstall kept startup shortcut' }
    if ((Get-Content -Raw -LiteralPath (Join-Path $userData 'credentials.dat')) -ne 'preserve-me') { throw 'default uninstall removed user data' }

    # 同名但不属于本程序的 净控.lnk（例如作者私有版）不得被覆盖或删除。
    $foreignShortcut = Join-Path $startMenu $shortcutName
    New-ForeignShortcut $foreignShortcut
    New-StagedRelease 'release-three'
    Invoke-ScriptChecked (Join-Path $source 'install.ps1') $common
    $foreignInfo = Get-ShortcutInspection $foreignShortcut
    if (-not $foreignInfo.Path.EndsWith('notepad.exe', [StringComparison]::OrdinalIgnoreCase)) { throw 'installer overwrote a foreign 净控.lnk' }
    Invoke-ScriptExpectedFailure (Join-Path $installRoot 'uninstall.ps1') ($uninstallArgs + @('-RemoveUserData'))
    if (-not (Test-Path -LiteralPath (Join-Path $userData 'credentials.dat'))) { throw 'remove-user-data without confirmation removed data' }
    if (-not (Test-Path -LiteralPath $installRoot)) { throw 'failed confirmation removed program directory' }
    Invoke-ScriptChecked (Join-Path $installRoot 'uninstall.ps1') ($uninstallArgs + @('-RemoveUserData', '-ConfirmRemoveUserData'))
    if (Test-Path -LiteralPath $userData) { throw 'explicit remove-user-data kept user data directory' }
    if (Test-Path -LiteralPath $installRoot) { throw 'explicit remove-user-data kept program directory' }
    if (-not (Test-Path -LiteralPath $foreignShortcut -PathType Leaf)) { throw 'uninstall removed a foreign 净控.lnk' }
    if (-not (Get-ShortcutInspection $foreignShortcut).Path.EndsWith('notepad.exe', [StringComparison]::OrdinalIgnoreCase)) { throw 'uninstall changed a foreign 净控.lnk' }

    $uninstallScript = Join-Path $source 'uninstall.ps1'
    $badRoot = [IO.Path]::GetPathRoot($sandbox)
    Invoke-ScriptExpectedFailure $uninstallScript @('-NoPrompt', '-SandboxRoot', $sandbox, '-InstallRoot', $badRoot, '-UserDataRoot', $userData, '-StartMenuRoot', $startMenu, '-DesktopRoot', $desktop, '-StartupRoot', $startup)
    $outside = Join-Path $env:TEMP ('OtherApp-' + [Guid]::NewGuid().ToString('N') + '\PurifierControlOpen')
    Invoke-ScriptExpectedFailure $uninstallScript @('-NoPrompt', '-SandboxRoot', $sandbox, '-InstallRoot', $outside, '-UserDataRoot', $userData, '-StartMenuRoot', $startMenu, '-DesktopRoot', $desktop, '-StartupRoot', $startup)
    $traversal = Join-Path $sandbox 'Programs\..\PurifierControlOpen'
    Invoke-ScriptExpectedFailure $uninstallScript @('-NoPrompt', '-SandboxRoot', $sandbox, '-InstallRoot', $traversal, '-UserDataRoot', $userData, '-StartMenuRoot', $startMenu, '-DesktopRoot', $desktop, '-StartupRoot', $startup)

    Write-Host '[PASS] install, update, uninstall, confirmation, sandbox confinement and unsafe-root checks'
    exit 0
} finally {
    $tempRoot = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\') + '\'
    $sandboxFull = [IO.Path]::GetFullPath($sandbox)
    if ($sandboxFull.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $sandboxFull).StartsWith('PurifierControlOpenInstallTests-')) {
        try { [IO.Directory]::Delete($sandboxFull, $true) } catch { }
    }
}
