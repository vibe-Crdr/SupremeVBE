using System;
using System.Drawing;
using System.Windows.Forms;
using SupremeVBE.Diagnostics;

namespace SupremeVBE.UI
{
    /// <summary>
    /// Sizes the ActiveX host to its VBE parent. CreateToolWindow does not
    /// reliably resize a .NET UserControl on its own.
    /// </summary>
    internal sealed class ParentWindowSizer : NativeWindow
    {
        private const int WmSize = 0x0005;
        private readonly Control _child;

        public ParentWindowSizer(Control child, IntPtr parent)
        {
            _child = child;
            AssignHandle(parent);
        }

        public void Sync()
        {
            NativeMethods.Rect rect;
            if (!NativeMethods.GetClientRect(Handle, out rect))
            {
                return;
            }

            Apply(rect.Right - rect.Left, rect.Bottom - rect.Top);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmSize)
            {
                try
                {
                    Sync();
                }
                catch (Exception ex)
                {
                    AddInLog.Error("ツールウィンドウのサイズ変更に失敗しました。", ex);
                }
            }

            base.WndProc(ref m);
        }

        private void Apply(int width, int height)
        {
            if (width <= 0 || height <= 0 || _child.IsDisposed)
            {
                return;
            }

            _child.Bounds = new Rectangle(0, 0, width, height);
        }
    }
}
