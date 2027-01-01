function Get-ShortcutInspection([string]$path) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "missing shortcut: $path" }
    $dir = Split-Path -Parent $path
    $name = Split-Path -Leaf $path
    $shell = $null; $folder = $null; $item = $null; $link = $null
    try {
        $shell = New-Object -ComObject Shell.Application
        $folder = $shell.Namespace($dir)
        if ($null -eq $folder) { throw "cannot open shortcut folder: $dir" }
        $item = $folder.ParseName($name)
        if ($null -eq $item) { throw "cannot parse shortcut: $path" }
        $link = $item.GetLink
        if ($null -eq $link) { throw "cannot read shortcut: $path" }
        $iconPath = ''
        $iconIndex = $link.GetIconLocation([ref]$iconPath)
        return [pscustomobject]@{
            Path = $link.Path
            Arguments = $link.Arguments
            WorkingDirectory = $link.WorkingDirectory
            Description = $link.Description
            IconPath = $iconPath
            IconIndex = $iconIndex
            AppUserModelId = [string]$item.ExtendedProperty('System.AppUserModel.ID')
            RelaunchIconResource = [string]$item.ExtendedProperty('System.AppUserModel.RelaunchIconResource')
        }
    } finally {
        foreach ($obj in @($link, $item, $folder, $shell)) { if ($null -ne $obj) { try { [Runtime.InteropServices.Marshal]::ReleaseComObject($obj) | Out-Null } catch { } } }
    }
}