using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SupremeVBE.Diagnostics;

namespace SupremeVBE.UI
{
    [ComVisible(true)]
    [Guid(AddInIds.ToolWindowClsid)]
    [ProgId(AddInIds.ToolWindowProgId)]
    [ClassInterface(ClassInterfaceType.AutoDispatch)]
    public sealed class ToolWindowHost : UserControl
    {
        private readonly PlaceholderPanel _panel;
        private ParentWindowSizer? _sizer;

        public ToolWindowHost()
        {
            Dock = DockStyle.Fill;
            _panel = new PlaceholderPanel { Dock = DockStyle.Fill };
            Controls.Add(_panel);
        }

        public void SetStatus(string status)
        {
            _panel.SetStatus(status);
        }

        public void AttachSizer()
        {
            if (_sizer != null || !IsHandleCreated)
            {
                return;
            }

            IntPtr parent = NativeMethods.GetParent(Handle);
            if (parent == IntPtr.Zero)
            {
                return;
            }

            _sizer = new ParentWindowSizer(this, parent);
            _sizer.Sync();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                AttachSizer();
            }
            catch (Exception ex)
            {
                AddInLog.Error("ツールウィンドウの親ウィンドウへ接続できませんでした。", ex);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _sizer != null)
            {
                _sizer.ReleaseHandle();
                _sizer = null;
            }

            base.Dispose(disposing);
        }
    }
}
