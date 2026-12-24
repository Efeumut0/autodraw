@echo off
rem Autodraw'u derler ve calistirilabilir programi bin\Autodraw klasorune koyar.
rem Program acilmaz. "Derle.bat sessiz" yazilirsa klasor acilmaz ve tus beklenmez.
setlocal
cd /d "%~dp0"
set "CIKTI=bin\Autodraw"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK bulunamadi. Kurmak icin: https://dotnet.microsoft.com/download
  if /i not "%~1"=="sessiz" pause
  exit /b 1
)

echo Derleniyor...
dotnet publish Autodraw.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o "%CIKTI%" -nologo -v q -clp:ErrorsOnly
if errorlevel 1 (
  echo.
  echo Derleme basarisiz. Hatalar yukarida.
  echo Program bin\Autodraw klasorunden acildiysa once kapat.
  if /i not "%~1"=="sessiz" pause
  exit /b 1
)

echo.
echo Derleme tamam: %~dp0%CIKTI%\Autodraw.exe
if /i "%~1"=="sessiz" exit /b 0
explorer "%~dp0%CIKTI%"
pause
exit /b 0
