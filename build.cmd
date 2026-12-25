@echo off
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if "%OUT%"=="" set OUT=bin
if not exist "%OUT%" mkdir "%OUT%"
set REFS=/r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll
if /i "%1"=="tests" goto tests
if exist src\Shell\App.cs (
  "%CSC%" /nologo /codepage:65001 /optimize+ /unsafe /warn:4 /target:winexe /platform:x64 /win32manifest:src\app.manifest %ICON% %REFS% /out:%OUT%\PerchPixies.exe /recurse:src\Core\*.cs /recurse:src\Shell\*.cs || exit /b 1
)
if exist src\Notify\Notify.cs "%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /platform:x64 %REFS% /out:%OUT%\perch-notify.exe src\Notify\Notify.cs || exit /b 1
if /i "%1"=="app" exit /b 0
:tests
"%CSC%" /nologo /codepage:65001 /unsafe /warn:4 /target:exe /platform:x64 %REFS% /out:%OUT%\tests.exe tests\*.cs /recurse:src\Core\*.cs || exit /b 1
if exist src\Shell\App.cs "%CSC%" /nologo /codepage:65001 /optimize+ /unsafe /warn:4 /target:exe /platform:x64 /main:WindowsTests %REFS% /out:%OUT%\windows-tests.exe tests\windows\*.cs /recurse:src\Core\*.cs /recurse:src\Shell\*.cs || exit /b 1
