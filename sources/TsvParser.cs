using System;
using System.Collections.Generic;
using System.Text;

namespace PutyPaste
{
    /// <summary>
    /// Разбор текста из буфера обмена (TSV, как копирует Excel/EPLAN):
    /// колонки — TAB, строки — CRLF/LF/CR, ячейки в кавычках с "" внутри.
    /// </summary>
    public static class TsvParser
    {
        /// <summary>
        /// Заголовки столбцов, которые EPLAN дописывает в начало скопированного столбца
        /// (например «Обозначение соединения»). Такая первая строка буфера — паразитная,
        /// при вставке в TubeMarking она не нужна и удаляется.
        /// </summary>
        private static readonly string[] EplanHeaderLabels = new string[]
        {
            "Обозначение соединения",
            "Connection designation",
            "Verbindungskennzeichen"
        };

        public static List<string[]> Parse(string text)
        {
            List<string[]> rows = new List<string[]>();
            if (text == null) return rows;
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            if (text.Length == 0) return rows;

            List<string> row = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool inQuotes = false;
            bool any = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else
                    {
                        cell.Append(c);
                    }
                    continue;
                }

                if (c == '"' && cell.Length == 0)
                {
                    inQuotes = true;
                    any = true;
                }
                else if (c == '\t')
                {
                    row.Add(cell.ToString());
                    cell.Length = 0;
                    any = true;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    row.Add(cell.ToString());
                    cell.Length = 0;
                    rows.Add(row.ToArray());
                    row.Clear();
                    any = false;
                }
                else
                {
                    cell.Append(c);
                    any = true;
                }
            }

            if (cell.Length > 0 || row.Count > 0 || any || inQuotes)
            {
                row.Add(cell.ToString());
                rows.Add(row.ToArray());
            }

            // Хвостовые пустые строки (завершающий перевод строки) не нужны.
            while (rows.Count > 0 && IsEmptyRow(rows[rows.Count - 1]))
            {
                rows.RemoveAt(rows.Count - 1);
            }
            return rows;
        }

        public static bool IsEmptyRow(string[] r)
        {
            if (r == null) return true;
            for (int i = 0; i < r.Length; i++)
            {
                if (!string.IsNullOrEmpty(r[i])) return false;
            }
            return true;
        }

        /// <summary>
        /// Убирает из разобранного буфера паразитную первую строку-заголовок EPLAN
        /// («Обозначение соединения» и её локализованные варианты).
        /// Удаляется только первая непустая строка, и только если все её непустые
        /// ячейки — такие заголовки (обычные маркировки не затрагиваются).
        /// </summary>
        /// <returns>true, если строка-заголовок была удалена.</returns>
        public static bool RemoveEplanHeader(List<string[]> rows)
        {
            if (rows == null || rows.Count == 0) return false;

            int idx = 0;
            while (idx < rows.Count && IsEmptyRow(rows[idx])) idx++;
            if (idx >= rows.Count) return false;
            if (!IsEplanHeaderRow(rows[idx])) return false;

            rows.RemoveAt(idx);
            return true;
        }

        private static bool IsEplanHeaderRow(string[] r)
        {
            if (r == null) return false;
            bool hasValue = false;
            for (int i = 0; i < r.Length; i++)
            {
                string v = r[i];
                if (string.IsNullOrEmpty(v)) continue;
                if (string.IsNullOrWhiteSpace(v)) continue;
                hasValue = true;
                if (!IsEplanHeaderLabel(v)) return false;
            }
            return hasValue;
        }

        private static bool IsEplanHeaderLabel(string v)
        {
            string s = NormalizeLabel(v);
            if (s.Length == 0) return false;
            for (int i = 0; i < EplanHeaderLabels.Length; i++)
            {
                if (string.Equals(s, NormalizeLabel(EplanHeaderLabels[i]), StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>
        /// Убирает пробелы/невидимые символы: EPLAN иногда добавляет их вокруг текста
        /// и внутри заголовка, сравнивать посимвольно «как есть» нельзя.
        /// </summary>
        private static string NormalizeLabel(string v)
        {
            if (string.IsNullOrEmpty(v)) return string.Empty;
            StringBuilder sb = new StringBuilder(v.Length);
            for (int i = 0; i < v.Length; i++)
            {
                char c = v[i];
                if (char.IsWhiteSpace(c) || char.IsControl(c)) continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        public static int MaxColumns(List<string[]> rows)
        {
            int n = 0;
            if (rows == null) return n;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null && rows[i].Length > n) n = rows[i].Length;
            }
            return n;
        }
    }
}
