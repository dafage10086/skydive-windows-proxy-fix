using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyProduct("Skydive Proxy Fix")]

namespace SkydiveProxyFix
{
    internal sealed class MainWindow : Form
    {
        private readonly Color navy = Color.FromArgb(20, 37, 64);
        private readonly Color blue = Color.FromArgb(29, 85, 206);
        private readonly Color green = Color.FromArgb(4, 117, 92);
        private readonly Color amber = Color.FromArgb(150, 75, 11);
        private readonly Label heading, detail, notice;
        private readonly Label[] names = new Label[3], states = new Label[3];
        private readonly Button action, refresh, language;
        private readonly IProxy proxy;
        private readonly ProxyPause pause;
        private readonly Stopwatch clock = new Stopwatch();
        private readonly Timer timer = new Timer { Interval = 500 };
        private bool zh;
        private int restoreFailures;
        private bool restored;
        private bool conflict;

        internal MainWindow(IProxy settings, bool chinese)
        {
            proxy = settings;
            zh = chinese;
            pause = new ProxyPause(settings);
            Text = "Skydive Proxy Fix";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(243, 247, 253);
            ClientSize = new Size(540, 466);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Microsoft YaHei UI", 10);
            ShowIcon = false;
            var brand = Line(this, 26, 14, 350, 28);
            brand.Text = "SKYDIVE  /  WINDOWS";
            brand.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            brand.ForeColor = blue;
            language = MakeButton(410, 14, 104, 30);
            language.Click += delegate { zh = !zh; Render(); };
            heading = Line(this, 24, 48, 497, 46);
            heading.Font = new Font(Font.FontFamily, 18, FontStyle.Bold);
            detail = Line(this, 27, 92, 486, 58);
            var box = new Panel { BackColor = Color.White, Bounds = new Rectangle(26, 162, 488, 138) };
            Controls.Add(box);
            for (int i = 0; i < 3; i++)
            {
                names[i] = Line(box, 17, i * 44 + 3, 260, 44);
                states[i] = Line(box, 276, i * 44 + 3, 194, 44);
                states[i].TextAlign = ContentAlignment.MiddleRight;
            }
            notice = Line(this, 27, 310, 485, 70);
            notice.ForeColor = amber;
            action = MakeButton(26, 397, 336, 45);
            action.BackColor = blue;
            action.ForeColor = Color.White;
            action.Click += delegate { Toggle(); };
            refresh = MakeButton(373, 397, 141, 45);
            refresh.Click += delegate { restored = conflict = false; Render(); };
            timer.Tick += delegate { Tick(); };
            FormClosing += ClosingWindow;
            Render();
        }

        private Label Line(Control parent, int x, int y, int width, int height)
        {
            var label = new Label {
                Bounds = new Rectangle(x, y, width, height),
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = navy, UseMnemonic = false
            };
            parent.Controls.Add(label);
            return label;
        }

        private Button MakeButton(int x, int y, int width, int height)
        {
            var b = new Button {
                Bounds = new Rectangle(x, y, width, height), FlatStyle = FlatStyle.Flat,
                BackColor = Color.White, ForeColor = blue, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            Controls.Add(b);
            return b;
        }

        private string T(string cn, string en) { return zh ? cn : en; }

        private void Render()
        {
            bool active = pause.Active;
            language.Text = T("English", "中文");
            refresh.Text = T("重新检测", "Check again");
            refresh.Enabled = !active;
            heading.Text = active ? T("现在回到 Skydive，点“重试”", "Click Retry in Skydive now")
                : restored ? T("手动代理已恢复", "Manual proxy restored")
                : T("Skydive 连不上？", "Couldn't connect to Skydive?");
            detail.Text = active ? T("保持 TUN 开启。连上后可立即恢复，也可以等倒计时结束。", "Keep TUN on. Restore once connected, or wait for the timer.")
                : T("聊天正常，点「控制电脑」却报错？请先确认单用 TUN 也能访问 ChatGPT。",
                    "Chat works but Control computer fails? First check that ChatGPT works over TUN alone.");
            names[0].Text = T("Clash TUN 虚拟网卡", "Clash TUN adapter");
            names[1].Text = T("本地代理端口", "Local proxy port");
            names[2].Text = T("Windows 手动代理", "Windows manual proxy");
            notice.Text = conflict ? T("设置已被其他程序更改，工具没有覆盖它。请在 Windows 设置中检查手动代理。",
                "Settings changed elsewhere. Check the manual proxy in Windows Settings.")
                : T("切换会影响其他应用，部分流量可能直连。\r\n如果当前网络必须使用指定代理，请勿运行。",
                    "Other apps may disconnect or connect directly. Do not use this on a network that requires a specific proxy.");
            action.Text = T("暂停手动代理 60 秒", "Pause manual proxy for 60 s");
            action.Enabled = active;
            try
            {
                bool tun = proxy.TunUp, local = proxy.Listening;
                bool manual = proxy.Flags == 3 && proxy.Manual;
                Status(0, tun, T("已启用", "Up"), T("未检测到", "Not detected"));
                Status(1, local, T("正在监听", "Listening"), T("未检测到", "Not detected"));
                Status(2, manual, T("已开启", "On"), active ? T("已暂停", "Paused") : T("关闭或不支持", "Off / unsupported"));
                if (!active) action.Enabled = tun && local && manual && !conflict;
            }
            catch
            {
                notice.Text = T("无法读取网络设置。请手动检查 Windows 代理。", "Cannot read network settings. Check Windows proxy settings.");
            }
            if (active) Countdown();
        }

        private void Status(int index, bool ok, string yes, string no)
        {
            states[index].Text = ok ? yes : no;
            states[index].ForeColor = ok ? green : amber;
        }

        private void Countdown()
        {
            int remaining = Math.Max(0, ProxyPause.Seconds - (int)clock.Elapsed.TotalSeconds);
            action.Text = T("立即恢复手动代理", "Restore manual proxy now") + "  ·  " + remaining + " s";
        }

        private void Toggle()
        {
            if (pause.Active) { Finish(); return; }
            if (MessageBox.Show(this, T("请先打开 Skydive 的重试界面。确定已验证 TUN 可用，并同意临时暂停当前用户的手动代理吗？",
                "Have Skydive ready. Is TUN working, and do you agree to pause the manual proxy for this Windows user?"),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try
            {
                restored = conflict = false;
                restoreFailures = 0;
                timer.Interval = 500;
                clock.Restart();
                pause.Start();
                timer.Start();
                Render();
            }
            catch
            {
                if (pause.Active) { Finish(); return; }
                Render();
                notice.Text = T("无法安全切换，请检查 TUN 和 Windows 手动代理设置。", "Could not start. Check TUN and the manual proxy in Windows.");
            }
        }

        private void Tick()
        {
            if (restoreFailures > 0) { Finish(); return; }
            bool stop;
            try { stop = pause.ShouldRestore(clock.Elapsed.TotalSeconds); }
            catch { stop = true; }
            if (stop) Finish(); else Countdown();
        }

        private void Finish()
        {
            timer.Stop();
            try
            {
                restored = pause.Restore();
                restoreFailures = 0;
                language.Enabled = true;
                conflict = !restored;
                Render();
            }
            catch
            {
                if (++restoreFailures <= 3)
                {
                    timer.Interval = 1200;
                    timer.Start();
                }
                language.Enabled = false;
                action.Text = T("重试恢复", "Retry restore");
                action.Enabled = true;
                notice.Text = T("无法确认已恢复。请在 Windows 设置 → 网络和 Internet → 代理中打开“使用代理服务器”。",
                    "Restore unconfirmed. In Windows Settings > Network & Internet > Proxy, turn on Use a proxy server.");
            }
        }

        private void ClosingWindow(object sender, FormClosingEventArgs args)
        {
            if (!pause.Active) return;
            Finish();
            if (pause.Active)
            {
                bool exit = MessageBox.Show(this, notice.Text + Environment.NewLine +
                    T("确认退出并自行恢复？", "Exit and restore manually?"), Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
                args.Cancel = !exit;
                if (exit) timer.Stop();
            }
            else if (conflict)
                MessageBox.Show(this, notice.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        [STAThread]
        private static int Main(string[] args)
        {
            var proxy = new WindowsProxy();
            if (args.Length != 0)
            {
                if (args.Length != 1 || args[0] != "--check") return 2;
                try { return proxy.TunUp && proxy.Listening && proxy.Flags == 3 && proxy.Manual ? 0 : 1; }
                catch { return 2; }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            using (var form = new MainWindow(proxy, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"))
            {
                try { Application.Run(form); }
                finally
                {
                    if (form.pause.Active)
                    {
                        try { form.pause.Restore(); }
                        catch { MessageBox.Show(form.T("请手动检查 Windows 手动代理。", "Check the Windows manual proxy setting.")); }
                    }
                }
            }
            return 0;
        }
    }
}
