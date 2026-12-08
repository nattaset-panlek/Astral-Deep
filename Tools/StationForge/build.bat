@echo off
setlocal
cd /d "%~dp0"
if not exist node_modules (
  call npm install || goto :fail
)
if not exist node_modules\electron\dist\electron.exe (
  node node_modules\electron\install.js || goto :fail
)
call npm test || goto :fail
call npm run build || goto :fail
call npm run dist || goto :fail
echo.
echo Done: %~dp0release\win-unpacked\StationForge.exe
exit /b 0
:fail
echo.
echo BUILD FAILED
pause
exit /b 1
