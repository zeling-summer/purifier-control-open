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


function ConvertTo-LongPath([string]$path) {
    if ([string]::IsNullOrEmpty($path)) { return $path }
    if (-not ('PurifierTest.LongPath' -as [type])) {
        Add-Type -Namespace 'PurifierTest' -Name 'LongPath' -MemberDefinition '[DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern uint GetLongPathName(string lpszShortPath, System.Text.StringBuilder lpszLongPath, uint cchBuffer);'
    }
    $sb = New-Object System.Text.StringBuilder 1024
    $n = [PurifierTest.LongPath]::GetLongPathName($path, $sb, $sb.Capacity)
    if ($n -gt 0 -and $n -lt $sb.Capacity) { return $sb.ToString(0, [int]$n) }
    return $path
}
