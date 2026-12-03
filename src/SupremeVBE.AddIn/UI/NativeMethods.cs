using System;
using System.Runtime.InteropServices;

namespace SupremeVBE.UI
{
    internal static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", SetLastError = false)]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = false)]
        public static extern bool GetClientRect(IntPtr hWnd, out Rect lpRect);
    }
}
