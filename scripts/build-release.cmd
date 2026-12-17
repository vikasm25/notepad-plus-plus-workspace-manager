@echo off
setlocal
set "ROOT=%~dp0.."
set "SOURCE=%ROOT%\src\Workspace.cs"
set "ICON=%ROOT%\assets\NotepadPlusPlus.ico"
set "OUTDIR=%ROOT%\release"
set "OUTPUT=%OUTDIR%\Workspace.exe"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
if not exist "%CSC%" (
  echo The .NET Framework 4.x compiler was not found.
  exit /b 1
)
if not exist "%ICON%" (
  echo The Notepad++ icon asset was not found: %ICON%
  exit /b 1
)
if not exist "%OUTDIR%" mkdir "%OUTDIR%"
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%ICON%" /reference:System.Core.dll /reference:System.Xml.Linq.dll /reference:System.Windows.Forms.dll /out:"%OUTPUT%" "%SOURCE%"
if errorlevel 1 exit /b %errorlevel%
echo Built %OUTPUT% with the Notepad++ icon.