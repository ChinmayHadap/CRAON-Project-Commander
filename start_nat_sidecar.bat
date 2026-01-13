@echo off
REM CRAON NAT Sidecar - Start Script (CMD)
REM Adjust paths if your CRAON folder is different.

set "CRAON_ROOT=C:\CRAON"
set "VENV=%CRAON_ROOT%\nat-venv"
set "WORKFLOWS=%CRAON_ROOT%\nat-workflows"
set "CONFIG=%WORKFLOWS%\craon_import_plan2\configs\config.yml"

cd /d "%WORKFLOWS%"
call "%VENV%\Scripts\activate.bat"

REM Start NAT server (FastAPI) on http://localhost:8000
nat serve --config_file "%CONFIG%"
