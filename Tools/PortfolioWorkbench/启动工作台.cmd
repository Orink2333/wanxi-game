@echo off
setlocal
cd /d "%~dp0"
where python >nul 2>nul
if errorlevel 1 (
    py -3 -B server.py --open
) else (
    python -B server.py --open
)
if errorlevel 1 pause
