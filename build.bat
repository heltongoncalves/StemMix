@echo off
setlocal enabledelayedexpansion

set "ROOT=%~dp0"
set "VERSION_FILE=%ROOT%version.txt"
set "SLN=%ROOT%StemMix.slnx"
set "BUILD_DIR=%ROOT%build"

if not exist "%VERSION_FILE%" (
    echo 0.0.1 > "%VERSION_FILE%"
)

set /p CURRENT_VER=<"%VERSION_FILE%"

for /f "tokens=1,2,3 delims=." %%a in ("%CURRENT_VER%") do (
    set MAJOR=%%a
    set MINOR=%%b
    set PATCH=%%c
)

set /a PATCH=!PATCH!+1
set NEW_VER=!MAJOR!.!MINOR!.!PATCH!

echo !NEW_VER! > "%VERSION_FILE%"

echo Building StemMix version !NEW_VER! ...
dotnet build "%SLN%" -c Release /p:Version=!NEW_VER! /p:OutputPath="%BUILD_DIR%\!NEW_VER!"

if errorlevel 1 (
    echo Build falhou na versao !NEW_VER!.
    exit /b 1
)

echo Build concluida em "%BUILD_DIR%\!NEW_VER!"

rem Mantem apenas as 3 versoes mais recentes na pasta build
set "count=0"
for /f "delims=" %%d in ('dir /b /a:d /o:-d "%BUILD_DIR%"') do (
    set /a count=!count!+1
    if !count! GTR 3 (
        rd /s /q "%BUILD_DIR%\%%d"
    )
)

endlocal
