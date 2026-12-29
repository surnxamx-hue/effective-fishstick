@echo off
setlocal
cd /d "%~dp0.."
echo === NOVA.RobloxFusion Build ===
dotnet restore NOVA.RobloxFusion.sln
if errorlevel 1 exit /b 1
dotnet build NOVA.RobloxFusion.sln -c Release --no-restore
if errorlevel 1 exit /b 1
echo Build succeeded.
endlocal
