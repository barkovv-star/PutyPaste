using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using TubeMarking.Models;
using TubeMarking.ViewModels;

namespace PutyPaste
{
    /// <summary>
    /// Вставка из буфера в TubeMarking: использует те же методы, что и штатный
    /// «Импорт → Excel» (AppViewModel.ImportDataTable + MainWindow.AddColumn/AutoBuildImages).
    /// </summary>
    public static class PasteService
    {
        public static void PasteClipboardIntoDocument(Window win)
        {
            string text = null;
            if (Clipboard.ContainsText()) text = Clipboard.GetText();
            Diag.Log("Paste: clipboard text length=" + (text == null ? -1 : text.Length));
            if (string.IsNullOrEmpty(text)) return;

            List<string[]> rows = TsvParser.Parse(text);
            Diag.Log("Paste: rows=" + rows.Count + " cols=" + TsvParser.MaxColumns(rows));

            // EPLAN копирует столбец вместе с заголовком «Обозначение соединения» —
            // эта первая ячейка паразитная, в TubeMarking она не нужна.
            if (TsvParser.RemoveEplanHeader(rows))
            {
                Diag.Log("Paste: EPLAN header row removed, rows=" + rows.Count);
            }
            if (rows.Count == 0) return;

            int cols = TsvParser.MaxColumns(rows);
            if (cols > 4) cols = 4;      // в абзаце 4 линии
            if (cols < 1) cols = 1;

            AppViewModel app = AppViewModel.Instance;
            if (app == null) { Diag.Log("Paste: AppViewModel.Instance == null"); return; }

            if (app.EditingDocument == null)
            {
                Diag.Log("Paste: EditingDocument == null -> CreateNewDocument");
                Invoke(app, "CreateNewDocument", new object[0]);
            }
            DocumentViewModel doc = app.EditingDocument;
            if (doc == null) { Diag.Log("Paste: EditingDocument still null"); return; }

            DataTable dt = BuildTable(rows, cols);

            int maxRowCount = doc.MaxRowCount;
            int curMax = doc.CurrentMaxRowCount;
            int n = Math.Min(dt.Columns.Count - 2, maxRowCount);
            if (n < 1) n = 1;
            Diag.Log("Paste: maxRowCount=" + maxRowCount + " curMax=" + curMax + " n=" + n);

            SetField(win, "IsNendUpdated", false);
            try
            {
                if (curMax > n) Invoke(win, "AddColumn", new object[] { n - curMax });
                app.ImportDataTable(dt, n);
                Diag.Log("Paste: ImportDataTable done");
            }
            finally
            {
                SetField(win, "IsNendUpdated", true);
            }

            Invoke(win, "AutoBuildImages", new object[0]);

            Diag.DumpIfRequested();
        }

        private static DataTable BuildTable(List<string[]> rows, int cols)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("IsSelected", typeof(bool));
            dt.Columns.Add("ID", typeof(int));
            for (int c = 0; c < cols; c++)
            {
                dt.Columns.Add(((char)('A' + c)).ToString(), typeof(string));
            }

            int id = 1;
            for (int r = 0; r < rows.Count; r++)
            {
                DataRow dr = dt.NewRow();
                dr["IsSelected"] = true;
                dr["ID"] = id++;
                for (int c = 0; c < cols; c++)
                {
                    string v = (c < rows[r].Length) ? rows[r][c] : null;
                    dr[c + 2] = v ?? string.Empty;
                }
                dt.Rows.Add(dr);
            }
            return dt;
        }

        private static void Invoke(object target, string method, object[] args)
        {
            if (target == null) return;
            MethodInfo mi = target.GetType().GetMethod(method,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi != null) mi.Invoke(target, args);
        }

        private static void SetField(object target, string field, object value)
        {
            if (target == null) return;
            FieldInfo fi = target.GetType().GetField(field,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fi != null) fi.SetValue(target, value);
        }
    }
}
