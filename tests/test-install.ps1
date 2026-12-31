$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$sandbox = Join-Path $env:TEMP ('PurifierControlOpenInstallTests-' + [Guid]::NewGuid().ToString('N'))
$source = Join-Path $sandbox 'release'
$installRoot = Join-Path $sandbox 'Programs\PurifierControlOpen'
$userData = Join-Path $sandbox 'UserData\PurifierControlOpen'
$startMenu = Join-Path $sandbox 'StartMenu'
$desktop = Join-Path $sandbox 'Desktop'
$startup = Join-Path $sandbox 'Startup'
$appId = 'PurifierControlOpen.Desktop.1'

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
    [IO.File]::WriteAllText((Join-Path $source '净控开源版.exe'), $exeText, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $source 'README.md'), "test readme $exeText", [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $source 'LICENSE'), 'test license', [Text.UTF8Encoding]::new($false))
}

function Assert-Shortcut([string]$path, [string]$expectedArguments) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "missing shortcut: $path" }
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($path)
    $expectedExe = Join-Path $installRoot '净控开源版.exe'
    $expectedIcon = (Join-Path $installRoot 'icons\purifier-control-open.ico') + ',0'
    if (-not [string]::Equals($link.TargetPath, $expectedExe, [StringComparison]::OrdinalIgnoreCase)) { throw "shortcut target mismatch: $path" }
    if (-not [string]::Equals($link.IconLocation, $expectedIcon, [StringComparison]::OrdinalIgnoreCase)) { throw "shortcut icon mismatch: $path" }
    if ($link.Arguments -ne $expectedArguments) { throw "shortcut arguments mismatch: $path => $($link.Arguments)" }
    $raw = [Text.Encoding]::Unicode.GetString([IO.File]::ReadAllBytes($path))
    if (-not $raw.Contains($appId)) { throw "shortcut identity missing: $path" }
}

try {
    New-Item -ItemType Directory -Path $userData, $startMenu, $desktop, $startup -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $userData 'config.json'), '{"test":true}', [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $userData 'credentials.dat'), 'preserve-me', [Text.UTF8Encoding]::new($false))
    New-StagedRelease 'release-one'

    $common = @('-NoPrompt', '-InstallRoot', $installRoot, '-StartMenuRoot', $startMenu, '-DesktopRoot', $desktop, '-StartupRoot', $startup)
    Invoke-ScriptChecked (Join-Path $source 'install.ps1') ($common + @('-DesktopShortcut', '-Autostart'))

    $installedExe = Join-Path $installRoot '净控开源版.exe'
    if (-not (Test-Path -LiteralPath $installedExe -PathType Leaf)) { throw 'installed exe missing' }
    if ((Get-Content -Raw -LiteralPath $installedExe) -ne 'release-one') { throw 'installed exe content mismatch' }
    if (-not (Test-Path -LiteralPath (Join-Path $installRoot 'uninstall.ps1') -PathType Leaf)) { throw 'installed uninstaller missing' }
    $shortcutName = '净控开源版.lnk'
    Assert-Shortcut (Join-Path $startMenu $shortcutName) ''
    Assert-Shortcut (Join-Path $desktop $shortcutName) ''
    Assert-Shortcut (Join-Path $startup $shortcutName) '-Hidden'
    if (-not (Test-Path -LiteralPath (Join-Path $userData 'credentials.dat') -PathType Leaf)) { throw 'installer touched user data' }

    New-StagedRelease 'release-two'
    Invoke-ScriptChecked (Join-Path $source 'install.ps1') $common
    if ((Get-Content -Raw -LiteralPath $installedExe) -ne 'release-two') { throw 'update did not replace exe' }
    if (-not (Test-Path -LiteralPath (Join-Path $desktop $shortcutName) -PathType Leaf)) { throw 'update removed desktop shortcut' }
    if (-not (Test-Path -LiteralPath (Join-Path $startup $shortcutName) -PathType Leaf)) { throw 'update removed startup shortcut' }
    if ((Get-Content -Raw -LiteralPath (Join-Path $userData 'credentials.dat')) -ne 'preserve-me') { throw 'update touched user data' }

    $uninstallArgs = @('-NoPrompt', '-SandboxRoot', $sandbox, '-InstallRoot', $installRoot, '-UserDataRoot', $userData, '-StartMenuRoot', $startMenu, '-DesktopRoot', $desktop, '-StartupRoot', $startup)
    Invoke-ScriptChecked (Join-Path $installRoot 'uninstall.ps1') $uninstallArgs
    if (Test-Path -LiteralPath $installRoot) { throw 'default uninstall kept program directory' }
    if (Test-Path -LiteralPath (Join-Path $startMenu $shortcutName)) { throw 'default uninstall kept start menu shortcut' }
    if (Test-Path -LiteralPath (Join-Path $desktop $shortcutName)) { throw 'default uninstall kept desktop shortcut' }
    if (Test-Path -LiteralPath (Join-Path $startup $shortcutName)) { throw 'default uninstall kept startup shortcut' }
    if ((Get-Content -Raw -LiteralPath (Join-Path $userData 'credentials.dat')) -ne 'preserve-me') { throw 'default uninstall removed user data' }

    New-StagedRelease 'release-three'
    Invoke-ScriptChecked (Join-Path $source 'install.ps1') $common
    Invoke-ScriptExpectedFailure (Join-Path $installRoot 'uninstall.ps1') ($uninstallArgs + @('-RemoveUserData'))
    if (-not (Test-Path -LiteralPath (Join-Path $userData 'credentials.dat'))) { throw 'remove-user-data without confirmation removed data' }
    if (-not (Test-Path -LiteralPath $installRoot)) { throw 'failed confirmation removed program directory' }
    Invoke-ScriptChecked (Join-Path $installRoot 'uninstall.ps1') ($uninstallArgs + @('-RemoveUserData', '-ConfirmRemoveUserData'))
    if (Test-Path -LiteralPath $userData) { throw 'explicit remove-user-data kept user data directory' }
    if (Test-Path -LiteralPath $installRoot) { throw 'explicit remove-user-data kept program directory' }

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
