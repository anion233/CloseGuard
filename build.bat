@echo off
chcp 65001 >nul
cd /d "%~dp0"

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERROR] .NET Framework compiler not found.
  pause
  exit /b 1
)

set "WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
if not exist "%WPF%\PresentationCore.dll" set "WPF=C:\Windows\Microsoft.NET\Framework\v4.0.30319\WPF"

echo Building CloseGuard.exe v1.0.0 ...
"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /out:CloseGuard.exe ^
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll ^
  /r:System.Core.dll /r:System.Management.dll ^
  /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\WindowsBase.dll" ^
  /win32icon:CloseGuard.ico /resource:CloseGuard.ico,CloseGuard.app.ico ^
  /resource:art\grass128.png,cg_grass128.png /resource:art\flower128.png,cg_flower128.png ^
  /resource:art\water128.png,cg_water128.png /resource:art\tree.png,cg_tree.png ^
  CloseGuard.Core.cs CloseGuard.UI.cs CloseGuard.Settings.cs CloseGuard.Version.cs

if errorlevel 1 (
  echo [ERROR] Build failed. Backup builds are in the archived folder.
  pause
  exit /b 1
)

echo [OK] CloseGuard.exe built.

echo Building CloseGuard-Setup-1.0.0.exe ...
if exist CloseGuard-Setup-1.0.0.exe del /q CloseGuard-Setup-1.0.0.exe
"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /out:CloseGuard-Setup-1.0.0.exe ^
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /win32icon:CloseGuard.ico /resource:CloseGuard.ico,cg.ico ^
  /resource:CloseGuard.exe,cg_app.exe CloseGuard.Setup.cs CloseGuard.Setup.Version.cs

if errorlevel 1 (
  echo [ERROR] Setup build failed.
  pause
  exit /b 1
)
echo [OK] CloseGuard-Setup-1.0.0.exe built.
pause








