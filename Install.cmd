@echo off
rem Installs MyRig XR for all OpenXR apps (asks for administrator permission)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1" -AllUsers
