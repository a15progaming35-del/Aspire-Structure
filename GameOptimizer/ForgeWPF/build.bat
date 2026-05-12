@echo off
setlocal

set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF
set FX=C:\Windows\Microsoft.NET\Framework64\v4.0.30319
set OUT=%~dp0out
if not exist "%OUT%" mkdir "%OUT%"

echo.
echo =========================================
echo  Building Forge WPF
echo =========================================

"%CSC%" /target:winexe /platform:x64 /optimize+ ^
  /lib:"%WPF%" ^
  /r:PresentationCore.dll ^
  /r:PresentationFramework.dll ^
  /r:WindowsBase.dll ^
  /r:"%FX%\System.Xaml.dll" ^
  /r:System.dll ^
  /r:System.Core.dll ^
  /r:System.Windows.Forms.dll ^
  /r:System.Drawing.dll ^
  /r:System.ServiceProcess.dll ^
  /r:System.Xml.dll ^
  /r:System.Management.dll ^
  /out:"%OUT%\Forge.exe" ^
  "%~dp0ForgeWPF.cs"

if %ERRORLEVEL% NEQ 0 (
    echo [FAIL] Build failed.
) else (
    echo [OK]   Forge.exe built to: %OUT%
)
endlocal
