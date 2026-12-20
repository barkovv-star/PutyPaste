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
