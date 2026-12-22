@echo off
setlocal
cd /d "%~dp0"
echo Building MicLock (Release)...
dotnet build MicLock.csproj -c Release -nologo
if errorlevel 1 (
  echo Build failed.
  exit /b 1
)
if not exist dist mkdir dist
copy /y "bin\Release\net48\MicLock.exe" "dist\MicLock.exe" >nul
echo.
echo Done: dist\MicLock.exe
endlocal
