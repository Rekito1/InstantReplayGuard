@echo off
setlocal
set "LINK=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\Instant Replay Guard.lnk"
if exist "%LINK%" del "%LINK%"
taskkill /im InstantReplayGuard.exe /f >nul 2>nul
echo Removed the startup shortcut and stopped the monitor.
pause
