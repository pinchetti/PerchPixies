@echo off
rem Builds into build\ so a running Johnny is not disturbed.
cd /d "%~dp0"
set OUT=build
call "%~dp0build.cmd" || exit /b 1
build\tests.exe %* || exit /b 1
build\windows-tests.exe
