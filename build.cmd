@echo off
setlocal
pushd "%~dp0"
rem Builds VoiceX.exe from the source in "src" with the C# compiler that is part of Windows.
rem Nothing is downloaded or installed. "build.cmd nostart" only builds and does not start the app.
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework 4 compiler was not found on this PC.
  goto fail
)
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:app.ico /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:VoiceX.exe src\*.cs
if errorlevel 1 (
  echo.
  echo Build failed. If VoiceX is running, right-click its taskbar icon, choose Exit and try again.
  goto fail
)
echo Done: VoiceX.exe
if /i not "%~1"=="nostart" start "" "VoiceX.exe"
popd
exit /b 0
:fail
popd
if /i not "%~1"=="nostart" pause
exit /b 1
