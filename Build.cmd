@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework C# compiler was not found.
  exit /b 1
)
"%CSC%" /nologo /target:winexe /out:dist\InstantReplayGuard.exe /reference:System.dll src\InstantReplayGuard.cs
exit /b %ERRORLEVEL%
