param(
    [switch]$Undo,
    [switch]$Force
)

# ============================================================================
#  PutyPaste - вынос папки Temp TubeMarking из "Документов" через junction.
#
#  Зачем: TubeMarking пишет временные PNG маркировок в
#     Документы\Puty\TubeMarking\Temp\Images
#  и постоянно их создаёт/удаляет. Если папка "Документы" синхронизируется
#  (Яндекс.Диск, OneDrive и т.п.), клиент синхронизации видит бесконечные
#  "создан/удалён" и спрашивает "удалять файлы с Диска или нет".
#
#  Что делает скрипт: заменяет Temp на NTFS-junction (ссылку) на
#     %LOCALAPPDATA%\Puty\TubeMarking\DocTemp
#  Программа продолжает писать "в свой путь", а файлы физически лежат вне
#  "Документов" -> синхронизация их не видит.
#
#  Использование:
#     temp-junction.cmd            создать ссылку (TubeMarking должен быть закрыт)
#     temp-junction.cmd undo       откатить (Temp снова обычная папка)
#     temp-junction.cmd -Force     при создании принудительно закрыть TubeMarking
# ============================================================================

$ErrorActionPreference = 'Stop'

function Write-Ok([string]$m)   { Write-Host ('[OK]   ' + $m) -ForegroundColor Green }
function Write-Note([string]$m) { Write-Host ('       ' + $m) }
function Write-Warn2([string]$m) { Write-Host ('[WARN] ' + $m) -ForegroundColor Yellow }
function Write-Err([string]$m)  { Write-Host ('[FAIL] ' + $m) -ForegroundColor Red }

function Test-Junction([string]$p) {
    if (-not (Test-Path -LiteralPath $p)) { return $false }
    $i = Get-Item -LiteralPath $p -Force
    return [bool]($i.Attributes -band [IO.FileAttributes]::ReparsePoint)
}

$docs = [Environment]::GetFolderPath('MyDocuments')
if ([string]::IsNullOrWhiteSpace($docs)) {
    Write-Err 'Не удалось определить папку "Документы" (MyDocuments).'
    exit 1
}

$base = Join-Path $docs 'Puty\TubeMarking'
$temp = Join-Path $base 'Temp'
$dst  = Join-Path $env:LOCALAPPDATA 'Puty\TubeMarking\DocTemp'

Write-Note ('Документы     : ' + $docs)
Write-Note ('Temp          : ' + $temp)
Write-Note ('Целевая папка : ' + $dst)
Write-Note ''

# ---------------------------------------------------------------- откат -----
if ($Undo) {
    if (-not (Test-Path -LiteralPath $temp)) {
        Write-Warn2 'Папки Temp нет - откатывать нечего.'
        exit 0
    }
    if (-not (Test-Junction $temp)) {
        Write-Warn2 'Temp - обычная папка (не ссылка). Откатывать нечего.'
        exit 0
    }
    if (Get-Process TubeMarking -ErrorAction SilentlyContinue) {
        Write-Err 'TubeMarking запущен - закройте программу и повторите откат.'
        exit 1
    }
    # Удаляем именно ссылку (Directory.Delete без рекурсии junction не разыменовывает,
    # содержимое целевой папки остаётся на месте).
    [IO.Directory]::Delete($temp)
    if (Test-Path -LiteralPath $temp) {
        Write-Err 'Не удалось удалить ссылку Temp.'
        exit 1
    }
    New-Item -ItemType Directory -Path (Join-Path $temp 'Images') -Force | Out-Null
    Write-Ok 'Ссылка убрана, Temp снова обычная папка.'
    Write-Note ('Файлы в ' + $dst + ' остались на месте - можно удалить вручную.')
    exit 0
}

# ------------------------------------------------------------- установка ---
$proc = Get-Process TubeMarking -ErrorAction SilentlyContinue
if ($proc) {
    if (-not $Force) {
        Write-Err 'TubeMarking запущен - закройте программу и повторите (или запустите с -Force).'
        exit 1
    }
    Write-Warn2 'TubeMarking запущен - закрываю принудительно (-Force).'
    try { $proc | Stop-Process -Force } catch { }
    Start-Sleep -Seconds 2
}

if (Test-Path -LiteralPath $temp) {
    if (Test-Junction $temp) {
        $cur = (Get-Item -LiteralPath $temp -Force).Target
        if ($cur -and (($cur -join '') -ieq $dst)) {
            Write-Ok ('Уже настроено: Temp -> ' + $dst)
            exit 0
        }
        Write-Warn2 ('Temp уже является ссылкой в другое место: ' + ($cur -join ''))
        Write-Note 'Ничего не меняю.'
        exit 1
    }
    Write-Note 'Удаляю обычную папку Temp (внутри только временные файлы TubeMarking)...'
    Remove-Item -LiteralPath $temp -Recurse -Force
}

New-Item -ItemType Directory -Path $dst -Force | Out-Null
New-Item -ItemType Directory -Path $base -Force | Out-Null
try {
    New-Item -ItemType Junction -Path $temp -Target $dst -ErrorAction Stop | Out-Null
} catch {
    Write-Err ('Не удалось создать junction: ' + $_.Exception.Message)
    Write-Note ('Создайте вручную: mklink /J "' + $temp + '" "' + $dst + '"')
    exit 1
}

# Проверка: запись через путь в "Документах" должна попасть в AppData.
$probeDir  = Join-Path $temp 'Images'
$probeFile = Join-Path $probeDir '_junction_test.txt'
New-Item -ItemType Directory -Path $probeDir -Force | Out-Null
Set-Content -LiteralPath $probeFile -Value 'ok' -Encoding ASCII
$ok = Test-Path -LiteralPath (Join-Path $dst 'Images\_junction_test.txt')
if ($ok) { Remove-Item -LiteralPath $probeFile -Force }

if (-not $ok) {
    Write-Err 'Ссылка создана, но запись через неё не попала в целевую папку.'
    exit 1
}

Write-Ok ('Готово: ' + $temp + ' -> ' + $dst)
Write-Note 'Временные PNG TubeMarking теперь физически лежат вне "Документов" и не попадают в синхронизацию.'
Write-Note 'Откат: temp-junction.cmd undo'
exit 0
