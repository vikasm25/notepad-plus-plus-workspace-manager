@echo off
setlocal
set "SCRIPT=%~dp0install.ps1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%" %*
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" (
  echo.
  echo Installation failed. Read the error above.
  pause
  exit /b %RESULT%
)
echo.
echo Installation complete. Right-click a project folder to open it in Notepad++.
pause
exit /b 0