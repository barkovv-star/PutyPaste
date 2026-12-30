@echo off
setlocal EnableExtensions
rem ============================================================================
rem  PutyPaste - вынос папки Temp TubeMarking из "Документов" (NTFS junction)
rem
rem  Нужен, если папка "Документы" синхронизируется (Яндекс.Диск, OneDrive, ...):
rem  TubeMarking постоянно создаёт/удаляет временные PNG в
rem  Документы\Puty\TubeMarking\Temp\Images, и клиент синхронизации спрашивает
rem  "удалять файлы с Диска или нет".
rem
rem  Использование:
rem     temp-junction.cmd            создать ссылку (TubeMarking должен быть закрыт)
rem     temp-junction.cmd undo       откатить (Temp снова обычная папка)
rem     temp-junction.cmd -Force     принудительно закрыть TubeMarking
rem ============================================================================

set "HERE=%~dp0"

if /i "%~1"=="undo" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%temp-junction.ps1" -Undo
  exit /b %errorlevel%
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%temp-junction.ps1" %*
exit /b %errorlevel%
