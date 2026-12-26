using System;
using System.Net;
using System.Net.NetworkInformation;
using Microsoft.Win32;

namespace SkydiveProxyFix
{
    internal interface IProxy
    {
        int Flags { get; set; }
        bool Manual { get; }
        string Server { get; }
        bool TunUp { get; }
        bool Listening { get; }
    }

    internal sealed class WindowsProxy : IProxy
    {
        public int Flags
        {
            get { return WinInet.ReadFlags(); }
            set { WinInet.SetFlags(value); }
        }
        public bool Manual { get { return WinInet.HasManualProxy(Server); } }
        public string Server
        {
            get
            {
                const string policy = @"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\CurrentVersion\Internet Settings";
                if (Object.Equals(Registry.GetValue(policy, "ProxySettingsPerUser", 1), 0))
                    throw new InvalidOperationException();
                const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Internet Settings";
                return Registry.GetValue(key, "ProxyServer", null) as string;
            }
        }
        public bool TunUp
        {
            get
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up) continue;
                    var name = (adapter.Name + " " + adapter.Description).ToLowerInvariant();
                    if (name.Contains("meta tunnel") || name.Contains("mihomo") ||
                        name.Contains("flclash") || name.Contains("clash verge") ||
                        name.Contains("clash meta")) return true;
                }
                return false;
            }
        }

        // Accept only a single local proxy endpoint. Never connect to a remote host.
        internal static int LocalPort(string server)
        {
            if (String.IsNullOrEmpty(server)) return 0;
            var fields = server.Split(':');
            int port;
            if (fields.Length != 2 ||
                (fields[0] != "127.0.0.1" && !String.Equals(fields[0], "localhost", StringComparison.OrdinalIgnoreCase)) ||
                !Int32.TryParse(fields[1], System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out port)) return 0;
            return port > 0 && port <= 65535 ? port : 0;
        }
        public bool Listening
        {
            get
            {
                int port = LocalPort(Server);
                if (port == 0) return false;
                foreach (var ep in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners())
                    if (ep.Port == port && (ep.Address.Equals(IPAddress.Loopback) ||
                        ep.Address.Equals(IPAddress.Any))) return true;
                return false;
            }
        }
    }

    internal sealed class ProxyPause
    {
        private const int Direct = 1, WithManual = 3;
        internal const int Seconds = 60;
        private readonly IProxy proxy;
        private string originalServer;
        private bool retryWrite;
        internal bool Active { get; private set; }

        internal ProxyPause(IProxy proxy) { this.proxy = proxy; }

        internal void Start()
        {
            if (Active) return;
            originalServer = proxy.Server;
            retryWrite = false;
            if (!proxy.TunUp || !proxy.Listening || !proxy.Manual ||
                proxy.Flags != WithManual || proxy.Server != originalServer)
                throw new InvalidOperationException();
            // Arm restoration before entering WinINet. A refresh may fail after a write.
            Active = true;
            try
            {
                proxy.Flags = Direct;
                if (proxy.Flags != Direct || proxy.Manual || proxy.Server != originalServer)
                    throw new InvalidOperationException();
            }
            catch { Restore(); throw; }
        }

        internal bool ShouldRestore(double elapsed)
        {
            return Active && (elapsed >= Seconds || proxy.Flags != Direct ||
                proxy.Server != originalServer || !proxy.TunUp || !proxy.Listening);
        }

        // Never overwrite a different configuration chosen during the countdown.
        internal bool Restore()
        {
            if (!Active) return true;
            int flags = proxy.Flags;
            if (proxy.Server != originalServer || (flags != Direct && flags != WithManual))
            {
                Active = false;
                return false;
            }
            if (flags == Direct || retryWrite)
            {
                // A failed notification can leave the flags restored but apps unaware.
                retryWrite = true;
                proxy.Flags = WithManual;
                retryWrite = false;
            }
            if (proxy.Flags != WithManual || !proxy.Manual || proxy.Server != originalServer)
                throw new InvalidOperationException();
            Active = false;
            return true;
        }
    }
}
