@echo off
setlocal
echo ============================================
echo   Desktop Icon Manager - Setup
echo ============================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
if errorlevel 1 (
  echo.
  echo Instalasi gagal.
  pause
  exit /b 1
)
echo.
echo Instalasi selesai.
pause
