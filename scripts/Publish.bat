@echo off
setlocal
cd /d "%~dp0.."
echo === NOVA.RobloxFusion Publish (self-contained win-x64) ===
dotnet publish src\NOVA.RobloxFusion\NOVA.RobloxFusion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish\win-x64
if errorlevel 1 exit /b 1
echo Published to publish\win-x64
endlocal
