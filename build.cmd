@echo off
setlocal
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%fx%\csc.exe" (
  echo The .NET Framework compiler is missing.
  exit /b 1
)
if not exist out mkdir out
set "flags=/nologo /codepage:65001 /warn:4 /warnaserror+ /optimize+ /debug- /platform:anycpu /r:System.dll /r:System.Core.dll"
set "core=src\Inputs.cs src\Ledger.cs src\Brief.cs"
"%fx%\csc.exe" %flags% /r:"%fx%\Microsoft.VisualBasic.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll /target:winexe /out:out\PortLedger.exe %core% src\Desk.cs
if errorlevel 1 exit /b 1
if /i not "%~1"=="test" exit /b 0
"%fx%\csc.exe" %flags% /r:"%fx%\Microsoft.VisualBasic.dll" /target:exe /out:out\Checks.exe %core% tests\Checks.cs
if errorlevel 1 exit /b 1
out\Checks.exe
exit /b %errorlevel%
