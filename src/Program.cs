using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using MiPurifierNext.Ui;

[assembly: AssemblyTitle("净控")]
[assembly: AssemblyDescription("净控 — 小米净化器本地温控与设备控制")]
[assembly: AssemblyProduct("净控")]
[assembly: AssemblyCompany("zeling-summer")]
[assembly: AssemblyCopyright("Copyright (c) 2026 zeling-summer")]
[assembly: AssemblyVersion("1.3.3.0")]
[assembly: AssemblyFileVersion("1.3.3.0")]
[assembly: AssemblyInformationalVersion("1.3.3")]

namespace MiPurifierNext
{
    internal static class Program
    {
        public const string ProductName = "净控";
        public const string Version = "1.3.3";
        public const string AppUserModelId = "PurifierControlOpen.Desktop.1";
        public static volatile bool AllowClose;
        private static volatile bool _exitRequested;
        private static Controller _ctl;
        private static AppUi _ui;
        private static ApplicationContext _ctx;
        private static EventWaitHandle _showUiEvent;
        private static Mutex _singleMutex;

        [STAThread]
        private static void Main(string[] args)
        {
            bool hidden = false;
            bool simTemp = false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim().ToLowerInvariant();
                if (a == "-hidden" || a == "/hidden") hidden = true;
                if (a == "-simulatetemp" || a == "/simulatetemp") simTemp = true;
                if (a == "-version") { Console.WriteLine(ProductName + " " + Version); return; }
            }

            string rootDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string dataRoot;
            try
            {
                dataRoot = AppPaths.ResolveRoot();
                AppPaths.EnsureRoot(dataRoot);
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法准备用户数据目录：\n" + ex.Message,
                    ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            UiNative.SetAppUserModelId(AppUserModelId);
            if (simTemp)
            {
                TempSimulator.RunAndSave(dataRoot, AppPaths.ConfigPath(dataRoot));
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 必须存为静态字段防止被 GC 终结释放内核句柄（局部变量在 Main 后半段会被 JIT 判定死亡）
            _singleMutex = new Mutex(false, "Local\\PurifierControlOpen_SingleInstance");
            bool owned = AcquireSingleInstanceMutex(_singleMutex);
            if (!owned)
            {
                if (!hidden)
                {
                    try
                    {
                        EventWaitHandle evt = EventWaitHandle.OpenExisting("Local\\PurifierControlOpen_ShowUI");
                        evt.Set();
                        evt.Dispose();
                    }
                    catch { }
                }
                _singleMutex.Close();
                _singleMutex = null;
                return;
            }

            try
            {
                try
                {
                    _showUiEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\PurifierControlOpen_ShowUI");
                }
                catch { }

                string configPath = AppPaths.ConfigPath(dataRoot);
                string logDir = AppPaths.LogDirectory(dataRoot);
                AppConfig cfg;
                try
                {
                    cfg = new AppConfig(configPath);
                    AppLog.Init(logDir, cfg.GetStr("logging.minLevel", "info"),
                        cfg.GetInt("logging.keepDays", 14), false);
                }
                catch (Exception)
                {
                    MessageBox.Show("无法初始化当前用户的本地应用数据目录。请检查目录权限后重试。",
                        ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                AppLog.Info("");
                AppLog.Info("================ 启动 ================");
                AppLog.Info("版本 " + Version);
                if (!string.IsNullOrEmpty(cfg.LoadWarning)) AppLog.Warn("配置恢复：" + cfg.LoadWarning);

                CredentialStore credentials = new CredentialStore(AppPaths.CredentialsPath(dataRoot));
                DeviceConnection connection = null;
                bool persistConnection = false;
                string connectionNotice = null;
                try { connection = credentials.Load(); persistConnection = connection != null; }
                catch (Exception)
                {
                    connectionNotice = "已保存的连接信息无法读取，请重新录入设备令牌。";
                    AppLog.Warn("设备连接信息无法读取，需要重新连接");
                }

                if (connection == null)
                {
                    using (ConnectionWizardForm wizard = new ConnectionWizardForm(new ConnectionTester(), connectionNotice))
                    {
                        if (wizard.ShowDialog() == DialogResult.OK && wizard.Connection != null)
                        {
                            if (!wizard.RememberConnection)
                            {
                                connection = wizard.Connection;
                                persistConnection = false;
                                AppLog.Info("设备连接仅本次运行有效，未保存");
                            }
                            else
                            {
                                try
                                {
                                    credentials.Save(wizard.Connection);
                                    connection = wizard.Connection;
                                    persistConnection = true;
                                    AppLog.Info("设备连接已加密保存");
                                }
                                catch (Exception)
                                {
                                    connection = null;
                                    persistConnection = false;
                                    AppLog.Error("设备连接保存失败");
                                    MessageBox.Show("无法保存设备连接。请检查当前用户的本地应用数据目录是否可写。",
                                        ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }
                        }
                    }
                }

                SessionWatch.Start(Path.Combine(logDir, "session-hook.log"),
                    connection == null ? "" : connection.Address,
                    connection == null ? "" : connection.Token,
                    cfg.GetBool("lifecycle.powerOffAtShutdown", true),
                    connection == null ? 0 : connection.DeviceId,
                    connection == null ? "" : connection.Model);
                _ctl = new Controller(cfg, connection, credentials);
                _ctl.PersistConnection = persistConnection;
                _ui = new AppUi(_ctl, cfg, rootDir, Version, credentials);
                try { _ui.CreateTray(); }
                catch (Exception ex) { AppLog.Warn("托盘图标创建失败：" + ex.Message); }

                // 所有 WinForms 控件和绘制在主 STA 线程驱动，避免跨线程创建导致界面空白
                // 非 -Hidden 启动（桌面/开始菜单快捷方式）时打开主界面；-Hidden 启动（开机自启）时静默驻留托盘
                bool pendingInitialShow = !hidden;
                System.Windows.Forms.Timer uiTimer = new System.Windows.Forms.Timer();
                uiTimer.Interval = 1000;
                uiTimer.Tick += delegate(object s, EventArgs e)
                {
                    try
                    {
                        bool showReq = (_showUiEvent != null && _showUiEvent.WaitOne(0));
                        if (pendingInitialShow || showReq)
                        {
                            pendingInitialShow = false;
                            _ui.ShowMain();
                        }
                        _ui.Refresh();
                        _ui.TickUpdateCheck();
                    }
                    catch (Exception ex) { AppLog.ErrorThrottled("ui-timer", "界面定时刷新异常：" + ex.Message, 300); }
                    if (_exitRequested)
                    {
                        uiTimer.Stop();
                        RequestExit();
                    }
                };
                uiTimer.Start();

                if (connection != null)
                {
                    _ctl.Start();
                    string strategyNow = cfg.GetStr("control.strategy", "temp2");
                    string strategyDesc = strategyNow == "temp2" ? "两态温控(temp2)"
                        : (strategyNow == "temp" ? ("智能温控(stStages=" + cfg.GetInt("control.stStages", 3) + ")")
                        : (strategyNow == "custom" ? "自定义曲线(custom)" : strategyNow));
                    AppLog.Info("控制循环已启动（策略 " + strategyDesc + "，" +
                        (_ctl.DryRun ? "只读影子模式，不下发控制" : "自动控制模式") + "）");
                }
                else
                {
                    AppLog.Info("尚未绑定设备，控制循环等待连接设置");
                }

                _ctx = new ApplicationContext();
                Application.Run(_ctx);
                uiTimer.Stop();
                uiTimer.Dispose();

                _ctl.StopSilent();
                if (_ui != null) _ui.Dispose();
                AppLog.Info("程序已退出");
            }
            finally
            {
                ReleaseSingleInstanceMutex();
            }
        }

        internal static bool AcquireSingleInstanceMutex(Mutex mutex)
        {
            if (mutex == null) return false;
            try { return mutex.WaitOne(0, false); }
            catch (AbandonedMutexException) { return true; } // 上一个实例异常退出：CLR 已把所有权交给当前线程
            catch { return false; }
        }

        internal static void ReleaseMutexQuietly(Mutex mutex)
        {
            if (mutex == null) return;
            try { mutex.ReleaseMutex(); } catch { }
        }

        private static void ReleaseSingleInstanceMutex()
        {
            Mutex m = _singleMutex;
            _singleMutex = null;
            if (m == null) return;
            ReleaseMutexQuietly(m);
            try { m.Close(); } catch { }
        }

        public static void RequestExit()
        {
            _exitRequested = true;
            AllowClose = true;
            if (_ctx != null)
            {
                try { _ctx.ExitThread(); } catch { }
            }
        }
    }
}
