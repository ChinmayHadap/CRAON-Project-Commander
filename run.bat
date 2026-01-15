@echo off
title CRAON Project Commander
cls

echo ========================================
echo   CRAON Project Commander
echo ========================================
echo.
echo Starting application...
echo.

REM Navigate to project directory
cd /d "%~dp0"

REM Run the application detached so closing this window won't stop the app
powershell -NoProfile -WindowStyle Hidden -Command "Start-Process dotnet -ArgumentList 'run --project \"src\\CRAON.ProjectCommander.App\\CRAON.ProjectCommander.App.csproj\"' -WindowStyle Hidden"

REM If PowerShell fails to launch, show error
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo ========================================
    echo   ERROR: Failed to start application
    echo ========================================
    echo.
    echo Possible reasons:
    echo - PowerShell is not available
    echo - .NET 9.0 SDK not installed
    echo - Project files corrupted
    echo.
    echo Press any key to exit...
    pause >nul
    exit /b 1
)

echo.
echo Application launched. You can close this window.
