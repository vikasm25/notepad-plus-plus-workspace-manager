$ErrorActionPreference = 'Stop'
$runtime = Join-Path $env:LOCALAPPDATA 'Notepad++ Workspaces'
if (Get-Process -Name 'Workspace' -ErrorAction SilentlyContinue) {
    throw 'Close the running Workspace launcher and run uninstall again.'
}
foreach ($keyPath in @(
    'Software\Classes\Directory\shell\NotepadPlusPlusWorkspace',
    'Software\Classes\Directory\Background\shell\NotepadPlusPlusWorkspace'
)) {
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($keyPath, $false)
}
$exe = Join-Path $runtime 'Workspace.exe'
if (Test-Path -LiteralPath $exe -PathType Leaf) { Remove-Item -LiteralPath $exe -Force }
Write-Host 'Removed the Explorer entries and Workspace.exe.'
Write-Host "Saved profiles were left in place: $(Join-Path $runtime 'Profiles')"