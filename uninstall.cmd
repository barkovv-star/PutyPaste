@echo off
setlocal EnableExtensions
rem ============================================================================
rem  PutyPaste - удаление расширения Ctrl+V из PUTY Tube Marking Soft V2.0.3
rem
rem  Использование:
rem     uninstall.cmd                        - найти TubeMarking автоматически
rem     uninstall.cmd "C:\Путь\TubeMarking"  - указать папку с TubeMarking.exe
rem
rem  Удаляются только файлы расширения: PutyPaste.dll и TubeMarking.exe.config
rem  (если при установке был сохранён TubeMarking.exe.config.bak - он возвращается).
rem ============================================================================

set "HERE=%~dp0"
set "APPDIR="

for /f "usebackq delims=" %%i in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%find-tubemarking.ps1" "%~1" 2^>nul`) do if not defined APPDIR set "APPDIR=%%i"

if not defined APPDIR (
  echo TubeMarking.exe не найден автоматически.
  set /p "APPDIR=Введите полный путь к папке с TubeMarking.exe: "
)
if not defined APPDIR ( echo [ERROR] Папка не указана. & exit /b 1 )
if not exist "%APPDIR%\TubeMarking.exe" (
  echo [ERROR] В папке "%APPDIR%" нет TubeMarking.exe
  exit /b 1
)

echo Папка TubeMarking: %APPDIR%

if exist "%APPDIR%\PutyPaste.dll" del /f /q "%APPDIR%\PutyPaste.dll"

if exist "%APPDIR%\TubeMarking.exe.config" (
  findstr /c:"PutyPaste" "%APPDIR%\TubeMarking.exe.config" >nul 2>&1
  if not errorlevel 1 del /f /q "%APPDIR%\TubeMarking.exe.config"
)

if exist "%APPDIR%\TubeMarking.exe.config.bak" (
  move /y "%APPDIR%\TubeMarking.exe.config.bak" "%APPDIR%\TubeMarking.exe.config" >nul
  echo Восстановлен прежний TubeMarking.exe.config
)

echo UNINSTALL OK
endlocal
