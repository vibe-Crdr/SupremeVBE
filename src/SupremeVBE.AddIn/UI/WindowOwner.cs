using System;
using System.Windows.Forms;

namespace SupremeVBE.UI
{
    internal sealed class WindowOwner : IWin32Window
    {
        public WindowOwner(IntPtr handle)
        {
            Handle = handle;
        }

        public IntPtr Handle { get; private set; }
    }
}
