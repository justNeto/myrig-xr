@echo off
rem Removes MyRig XR (asks for administrator permission)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0uninstall.ps1"
