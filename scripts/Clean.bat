@echo off
cd /d "%~dp0.."
dotnet clean NOVA.RobloxFusion.sln -c Release
dotnet clean NOVA.RobloxFusion.sln -c Debug
echo Clean done.
