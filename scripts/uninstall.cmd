@echo off
setlocal
set "SCRIPT=%~dp0uninstall.ps1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%" %*
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" (
  echo.
  echo Uninstall failed. Read the error above.
  pause
  exit /b %RESULT%
)
echo.
echo Uninstall complete. Saved profiles were kept.
pause
exit /b 0