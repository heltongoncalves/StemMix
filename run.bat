@echo off
setlocal
cd /d "%~dp0"
dotnet run --project "%~dp0StemMix\StemMix.csproj"
if errorlevel 1 pause
