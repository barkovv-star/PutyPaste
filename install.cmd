@echo off
setlocal EnableExtensions
rem ============================================================================
rem  PutyPaste - установка расширения Ctrl+V в PUTY Tube Marking Soft V2.0.3
rem
rem  Использование:
rem     install.cmd                        - найти TubeMarking автоматически
rem     install.cmd "C:\Путь\TubeMarking"  - указать папку с TubeMarking.exe
rem
rem  Добавляются ТОЛЬКО два новых файла; оригинальные файлы PUTY не изменяются:
rem     <папка TubeMarking>\PutyPaste.dll
rem     <папка TubeMarking>\TubeMarking.exe.config
rem  Удаление: uninstall.cmd
rem ============================================================================

set "HERE=%~dp0"

if not exist "%HERE%bin\PutyPaste.dll" goto :e_nodll

set "APPDIR="
for /f "usebackq delims=" %%i in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%find-tubemarking.ps1" "%~1" 2^>nul`) do if not defined APPDIR set "APPDIR=%%i"

if not defined APPDIR echo TubeMarking.exe не найден автоматически.
if not defined APPDIR set /p "APPDIR=Введите полный путь к папке с TubeMarking.exe: "
if not defined APPDIR goto :e_noapp
if not exist "%APPDIR%\TubeMarking.exe" goto :e_noexe

echo Папка TubeMarking: %APPDIR%

set "VER=unknown"
if not exist "%APPDIR%\Updater\AppInfo.json" goto :ver_done
findstr /c:"TubeMarking_v2.0.3" "%APPDIR%\Updater\AppInfo.json" >nul 2>&1
if errorlevel 1 (set "VER=другая") else (set "VER=2.0.3")
:ver_done
echo Версия по Updater\AppInfo.json: %VER%
if not "%VER%"=="2.0.3" echo [WARN] Расширение проверено на TubeMarking Soft V2.0.3 - на другой версии Ctrl+V может не работать.

if exist "%APPDIR%\TubeMarking.exe.config" call :check_bak "%APPDIR%\TubeMarking.exe.config"

copy /y "%HERE%bin\PutyPaste.dll" "%APPDIR%\PutyPaste.dll" >nul
if errorlevel 1 goto :e_copy
copy /y "%HERE%TubeMarking.exe.config" "%APPDIR%\TubeMarking.exe.config" >nul
if errorlevel 1 goto :e_copy

echo.
echo INSTALL OK:
echo   %APPDIR%\PutyPaste.dll
echo   %APPDIR%\TubeMarking.exe.config
echo.
echo Теперь: EPLAN -^> копировать столбец -^> открыть TubeMarking -^> Ctrl+V
echo Проверка установки: check.cmd
exit /b 0

:check_bak
findstr /c:"PutyPaste" "%~1" >nul 2>&1
if not errorlevel 1 exit /b 0
echo [WARN] Существующий "%~1" сохранён как .bak
copy /y "%~1" "%~1.bak" >nul
exit /b 0

:e_nodll
echo [ERROR] Не найден "%HERE%bin\PutyPaste.dll".
echo         Сначала выполните build.cmd или возьмите готовый bin\PutyPaste.dll из репозитория.
exit /b 1

:e_noapp
echo [ERROR] Папка TubeMarking не указана.
exit /b 1

:e_noexe
echo [ERROR] В папке "%APPDIR%" нет TubeMarking.exe
exit /b 1

:e_copy
echo [ERROR] Не удалось скопировать файлы. Возможно, нет прав - запустите от администратора.
exit /b 1
