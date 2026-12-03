#nullable disable
using System;
using System.Runtime.InteropServices;

namespace SupremeVBE.Com
{
    [ComImport]
    [Guid("000C0351-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    internal interface ICommandBarButtonEvents
    {
        [DispId(1)]
        void Click(
            [MarshalAs(UnmanagedType.IDispatch)] object ctrl,
            [In, Out] ref bool cancelDefault);
    }

    [ComImport]
    [Guid("B196B284-BAB4-101A-B69C-00AA00341D07")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IConnectionPointContainer
    {
        void EnumConnectionPoints(out IntPtr enumerator);

        void FindConnectionPoint(ref Guid riid, out IConnectionPoint point);
    }

    [ComImport]
    [Guid("B196B286-BAB4-101A-B69C-00AA00341D07")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IConnectionPoint
    {
        void GetConnectionInterface(out Guid iid);

        void GetConnectionPointContainer(out IConnectionPointContainer container);

        void Advise([MarshalAs(UnmanagedType.IUnknown)] object sink, out int cookie);

        void Unadvise(int cookie);

        void EnumConnections(out IntPtr enumerator);
    }

    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    public sealed class MenuCommandSink : ICommandBarButtonEvents
    {
        private readonly Action _onClick;

        public MenuCommandSink(Action onClick)
        {
            if (onClick == null)
            {
                throw new ArgumentNullException(nameof(onClick));
            }

            _onClick = onClick;
        }

        public void Click(object ctrl, ref bool cancelDefault)
        {
            cancelDefault = false;
            _onClick();
        }
    }
}
