using System;

namespace SkydiveProxyFix
{
    internal static class ProxyPauseTests
    {
        private sealed class FakeProxy : IProxy
        {
            internal int Mode = 3, Writes;
            internal bool Pac, FailRefresh, FailRestore, FailRestoreRefresh;
            public string Server { get; set; }
            public bool TunUp { get; set; }
            public bool Listening { get; set; }
            public bool Manual { get { return Mode == 3 && !Pac; } }
            public int Flags
            {
                get { return Mode; }
                set
                {
                    Writes++;
                    if (value == 3 && FailRestore) throw new InvalidOperationException();
                    Mode = value;
                    if (value == 3 && FailRestoreRefresh) throw new InvalidOperationException();
                    if (value == 1 && FailRefresh) throw new InvalidOperationException();
                }
            }
            internal FakeProxy()
            {
                Server = "127.0.0.1:7890";
                TunUp = Listening = true;
            }
        }

        private static void Check(bool condition, string scenario)
        {
            if (!condition) throw new Exception("Failed: " + scenario);
        }

        private static void ExpectFailure(Action action)
        {
            try { action(); }
            catch (InvalidOperationException) { return; }
            throw new Exception("Expected an InvalidOperationException");
        }

        public static int Main()
        {
            Check(WindowsProxy.LocalPort("127.0.0.1:7890") == 7890 &&
                  WindowsProxy.LocalPort("LOCALHOST:65535") == 65535, "local port");
            foreach (var invalid in new[] { null, "", "localhost", "localhost:0", "localhost:+1",
                         "localhost:65536", "example.com:7890", "http=127.0.0.1:7890", "127.0.0.1:80:81" })
                Check(WindowsProxy.LocalPort(invalid) == 0, "reject " + invalid);

            foreach (var blocked in new[] { new FakeProxy { Pac = true }, new FakeProxy { Mode = 7 },
                         new FakeProxy { TunUp = false }, new FakeProxy { Listening = false } })
            {
                var refused = new ProxyPause(blocked);
                ExpectFailure(refused.Start);
                Check(blocked.Writes == 0 && !refused.Active, "preconditions");
            }

            var fake = new FakeProxy();
            var pause = new ProxyPause(fake);
            pause.Start();
            Check(fake.Mode == 1 && pause.Active && !pause.ShouldRestore(59.99) &&
                  pause.ShouldRestore(60), "60 second deadline");
            Check(pause.Restore() && !pause.Active && fake.Manual, "restore at timeout");
            pause.Start();
            Check(pause.Restore() && pause.Restore() && fake.Writes == 4, "early restore once");

            pause.Start();
            fake.TunUp = false;
            Check(pause.ShouldRestore(1), "TUN dropped");
            fake.TunUp = true;
            fake.Listening = false;
            Check(pause.ShouldRestore(2) && pause.Restore() && fake.Manual, "listener stopped");

            fake = new FakeProxy { FailRefresh = true };
            pause = new ProxyPause(fake);
            ExpectFailure(pause.Start);
            Check(fake.Manual && !pause.Active && fake.Writes == 2, "rollback after refresh failure");
            fake.FailRefresh = false;
            pause.Start();
            fake.FailRestore = true;
            ExpectFailure(() => pause.Restore());
            fake.FailRestore = false;
            Check(pause.Active && pause.Restore() && fake.Manual, "retry restore");

            fake = new FakeProxy { FailRestoreRefresh = true };
            pause = new ProxyPause(fake);
            pause.Start();
            ExpectFailure(() => pause.Restore());
            fake.FailRestoreRefresh = false;
            Check(fake.Manual && pause.Active && pause.Restore() && fake.Writes == 3,
                "retry a failed restore notification even if flags already changed");

            foreach (bool changeServer in new[] { true, false })
            {
                fake = new FakeProxy();
                pause = new ProxyPause(fake);
                pause.Start();
                if (changeServer) fake.Server = "localhost:8080";
                else fake.Mode = 9;
                Check(pause.ShouldRestore(1) && !pause.Restore() && !pause.Active &&
                      fake.Writes == 1, "respect external changes");
            }
            Console.WriteLine("ProxyPause tests passed (simulated proxy).");
            return 0;
        }
    }
}
