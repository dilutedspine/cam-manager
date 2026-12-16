@echo off
setlocal
cd /d "%~dp0"
echo Building Webcam Zoom Manager (CamMgr.exe)...

set CSC="%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist %CSC% (
    echo Error: csc.exe not found at %CSC%
    exit /b 1
)

%CSC% /nologo /target:winexe /optimize+ /warnaserror+ /out:CamMgr.exe /r:System.dll,System.Windows.Forms.dll,System.Drawing.dll src\*.cs

if %ERRORLEVEL% EQU 0 (
    echo Build succeeded: CamMgr.exe
) else (
    echo Build failed with error %ERRORLEVEL%
    exit /b %ERRORLEVEL%
)
