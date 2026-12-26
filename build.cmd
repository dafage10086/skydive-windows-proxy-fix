@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
if not exist dist mkdir dist
set "FLAGS=/nologo /codepage:65001 /warnaserror+ /optimize+ /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll"
"%CSC%" %FLAGS% /target:winexe /out:dist\SkydiveProxyFix.exe src\*.cs || exit /b 1
if /i not "%~1"=="test" exit /b 0
"%CSC%" %FLAGS% /target:exe /main:SkydiveProxyFix.ProxyPauseTests /out:dist\ProxyPauseTests.exe src\*.cs tests\ProxyPauseTests.cs || exit /b 1
dist\ProxyPauseTests.exe
exit /b %errorlevel%
