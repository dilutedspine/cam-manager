@echo off
setlocal
cd /d "%~dp0"

call "%~dp0build.bat" || exit /b 1

set CSC="%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist tests\bin mkdir tests\bin
copy /y CamMgr.exe tests\bin\CamMgr.exe >nul

echo Building tests...
%CSC% /nologo /target:exe /warnaserror+ /out:tests\bin\CamMgr.Tests.exe /r:tests\bin\CamMgr.exe /r:System.dll tests\*.cs
if %ERRORLEVEL% NEQ 0 (
    echo Test build failed with error %ERRORLEVEL%
    exit /b %ERRORLEVEL%
)

tests\bin\CamMgr.Tests.exe %*
exit /b %ERRORLEVEL%
