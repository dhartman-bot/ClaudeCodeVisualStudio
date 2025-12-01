@echo off
REM Claude Code for Visual Studio - Build Launcher
REM Run this from the solution root directory

echo.
echo ========================================
echo   Claude Code for Visual Studio Build
echo ========================================
echo.

REM Check for PowerShell
where powershell >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ERROR: PowerShell not found. Please install PowerShell.
    exit /b 1
)

REM Parse arguments
set "ARGS="
if "%1"=="" set "ARGS=-Debug"
if "%1"=="debug" set "ARGS=-Debug"
if "%1"=="release" set "ARGS=-Release"
if "%1"=="clean" set "ARGS=-Clean"
if "%1"=="fix" set "ARGS=-Fix -Debug"
if "%1"=="package" set "ARGS=-Release -Package"

REM Run the build script
powershell -ExecutionPolicy Bypass -File "%~dp0scripts\build.ps1" %ARGS%

if %ERRORLEVEL% neq 0 (
    echo.
    echo Build failed! Check errors above.
    echo Run 'build fix' to attempt automatic fixes.
    exit /b 1
)

echo.
echo Build complete!
