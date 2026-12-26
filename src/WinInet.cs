using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SkydiveProxyFix
{
    internal static class WinInet
    {
        private const int PerConnectionOption = 75;
        private const int Flags = 1;
        private const int FlagsUI = 10;
        private const int SettingsChanged = 39;
        private const int Refresh = 37;

        // The native union is eight bytes, with pointer alignment on x64.
        [StructLayout(LayoutKind.Explicit)]
        private struct OptionValue
        {
            [FieldOffset(0)] public int Number;
            [FieldOffset(0)] public IntPtr Text;
            [FieldOffset(0)] public System.Runtime.InteropServices.ComTypes.FILETIME Time;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Option
        {
            public int Kind;
            public OptionValue Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct OptionList
        {
            public int Size;
            public IntPtr Connection;
            public int Count;
            public int Error;
            public IntPtr Options;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ProxyConfig
        {
            public int AutoDetect;
            public IntPtr AutoConfigUrl;
            public IntPtr Proxy;
            public IntPtr Bypass;
        }

        [DllImport("wininet.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool InternetQueryOptionW(IntPtr handle, int option, ref OptionList list, ref int size);

        [DllImport("wininet.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool InternetSetOptionW(IntPtr handle, int option, ref OptionList list, int size);

        [DllImport("wininet.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool InternetSetOptionW(IntPtr handle, int option, IntPtr buffer, int size);

        [DllImport("winhttp.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool WinHttpGetIEProxyConfigForCurrentUser(out ProxyConfig config);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr GlobalFree(IntPtr memory);

        internal static int ReadFlags()
        {
            return AccessFlags(null);
        }

        internal static void SetFlags(int flags)
        {
            AccessFlags(flags);
            // The flags may already have changed if either notification fails.
            int error = 0;
            if (!InternetSetOptionW(IntPtr.Zero, SettingsChanged, IntPtr.Zero, 0))
                error = Marshal.GetLastWin32Error();
            if (!InternetSetOptionW(IntPtr.Zero, Refresh, IntPtr.Zero, 0))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            if (error != 0) throw new Win32Exception(error);
        }

        private static int AccessFlags(int? newFlags)
        {
            var options = new Option[1];
            var pinned = GCHandle.Alloc(options, GCHandleType.Pinned);
            try
            {
                // A null connection selects LAN. No server or bypass strings are set.
                var list = new OptionList {
                    Size = Marshal.SizeOf(typeof(OptionList)), Count = 1,
                    Connection = IntPtr.Zero, Options = pinned.AddrOfPinnedObject()
                };
                if (newFlags.HasValue)
                {
                    options[0].Kind = Flags;
                    options[0].Value.Number = newFlags.Value;
                    if (!InternetSetOptionW(IntPtr.Zero, PerConnectionOption, ref list, list.Size))
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                }
                else
                {
                    int size = list.Size;
                    options[0].Kind = FlagsUI;
                    if (!InternetQueryOptionW(IntPtr.Zero, PerConnectionOption, ref list, ref size))
                    {
                        options[0].Kind = Flags;
                        list.Error = 0;
                        size = list.Size;
                        if (!InternetQueryOptionW(IntPtr.Zero, PerConnectionOption, ref list, ref size))
                            throw new Win32Exception(Marshal.GetLastWin32Error());
                    }
                }
                return options[0].Value.Number;
            }
            finally { pinned.Free(); }
        }

        internal static bool HasManualProxy(string server)
        {
            ProxyConfig config;
            if (!WinHttpGetIEProxyConfigForCurrentUser(out config))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                string effective = Marshal.PtrToStringUni(config.Proxy);
                if (config.AutoConfigUrl != IntPtr.Zero ||
                    (!String.IsNullOrEmpty(effective) && effective != server))
                    throw new InvalidOperationException();
                return !String.IsNullOrEmpty(effective);
            }
            finally
            {
                if (config.AutoConfigUrl != IntPtr.Zero) GlobalFree(config.AutoConfigUrl);
                if (config.Proxy != IntPtr.Zero) GlobalFree(config.Proxy);
                if (config.Bypass != IntPtr.Zero) GlobalFree(config.Bypass);
            }
        }
    }
}
