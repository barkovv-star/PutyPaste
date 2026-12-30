# PutyPaste — Ctrl+V (вставка из буфера) для PUTY Tube Marking Soft V2.0.3 (PT-1010)

**Репозиторий (открытый, можно скачивать и пользоваться):** https://github.com/barkovv-star/PutyPaste
Лицензия: [MIT](LICENSE).

> ⚠️ Неофициальное расширение. Не связано с производителем PUTY; используйте на свой риск.
> Проверено только на **PUTY Tube Marking Soft V2.0.3**.

Расширение добавляет в главное окно **PUTY Tube Marking Soft V2.0.3** вставку из буфера обмена по **Ctrl+V**:
строки буфера становятся **абзацами** (каждая маркировка — на своей строке), текст идёт в **«Линию 1»**;
колонки через TAB — в «Линии 1..4». Результат — как у «Импорт → Excel», но без Excel и без файла.
Паразитная первая ячейка **«Обозначение соединения»**, которую EPLAN дописывает к скопированному столбцу,
при вставке автоматически отбрасывается.

**Оригинальные файлы PUTY не изменяются.** В папку программы добавляются только два новых файла:
`PutyPaste.dll` и `TubeMarking.exe.config` (удаление — `uninstall.cmd`).

### Глубина надреза (Cut depth)

В новых документах PutyPaste заменяет штатный **0** на **−1** для серии P900
и тех вариантов P800, которые поддерживают отрицательную глубину. Для PT-1010
выберите подключённый принтер перед созданием документа. Если программа показывает
диапазон от 1 до 10, расширение оставляет заводскую настройку.
При первом открытии окна печати для нового документа расширение повторно проверяет
глубину и обновляет поле Cut depth. Ручной выбор, включая 0, сохраняется при повторном
открытии окна в том же документе. Для файлов с диска расширение глубину не меняет.

Чтобы обновить расширение, закройте TubeMarking и запустите `install.cmd`
от имени администратора. Установщик заменит DLL и конфигурацию PutyPaste.
В файле `TubeMarking.exe.config` рядом с `TubeMarking.exe` за глубину отвечает строка

```xml
<add key="PutyPaste.CutDepth" value="-1" />
```

Для изменения укажите целое число от −10 до 10. Для возврата к штатным настройкам
удалите эту строку. После изменения перезапустите программу, создайте новый документ
и проверьте Cut depth в окне печати. Перед тиражом проверьте надрез на обрезке материала.

### Что нового в 1.0.1

* EPLAN копирует столбец вместе с заголовком «Обозначение соединения» — эта паразитная первая ячейка
  теперь **автоматически удаляется** при вставке (проверено на реальном буфере: 24 строки → 23 маркировки).
* добавлен `temp-junction.cmd` — если «Документы» синхронизируются (Яндекс.Диск, OneDrive), он выносит
  папку `Temp` из «Документов» в `%LOCALAPPDATA%` и убирает бесконечные окна синхронизации.

> 📖 **Установка на второй компьютер (другой ПК) — [`INSTALL.md`](INSTALL.md)**

---

## Быстрый старт

```
install.cmd                 установить (найдёт папку TubeMarking сама)
check.cmd                   проверить установку
uninstall.cmd               удалить расширение
build.cmd                   пересобрать bin\PutyPaste.dll (нужен .NET Framework 4.x)
temp-junction.cmd           вынести Temp из «Документов» (если Документы синхронизируются)
```

Если TubeMarking установлен нестандартно: `install.cmd "C:\путь\к\TubeMarking"`.

Использование: **EPLAN → копировать столбец → открыть TubeMarking → Ctrl+V**.

---

## Как это работает

1. `TubeMarking.exe.config` (новый файл, в папке TubeMarking) подключает наш `AppDomainManager`
   (`<appDomainManagerAssembly>` / `<appDomainManagerType>` — штатный механизм .NET; сборки PUTY не правятся).
2. Фоновый поток ждёт окно (Win32 `EnumWindows` по PID; `Application.Current` из чужого потока недоступен —
   WPF кидает `InvalidOperationException`) и через `HwndSource.FromHwnd(...).Dispatcher` ставит обработчик в UI-поток:
   `MainWindow.AddHandler(UIElement.PreviewKeyDownEvent, …, handledEventsToo: true)`.
3. При **Ctrl+V** (если фокус не в `TextBox` — не редактируется ячейка/поле):
   * `Clipboard.GetText()` → `TsvParser` (TSV как в Excel: `\t`, кавычки, `""`, переводы строк в кавычках,
     хвостовые пустые строки отбрасываются);
   * `TsvParser.RemoveEplanHeader` — паразитная первая ячейка EPLAN («Обозначение соединения»,
     а также «Connection designation» / «Verbindungskennzeichen»; регистр, лишние пробелы и табы не важны)
     отбрасывается до импорта. Удаляется только первая непустая строка и только если **все** её непустые
     ячейки — такие заголовки, поэтому обычные маркировки не пострадают;
   * `DataTable` **точно как у диалога «Импорт Excel»**: колонки `IsSelected` (bool = true), `ID` (int), далее `A`, `B`, `C`, `D`;
   * вызывается **тот же код**, что в `MainWindow.ImportExcelMenuItem_Click`:
     `n = min(колонок, EditingDocument.MaxRowCount)`, при необходимости `MainWindow.AddColumn`,
     флаг `MainWindow.IsNendUpdated`, **`AppViewModel.Instance.ImportDataTable(dt, n)`**, затем `MainWindow.AutoBuildImages()`
     (приватные методы — через reflection);
   * настройки документа (материал, отрезка, шрифт, насыщенность…) **наследуются от текущего документа** — как при импорте Excel;
   * если документа нет — вызывается `CreateNewDocument()`.
4. Всю «логику TubeMarking» (очистка переводов строк, авто-подбор размера шрифта, лимиты 5000/4, обновление UI)
   делает само приложение.

---

## Использование

1. В EPLAN (или любом другом месте) скопировать столбец маркировок (Ctrl+C).
2. Открыть TubeMarking (если показан диалог «Новый документ» — выбрать серию, ОК; PT-1010 — это P800).
3. **Ctrl+V** — маркировки в таблице: каждый абзац — своя строка, текст в колонке «Линия 1».

Нюансы:
* EPLAN копирует столбец вместе с заголовком «Обозначение соединения» — эта первая ячейка при вставке
  удаляется автоматически (в таблице сразу идут маркировки: 95, 88, 77 …). Если такая строка стоит
  не первой или содержит не только заголовок — она остаётся как есть;
* фокус в редактируемой ячейке (F2 / двойной клик) → Ctrl+V вставляет текст в ячейку, как обычно;
* повторный Ctrl+V при несохранённых изменениях → штатный вопрос программы «File revised, save?» (как при импорте);
* в модальных диалогах Ctrl+V не перехватывается — только в главном окне;
* вставка **заменяет** содержимое документа (как импорт Excel), вставки в середину таблицы нет.

---

## Диагностика

Переменная окружения `PUTYPASTE_DUMP=1` перед запуском TubeMarking включает отладочный вывод в
`%LOCALAPPDATA%\PutyPaste\`: `diag.log` (события) и `last_paste.txt` (состояние документа после вставки).
Без этой переменной расширение ничего не пишет на диск и не обращается к сети.

---

## Если «Документы» синхронизируются (Яндекс.Диск, OneDrive, …)

TubeMarking держит временные картинки маркировок в `Документы\Puty\TubeMarking\Temp\Images`
(`20261229_Row1_<guid>.png`) и постоянно их создаёт и удаляет — при каждом пересчёте и при старте.
Путь зашит в программе (`Utils.dll`, `GetDocTempDir`), настройки «куда писать Temp» в TubeMarking нет.

Если папка «Документы» синхронизируется (например, Яндекс.Диск подключает её как свою папку
«Документы»), клиент синхронизации видит бесконечную череду «создан / удалён»: грузит каждый PNG
в облако и показывает предупреждение «файлы удалены локально — удалять их с Диска или нет».
Скрытые/системные атрибуты на папку не помогают (проверено: Яндекс.Диск синхронизирует и их).

Решение — вынести `Temp` из «Документов» через NTFS-junction (проверено на Яндекс.Диске 3.2.53):

```
temp-junction.cmd            Temp -> %LOCALAPPDATA%\Puty\TubeMarking\DocTemp
temp-junction.cmd undo       откат (Temp снова обычная папка)
temp-junction.cmd -Force     при необходимости принудительно закрыть TubeMarking
```

TubeMarking перед этим закрыть. Программа продолжает писать «в свой путь», а физически файлы лежат
в AppData — синхронизация их не видит, окна прекращаются. Ссылку TubeMarking при старте не ломает
(чистит только содержимое Temp). Откат — `temp-junction.cmd undo`.

---

## Проверено на TubeMarking Soft V2.0.3

| Тест | Результат |
|---|---|
| Столбец из 3 марок (кириллица) | 3 абзаца, текст в «Линии 1», авто-шрифт 5 (Tube4, 1 линия), `CurrentMaxRowCount=1` |
| Столбец из EPLAN: `Обозначение соединения` + 23 маркировки | заголовок отброшен, 23 абзаца, первая марка `95` |
| «Документы» синхронизируются (Яндекс.Диск 3.2.53) | `temp-junction.cmd`: PNG уходят в `%LOCALAPPDATA%\Puty\TubeMarking\DocTemp`, alert'ы `deleted_locally` и `op_upload` по `Puty/TubeMarking` исчезли |
| TSV 3×2 | 3 абзаца × 2 линии, `CurrentMaxRowCount=2`, шрифт 2 |
| Ячейка `"multi\nline"`, `"say ""hi"""` | `multiline`, `say "hi"` (перевод строки удалён, `""` → `"`) |
| UI Automation | в таблице реально 3 строки, видны «Line 1», «Line 2» |
| MD5 40 исходных файлов `TubeMarking_v2.0` до/после | без изменений |

Требуется **именно V2.0.3** (на старой 1.4.1 другие сборки — не подходит).

---

## Состав репозитория

```
README.md                 это описание
INSTALL.md                гид по установке (в т.ч. на второй компьютер)
LICENSE                   лицензия MIT
TubeMarking.exe.config    шаблон конфига .NET (копируется в папку TubeMarking)
bin\PutyPaste.dll         готовое расширение (проверенная сборка, версия 1.0.1)
sources\
  DomainManager.cs        AppDomainManager + обработчик Ctrl+V
  PasteService.cs         буфер → DataTable → AppViewModel.ImportDataTable
  TsvParser.cs            разбор TSV из буфера + удаление заголовка EPLAN
  Diag.cs                 диагностика (PUTYPASTE_DUMP=1)
  AssemblyInfo.cs
build.cmd                 сборка DLL через csc.exe (.NET Framework 4.x)
install.cmd / uninstall.cmd / check.cmd
find-tubemarking.ps1      поиск папки TubeMarking (реестр / рядом)
temp-junction.cmd         вынос папки Temp из «Документов» (если Документы синхронизируются)
temp-junction.ps1         сам скрипт junction/откат (запускается через temp-junction.cmd)
.gitignore
```

Файлов и бинарников PUTY в репозитории нет — только наш код и документация по установке.

---

## Лицензия и отказ от ответственности

Код и скрипты — под лицензией **MIT** (см. [LICENSE](LICENSE)): можно свободно использовать, копировать,
изменять и распространять. ПО даётся «как есть», без гарантий; автор не отвечает за возможные потери данных
или проблемы с оборудованием. Расширение неофициальное, не связано с PUTY и не изменяет оригинальные
файлы программы. Перед использованием на ответственном участке сделайте резервную копию документов.

---

## English summary

**PutyPaste** adds real **Ctrl+V (clipboard paste)** to the main window of **PUTY Tube Marking Soft V2.0.3**
(PT-1010). A copied column of markings (e.g. from EPLAN) becomes paragraphs — one marking per row, text in
"Line 1" (tab-separated columns go to Lines 1..4). It behaves exactly like the built-in "Import → Excel",
but without Excel files. The parasitic leading EPLAN header cell ("Обозначение соединения" /
"Connection designation") is dropped automatically when pasting.

Install (Windows, .NET Framework 4.x; tested on V2.0.3 only): run `install.cmd` (it locates the TubeMarking
folder automatically, or use `install.cmd "C:\path\to\TubeMarking"`), then `check.cmd`, restart TubeMarking.
Only two new files are added to the TubeMarking folder (`PutyPaste.dll`, `TubeMarking.exe.config`);
original PUTY files are not modified. Remove with `uninstall.cmd`.

**If your Documents folder is synced** (Yandex.Disk, OneDrive, …): TubeMarking constantly creates and
deletes preview PNGs in `Documents\Puty\TubeMarking\Temp\Images`, and the sync client keeps asking
"files were deleted locally — delete them from the cloud?". Run `temp-junction.cmd` (close TubeMarking
first): it replaces that `Temp` folder with an NTFS junction to `%LOCALAPPDATA%\Puty\TubeMarking\DocTemp`,
so the temp files never reach the synced folder. Undo: `temp-junction.cmd undo`.

Unofficial extension, not affiliated with PUTY. MIT license, provided "as is", no warranty.
