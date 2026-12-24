@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 goto missing
dotnet --list-sdks | findstr /b /l /c:"9." >nul
if errorlevel 1 goto missing
echo OPA Pay - local SQLite demo
echo The first run downloads NuGet packages. Wait for "Now listening on".
echo Then open http://localhost:5286 in your browser. Press Ctrl+C here to stop.
dotnet run --project ".\OPA_Pay\OPA_Pay.csproj" --launch-profile demo
if errorlevel 1 goto failed
exit /b 0

:missing
echo Install the .NET 9 SDK for Windows, then run this file again.
echo https://dotnet.microsoft.com/download/dotnet/9.0
pause
exit /b 1

:failed
echo Startup stopped. Check the first error above and see README.md.
pause
exit /b 1
