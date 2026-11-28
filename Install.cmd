@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
 echo .NET Framework compiler not found.
 pause
 exit /b 1
)
set "TEMP_EXE=%TEMP%\ScreenBridgeSetup-%RANDOM%-%RANDOM%.exe"
"%CSC%" /nologo /target:winexe /codepage:65001 /out:"%TEMP_EXE%" /reference:System.dll /reference:System.Core.dll /reference:System.Windows.Forms.dll "%~dp0Launcher.cs"
if errorlevel 1 (
 echo Setup compilation failed.
 pause
 exit /b 1
)
start "" /wait "%TEMP_EXE%" --install "%~dp0."
del "%TEMP_EXE%" >nul 2>&1
endlocal
