@echo off
setlocal
set "PSModulePath="
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0Start.ps1" -ShowAdmin
pause
