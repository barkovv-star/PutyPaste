@echo off
setlocal EnableExtensions
rem ============================================================================
rem  PutyPaste - сборка PutyPaste.dll (расширение Ctrl+V для PUTY Tube Marking V2.0.3)
rem
rem  Требуется только .NET Framework 4.x (csc.exe), Visual Studio не нужен.
rem  Для компиляции нужны сборки TubeMarking - папка ищется автоматически,
rem  либо укажите её: build.cmd "C:\Путь\TubeMarking"
rem ============================================================================

set "HERE=%~dp0"
set "FWDIR=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FWDIR%\csc.exe" set "FWDIR=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
set "CSC=%FWDIR%\csc.exe"
set "WPF=%FWDIR%\WPF"

if not exist "%CSC%" goto :e_nocsc

set "APPDIR="
for /f "usebackq delims=" %%i in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%find-tubemarking.ps1" "%~1" 2^>nul`) do if not defined APPDIR set "APPDIR=%%i"
if not defined APPDIR goto :e_noapp
echo Референсные сборки: %APPDIR%

if not exist "%HERE%bin" mkdir "%HERE%bin"

"%CSC%" /nologo /target:library /platform:anycpu /out:"%HERE%bin\PutyPaste.dll" ^
  /r:System.dll /r:System.Core.dll /r:System.Data.dll /r:System.Configuration.dll ^
  /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\WindowsBase.dll" /r:"%FWDIR%\System.Xaml.dll" ^
  /r:"%APPDIR%\TubeMarking.Models.dll" /r:"%APPDIR%\TubeMarking.ViewModels.dll" ^
  /r:"%APPDIR%\Utils.dll" /r:"%APPDIR%\WPF.dll" /r:"%APPDIR%\Puty.Languages.dll" ^
  /r:"%APPDIR%\Puty.Symbols.dll" /r:"%APPDIR%\Puty.Update.dll" /r:"%APPDIR%\Print.dll" ^
  /r:"%APPDIR%\Puty.BarCodes.dll" /r:"%APPDIR%\USB.dll" /r:"%APPDIR%\Newtonsoft.Json.dll" ^
  /r:"%APPDIR%\System.Windows.Interactivity.dll" ^
  "%HERE%sources\DomainManager.cs" "%HERE%sources\CutDepthDefaults.cs" "%HERE%sources\TsvParser.cs" "%HERE%sources\PasteService.cs" "%HERE%sources\Diag.cs" "%HERE%sources\AssemblyInfo.cs"

if errorlevel 1 goto :e_fail
echo BUILD OK: %HERE%bin\PutyPaste.dll
exit /b 0

:e_nocsc
echo [ERROR] Не найден csc.exe из .NET Framework 4.x: %CSC%
exit /b 1

:e_noapp
echo [ERROR] Не найдена папка TubeMarking - нужны TubeMarking.Models.dll и TubeMarking.ViewModels.dll.
echo         Запустите: build.cmd "C:\Путь\TubeMarking"
exit /b 1

:e_fail
echo BUILD FAILED
exit /b 1
