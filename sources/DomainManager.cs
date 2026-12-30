using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace PutyPaste
{
    /// <summary>
    /// Точка входа расширения. Подключается через TubeMarking.exe.config
    /// (appDomainManagerAssembly / appDomainManagerType) — оригинальные сборки PUTY не изменяются.
    /// Добавляет обработчик Ctrl+V в главное окно TubeMarking.
    /// </summary>
    public class DomainManager : AppDomainManager
    {
        private static int _attached;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        public override void InitializeNewDomain(AppDomainSetup appDomainInfo)
        {
            try { base.InitializeNewDomain(appDomainInfo); }
            catch { }
            Diag.Log("DomainManager.InitializeNewDomain");
            try
            {
                Thread t = new Thread(WatcherLoop);
                t.IsBackground = true;
                t.Name = "PutyPaste.Watcher";
                t.Start();
            }
            catch { }
        }

        /// <summary>
        /// Ждём появления окна WPF у нашего процесса. Обращаться к Application.Current
        /// из фонового потока нельзя (WPF требует UI-поток), поэтому ищем окно через Win32
        /// и маршалим установку обработчика в диспетчер этого окна.
        /// </summary>
        private static void WatcherLoop()
        {
            for (int i = 0; i < 1800 && _attached == 0; i++)   // до ~3 минут
            {
                try { TryPostInstall(); }
                catch { }
                Thread.Sleep(100);
            }
            if (_attached == 0) Diag.Log("Watcher: timeout (window not found)");
        }

        private static void TryPostInstall()
        {
            uint myPid = (uint)Process.GetCurrentProcess().Id;
            List<IntPtr> hwnds = new List<IntPtr>();

            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid == myPid && IsWindowVisible(h)) hwnds.Add(h);
                return true;
            }, IntPtr.Zero);

            for (int i = 0; i < hwnds.Count; i++)
            {
                HwndSource src = null;
                try { src = HwndSource.FromHwnd(hwnds[i]); }
                catch { }
                if (src == null) continue;
                Dispatcher d = src.Dispatcher;
                if (d == null) continue;
                d.BeginInvoke(DispatcherPriority.Normal, (Action)(delegate { Install(); }));
                return;
            }
        }

        /// <summary>Выполняется в UI-потоке TubeMarking.</summary>
        private static void Install()
        {
            if (_attached != 0) return;
            try
            {
                Application app = Application.Current;
                if (app == null) return;
                Window w = app.MainWindow;
                if (w == null) return;

                w.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnPreviewKeyDown), true);
                _attached = 1;
                Diag.Log("Watcher: PreviewKeyDown attached to " + w.GetType().FullName);
                CutDepthDefaults.Attach();
            }
            catch { }
        }

        private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                Diag.Log("PreviewKeyDown: Key=" + e.Key + " Modifiers=" + Keyboard.Modifiers);
                if (e.Key != Key.V) return;

                ModifierKeys m = Keyboard.Modifiers;
                if ((m & ModifierKeys.Control) != ModifierKeys.Control) return;
                if ((m & (ModifierKeys.Alt | ModifierKeys.Shift | ModifierKeys.Windows)) != ModifierKeys.None) return;

                // В редактируемой ячейке (TextBox) не мешаем обычной вставке текста.
                if (IsTextInputFocused()) return;

                e.Handled = true;
                PasteService.PasteClipboardIntoDocument(sender as Window);
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show("PutyPaste (Ctrl+V): " + ex.Message, "PutyPaste",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch { }
            }
        }

        private static bool IsTextInputFocused()
        {
            IInputElement f = Keyboard.FocusedElement;
            if (f == null) return false;
            if (f is TextBoxBase) return true;
            if (f is PasswordBox) return true;
            return false;
        }
    }
}
