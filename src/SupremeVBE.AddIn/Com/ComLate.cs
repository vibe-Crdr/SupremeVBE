using System;
using System.Globalization;
using System.Reflection;

namespace SupremeVBE.Com
{
    internal static class ComLate
    {
        private const BindingFlags GetFlags =
            BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance;

        private const BindingFlags SetFlags =
            BindingFlags.SetProperty | BindingFlags.Public | BindingFlags.Instance;

        private const BindingFlags CallFlags =
            BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.Instance;

        public static object Get(object target, string name)
        {
            object? value = Invoke(target, name, GetFlags, null);
            if (value == null)
            {
                throw new InvalidOperationException("COM property '" + name + "' returned null.");
            }

            return value;
        }

        public static object Item(object target, object index)
        {
            object? value = Invoke(target, "Item", GetFlags, new[] { index });
            if (value == null)
            {
                throw new InvalidOperationException("COM Item returned null.");
            }

            return value;
        }

        public static void Set(object target, string name, object value)
        {
            Invoke(target, name, SetFlags, new[] { value });
        }

        public static object? Call(object target, string name, params object[] args)
        {
            return Invoke(target, name, CallFlags, args);
        }

        private static object? Invoke(object target, string name, BindingFlags flags, object[]? args)
        {
            return target.GetType().InvokeMember(
                name,
                flags,
                null,
                target,
                args,
                CultureInfo.InvariantCulture);
        }
    }
}
