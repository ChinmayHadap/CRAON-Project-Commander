@echo off
echo ========================================
echo   Building CRAON Project Commander
echo ========================================
echo.

REM Clean previous builds
echo [1/3] Cleaning previous builds...
dotnet clean
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Clean failed
    pause
    exit /b 1
)

REM Build the application
echo.
echo [2/3] Building standalone executable...
dotnet publish src\CRAON.ProjectCommander.App\CRAON.ProjectCommander.App.csproj ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -o "dist"

if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Build failed
    pause
    exit /b 1
)

REM Create README
echo.
echo [3/3] Creating README...
(
echo CRAON Project Commander
echo ======================
echo.
echo Quick Start:
echo 1. Double-click CRAON.ProjectCommander.App.exe
echo 2. NAT server will start automatically if available
echo 3. Database will be created at: %%LOCALAPPDATA%%\CRAON.ProjectCommander\projectcommander.db
echo.
echo Features:
echo - Projects Management
echo - Tasks Management with Filtering
echo - AI-Powered Task Remarks ^(requires NAT^)
echo - Import Project Plans from JSON
echo - Activity Logging
echo.
echo NAT Configuration:
echo - NAT will auto-start on port 8000
echo - If NAT is not installed, app works without AI features
echo - Configure NAT path in Settings if needed
echo.
echo Database Location:
echo %%LOCALAPPDATA%%\CRAON.ProjectCommander\projectcommander.db
echo.
echo To reset database: Delete the .db file and restart the app
) > "dist\README.txt"

echo.
echo ========================================
echo   Build Complete!
echo ========================================
echo.
echo Executable: dist\CRAON.ProjectCommander.App.exe
echo Size: ~80-100 MB ^(includes .NET runtime^)
echo.
echo To run: Double-click the .exe file
echo NAT will start automatically if available
echo.
pause
