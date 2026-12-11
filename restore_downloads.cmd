@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0restore_downloads.ps1"
if errorlevel 1 pause
