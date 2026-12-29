@echo off
setlocal
chcp 65001 >nul

rem ============================================================
rem  校园网自动登录 - 一键编译脚本
rem  使用 Windows 自带的 .NET Framework 4.x 编译器（csc.exe），
rem  无需安装 Visual Studio 或任何 SDK。
rem
rem  用法：
rem    scripts\build.bat          标准版（单用户）
rem    scripts\build.bat clean    CLEAN_BUILD 模式（独立互斥体，适合多人分发）
rem  产物：dist\CampusNetLogin.exe
rem ============================================================

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [错误] 未找到 .NET Framework 4.x 的 csc.exe，请确认系统为 Windows 10 / 11。
  exit /b 1
)

for %%I in ("%~dp0..") do set "ROOT=%%~fI"
set "OUT=%ROOT%\dist"
if not exist "%OUT%" mkdir "%OUT%"

set "DEFINE="
if /I "%~1"=="clean" set "DEFINE=/define:CLEAN_BUILD"

"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 %DEFINE% ^
  /out:"%OUT%\CampusNetLogin.exe" ^
  /win32icon:"%ROOT%\assets\app.ico" ^
  /win32manifest:"%ROOT%\src\app.manifest" ^
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /r:System.Web.Extensions.dll /r:System.Security.dll ^
  "%ROOT%\src\AppConfig.cs" ^
  "%ROOT%\src\Controls.cs" ^
  "%ROOT%\src\Logger.cs" ^
  "%ROOT%\src\MainForm.cs" ^
  "%ROOT%\src\Native.cs" ^
  "%ROOT%\src\PortalClient.cs" ^
  "%ROOT%\src\Program.cs" ^
  "%ROOT%\src\SettingsForm.cs" ^
  "%ROOT%\src\ToastForm.cs"

if errorlevel 1 (
  echo [错误] 编译失败。
  exit /b 1
)

echo 构建完成：%OUT%\CampusNetLogin.exe
exit /b 0