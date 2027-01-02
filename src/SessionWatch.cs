using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MiPurifierNext
{
    public static class SessionWatch
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(IntPtr hProcess, uint uExitCode);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

        private static readonly object Gate = new object();
        private static bool _started;
        private static bool _done;
        private static bool _armed;
        private static string _logPath;
        private static string _ip;
        private static string _token;
        private static bool _powerOffEnabled;
        private static long _expectedDeviceId;
        private static string _model;

        public static volatile bool SessionEnding;

        public static void Start(string logPath, string ip, string token, bool powerOffEnabled, long expectedDeviceId = 0, string model = null)
        {
            lock (Gate)
            {
                if (_started) return;
                _started = true;
                _logPath = logPath;
                _ip = ip;
                _token = token;
                _powerOffEnabled = powerOffEnabled;
                _expectedDeviceId = expectedDeviceId;
                _model = model;
            }
            Log("listener started (WS_VISIBLE + DWM Cloak)");
            Thread t = new Thread(Run);
            t.IsBackground = true;
            t.Name = "SessionWatch";
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        public static void UpdateEndpoint(string ip, string token, bool powerOffEnabled, long expectedDeviceId = 0, string model = null)
        {
            lock (Gate)
            {
                _ip = ip;
                _token = token;
                _powerOffEnabled = powerOffEnabled;
                _expectedDeviceId = expectedDeviceId;
                _model = model;
            }
        }

        private static void Run()
        {
            try { Application.Run(new WatchForm()); }
            catch (Exception ex) { Log("listener error: " + ex.Message); }
        }

        private sealed class WatchForm : Form
        {
            private const int WS_EX_TOOLWINDOW = 0x00000080;
            private const int WS_EX_NOACTIVATE = 0x08000000;
            private const int DWMWA_CLOAK = 13;
            private const uint SWP_NOSIZE = 0x0001;
            private const uint SWP_NOZORDER = 0x0004;
            private const uint SWP_NOACTIVATE = 0x0010;

            public WatchForm()
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                MinimumSize = new Size(1, 1);
                MaximumSize = new Size(4, 4);
                Location = new Point(-32000, -32000);
                Size = new Size(2, 2);
                Text = "PurifierControlOpenWatch";
                MinimizeBox = false;
                MaximizeBox = false;
                // 关键：必须保持 WS_VISIBLE（IsWindowVisible=true），Windows 注销/关机广播只发给可见顶层窗口。
                // 同时对用户不可见由 DWM Cloak + ToolWindow + 离屏坐标保证。
                IntPtr handle = Handle;
                ApplyCloak(handle);
                GC.KeepAlive(handle);
            }

            protected override bool ShowWithoutActivation { get { return true; } }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                    return cp;
                }
            }

            private void ApplyCloak(IntPtr h)
            {
                try
                {
                    int on = 1;
                    DwmSetWindowAttribute(h, DWMWA_CLOAK, ref on, sizeof(int));
                }
                catch { }
                try { SetWindowPos(h, IntPtr.Zero, -32000, -32000, 2, 2, SWP_NOZORDER | SWP_NOACTIVATE); } catch { }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                ApplyCloak(Handle);
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                ApplyCloak(Handle);
            }

            protected override void WndProc(ref Message m)
            {
                const int WM_QUERYENDSESSION = 0x0011;
                const int WM_ENDSESSION = 0x0016;
                if (m.Msg == WM_QUERYENDSESSION)
                {
                    Log("listener: WM_QUERYENDSESSION");
                    m.Result = (IntPtr)1;
                    return;
                }
                if (m.Msg == WM_ENDSESSION)
                {
                    Handle(m.WParam != IntPtr.Zero);
                    m.Result = IntPtr.Zero;
                    return;
                }
                base.WndProc(ref m);
            }
        }

        public static void ArmExitWatchdog()
        {
            lock (Gate)
            {
                if (_armed) return;
                _armed = true;
            }
            Thread t = new Thread(delegate()
            {
                // 覆盖等待在途设备写入（最长约 3 秒）加关机包重试；到点仍未完成再强制退出。
                try { Thread.Sleep(8000); } catch { }
                Log("listener: watchdog hard-exit");
                HardExit();
            });
            t.IsBackground = true;
            t.Name = "ExitWatchdog";
            t.Start();
        }

        private static void Handle(bool ending)
        {
            Log("listener: WM_ENDSESSION ending=" + (ending ? "true" : "false"));
            if (!ending) return;
            TriggerPowerOff("WM_ENDSESSION");
        }

        /// <summary>幂等触发关机断电（只由已确认的 WM_ENDSESSION 调用；关机询问阶段不动作）。</summary>
        public static void TriggerPowerOff(string source)
        {
            lock (Gate)
            {
                if (_done) return;
                _done = true;
            }
            Log("trigger power-off via " + source);
            SessionEnding = true;
            ArmExitWatchdog();
            MiIoClient.SendPowerOffFast(_ip, _token, _powerOffEnabled, _logPath, _expectedDeviceId, _model);
            Log("listener: exit");
            HardExit();
        }

        public static void HardExit()
        {
            try { TerminateProcess(GetCurrentProcess(), 0); } catch { }
            try { Environment.Exit(0); } catch { }
        }

        public static void Log(string text)
        {
            string path = _logPath;
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                lock (Gate)
                {
                    File.AppendAllText(path,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + AppLog.Redact(text) + "\r\n",
                        new UTF8Encoding(false));
                }
            }
            catch { }
        }
    }
}
