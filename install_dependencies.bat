@echo off
setlocal

rem Verifica se esta rodando como administrador
net session >nul 2>&1
if %errorLevel% == 0 goto admin_required

echo Solicitando permissao de administrador...
powershell -Command "Start-Process '%~f0' -Verb RunAs"
exit /b

:admin_required
setlocal enabledelayedexpansion

echo Chamando o instalador de dependencias do StemMix...
echo.

dotnet run --project "%~dp0StemMixDependenciesInstaller\StemMixDependenciesInstaller.csproj"

if errorlevel 1 (
    echo.
    echo O instalador terminou com erro. Verifique as dependencias acima.
    pause
    exit /b 1
)

pause
exit /b 0
