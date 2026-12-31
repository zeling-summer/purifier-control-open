using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using MiPurifierNext.Ui;

namespace MiPurifierNext
{
    public sealed class AppUi
    {
        private readonly Controller _ctl;
        private readonly AppConfig _cfg;
        private readonly CredentialStore _credentials;
        private readonly string _root;
        private UiCompactForm _form;
        private UiCompactTrayMenuForm _trayMenu;
        private NotifyIcon _tray;
        private Icon _trayIcon;
        private Icon _dynamicTrayIcon;
        private string _trayIconKey = "";
        private UserPreferenceChangedEventHandler _themeHandler;
        private SynchronizationContext _uiContext;
        private volatile bool _disposed;
        private bool _closeHintShown;
        private DateTime _suppressTrayOpenUntil = DateTime.MinValue;
        private DateTime _lastDismissUtc = DateTime.MinValue;

        public AppUi(Controller ctl, AppConfig cfg, string root, string version, CredentialStore credentials)
        {
            _ctl = ctl;
            _cfg = cfg;
            _credentials = credentials;
            _root = root;
            ApplyCurrentUiTheme();
        }

        public void SetTrayPinned()
        {
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                using (Microsoft.Win32.RegistryKey baseKey =
                    Microsoft.Win32.Registry.CurrentUser.OpenSubKey("Control Panel\\NotifyIconSettings"))
                {
                    if (baseKey == null) return;
                    string[] subs = baseKey.GetSubKeyNames();
                    for (int i = 0; i < subs.Length; i++)
                    {
                        using (Microsoft.Win32.RegistryKey sub = baseKey.OpenSubKey(subs[i], true))
                        {
                            if (sub == null) continue;
                            object path = sub.GetValue("ExecutablePath");
                            if (path != null && string.Equals(Convert.ToString(path), exe, StringComparison.OrdinalIgnoreCase))
                                sub.SetValue("IsPromoted", 1, Microsoft.Win32.RegistryValueKind.DWord);
                        }
                    }
                }
            }
            catch { }
        }

        public void CreateTray()
        {
            _tray = new NotifyIcon();
            try
            {
                _trayIcon = UiTheme.LoadAppIcon();
                _tray.Icon = _trayIcon != null ? _trayIcon : SystemIcons.Application;
            }
            catch { _tray.Icon = SystemIcons.Application; }
            _tray.Text = "净控开源版";
            _tray.Visible = true;
            _tray.MouseUp += delegate(object sender, MouseEventArgs e)
            {
                try
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        if (DateTime.UtcNow >= _suppressTrayOpenUntil)
                        {
                            // 点托盘时浮窗通常已先被 OnDeactivate→Dismiss 藏掉；用“刚隐藏”的时间判定这次点击是“关闭”，别再重新打开。
                            if ((DateTime.UtcNow - _lastDismissUtc).TotalMilliseconds < 500) { _lastDismissUtc = DateTime.MinValue; return; }
                            if (_form != null && !_form.IsDisposed && _form.Visible) { _lastDismissUtc = DateTime.MinValue; HideMain(); return; }
                            ShowMain();
                        }
                    }
                    else if (e.Button == MouseButtons.Right) ShowTrayMenu();
                }
                catch (Exception ex) { AppLog.Error("托盘操作失败：" + ex.Message); }
            };
            Refresh();
            SetTrayPinned();
            AppLog.Info("托盘图标已创建（动态温度图标，回退：icons\\purifier-control-open.ico）");
        }

        private void EnsureThemeSubscription()
        {
            if (_themeHandler != null || _disposed) return;
            SynchronizationContext context = SynchronizationContext.Current;
            if (context == null) return;
            _uiContext = context;
            _themeHandler = delegate
            {
                if (_disposed) return;
                SynchronizationContext captured = _uiContext;
                if (captured == null) return;
                try { captured.Post(delegate { if (!_disposed) { try { Refresh(); } catch { } } }, null); }
                catch { }
            };
            try { SystemEvents.UserPreferenceChanged += _themeHandler; }
            catch { _themeHandler = null; }
        }

        public void SetTrayText(string text)
        {
            try
            {
                if (text == null) return;
                if (text.Length > 63) text = text.Substring(0, 63);
                if (_tray != null && _tray.Text != text) _tray.Text = text;
            }
            catch { }
        }

        private UiDataInput BuildDataInput(ControllerSnapshot snapshot)
        {
            ControllerSnapshot state = snapshot ?? new ControllerSnapshot();
            string strategy = state.ActiveStrategy ?? "temp";
            bool fanStrategy = strategy == "fan";
            bool threeStage = fanStrategy || (strategy == "temp" && _cfg.GetInt("control.stStages", 3) >= 3);
            string modeShort;
            if (fanStrategy) modeShort = "风扇三档";
            else if (strategy == "temp") modeShort = threeStage ? "智能三档" : "智能两态";
            else if (strategy == "temp2") modeShort = "两态温控";
            else if (strategy == "tempLegacy") modeShort = "经典两态";
            else modeShort = "温控";
            double high, low;
            if (strategy == "temp2" || strategy == "tempLegacy")
            {
                low = _cfg.GetNum("control.tempOffC", 64);
                high = _cfg.GetNum("control.tempOnC", 68);
            }
            else
            {
                low = _cfg.GetNum("control.stLowOnC", 66);
                high = _cfg.GetNum("control.stHighOnC", 72);
            }
            return new UiDataInput
            {
                StrategyText = (state.DryRun ? "影子 · " : "") + modeShort,
                HighThresholdText = high.ToString("0.#", CultureInfo.InvariantCulture) + "°C",
                LowThresholdText = low.ToString("0.#", CultureInfo.InvariantCulture) + "°C",
                FanLinkText = state.FanFresh ? (state.FanCpuDuty + "%") : "--",
                AreaBase = _cfg.GetNum("display.areaBase", 10.7),
                AreaStep = _cfg.GetNum("display.areaStep", 1.26)
            };
        }

        public void Refresh()
        {
            EnsureThemeSubscription();
            ControllerSnapshot snapshot = _ctl.GetSnapshot();
            DateTime now = DateTime.Now;
            bool mainVisible = _form != null && !_form.IsDisposed && _form.Visible;
            if (mainVisible)
            {
                _form.SetConnectionConfigured(snapshot.HasConnection);
                _form.UpdateState(snapshot, now);
                _form.RefreshTheme();
                if (_form.IsGameListView) _form.UpdateRunningGames(snapshot.RunningGames);
            }
            if (_tray != null) UpdateTrayIcon(snapshot);
            if (_trayMenu != null && !_trayMenu.IsDisposed && _trayMenu.Visible)
                _trayMenu.SetAutostart(AutostartInstalled());
        }

        private void UpdateTrayIcon(ControllerSnapshot snapshot)
        {
            UiTrayPresentation presentation = UiViewRules.BuildTrayPresentation(snapshot);
            SetTrayText(presentation.Tooltip);
            if (presentation.UseDefaultIcon)
            {
                if (_trayIconKey == "default" && _dynamicTrayIcon == null) return;
                SetDefaultTrayIcon();
                _trayIconKey = "default";
                return;
            }
            bool lightTaskbar = UiTrayIconRenderer.IsLightTaskbar();
            int size = UiTrayIconRenderer.RecommendedSize();
            string key = UiTrayIconRenderer.CacheKey(presentation.Temperature, presentation.Mode, lightTaskbar, size);
            if (presentation.Dimmed) key += "|dim";
            if (_trayIconKey == key && _dynamicTrayIcon != null) return;
            try
            {
                Icon next = UiTrayIconRenderer.Create(presentation.Temperature, presentation.Mode, lightTaskbar, size, presentation.Dimmed);
                if (_tray != null) _tray.Icon = next;
                Icon previous = _dynamicTrayIcon;
                _dynamicTrayIcon = next;
                _trayIconKey = key;
                if (previous != null) { try { previous.Dispose(); } catch { } }
            }
            catch (Exception ex)
            {
                _trayIconKey = "";
                SetDefaultTrayIcon();
                AppLog.Warn("动态托盘图标绘制失败，已回退静态图标：" + ex.Message);
            }
        }

        private void SetDefaultTrayIcon()
        {
            if (_tray != null) _tray.Icon = _trayIcon != null ? _trayIcon : SystemIcons.Application;
            if (_dynamicTrayIcon != null)
            {
                try { _dynamicTrayIcon.Dispose(); } catch { }
                _dynamicTrayIcon = null;
            }
        }

        private void ReloadConfigIfChanged()
        {
            string error;
            if (!_cfg.ReloadIfChanged(out error))
            {
                if (!string.IsNullOrEmpty(error))
                {
                    AppLog.Warn(error);
                    ApplyCurrentUiTheme();
                    UiMessageBox.Info(error, "配置");
                }
                return;
            }
            string warning = _ctl.ReloadConfig();
            AppLog.Info("配置文件已重新加载");
            if (!string.IsNullOrEmpty(warning))
            {
                AppLog.Warn(warning);
                ApplyCurrentUiTheme();
                UiMessageBox.Info(warning, "配置");
            }
        }

        public void ShowMain()
        {
            CloseTrayMenu();
            if (_form == null || _form.IsDisposed)
            {
                _form = new UiCompactForm();
                _form.PowerClicked += delegate { ToggleManualPower(); };
                _form.ModeClicked += delegate(UiPurifierMode mode)
                {
                    string value = mode == UiPurifierMode.Sleep ? "silent" : (mode == UiPurifierMode.Auto ? "auto" : "favorite");
                    DoAction(delegate { _ctl.ManualSetMode(value); }, "切换" + ModeName(mode) + "模式");
                };
                _form.LevelCommitted += delegate(int level) { DoAction(delegate { _ctl.ManualSetFavoriteLevel(level); }, "设置风速档位"); };
                _form.ResumeAutomaticClicked += delegate { DoAction(_ctl.ResumeAutomaticControl, "恢复自动温控"); };
                _form.ReconnectClicked += delegate { DoAction(_ctl.Reconnect, "重新连接设备"); };
                _form.GamesClicked += delegate { CloseTrayMenu(); LoadCompactGameData(); };
                _form.SettingsClicked += delegate { CloseTrayMenu(); ShowSettings(0); };
                _form.HideRequested += delegate { _lastDismissUtc = DateTime.UtcNow; CloseTrayMenu(); };
                _form.FormClosing += delegate(object s, FormClosingEventArgs e)
                {
                    if (!Program.AllowClose) { e.Cancel = true; HideMain(); }
                };
                _form.Activated += delegate { ReloadConfigIfChanged(); };
            }
            ReloadConfigIfChanged();
            if (!_form.Visible) _form.ShowControlView();
            ControllerSnapshot snapshot = _ctl.GetSnapshot();
            _form.SetConnectionConfigured(snapshot.HasConnection);
            _form.UpdateState(snapshot, DateTime.Now);
            _form.RefreshTheme();
            _form.ShowPopup(ShouldShowWithoutActivation(snapshot));
        }

        private static string ModeName(UiPurifierMode mode)
        {
            if (mode == UiPurifierMode.Sleep) return "睡眠";
            if (mode == UiPurifierMode.Auto) return "自动";
            return "最爱";
        }

        private bool ShouldShowWithoutActivation(ControllerSnapshot snapshot)
        {
            if (!GameRuleCodec.NoFocusWhileGameRunning(_cfg)) return false;
            return snapshot != null && snapshot.RunningGames != null && snapshot.RunningGames.Length > 0;
        }

        private void LoadCompactGameData()
        {
            if (_form == null || _form.IsDisposed) return;
            ControllerSnapshot snapshot = _ctl.GetSnapshot();
            _form.SetGameRules(GameRuleCodec.Load(_cfg), snapshot.RunningGames);
            _form.SetGameSettings(GameRuleCodec.NoFocusWhileGameRunning(_cfg), SaveCompactGameRules);
        }

        private bool SaveCompactGameRules(IList<GameRule> rules, bool noFocus, out string error)
        {
            if (!GameRuleCodec.SaveTransactional(_cfg, rules, noFocus, out error))
            {
                AppLog.Error("保存游戏规则失败：" + (error ?? "未知错误"));
                return false;
            }
            string warning = _ctl.ReloadConfig();
            AppLog.Info("游戏规则已更新并立即生效（" + rules.Count + " 个，运行时不抢焦点=" + (noFocus ? "开" : "关") + "）");
            if (!string.IsNullOrEmpty(warning)) AppLog.Warn(warning);
            return true;
        }

        private void ApplyCurrentUiTheme()
        {
            try { UiTheme.ApplyCompactPalette(UiCompactPalette.Current()); } catch { }
        }

        private void HideMain()
        {
            CloseTrayMenu();
            if (_form != null && !_form.IsDisposed) _form.Hide();
            NotifyTrayHideOnce();
        }

        private void ShowTrayMenu()
        {
            CloseTrayMenu();
            UiCompactTrayMenuForm menu = new UiCompactTrayMenuForm();
            _trayMenu = menu;
            menu.SetAutostart(AutostartInstalled());
            menu.GamesButton.Click += delegate
            {
                _suppressTrayOpenUntil = DateTime.UtcNow.AddMilliseconds(700);
                PostUi(delegate
                {
                    CloseTrayMenu();
                    ShowGameList();
                });
            };
            menu.DetailsButton.Click += delegate { PostUi(delegate { CloseTrayMenu(); ShowDetails(); }); };
            menu.SettingsButton.Click += delegate { PostUi(delegate { ShowSettings(0); }); };
            menu.AutostartButton.Click += delegate { PostUi(delegate { CloseTrayMenu(); DoAction(ToggleAutostart, "开机自启"); }); };
            menu.ExitButton.Click += delegate { PostUi(delegate { CloseTrayMenu(); ConfirmExit(); }); };
            menu.FormClosed += delegate { if (ReferenceEquals(_trayMenu, menu)) _trayMenu = null; };
            menu.ShowNearCursor(ShouldShowWithoutActivation(_ctl.GetSnapshot()));
        }

        private void CloseTrayMenu()
        {
            if (_trayMenu != null && !_trayMenu.IsDisposed) { try { _trayMenu.Close(); } catch { } }
            _trayMenu = null;
        }
        private void ToggleBoost()
        {
            ControllerSnapshot snapshot = _ctl.GetSnapshot();
            if (snapshot.IsBoosting) _ctl.CancelBoost(); else _ctl.BoostMinutes(30);
        }

        private void ToggleManualPower()
        {
            ControllerSnapshot s = _ctl.GetSnapshot();
            string power = s.LastStatus == null ? null : MiIoClient.GetString(s.LastStatus, "power");
            if (string.IsNullOrEmpty(power)) return;
            bool on = string.Equals(power, "on", StringComparison.OrdinalIgnoreCase);
            DoAction(delegate { _ctl.ManualSetPower(!on); }, "手动控制电源");
        }

        private void ToggleAutostart()
        {
            if (AutostartInstalled()) RemoveAutostart(); else InstallAutostart();
        }

        private void DoAction(Action action, string title)
        {
            try { action(); Refresh(); }
            catch (Exception ex) { AppLog.Error(title + "失败：" + ex.Message); }
        }

        private static void PostUi(Action action)
        {
            Action run = delegate
            {
                try { action(); }
                catch (Exception ex) { AppLog.Error("界面操作失败：" + ex.Message); }
            };
            SynchronizationContext context = SynchronizationContext.Current;
            if (context != null) context.Post(delegate { run(); }, null);
            else run();
        }

        public void ShowGameList()
        {
            CloseTrayMenu();
            if (_form == null || _form.IsDisposed || !_form.Visible) ShowMain();
            LoadCompactGameData();
            _form.ShowGameListView();
        }
        private void ShowSettings(int initialTab)
        {
            CloseTrayMenu();
            ApplyCurrentUiTheme();
            using (SettingsForm dlg = new SettingsForm(_cfg, _ctl, _credentials, initialTab))
            {
                Form owner = _form != null && !_form.IsDisposed && _form.Visible ? _form : null;
                if (owner != null)
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(owner);
                }
                else
                {
                    dlg.StartPosition = FormStartPosition.CenterScreen;
                    dlg.ShowDialog();
                }
            }
            Refresh();
        }
        private void ShowDetails()
        {
            ApplyCurrentUiTheme();
            ControllerSnapshot snapshot = _ctl.GetSnapshot();
            UiMainView view = UiViewRules.Build(snapshot, DateTime.Now, BuildDataInput(snapshot), true);
            using (UiDetailsDialog dlg = new UiDetailsDialog(view))
            {
                Form owner = _form != null && !_form.IsDisposed && _form.Visible ? _form : null;
                dlg.PrepareToShow(owner);
                if (owner != null) dlg.ShowDialog(owner); else dlg.ShowDialog();
            }
        }

        private void ConfirmExit()
        {
            ApplyCurrentUiTheme();
            bool ok = UiMessageBox.Confirm(
                "确定要退出净控开源版吗？\n\n退出后自动控制将停止，净化器保持当前档位不变（不会关闭）。\n正常 Windows 关机才会自动关闭净化器。",
                "退出确认", false, true);
            if (ok) Program.RequestExit();
        }

        private static string StartupLinkPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "净控开源版.lnk");
        }

        public static bool AutostartInstalled()
        {
            return File.Exists(StartupLinkPath());
        }

        private void NotifyTrayHideOnce()
        {
            if (_closeHintShown) return;
            _closeHintShown = true;
            try
            {
                if (_tray != null)
                    _tray.ShowBalloonTip(3500, "净控开源版仍在后台控温",
                        "点关闭或最小化只会收起窗口。右键托盘可选择「游戏名单」「运行详情」「开机自启」或「退出」，只有退出才会停止自动控制（不会关净化器）。",
                        ToolTipIcon.Info);
            }
            catch { }
        }

        public static string DesktopShortcutPath()
        {
            string dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(dir)) dir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            return Path.Combine(dir, "净控开源版.lnk");
        }

        public static string StartMenuShortcutPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "净控开源版.lnk");
        }

        public static string CreateShortcutLink(string lnkPath, string args, string description)
        {
            string exe = Process.GetCurrentProcess().MainModule.FileName;
            string dir = Path.GetDirectoryName(exe);
            string ico = Path.Combine(dir, "icons", "purifier-control-open.ico");
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            try
            {
                object link = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                    new object[] { lnkPath });
                try
                {
                    t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { exe });
                    t.InvokeMember("Arguments", BindingFlags.SetProperty, null, link, new object[] { args ?? "" });
                    t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { dir });
                    t.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { description ?? "净控开源版" });
                    if (File.Exists(ico))
                        t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { ico + ",0" });
                    t.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
                    if (File.Exists(ico)) { UiNative.SetShortcutIdentity(lnkPath, Program.AppUserModelId, ico + ",0"); UiNative.RefreshShellItem(lnkPath); }
                }
                finally { Marshal.ReleaseComObject(link); }
            }
            finally { Marshal.ReleaseComObject(shell); }
            return lnkPath;
        }

        public static void InstallAutostart()
        {
            try
            {
                CreateShortcutLink(StartupLinkPath(), "-Hidden", "净控开源版 开机自启");
                AppLog.Info("已开启开机自启");
            }
            catch (Exception ex) { AppLog.Error("开启开机自启失败：" + ex.Message); }
        }

        public static void RemoveAutostart()
        {
            try
            {
                string p = StartupLinkPath();
                if (File.Exists(p)) File.Delete(p);
                AppLog.Info("已关闭开机自启");
            }
            catch (Exception ex) { AppLog.Error("关闭开机自启失败：" + ex.Message); }
        }

        public void Dispose()
        {
            _disposed = true;
            if (_themeHandler != null)
            {
                try { SystemEvents.UserPreferenceChanged -= _themeHandler; } catch { }
                _themeHandler = null;
            }
            CloseTrayMenu();
            if (_form != null && !_form.IsDisposed) { try { _form.Close(); _form.Dispose(); } catch { } }
            if (_tray != null) { try { _tray.Visible = false; _tray.Dispose(); } catch { } _tray = null; }
            if (_dynamicTrayIcon != null) { try { _dynamicTrayIcon.Dispose(); } catch { } _dynamicTrayIcon = null; }
            if (_trayIcon != null) { try { _trayIcon.Dispose(); } catch { } _trayIcon = null; }
        }
    }
}
