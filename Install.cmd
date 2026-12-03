@echo off
setlocal
set "APP=%~dp0InstantReplayGuard.exe"
set "APPDIR=%~dp0"
set "IRG_APP=%APP%"
set "IRG_DIR=%APPDIR%"
if not exist "%APP%" (
  echo InstantReplayGuard.exe was not found beside this installer.
  pause
  exit /b 1
)
powershell.exe -NoProfile -Command "$p=Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Startup\Instant Replay Guard.lnk'; $w=New-Object -ComObject WScript.Shell; $s=$w.CreateShortcut($p); $s.TargetPath=$env:IRG_APP; $s.WorkingDirectory=$env:IRG_DIR; $s.Save()"
if errorlevel 1 (
  echo Could not add the startup shortcut.
  pause
  exit /b 1
)
start "" "%APP%"
echo Installed. The monitor will start now and at each Windows sign-in.
pause
