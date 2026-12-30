using System;
using System.Configuration;
using System.Windows;
using Print.Printers;
using TubeMarking.Models;
using TubeMarking.ViewModels;

namespace PutyPaste
{
    internal static class CutDepthDefaults
    {
        private static bool printDialogSeen;

        public static void Attach()
        {
            int depth;
            if (!int.TryParse(ConfigurationManager.AppSettings["PutyPaste.CutDepth"], out depth)
                || depth < -10 || depth > 10) return;

            var app = AppViewModel.Instance;
            if (app == null) return;
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
                new RoutedEventHandler(delegate(object sender, RoutedEventArgs e)
                {
                    var print = ((Window)sender).DataContext as PrintViewModel;
                    if (print == null) return;
                    try { OnPrintLoaded(print, depth); }
                    catch (Exception ex) { Diag.Log("Print depth: " + ex.Message); }
                }));
            Document previous = null;
            app.PropertyChanged += delegate(object sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName == "EditingDocument") Apply(app, depth, ref previous);
            };
            Apply(app, depth, ref previous);
        }

        private static void OnPrintLoaded(PrintViewModel print, int depth)
        {
            var doc = print.Document;
            if (doc == null || doc != AppViewModel.Instance.EditingDocument ||
                !string.IsNullOrEmpty(doc.FilePath) || printDialogSeen) return;
            printDialogSeen = true;

            // Здесь уже известен диапазон подключённого принтера и созданы привязки WPF.
            if (depth < print.MinHalfCutDepth || depth > print.MaxHalfCutDepth) return;
            if (print.HalfCutDepth == 0)
            {
                if (AppViewModel.Instance.IsP900() || (AppViewModel.Instance.SelectedPrinter == null &&
                    doc.DocumentSeries == TubePrinterSeries.P900))
                    doc.Model.TempHalfCutDepth = depth;
                else
                    doc.Model.HalfCutDepth = depth;
            }
            print.OnPropertyChanged("HalfCutDepth");
            Diag.Log("Print depth: " + print.HalfCutDepth);
        }

        private static void Apply(AppViewModel app, int depth, ref Document previous)
        {
            try
            {
                var doc = app.EditingDocument;
                var old = previous;
                var model = previous = doc == null ? null : doc.Model;
                // Импорт заменяет модель, но должен сохранить ручной выбор в окне печати.
                if (doc != null && !doc.IsChanged) printDialogSeen = false;
                if (model == null || !string.IsNullOrEmpty(doc.FilePath) || model.TempHalfCutDepth.HasValue) return;
                if (doc.IsChanged)
                {
                    // При импорте (включая Ctrl+V) PUTY копирует только основное поле.
                    if (old != null && old.TubePrinterSeries == TubePrinterSeries.P900
                        && model.TubePrinterSeries == old.TubePrinterSeries && model.HalfCutDepth == old.HalfCutDepth)
                        model.TempHalfCutDepth = old.TempHalfCutDepth;
                    return;
                }
                if (model.HalfCutDepth != 0) return;

                // Запись прямо в модель не помечает пустой документ как изменённый.
                if (model.TubePrinterSeries == TubePrinterSeries.P900)
                {
                    // При печати P900 читает временное поле, редактор читает основное.
                    model.TempHalfCutDepth = depth;
                    model.HalfCutDepth = depth;
                }
                else if (model.TubePrinterSeries == TubePrinterSeries.P800 &&
                         (app.IsNewP800() || app.IsNewNewP800() || app.SelectedPrinter is HalfNewP800))
                {
                    model.HalfCutDepth = depth;
                }
            }
            catch (Exception ex) { Diag.Log("Cut depth: " + ex.Message); }
        }
    }
}
