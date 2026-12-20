using System;
using System.IO;
using System.Text;
using TubeMarking.Models;
using TubeMarking.ViewModels;

namespace PutyPaste
{
    /// <summary>
    /// Диагностика: при переменной окружения PUTYPASTE_DUMP=1 сохраняет
    /// состояние активного документа в %LOCALAPPDATA%\PutyPaste\last_paste.txt.
    /// Нужна только для проверки/отладки, в обычной работе ничего не пишет.
    /// </summary>
    public static class Diag
    {
        /// <summary>Пишет строку в %LOCALAPPDATA%\PutyPaste\diag.log (только при PUTYPASTE_DUMP=1).</summary>
        public static void Log(string msg)
        {
            string flag = Environment.GetEnvironmentVariable("PUTYPASTE_DUMP");
            if (string.IsNullOrEmpty(flag)) return;
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PutyPaste");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "diag.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + msg + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch { }
        }

        public static void DumpIfRequested()
        {
            string flag = Environment.GetEnvironmentVariable("PUTYPASTE_DUMP");
            if (string.IsNullOrEmpty(flag)) return;
            try
            {
                AppViewModel app = AppViewModel.Instance;
                if (app == null || app.EditingDocument == null) return;
                DocumentViewModel doc = app.EditingDocument;
                Document model = doc.Model;

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("MaxRowCount=" + doc.MaxRowCount);
                sb.AppendLine("CurrentMaxRowCount=" + doc.CurrentMaxRowCount);
                if (model != null)
                {
                    sb.AppendLine("Material=" + model.Material);
                    sb.AppendLine("HalfCutMode=" + model.HalfCutMode
                        + "; HalfCutDepth=" + model.HalfCutDepth
                        + "; Margin=" + Fmt(model.Margin)
                        + "; TextAlignment=" + ((int)model.TextAlignment)
                        + "; Series=" + model.TubePrinterSeries
                        + "; FontFamily=" + (model.FontFamily == null ? "<null>" : model.FontFamily)
                        + "; Density=" + (model.Density.HasValue ? model.Density.Value.ToString() : "null"));
                    if (model.Paragraphs != null)
                    {
                        sb.AppendLine("Paragraphs=" + model.Paragraphs.Count);
                        for (int i = 0; i < model.Paragraphs.Count; i++)
                        {
                            Paragraph p = model.Paragraphs[i];
                            sb.Append("P" + (i + 1) + ": ");
                            if (p.Rows != null)
                            {
                                for (int r = 0; r < p.Rows.Count; r++)
                                {
                                    string t = (p.Rows[r] == null) ? "" : (p.Rows[r].Text ?? "");
                                    sb.Append("[" + t + "]");
                                }
                            }
                            sb.AppendLine(" len=" + (p.Length.HasValue ? Fmt(p.Length.Value) : "auto")
                                + " fs=" + p.FontSize + " rc=" + p.RepeatCount);
                        }
                    }
                }

                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PutyPaste");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "last_paste.txt"), sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        private static string Fmt(double d)
        {
            return d.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
