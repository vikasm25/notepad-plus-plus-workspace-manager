@echo off
setlocal
set "ROOT=%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework 4.x compiler was not found.
  exit /b 1
)
if not exist "%ROOT%\release\Workspace.exe" (
  echo Building the bundled workspace launcher...
  call "%ROOT%\scripts\build-release.cmd"
  if errorlevel 1 exit /b %errorlevel%
)
if not exist "%ROOT%\release\Workspace.exe" (
  echo Workspace.exe was not created.
  exit /b 1
)
if not exist "%ROOT%\assets\NotepadPlusPlus.ico" (
  echo The Notepad++ icon asset was not found.
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%ROOT%\assets\NotepadPlusPlus.ico" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /resource:"%ROOT%\release\Workspace.exe",Workspace.exe /out:"%ROOT%\release\NotepadPlusPlusWorkspaceInstaller-1.0.1.exe" "%ROOT%\src\Installer.cs"
if errorlevel 1 exit /b %errorlevel%
echo Built %ROOT%\release\NotepadPlusPlusWorkspaceInstaller-1.0.1.exe
