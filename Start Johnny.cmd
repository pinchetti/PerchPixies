@echo off
cd /d "%~dp0"
if not exist bin\PerchPixies.exe call "%~dp0build.cmd" app || (pause & exit /b 1)
start "" "%~dp0bin\PerchPixies.exe"
