[CmdletBinding()]
param(
    [string]$SourceExe
)

$ErrorActionPreference = 'Stop'
$explicitSource = $PSBoundParameters.ContainsKey('SourceExe') -and ![string]::IsNullOrWhiteSpace($SourceExe)
$repoRoot = Split-Path -Parent $PSScriptRoot
$runtime = Join-Path $env:LOCALAPPDATA 'Notepad++ Workspaces'
$exe = Join-Path $runtime 'Workspace.exe'

if (Get-Process -Name 'Workspace' -ErrorAction SilentlyContinue) {
    throw 'Close any Workspace.exe window and run installation again.'
}

if ($explicitSource) {
    if (!(Test-Path -LiteralPath $SourceExe -PathType Leaf)) {
        throw "The supplied executable was not found: $SourceExe"
    }
    $source = (Resolve-Path -LiteralPath $SourceExe).Path
} else {
    $source = Join-Path $repoRoot 'release\Workspace.exe'
    if (!(Test-Path -LiteralPath $source -PathType Leaf)) {
        $builder = Join-Path $PSScriptRoot 'build-release.cmd'
        Write-Host 'No release executable found; building Workspace.exe from source...'
        & $builder
        if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
    }
    if (!(Test-Path -LiteralPath $source -PathType Leaf)) {
        throw "Workspace.exe was not built at $source"
    }
    $source = (Resolve-Path -LiteralPath $source).Path
}

if ([IO.Path]::GetFullPath($source) -ne [IO.Path]::GetFullPath($exe)) {
    New-Item -ItemType Directory -Path $runtime -Force | Out-Null
    Copy-Item -LiteralPath $source -Destination $exe -Force
}
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) {
    throw "Workspace.exe was not installed at $exe"
}

$items = @(
    @{ Key = 'Directory\shell\NotepadPlusPlusWorkspace'; Argument = '%1\.' },
    @{ Key = 'Directory\Background\shell\NotepadPlusPlusWorkspace'; Argument = '%V\.' }
)
foreach ($item in $items) {
    $keyPath = 'Software\Classes\' + $item.Key
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($keyPath)
    $key.SetValue('', 'Open with Notepad++')
    $key.SetValue('Icon', ('"{0}",0' -f $exe))
    if ($item.Key -like 'Directory\shell\*') { $key.SetValue('MultiSelectModel', 'Single') }
    $key.Close()

    $command = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($keyPath + '\command')
    $command.SetValue('', ('"{0}" "{1}"' -f $exe, $item.Argument))
    $command.Close()
}

if (-not ('WorkspaceManagerShellRefresh_External' -as [type])) {
    Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class WorkspaceManagerShellRefresh_External { [DllImport("shell32.dll")] public static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2); }'
}
[WorkspaceManagerShellRefresh_External]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
Write-Host 'Installed Workspace.exe and registered the current-user File Explorer entries.'
Write-Host 'Menu text: Open with Notepad++'
Write-Host "Launcher: $exe"
Write-Host "Profiles are kept under: $(Join-Path $runtime 'Profiles')"