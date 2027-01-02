using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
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
        private UiDetailsDialog _detailsPopup;
        private bool _dialogOpen;
        private System.Windows.Forms.Timer _dismissTimer;
        private int _dismissAttempts;
        private NotifyIcon _tray;
        private Icon _trayIcon;
        private Icon _dynamicTrayIcon;
        private string _trayIconKey = "";
        private UserPreferenceChangedEventHandler _themeHandler;
        private SynchronizationContext _uiContext;
        private volatile bool _disposed;
        private bool _closeHintShown;
        private double _suppressTrayOpenUntil = double.NegativeInfinity;
        private double _lastDismissMono = double.NegativeInfinity;
        private const int UpdateCheckDelaySeconds = 15;
        private int _updateCheckCountdown;
        private string _updateReleaseUrl;

        public AppUi(Controller ctl, AppConfig cfg, string root, string version, CredentialStore credentials)
        {
            _ctl = ctl;
            _cfg = cfg;
            _credentials = credentials;
            _root = root;
            ApplyCurrentUiTheme();
            _updateCheckCountdown = _cfg.GetBool("update.autoCheck", true) ? UpdateCheckDelaySeconds : 0;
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
            _tray.Text = "净控";
            _tray.Visible = true;
            _tray.MouseUp += delegate(object sender, MouseEventArgs e)
            {
                try
                {
                    if (_dialogOpen)
                    {
                        // 模态窗口打开时右键托盘仍可用：先关掉当前对话框，再弹托盘菜单。
                        if (e.Button == MouseButtons.Right) { _dismissAttempts = 0; DismissDialogsAndShowTrayMenu(); }
                        return;
                    }
                    if (e.Button == MouseButtons.Left)
                    {
                        if (PolicyEngine.MonotonicSec() >= _suppressTrayOpenUntil)
                        {
                            // 点托盘时浮窗通常已先被 OnDeactivate→Dismiss 藏掉；用“刚隐藏”的时间判定这次点击是“关闭”，别再重新打开。
                            if ((PolicyEngine.MonotonicSec() - _lastDismissMono) < 0.5) { _lastDismissMono = double.NegativeInfinity; return; }
                            if (_form != null && !_form.IsDisposed && _form.Visible) { _lastDismissMono = double.NegativeInfinity; HideMain(); return; }
                            ShowMain();
                        }
                    }
                    else if (e.Button == MouseButtons.Right) ShowTrayMenu();
                }
                catch (Exception ex) { AppLog.Error("托盘操作失败：" + ex.Message); }
            };
            _tray.BalloonTipClicked += delegate { OpenUpdateReleasePage(); };
            _tray.BalloonTipClosed += delegate { _updateReleaseUrl = null; };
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
                try { captured.Post(delegate { if (!_disposed) { try { MiPurifierNext.Ui.UiCompactPalette.InvalidateThemeCache(); Refresh(); } catch { } } }, null); }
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
            string strategy = state.ActiveStrategy ?? "temp2";
            bool threeStage = strategy == "temp" && _cfg.GetInt("control.stStages", 3) >= 3;
            string modeShort;
            if (strategy == "temp") modeShort = threeStage ? "智能三档" : "智能两态";
            else if (strategy == "temp2") modeShort = "两态温控";
            else if (strategy == "tempLegacy") modeShort = "经典两态";
            else if (strategy == "custom") modeShort = "自定义曲线";
            else modeShort = "温控";
            string highText, lowText;
            if (strategy == "custom")
            {
                highText = "曲线";
                lowText = "按温度";
            }
            else
            {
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
                highText = high.ToString("0.#", CultureInfo.InvariantCulture) + "°C";
                lowText = low.ToString("0.#", CultureInfo.InvariantCulture) + "°C";
            }
            return new UiDataInput
            {
                StrategyText = (state.DryRun ? "影子 · " : "") + modeShort,
                HighThresholdText = highText,
                LowThresholdText = lowText,
                AreaBase = _cfg.GetNum("display.areaBase", 10.7),
                AreaStep = _cfg.GetNum("display.areaStep", 1.26)
            };
        }

        public void Refresh()
        {
            EnsureThemeSubscription();
            _ctl.ResumePendingStart();
            if (_form == null || _form.IsDisposed || !_form.Visible) ReloadConfigQuietIfChanged();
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
        }

        // 启动约 15 秒后最多触发一次自动检查更新；由 Program.Main 的 1 秒 UI 定时器调用。
        internal void TickUpdateCheck()
        {
            if (_updateCheckCountdown <= 0) return;
            _updateCheckCountdown--;
            if (_updateCheckCountdown > 0) return;
            if (!_cfg.GetBool("update.autoCheck", true)) return;
            try
            {
                UpdateCheck.CheckAsync(Program.Version, delegate(UpdateInfo info)
                {
                    SynchronizationContext context = _uiContext;
                    if (context == null) return;
                    try { context.Post(delegate { HandleAutoUpdateResult(info); }, null); } catch { }
                });
            }
            catch (Exception ex) { AppLog.Warn("自动检查更新失败：" + ex.Message); }
        }

        private void HandleAutoUpdateResult(UpdateInfo info)
        {
            if (_disposed || info == null) return;
            if (!info.Ok) { AppLog.Info("自动检查更新失败：" + (info.Error ?? "")); return; }
            if (!info.UpdateAvailable) { AppLog.Info("已是最新版本 " + Program.Version); return; }
            _updateReleaseUrl = info.ReleaseUrl;
            AppLog.Info("发现新版本 " + info.LatestVersion + "（当前 " + Program.Version + "）");
            if (_tray == null) return;
            try
            {
                _tray.ShowBalloonTip(6000, "发现新版本 v" + info.LatestVersion, "点击此通知打开 GitHub 发布页下载。", ToolTipIcon.Info);
            }
            catch { }
        }

        private void OpenUpdateReleasePage()
        {
            string url = _updateReleaseUrl;
            if (string.IsNullOrEmpty(url)) return;
            if (UiNative.OpenExternalUrl(url)) _updateReleaseUrl = null;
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
            ReloadConfigCore(false);
        }

        // 主窗隐藏时每秒检查：配置暂时读不到或用户手改 config.json 后也能自动重载，不弹模态框。
        private void ReloadConfigQuietIfChanged()
        {
            ReloadConfigCore(true);
        }

        private void ReloadConfigCore(bool quiet)
        {
            string error;
            if (!_cfg.ReloadIfChanged(out error))
            {
                if (!string.IsNullOrEmpty(error))
                {
                    AppLog.Warn(error);
                    ApplyCurrentUiTheme();
                    if (!quiet) UiMessageBox.Info(error, "配置");
                }
                return;
            }
            string warning = _ctl.ReloadConfig();
            AppLog.Info("配置文件已重新加载");
            if (!string.IsNullOrEmpty(warning))
            {
                AppLog.Warn(warning);
                ApplyCurrentUiTheme();
                if (!quiet) UiMessageBox.Info(warning, "配置");
            }
        }

        public void ShowMain()
        {
            CloseTrayMenu();
            CloseDetailsPopup();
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
                _form.AutostartClicked += delegate
                {
                    // 同名快捷方式冲突会弹出模态提示；期间主窗口失去焦点不能自动收起。
                    _form.EnterModalState();
                    try { DoAction(ToggleAutostart, "开机自启"); }
                    finally { _form.LeaveModalState(); }
                    if (_form != null && !_form.IsDisposed) _form.SetAutostart(AutostartInstalled());
                };
                _form.HideRequested += delegate { _lastDismissMono = PolicyEngine.MonotonicSec(); CloseTrayMenu(); };
                _form.FormClosing += delegate(object s, FormClosingEventArgs e)
                {
                    if (!Program.AllowClose) { e.Cancel = true; HideMain(); }
                };
                _form.Activated += delegate { ReloadConfigIfChanged(); };
            }
            ReloadConfigIfChanged();
            if (!_form.Visible && _form.View == UiCompactView.Control) _form.ShowControlView();
            ControllerSnapshot snapshot = _ctl.GetSnapshot();
            _form.SetConnectionConfigured(snapshot.HasConnection);
            _form.UpdateState(snapshot, DateTime.Now);
            _form.RefreshTheme();
            _form.SetAutostart(AutostartInstalled());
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
            AppLog.Info("游戏规则已更新并立即生效（" + rules.Count + " 个，游戏时小窗不切回桌面=" + (noFocus ? "开" : "关") + "）");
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
            CloseAllPopups();
            UiCompactTrayMenuForm menu = new UiCompactTrayMenuForm();
            _trayMenu = menu;
            menu.GamesButton.Click += delegate
            {
                _suppressTrayOpenUntil = PolicyEngine.MonotonicSec() + 0.7;
                PostUi(delegate
                {
                    CloseTrayMenu();
                    ShowGameList();
                });
            };
            menu.DetailsButton.Click += delegate { PostUi(delegate { CloseTrayMenu(); ShowDetails(); }); };
            menu.SettingsButton.Click += delegate { PostUi(delegate { ShowSettings(0); }); };
            menu.ExitButton.Click += delegate { PostUi(delegate { CloseTrayMenu(); ConfirmExit(); }); };
            menu.FormClosed += delegate { if (ReferenceEquals(_trayMenu, menu)) _trayMenu = null; };
            menu.ShowNearCursor(ShouldShowWithoutActivation(_ctl.GetSnapshot()));
        }

        private void CloseTrayMenu()
        {
            if (_trayMenu != null && !_trayMenu.IsDisposed) { try { _trayMenu.Close(); } catch { } }
            _trayMenu = null;
        }

        private void CloseDetailsPopup()
        {
            if (_detailsPopup != null && !_detailsPopup.IsDisposed) { try { _detailsPopup.Close(); } catch { } }
            _detailsPopup = null;
        }

        // 同一时间只允许一个应用窗口：打开托盘菜单 / 运行详情 / 设置前，先关掉其余弹窗并收起主窗口。
        private void CloseAllPopups()
        {
            CloseTrayMenu();
            CloseDetailsPopup();
            if (_form != null && !_form.IsDisposed && _form.Visible)
            {
                try { _form.Hide(); } catch { }
            }
        }

        // 对话框是模态的：Close() 后要等当前消息处理完、内层消息循环退出才会回到外层，
        // 所以关掉一层后用 30ms UI 定时器再回来处理下一层（嵌套的向导/曲线/确认框也能处理），全部关完再弹托盘菜单。
        private void DismissDialogsAndShowTrayMenu()
        {
            if (!_dialogOpen)
            {
                _dismissAttempts = 0;
                ShowTrayMenu();
                return;
            }
            if (++_dismissAttempts > 20) { _dismissAttempts = 0; return; }
            Form top = null;
            for (int i = Application.OpenForms.Count - 1; i >= 0; i--)
            {
                Form f = Application.OpenForms[i];
                if (f == null || f == _form || !f.Visible || f.InvokeRequired) continue;
                top = f;
                break;
            }
            if (top == null) return;
            try { top.Close(); } catch { _dismissAttempts = 0; return; }
            ScheduleDismissRetry();
        }

        private void ScheduleDismissRetry()
        {
            if (_dismissTimer == null)
            {
                _dismissTimer = new System.Windows.Forms.Timer();
                _dismissTimer.Interval = 30;
                _dismissTimer.Tick += delegate
                {
                    _dismissTimer.Stop();
                    try { DismissDialogsAndShowTrayMenu(); }
                    catch (Exception ex) { AppLog.WarnThrottled("dismiss-timer", "收起对话框异常：" + ex.Message, 300); }
                };
            }
            _dismissTimer.Stop();
            _dismissTimer.Start();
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
            CloseDetailsPopup();
            if (_form == null || _form.IsDisposed || !_form.Visible) ShowMain();
            LoadCompactGameData();
            _form.ShowGameListView();
        }
        private void ShowSettings(int initialTab)
        {
            CloseTrayMenu();
            CloseDetailsPopup();
            if (_form == null || _form.IsDisposed || !_form.Visible) ShowMain();
            if (_form == null || _form.IsDisposed) return;
            ApplyCurrentUiTheme();
            SettingsForm dlg = new SettingsForm(_cfg, _ctl, _credentials, initialTab);
            dlg.EmbeddedHost = true;
            dlg.CloseButton.DialogResult = DialogResult.None;
            dlg.DialogOpened = delegate { if (_form != null && !_form.IsDisposed) _form.EnterModalState(); };
            dlg.DialogClosed = delegate { if (_form != null && !_form.IsDisposed) _form.LeaveModalState(); };
            dlg.CloseRequested = delegate { if (_form != null && !_form.IsDisposed) _form.ShowControlView(); };
            _form.ShowSettingsView(dlg);
            Refresh();
        }
        private void ShowDetails()
        {
            CloseAllPopups();
            ApplyCurrentUiTheme();
            ControllerSnapshot snapshot = _ctl.GetSnapshot();
            UiMainView view = UiViewRules.Build(snapshot, DateTime.Now, BuildDataInput(snapshot), true);
            UiDetailsDialog dlg = new UiDetailsDialog(view);
            _detailsPopup = dlg;
            dlg.FormClosed += delegate { if (ReferenceEquals(_detailsPopup, dlg)) _detailsPopup = null; };
            dlg.ShowPopup(ShouldShowWithoutActivation(snapshot));
        }

        private void ConfirmExit()
        {
            CloseAllPopups();
            ApplyCurrentUiTheme();
            bool ok;
            _dialogOpen = true;
            try
            {
                ok = UiMessageBox.Confirm(
                    "确定要退出净控吗？\n\n退出后自动控制将停止，净化器保持当前档位不变（不会关闭）。\n正常 Windows 关机才会自动关闭净化器。",
                    "退出确认", false, false);
            }
            finally { _dialogOpen = false; }
            if (ok) Program.RequestExit();
        }

        private static string StartupLinkPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "净控.lnk");
        }

        internal static bool IsOurShortcut(string path)
        {
            string appId = UiNative.ReadShortcutAppUserModelId(path);
            return string.Equals(appId, Program.AppUserModelId, StringComparison.Ordinal);
        }

        public static bool AutostartInstalled()
        {
            string path = StartupLinkPath();
            if (!File.Exists(path)) return false;
            return IsOurShortcut(path);
        }

        private void NotifyTrayHideOnce()
        {
            if (_closeHintShown) return;
            _closeHintShown = true;
            try
            {
                if (_tray != null)
                {
                    _updateReleaseUrl = null;
                    _tray.ShowBalloonTip(3500, "净控仍在后台控温",
                        "点窗口外、按 Esc 或再点托盘图标都会收起小窗。右键托盘可选择「游戏名单」「运行详情」「设置」或「退出」，只有退出才会停止自动控制（不会关净化器）。",
                        ToolTipIcon.Info);
                }
            }
            catch { }
        }

        public static string CreateShortcutLink(string lnkPath, string args, string description)
        {
            string exe = Process.GetCurrentProcess().MainModule.FileName;
            string dir = Path.GetDirectoryName(exe);
            string ico = Path.Combine(dir, "icons", "purifier-control-open.ico");
            UiNative.CreateShortcut(
                lnkPath,
                exe,
                args ?? "",
                dir,
                description ?? "净控",
                File.Exists(ico) ? ico : null,
                0,
                Program.AppUserModelId);
            return lnkPath;
        }

        public static void InstallAutostart()
        {
            try
            {
                string p = StartupLinkPath();
                if (File.Exists(p) && !IsOurShortcut(p))
                {
                    AppLog.Warn("启动文件夹里已有同名快捷方式且不属于本程序，未覆盖");
                    UiMessageBox.Info("启动文件夹里已有一个同名的「净控.lnk」，它不属于本程序，没有被覆盖。\n如果要为净控开启开机自启，请先手动处理那个快捷方式。", "开机自启");
                    return;
                }
                CreateShortcutLink(p, "-Hidden", "净控 开机自启");
                AppLog.Info("已开启开机自启");
            }
            catch (Exception ex) { AppLog.Error("开启开机自启失败：" + ex.Message); }
        }

        public static void RemoveAutostart()
        {
            try
            {
                string p = StartupLinkPath();
                if (File.Exists(p) && IsOurShortcut(p)) File.Delete(p);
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
            if (_dismissTimer != null) { try { _dismissTimer.Stop(); _dismissTimer.Dispose(); } catch { } _dismissTimer = null; }
            CloseTrayMenu();
            CloseDetailsPopup();
            if (_form != null && !_form.IsDisposed) { try { _form.Close(); _form.Dispose(); } catch { } }
            if (_tray != null) { try { _tray.Visible = false; _tray.Dispose(); } catch { } _tray = null; }
            if (_dynamicTrayIcon != null) { try { _dynamicTrayIcon.Dispose(); } catch { } _dynamicTrayIcon = null; }
            if (_trayIcon != null) { try { _trayIcon.Dispose(); } catch { } _trayIcon = null; }
        }
    }
}
