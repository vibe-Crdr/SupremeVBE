using System;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using SupremeVBE.Com;
using SupremeVBE.Diagnostics;

namespace SupremeVBE.UI
{
    internal sealed class ToolWindowController
    {
        private const int MinimumWidth = 320;
        private const int MinimumHeight = 200;

        private readonly object _vbe;
        private readonly object _addIn;
        private object _toolWindow;
        private object _toolWindowDocument;
        private Form _fallback;

        public ToolWindowController(object vbe, object addIn)
        {
            if (vbe == null)
            {
                throw new ArgumentNullException("vbe");
            }

            if (addIn == null)
            {
                throw new ArgumentNullException("addIn");
            }

            _vbe = vbe;
            _addIn = addIn;
        }

        public void Show()
        {
            if (_toolWindow != null)
            {
                try
                {
                    ComLate.Set(_toolWindow, "Visible", true);
                    return;
                }
                catch (Exception ex)
                {
                    AddInLog.Error("既存のツールウィンドウを表示できませんでした。", ex);
                }
            }

            if (_fallback != null && !_fallback.IsDisposed)
            {
                _fallback.Show();
                _fallback.Activate();
                return;
            }

            try
            {
                ShowDockable();
            }
            catch (Exception ex)
            {
                AddInLog.Error("CreateToolWindow に失敗したため、別ウィンドウに切り替えます。", ex);
                if (_toolWindow == null)
                {
                    ShowFallback();
                }
            }
        }

        public void ShowAbout()
        {
            string text = "SupremeVBE " + AddInIds.Version
                + Environment.NewLine + Environment.NewLine
                + AddInIds.Description
                + Environment.NewLine + Environment.NewLine
                + "ログ: " + AddInLog.FilePath;
            IntPtr owner = MainWindowHandle;
            if (owner == IntPtr.Zero)
            {
                MessageBox.Show(text, "SupremeVBE", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            MessageBox.Show(new WindowOwner(owner), text, "SupremeVBE", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public void Close()
        {
            if (_toolWindow != null)
            {
                try
                {
                    ComLate.Set(_toolWindow, "Visible", false);
                }
                catch (Exception ex)
                {
                    AddInLog.Info("ツールウィンドウを隠せませんでした。" + ex.Message);
                }
            }

            if (_fallback != null && !_fallback.IsDisposed)
            {
                try
                {
                    _fallback.Close();
                }
                catch (Exception ex)
                {
                    AddInLog.Info("フォールバックウィンドウを閉じられませんでした。" + ex.Message);
                }
            }

            _toolWindow = null;
            _toolWindowDocument = null;
            _fallback = null;
        }

        private void ShowDockable()
        {
            object windows = ComLate.Get(_vbe, "Windows");
            object document = null;
            object[] args =
            {
                _addIn,
                AddInIds.ToolWindowProgId,
                "SupremeVBE",
                AddInIds.ToolWindowPosition,
                document
            };
            ParameterModifier[] modifiers = { new ParameterModifier(5) };
            modifiers[0][4] = true;

            object window = windows.GetType().InvokeMember(
                "CreateToolWindow",
                BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.Instance,
                null,
                windows,
                args,
                modifiers,
                CultureInfo.InvariantCulture,
                null);
            if (window == null)
            {
                throw new InvalidOperationException("CreateToolWindow が null を返しました。");
            }

            _toolWindow = window;
            _toolWindowDocument = args[4];
            ComLate.Set(window, "Visible", true);
            TrySetMinimumSize(window);
            ToolWindowHost host = _toolWindowDocument as ToolWindowHost;
            if (host != null)
            {
                host.SetStatus("VBE のツールウィンドウとして開きました。枠をドラッグするとドッキングできます。");
                host.AttachSizer();
            }
            else
            {
                AddInLog.Info("CreateToolWindow の文書オブジェクトを ToolWindowHost として受け取れませんでした。");
            }
        }

        private void ShowFallback()
        {
            var panel = new PlaceholderPanel { Dock = DockStyle.Fill };
            panel.SetStatus("CreateToolWindow が使えなかったため、VBE に従属する別ウィンドウで開いています。");
            var form = new Form
            {
                Text = "SupremeVBE",
                Width = 440,
                Height = 320,
                StartPosition = FormStartPosition.CenterScreen,
                ShowInTaskbar = false
            };
            form.Controls.Add(panel);
            form.FormClosed += delegate
            {
                if (ReferenceEquals(_fallback, form))
                {
                    _fallback = null;
                }
            };

            IntPtr owner = MainWindowHandle;
            if (owner == IntPtr.Zero)
            {
                form.Show();
            }
            else
            {
                form.Show(new WindowOwner(owner));
            }

            _fallback = form;
        }

        private IntPtr MainWindowHandle
        {
            get
            {
                try
                {
                    object mainWindow = ComLate.Get(_vbe, "MainWindow");
                    object hwnd = ComLate.Get(mainWindow, "HWnd");
                    return HwndFromCom(hwnd);
                }
                catch (Exception ex)
                {
                    AddInLog.Info("VBE のメインウィンドウハンドルを読めませんでした。" + ex.Message);
                    return IntPtr.Zero;
                }
            }
        }

        private static IntPtr HwndFromCom(object value)
        {
            // VBIDE exposes HWnd as a 32-bit LONG. Keep a 64-bit value when COM returns one.
            // C# 5 has no type-pattern switch, so the COM numeric kinds are tested in order.
            if (value is int)
            {
                return new IntPtr((int)value);
            }

            if (value is long)
            {
                return new IntPtr((long)value);
            }

            return new IntPtr(Convert.ToInt64(value, CultureInfo.InvariantCulture));
        }

        private static void TrySetMinimumSize(object window)
        {
            try
            {
                int width = Convert.ToInt32(ComLate.Get(window, "Width"), CultureInfo.InvariantCulture);
                int height = Convert.ToInt32(ComLate.Get(window, "Height"), CultureInfo.InvariantCulture);
                if (width < MinimumWidth)
                {
                    ComLate.Set(window, "Width", MinimumWidth);
                }

                if (height < MinimumHeight)
                {
                    ComLate.Set(window, "Height", MinimumHeight);
                }
            }
            catch (Exception ex)
            {
                AddInLog.Info("ツールウィンドウの初期サイズはそのままにします。" + ex.Message);
            }
        }
    }
}
