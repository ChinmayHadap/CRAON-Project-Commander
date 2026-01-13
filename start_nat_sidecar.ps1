# CRAON NAT Sidecar - Start Script (PowerShell)
# Adjust paths if your CRAON folder is different.

$CRAON_ROOT = "C:\CRAON"
$VENV = Join-Path $CRAON_ROOT "nat-venv"
$WORKFLOWS = Join-Path $CRAON_ROOT "nat-workflows"
$CONFIG = Join-Path $WORKFLOWS "craon_import_plan2\configs\config.yml"

Set-Location $WORKFLOWS

# Activate venv
. (Join-Path $VENV "Scripts\Activate.ps1")

# Start NAT server (FastAPI) on http://localhost:8000
nat serve --config_file $CONFIG
