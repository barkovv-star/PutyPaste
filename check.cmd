@echo off
setlocal EnableExtensions
rem ============================================================================
rem  PutyPaste - проверка установки расширения Ctrl+V
rem  Использование: check.cmd ["C:\Путь\TubeMarking"]
rem ============================================================================

set "HERE=%~dp0"
set "APPDIR="
for /f "usebackq delims=" %%i in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%find-tubemarking.ps1" "%~1" 2^>nul`) do if not defined APPDIR set "APPDIR=%%i"

if not defined APPDIR goto :e_noapp
echo Папка TubeMarking : %APPDIR%

set "VER=unknown"
if not exist "%APPDIR%\Updater\AppInfo.json" goto :ver_done
findstr /c:"TubeMarking_v2.0.3" "%APPDIR%\Updater\AppInfo.json" >nul 2>&1
if errorlevel 1 (set "VER=другая") else (set "VER=2.0.3")
:ver_done
echo Версия            : %VER% - расширение проверено на 2.0.3

if exist "%APPDIR%\PutyPaste.dll" goto :dll_yes
echo PutyPaste.dll     : ОТСУТСТВУЕТ - запустите install.cmd
goto :dll_done
:dll_yes
for %%f in ("%APPDIR%\PutyPaste.dll") do echo PutyPaste.dll     : ЕСТЬ - %%~zf байт, %%~tf
:dll_done

if not exist "%APPDIR%\TubeMarking.exe.config" goto :cfg_none
findstr /c:"PutyPaste" "%APPDIR%\TubeMarking.exe.config" >nul 2>&1
if errorlevel 1 goto :cfg_other
echo TubeMarking.exe.config : ЕСТЬ - подключает PutyPaste
goto :cfg_done
:cfg_other
echo TubeMarking.exe.config : есть, но БЕЗ PutyPaste - запустите install.cmd
goto :cfg_done
:cfg_none
echo TubeMarking.exe.config : ОТСУТСТВУЕТ - запустите install.cmd
:cfg_done

echo.
echo Запущен ли TubeMarking сейчас:
tasklist /fi "imagename eq TubeMarking.exe" 2>nul | find /i "TubeMarking.exe" >nul
if errorlevel 1 goto :not_running
echo   да - перезапустите TubeMarking, чтобы изменения вступили в силу
goto :run_done
:not_running
echo   нет
:run_done

echo.
echo Отладочный дамп, появляется только при PUTYPASTE_DUMP=1:
if exist "%LOCALAPPDATA%\PutyPaste\last_paste.txt" goto :dump_yes
echo   нет: %LOCALAPPDATA%\PutyPaste\last_paste.txt
exit /b 0
:dump_yes
echo   есть: %LOCALAPPDATA%\PutyPaste\last_paste.txt
exit /b 0

:e_noapp
echo [FAIL] Папка TubeMarking не найдена. Укажите её: check.cmd "C:\Путь\TubeMarking"
exit /b 1
