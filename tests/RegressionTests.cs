using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using MiPurifierNext.Ui;

namespace MiPurifierNext.Tests
{
    internal static class RegressionTests
    {
        private static int _passed;
        private static int _failed;

        [STAThread]
        private static int Main()
        {
            Run("ui compact view rules", TestUiViewRules);
            Run("tray icon presentation", TestTrayIconPresentation);
            Run("ui compact state and theme", TestUiCompactStateAndTheme);
            Run("ui compact level slider", TestUiCompactLevelSlider);
            Run("ui compact form shell", TestUiCompactFormShell);            Run("ui compact responsive layout", TestUiCompactResponsiveLayout);

            Run("ui compact game views", TestUiCompactGameViews);
            Run("ui compact process picker", TestUiCompactProcessPicker);
            Run("ui text contrast", TestUiTextContrast);
            Run("ui popup placement", TestUiPopupPlacement);
            Run("unicode shortcut link", TestUnicodeShortcutLink);
            Run("config concurrent access", TestConfigConcurrency);
            Run("config reload and recovery", TestConfigReloadAndRecovery);
            Run("app data path resolution", TestAppPathResolution);
            Run("xiaomi cloud protocol vectors", TestXiaomiCloudProtocolVectors);
            Run("xiaomi qr login flow", TestXiaomiQrLoginFlow);
            Run("xiaomi cloud directory flow", TestXiaomiCloudDirectoryFlow);
            Run("unified connection defaults to scan", TestUnifiedConnectionDefaultsToScan);
            Run("unified scan verification and save flow", TestUnifiedScanVerificationAndSave);
            Run("unified mode switch and manual fallback", TestUnifiedModeSwitchAndManualFallback);
            Run("unified scan states and retry", TestUnifiedScanStatesAndRetry);
            Run("credential store protects connection", TestCredentialStoreProtectsConnection);
            Run("connection tester validates and connects", TestConnectionTesterValidationAndSuccess);
            Run("connection tester miot models", TestConnectionTesterMiotModels);
            Run("controller miot favorite level clamp", TestControllerMiotFavoriteLevelClamp);
            Run("controller miot model plumbing", TestControllerMiotModelPlumbing);
            Run("connection wizard inline validation", TestConnectionWizardInlineValidation);
            Run("lan discovery reply parsing", TestLanDiscoveryReplyParsing);
            Run("lan discovery loopback candidate", TestLanDiscoveryLoopbackCandidate);
            Run("lan discovery retries lost packet", TestLanDiscoveryRetriesLostPacket);
            Run("lan discovery broadcast targets", TestLanDiscoveryBroadcastTargets);
            Run("lan discovery multiple targets", TestLanDiscoveryMultipleTargets);
            Run("wizard applies discovery candidates", TestWizardDiscoverySelection);
            Run("controller rediscovery updates encrypted address", TestControllerRediscoveryUpdatesAddress);
            Run("compact connection state and settings entry", TestCompactConnectionStateAndSettingsEntry);
            Run("controller set connection updates endpoint", TestControllerSetConnection);
            Run("settings form advanced values", TestSettingsFormAdvancedSettings);
            Run("settings form connection lifecycle", TestSettingsFormConnectionLifecycle);
            Run("probe report hides connection details", TestProbeReportRedaction);
            Run("game detector normalization", TestGameDetectorNormalization);
            Run("game rule codec", TestGameRuleCodec);
            Run("game detector rules", TestGameDetectorRules);
            Run("controller game hot level", TestControllerGameHotLevel);
            Run("temp2 game cooldown timestamp", TestTemp2GameCooldown);
            Run("custom temperature curve", TestCustomTempCurve);
            Run("controller queued commands", TestControllerCommands);
            Run("manual command executes on control path", TestManualCommandExecution);
            Run("manual control keeps sampling temperature", TestManualControlSamplesTemperature);
            Run("sensor helper terminates a hung child", TestHungChildTimeout);
            Run("miIO normal response", delegate { TestMiIo("normal", delegate(MiIoClient c) { Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "power result"); }); });
            Run("miIO ignores wrong transaction id", delegate { TestMiIo("wrong", delegate(MiIoClient c) { Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "matched response"); }); });
            Run("miIO accepts empty ACK", delegate { TestMiIo("empty", delegate(MiIoClient c) { c.SetPower(true); }); });
            Run("miIO ignores stale empty ACK", delegate { TestMiIo("staleempty", delegate(MiIoClient c) { Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "fresh response"); }); });
            Run("miIO rejects empty ACK for get_prop", delegate { TestMiIo("empty", delegate(MiIoClient c) { bool failed = false; try { c.GetProp(new[] { "power" }); } catch (IOException) { failed = true; } Check(failed, "get_prop requires a result array"); }); });
            Run("miIO retires socket after timeout", delegate { TestMiIo("delayed", delegate(MiIoClient c) { bool failed = false; try { c.GetProp(new[] { "power" }); } catch { failed = true; } Check(failed, "first call times out"); Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "second call gets a fresh response"); }); });
            Run("miIO retires socket after malformed packet", delegate { TestMiIo("malformed", delegate(MiIoClient c) { bool failed = false; try { c.GetProp(new[] { "power" }); } catch { failed = true; } Check(failed, "first call fails"); Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "second call reconnects"); }); });
            Run("miIO rejects wrong device id and stale replies", TestMiIoRejectsWrongDidAndStaleReplies);
            Run("miIO random initial transaction id", TestMiIoRandomMessageId);
            Run("controller status cache refresh", TestControllerStatusCacheRefresh);
            Run("two-state without temperature basis", TestTwoStateWithoutTemperatureBasis);
            Run("manual reset deferred to control thread", TestManualResetDeferredToControlThread);
            Run("configured levels clamped", TestConfiguredLevelsClamped);
            Run("sensors stale cpu expires", TestSensorsStaleCpuExpires);
            Run("monotonic clock fields", TestMonotonicClockFields);
            Run("config transient read does not overwrite", TestConfigTransientReadDoesNotOverwrite);
            Run("config reload retries same stamp", TestConfigReloadRetriesSameStamp);
            Run("program ui exit ignores session ending", TestProgramUiExitCondition);
            Run("session watch update endpoint", TestSessionWatchUpdateEndpoint);
            Run("controller reload syncs session watch", TestControllerReloadSyncsSessionWatch);
            Run("dry run defaults to automatic control", TestDryRunDefaultsToAutoControl);
            Run("miIO error response advances stamp", TestMiIoErrorResponseAdvancesStamp);
            Run("power-off fast validates ack", TestPowerOffFastValidatesAck);
            Run("miot power-off fast", TestMiotPowerOffFast);
            Run("miot purifier catalog", TestMiotPurifierCatalog);
            Run("miot value conversion", TestMiotValueConversion);
            Run("miot client reads legacy shaped status", TestMiotClientReadsLegacyShapedStatus);
            Run("miot client writes and clamps", TestMiotClientWritesAndClamps);
            Run("miot client error semantics", TestMiotClientErrorSemantics);
            Run("miot probe and legacy regression", TestMiotProbeAndLegacyRegression);

            Run("rediscover skipped without known device id", TestRediscoverSkippedWithoutKnownDeviceId);
            Run("session watch only powers off after confirmed ending", TestSessionWatchConfirmedEndingOnly);
            Run("device write gate serializes shutdown power-off", TestDeviceWriteGateSerializesShutdownPowerOff);
            Run("controller device write respects shutdown fence", TestControllerWriteRespectsShutdownFence);
            Run("wizard failure focus and hide hint copy", TestWizardFailureFocusAndCopy);
            Run("user facing copy avoids jargon and unreal controls", TestUserFacingCopyFixes);
            Run("snapshot exposes monotonic status age", TestSnapshotExposesMonotonicStatusAge);
            Run("theme switch reapplies tone colors without a state change", TestThemeSwitchReappliesToneColors);
            Run("unchanged running games keep the cached list", TestRunningGamesUpdateIsStable);
            Run("config try commit is transactional", TestConfigTryCommitIsTransactional);
            Run("log keep days applies on reload", TestLogKeepDaysAppliesOnReload);
            Run("app log throttled by key", TestAppLogThrottled);
            Run("settings status resets after further edits", TestSettingsStatusResetsAfterEdit);
            Run("main window exposes state accessibility summary", TestMainWindowAccessibilitySummary);
            Run("confirm and details dialogs expose their content", TestConfirmAndDetailsAccessibility);
            Run("game subviews keep state on dismiss and escape", TestGameSubviewsKeepStateOnDismissAndEscape);
            Run("show main keeps game subview", TestShowMainKeepsGameSubview);
            Run("curve chart keyboard selects points", TestCurveChartKeyboardSelectsPoints);
            Run("compact form skips unchanged state updates", TestCompactFormSkipsUnchangedState);
            Run("theme lookups are cached until invalidated", TestThemeLookupsAreCached);
            Run("installed fonts are enumerated once", TestFontFamiliesEnumeratedOnce);
            Run("form dispose releases the rounded region", TestFormDisposeReleasesRegion);
            Run("compact state exposes structured fields", TestCompactStateStructuredFields);
            Run("game detector scan does not block snapshot readers", TestGameDetectorScanDoesNotBlockSnapshot);
            Run("sensor probes back off after failures and fallback success", TestSensorProbeBackoff);
            Run("log redaction covers redirected user paths", TestAppLogRedactionCoversRedirectedPaths);
            Run("config save refusal omits the full path", TestConfigSaveErrorOmitsFullPath);
            Run("abandoned single instance mutex counts as owned", TestAbandonedMutexIsTreatedAsOwned);
            Run("released single instance mutex allows a new owner", TestReleaseMutexAllowsNewOwner);
            Run("controller deadlines use monotonic clock", TestControllerUsesMonotonicDeadlines);
            Run("monotonic deadlines follow injected clock", TestMonotonicDeadlinesFollowInjectedClock);
            Run("config numeric values reject NaN and overflow", TestConfigNumericValueValidation);
            Run("custom curve rejects non-finite points", TestCustomCurveRejectsNonFinite);
            Run("huge sample interval does not kill control loop", TestHugeSampleIntervalDoesNotKillControlLoop);
            Run("hidden refresh reloads transiently unreadable config", TestHiddenRefreshReloadsTransientConfig);
            Run("controller stop timeout keeps a single control loop", TestControllerStopTimeoutSingleLoop);
            Run("controller commands wake the control loop", TestControllerCommandsWakeLoop);
            Run("ui compact tray menu", TestUiCompactTrayMenu);
            Run("dialog owner resolution", TestDialogOwnerResolution);
            Run("update check version compare and release parse", TestUpdateCheckParsing);
            Run("auto update check counts down once", TestAutoUpdateCheckSchedule);
            Run("settings form exposes update check button", TestSettingsUpdateCheckButton);
            Console.WriteLine("RESULT passed=" + _passed + " failed=" + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            int before = _failed;
            try { test(); }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + ": " + ex.GetType().Name + " " + ex.Message);
                return;
            }
            Console.WriteLine((_failed == before ? "[PASS] " : "[FAIL] ") + name);
        }

        private static void Check(bool ok, string what)
        {
            if (ok) { _passed++; return; }
            _failed++;
            throw new Exception("assertion failed: " + what);
        }

        private static bool ContainsBytes(byte[] haystack, byte[] needle)
        {
            if (haystack == null || needle == null || needle.Length == 0 || haystack.Length < needle.Length) return false;
            for (int i = 0; i <= haystack.Length - needle.Length; i++)
            {
                int j = 0;
                while (j < needle.Length && haystack[i + j] == needle[j]) j++;
                if (j == needle.Length) return true;
            }
            return false;
        }

        private static string TempFile(string name)
        {
            string dir = Path.Combine(Path.GetTempPath(), "MiPurifierNextTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, name);
        }

        private static void TestAppLogThrottled()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Func<double> previous = PolicyEngine.MonotonicSecOverride;
            try
            {
                AppLog.Init(dir, "debug", 14, false);
                double now = 1000;
                PolicyEngine.MonotonicSecOverride = delegate { return now; };
                AppLog.WarnThrottled("throttle-warn", "first message", 300);
                AppLog.WarnThrottled("throttle-warn", "second message", 300);
                now += 301;
                AppLog.WarnThrottled("throttle-warn", "third message", 300);
                AppLog.ErrorThrottled("throttle-err", "error once", 300);
                AppLog.DebugThrottled("throttle-dbg", "debug once", 300);
                string log = File.ReadAllText(AppLog.CurrentPath, Encoding.UTF8);
                Check(log.Contains("first message") && !log.Contains("second message") && log.Contains("third message"),
                    "throttled log writes once per window then resumes after the window");
                Check(log.Contains("error once") && log.Contains("debug once"), "throttled error and debug levels write when level allows");
            }
            finally
            {
                PolicyEngine.MonotonicSecOverride = previous;
                try { Directory.Delete(dir, true); } catch { }
            }
        }
        private static void TestUnicodeShortcutLink()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenShortcut-" + Guid.NewGuid().ToString("N") + "-中文目录");
            Directory.CreateDirectory(dir);
            string lnk = Path.Combine(dir, "启动 快捷方式.lnk");
            try
            {
                AppUi.CreateShortcutLink(lnk, "-Hidden", "净控 开机自启");
                Check(File.Exists(lnk), "unicode shortcut link is created");
                byte[] shortcutBytes = File.ReadAllBytes(lnk);
                Check(ContainsBytes(shortcutBytes, Encoding.Unicode.GetBytes(Program.AppUserModelId)), "unicode shortcut keeps AppUserModelID");
                Check(Directory.GetFiles(dir, "*.tmp.lnk").Length == 0, "unicode shortcut leaves no temporary files");
                Check(UiNative.ReadShortcutAppUserModelId(lnk) == Program.AppUserModelId, "shortcut AppUserModelID can be read back");
                Check(AppUi.IsOurShortcut(lnk), "our shortcut is recognised by AppUserModelID");
                string other = Path.Combine(dir, "别的程序.lnk");
                UiNative.CreateShortcut(other, Path.Combine(Environment.SystemDirectory, "notepad.exe"), "", "", "other", null, 0, "MiPurifierLink.Next.Desktop.1.7.6");
                Check(!AppUi.IsOurShortcut(other), "same-name shortcut from another app is not treated as ours");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
        private static void TestUiViewRules()
        {
            Font regular = UiTheme.Font(12f, FontStyle.Regular);
            Font same = UiTheme.Font(12.01f, FontStyle.Regular);
            Font bold = UiTheme.Font(12f, FontStyle.Bold);
            Check(object.ReferenceEquals(regular, same) && !object.ReferenceEquals(regular, bold), "font cache uses quantized size and style");
            DateTime now = new DateTime(2026, 12, 25, 12, 0, 0);
            ControllerSnapshot s = new ControllerSnapshot();
            s.Online = true; s.State = PurifierState.Cool; s.SlowTemp = 63.4;
            UiMainView v = UiViewRules.Build(s, now);
            Check(v.ModeText == "睡眠模式", "sleep mode title");
            Check(v.TempText == "63.4", "temperature text");
            Check(v.StatusText == "在线" && v.StatusTone == UiTone.Success, "online compact status");
            Check(v.PauseText == "暂停 30 分钟" && v.BoostText == "强风助推 30 分钟", "idle action labels");
            s.IsPaused = true; s.HoldUntil = now.AddSeconds(61);
            v = UiViewRules.Build(s, now);
            Check(v.PauseText.StartsWith("恢复控制") && v.PauseActive, "active pause label");
            Check(v.StatusText.StartsWith("已暂停") && v.StatusTone == UiTone.Warning, "active pause status");
            s.IsPaused = false; s.IsBoosting = true; s.BoostUntil = now.AddSeconds(121);
            v = UiViewRules.Build(s, now);
            Check(v.BoostText.StartsWith("取消助推") && v.BoostActive, "active boost label");
            Check(Math.Abs(v.RingFraction - (63.4 - 30.0) / 60.0) < 0.0001, "ring fraction follows the displayed temperature");
            s.IsBoosting = false;
            s.SlowTemp = 45.0;
            double ring45 = UiViewRules.Build(s, now).RingFraction;
            s.SlowTemp = 75.0; s.State = PurifierState.Hot; s.IsBoosting = true; s.GameActive = true;
            v = UiViewRules.Build(s, now);
            Check(Math.Abs(ring45 - 0.25) < 0.0001 && Math.Abs(v.RingFraction - 0.75) < 0.0001, "ring tracks temperature instead of gear, boost or game lock");
            s.IsBoosting = false; s.GameActive = false; s.State = PurifierState.Cool;
            s.SlowTemp = 20.0; v = UiViewRules.Build(s, now);
            Check(v.RingFraction == 0.0, "ring clamps to empty below 30C");
            s.SlowTemp = 95.0; v = UiViewRules.Build(s, now);
            Check(v.RingFraction == 1.0, "ring clamps to full at or above 90C");
            s.SlowTemp = null; v = UiViewRules.Build(s, now);
            Check(v.RingFraction == 0.0, "ring stays empty without a temperature reading");
            s.SlowTemp = 63.4;
            s.Online = false;
            v = UiViewRules.Build(s, now);
            Check(v.StatusText.StartsWith("设备离线") && v.StatusTone == UiTone.Danger, "offline status");
            s.Online = true; s.State = PurifierState.Cool; s.SlowTemp = 63.4; s.CpuTemp = 72.0; s.GpuTemp = 65.0;
            s.CpuLoad = 32; s.GpuLoad = 18;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on"; s.LastStatus["filter1_life"] = 82; s.LastStatus["f1_hour"] = 3500; s.LastStatus["aqi"] = 18; s.LastStatus["humidity"] = 45;
            s.LastStatus["temp_dec"] = "246"; s.LastStatus["mode"] = "silent"; s.LastStatus["favorite_level"] = 4;
            s.LastStatus["motor1_speed"] = "352"; s.StatusAgeSeconds = 0;
            UiDataInput data = new UiDataInput();
            data.StrategyText = "两态温控"; data.HighThresholdText = "68°C"; data.LowThresholdText = "64°C";
            v = UiViewRules.Build(s, now, data, true);
            Check(v.ControlText == "自动温控中" && v.ControlDetailText == "正在自动调节", "run control summary");
            Check(v.StrategyText == "两态温控", "run strategy text");
            Check(v.SlowValueText == "63.4°C" && v.CpuTempText == "72.0°C" && v.GpuTempText == "65.0°C", "run temperatures");
            Check(v.CpuLoadText == "32%" && v.GpuLoadText == "18%", "run loads");
            Check(v.HighThresholdText == "68°C" && v.LowThresholdText == "64°C", "thresholds");
            Check(v.GameLockText == "未触发", "game lock idle");
            Check(v.Pm25ValueText == "18" && v.Pm25GradeText == "优", "pm2.5 and grade");
            Check(v.FilterText == "82%" && v.FilterPercent == 82 && v.FilterDays == 119 && v.FilterDaysText == "预计还可使用 119 天", "filter life and estimated days");
            Check(v.HumidityText == "45%" && v.RoomTempText == "24.6°C", "humidity and room temp");
            Check(v.OnlineText == "在线" && v.DeviceBadgeText == "设备在线", "device online state");
            Check(v.DeviceModeText == "睡眠模式" && v.GearText == "静音" && v.RpmText == "352 rpm", "device mode gear and rpm");
            Check(UiViewRules.BuildTrayTooltip(v) == "睡眠模式 · 63°C", "tray tooltip contains mode and rounded CPU temperature");
            Check(UiViewRules.BuildTrayTooltip(s) == "睡眠模式 · 63°C", "lightweight tray tooltip uses rounded CPU temperature");
            s.CpuLoad = 99;
            UiMainView changedRun = UiViewRules.Build(s, now, data, true);
            Check(v.OverviewSameAs(changedRun) && !v.RunSameAs(changedRun), "overview ignores hidden run-page changes");
            s.CpuLoad = 32;
            Check(UiViewRules.TrayMenuItems.Length == 4 && UiViewRules.TrayMenuItems[0] == "游戏名单" && UiViewRules.TrayMenuItems[1] == "运行详情" && UiViewRules.TrayMenuItems[2] == "设置" && UiViewRules.TrayMenuItems[3] == "退出", "tray menu has four actions including settings without logs or autostart");
            Check(v.PurifierPowerKnown && v.PurifierPowerOn && v.PurifierMode == UiPurifierMode.Sleep, "manual power and sleep mode view");
            Check(v.FavoriteLevel == 4 && v.FavoriteAreaText == "约 14.5㎡" && v.PowerActionText == "关闭", "favorite level area and power action");
            s.LastStatus["mode"] = "favorite"; s.LastStatus["favorite_level"] = 7;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.ModeText == "最爱模式" && v.PurifierMode == UiPurifierMode.Favorite, "overview follows actual favorite mode");
            Check(UiViewRules.BuildTrayTooltip(s) == "最爱模式 · 63°C", "lightweight tooltip follows actual mode");
            s.ManualOverride = true; s.ManualPending = true; s.ManualTargetKind = 4; s.ManualTargetFavoriteLevel = 9;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.PurifierMode == UiPurifierMode.Favorite && v.FavoriteLevel == 9 && v.ManualPending, "pending slider target shown immediately");
            Check(v.ModeText == "最爱模式" && v.FavoriteAreaText == "约 20.8㎡", "pending favorite target reflected in overview and area");
            s.ManualOverride = false; s.ManualPending = false; s.ManualTargetKind = 0; s.ManualTargetFavoriteLevel = -1;
            s.LastStatus = null;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.FilterText == "--" && v.FilterPercent == -1 && v.FilterDaysText.Length == 0 && v.DeviceModeText == "--" && v.RpmText == "--", "missing device values fall back to --");
            s.ManualOverride = true; s.ManualPending = false;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.StatusText == "手动控制中" && v.ControlText == "手动控制中" && v.ControlDetailText == "自动温控已暂停", "persistent manual state view");
            s.ManualPending = true;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.StatusText == "正在应用手动命令" && v.ControlDetailText == "等待设备确认", "pending manual state view");
            s.ManualOverride = false; s.ManualPending = false;
            s.GameActive = true; s.GameName = "cs2.exe";
            v = UiViewRules.Build(s, now, data, true);
            Check(v.GameLockText == "已命中 · cs2.exe" && v.ControlText == "游戏锁", "game lock run page");
            Check(v.GameActive && v.GameNameText == "cs2.exe", "active game fields for compact banner");

            // v1.9.0 view additions: sync text, composed summary, delta captions
            s.GameActive = false; s.GameName = null;
            v = UiViewRules.Build(s, now, data, true);
            Check(!v.GameActive && v.GameNameText.Length == 0, "inactive game fields clear for compact banner");
            s.StatusAgeSeconds = -1;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "未同步", "sync text before first status");
            s.StatusAgeSeconds = 20;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "刚刚", "sync text under a minute");
            s.StatusAgeSeconds = 300;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "5 分钟前", "sync text minutes");
            s.StatusAgeSeconds = 10800;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "3 小时前", "sync text hours");
            UiMainView aged = v;
            s.StatusAgeSeconds = 10;
            UiMainView fresh = UiViewRules.Build(s, now, data, true);
            Check(!fresh.OverviewSameAs(aged) && !fresh.DeviceSameAs(aged), "sync text participates in page change detection");
            Check(fresh.RunSameAs(aged), "sync text does not invalidate the run page");

            s.SlowTemp = 69.2; s.CpuTemp = 72.0; s.GpuTemp = 54.0;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["mode"] = "favorite"; s.LastStatus["favorite_level"] = 4;
            s.LastStatus["motor1_speed"] = "352"; s.StatusAgeSeconds = 0; s.LastStatus["power"] = "on";
            s.LastStatus["temp_dec"] = "283"; s.LastStatus["humidity"] = "71";
            v = UiViewRules.Build(s, now, data, true);
            Check(v.ModeSummaryText == "4 档 · 约 352 rpm · 14.5㎡", "mode summary joins gear, rpm and area");
            Check(v.CpuDeltaText == "高于慢中值 2.8°C" && v.GpuDeltaText == "低于慢中值 15.2°C", "delta captions from slow median");
            s.CpuTemp = 69.2;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.CpuDeltaText == "与慢中值持平", "delta caption equal");
            s.CpuTemp = null;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.CpuDeltaText == "", "delta caption empty without cpu temp");
        }

        private static void TestTrayIconPresentation()
        {
            ControllerSnapshot s = new ControllerSnapshot();
            s.Online = true;
            s.SlowTemp = 24.4;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on";
            s.LastStatus["mode"] = "silent"; s.StatusAgeSeconds = 0;

            UiTrayPresentation p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Temperature == 24 && p.Mode == UiPurifierMode.Sleep, "tray icon uses rounded CPU slow median and sleep mode");
            Check(p.Tooltip == "睡眠模式 · 24°C", "tray tooltip shows sleep mode and integer CPU temperature");

            s.LastStatus["mode"] = "favorite";
            p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Mode == UiPurifierMode.Favorite && p.Tooltip == "最爱模式 · 24°C", "tray icon favorite mode");

            s.LastStatus["mode"] = "auto";
            p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Mode == UiPurifierMode.Auto && p.Tooltip == "自动模式 · 24°C", "tray icon auto mode");

            s.ManualOverride = true; s.ManualPending = true;
            p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Dimmed && p.Temperature == 24 && p.Mode == UiPurifierMode.Auto && p.Tooltip == "切换中 · --", "pending manual switch dims the temperature icon instead of swapping it");
            s.ManualOverride = false; s.ManualPending = false;

            s.SlowTemp = 103.6;
            p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Temperature == 104 && p.Tooltip == "自动模式 · 104°C", "tray icon handles three digit CPU temperature");
            s.SlowTemp = -5.5;
            p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Temperature == -6 && p.Tooltip == "自动模式 · -6°C", "tray icon rounds negative CPU temperature away from zero");

            s.SlowTemp = null;
            p = UiViewRules.BuildTrayPresentation(s);
            Check(p.UseDefaultIcon && p.Tooltip == "自动模式 · --", "missing CPU temperature falls back to default icon with mode tooltip");
            s.SlowTemp = double.NaN;
            p = UiViewRules.BuildTrayPresentation(s);
            Check(p.UseDefaultIcon && p.Tooltip == "自动模式 · --", "invalid CPU temperature falls back to default icon");
            s.SlowTemp = 24.0;
            s.Online = false;
            p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Dimmed && p.Temperature == 24 && p.Mode == UiPurifierMode.Auto && p.Tooltip == "设备离线 · --", "offline tray state dims the last temperature icon");
            s.Online = true;
            s.LastStatus["power"] = "off";
            p = UiViewRules.BuildTrayPresentation(s);
            Check(p.UseDefaultIcon && p.Tooltip == "已关闭", "powered off tray state uses default icon and tooltip");
            s.LastStatus["power"] = "on";
            s.LastStatus["mode"] = "other";
            p = UiViewRules.BuildTrayPresentation(s);
            Check(p.UseDefaultIcon && p.Tooltip == "等待状态", "unknown mode falls back to default icon and waiting tooltip");
            s.LastStatus["mode"] = "auto";
            s.StatusAgeSeconds = UiViewRules.StatusFreshSeconds + 5;
            p = UiViewRules.BuildTrayPresentation(s);
            Check(!p.UseDefaultIcon && p.Dimmed && p.Tooltip == "等待状态", "stale tray status dims the temperature icon");

            Check(UiTrayIconRenderer.Foreground(true).ToArgb() == Color.FromArgb(0xFF, 0x1A, 0x1A, 0x1A).ToArgb(), "light taskbar uses dark foreground");
            Check(UiTrayIconRenderer.Foreground(false).ToArgb() == Color.FromArgb(0xFF, 0xF5, 0xF5, 0xF5).ToArgb(), "dark taskbar uses light foreground");
            string k1 = UiTrayIconRenderer.CacheKey(24, UiPurifierMode.Sleep, true, 16);
            string k2 = UiTrayIconRenderer.CacheKey(25, UiPurifierMode.Sleep, true, 16);
            string k3 = UiTrayIconRenderer.CacheKey(24, UiPurifierMode.Favorite, true, 16);
            string k4 = UiTrayIconRenderer.CacheKey(24, UiPurifierMode.Sleep, false, 16);
            string k5 = UiTrayIconRenderer.CacheKey(24, UiPurifierMode.Sleep, true, 32);
            Check(k1 != k2 && k1 != k3 && k1 != k4 && k1 != k5, "tray cache key changes for temperature, mode, theme and size");

            using (Bitmap bmp16 = UiTrayIconRenderer.RenderBitmap(24, UiPurifierMode.Sleep, true, 16))
            {
                Check(bmp16.Width == 16 && bmp16.Height == 16 && bmp16.PixelFormat == System.Drawing.Imaging.PixelFormat.Format32bppArgb, "16px tray bitmap has ARGB format");
                Check(bmp16.GetPixel(0, 0).A == 0 && bmp16.GetPixel(15, 15).A == 0, "tray bitmap background is transparent");
            }
            using (Bitmap bmp32 = UiTrayIconRenderer.RenderBitmap(24, UiPurifierMode.Favorite, false, 32))
            using (Icon icon = UiTrayIconRenderer.Create(24, UiPurifierMode.Favorite, false, 32))
            {
                Check(bmp32.Width == 32 && bmp32.Height == 32, "32px tray candidate renders");
                Check(icon.Width == 32 && icon.Height == 32, "32px tray icon clone renders");
            }
            using (Icon icon16 = UiTrayIconRenderer.Create(24, UiPurifierMode.Auto, true, 16))
            {
                Check(icon16.Width == 16 && icon16.Height == 16, "16px tray icon renders");
            }
            using (Bitmap bmp16 = UiTrayIconRenderer.RenderDisplayBitmap(24, UiPurifierMode.Sleep, true, 16))
            {
                int top = 16, bottom = -1;
                // Scan the temperature digits only; the mode badge may extend past x=8.
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 8; x++)
                        if (bmp16.GetPixel(x, y).A > 40) { if (y < top) top = y; if (y > bottom) bottom = y; }
                Check(bottom - top + 1 >= 8 && bottom - top + 1 <= 11, "16px tray temperature digits match the reference proportion (8-11px tall)");
                Check(bottom - top + 1 > 0 && (8.4f + 1f) / (float)(bottom - top + 1) <= 1.35f, "16px tray temperature digits keep a natural aspect ratio");
                Check(bmp16.GetPixel(15, 15).A == 0 && bmp16.GetPixel(0, 0).A == 0, "enlarged tray digits keep icon corners clear");
            }
            using (Bitmap bmp3 = UiTrayIconRenderer.RenderDisplayBitmap(104, UiPurifierMode.Sleep, true, 16))
            using (Bitmap bmpNeg = UiTrayIconRenderer.RenderDisplayBitmap(-6, UiPurifierMode.Sleep, true, 16))
            {
                bool clear3 = true, clearNeg = true;
                for (int i = 0; i < 16; i++)
                {
                    if (i < 11 && (bmp3.GetPixel(i, 0).A > 0 || bmp3.GetPixel(i, 15).A > 0)) clear3 = false;
                    if (i < 11 && (bmpNeg.GetPixel(i, 0).A > 0 || bmpNeg.GetPixel(i, 15).A > 0)) clearNeg = false;
                }
                Check(clear3 && clearNeg, "three digit and negative tray temperatures stay inside the 16px box");
            }
            using (Bitmap mSleep = UiTrayIconRenderer.RenderDisplayBitmap(24, UiPurifierMode.Sleep, true, 16))
            using (Bitmap mFav = UiTrayIconRenderer.RenderDisplayBitmap(24, UiPurifierMode.Favorite, true, 16))
            using (Bitmap mAuto = UiTrayIconRenderer.RenderDisplayBitmap(24, UiPurifierMode.Auto, true, 16))
            {
                int diffSF = 0, diffFA = 0;
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        if (mSleep.GetPixel(x, y).ToArgb() != mFav.GetPixel(x, y).ToArgb()) diffSF++;
                        if (mFav.GetPixel(x, y).ToArgb() != mAuto.GetPixel(x, y).ToArgb()) diffFA++;
                    }
                Check(diffSF > 0 && diffFA > 0, "mode badge stays distinguishable on the 16px icon");
            }
            using (Bitmap direct32 = UiTrayIconRenderer.RenderBitmap(24, UiPurifierMode.Sleep, true, 32))
            using (Bitmap display32 = UiTrayIconRenderer.RenderDisplayBitmap(24, UiPurifierMode.Sleep, true, 32))
            {
                int diff = 0;
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                        if (direct32.GetPixel(x, y).ToArgb() != display32.GetPixel(x, y).ToArgb()) diff++;
                Check(diff > 0, "display renderer supersamples before scaling at every target size");
            }
            using (Bitmap display20 = UiTrayIconRenderer.RenderDisplayBitmap(48, UiPurifierMode.Favorite, false, 20))
            {
                Check(display20.Width == 20 && display20.Height == 20, "20px tray display candidate renders");
                Check(display20.GetPixel(0, 0).A == 0 && display20.GetPixel(19, 19).A == 0, "20px tray display candidate keeps corners transparent");
                bool hasInk = false;
                for (int y = 0; y < 20 && !hasInk; y++)
                    for (int x = 0; x < 20; x++)
                        if (display20.GetPixel(x, y).A > 40) { hasInk = true; break; }
                Check(hasInk, "20px tray display candidate contains ink");
            }
            using (Bitmap hiSleep = UiTrayIconRenderer.RenderBitmap(24, UiPurifierMode.Sleep, true, 128))
            using (Bitmap hiFavorite = UiTrayIconRenderer.RenderBitmap(24, UiPurifierMode.Favorite, true, 128))
            using (Bitmap hiAuto = UiTrayIconRenderer.RenderBitmap(24, UiPurifierMode.Auto, true, 128))
            {
                Check(hiSleep.GetPixel(95, 55).A > 0, "sleep badge is a filled crescent solid enough for the 16px taskbar");
                Check(hiSleep.GetPixel(86, 40).A > 0 && hiSleep.GetPixel(100, 64).A == 0, "sleep badge crescent spans the outer arc and stops at the rim");
                Check(hiSleep.GetPixel(122, 25).A == 0, "sleep badge opens toward the upper right");
                Check(hiFavorite.GetPixel(102, 56).A > 0, "favorite badge is a filled parametric heart");
                Check(hiAuto.GetPixel(106, 36).A == 0, "auto badge is hollow");
                Check(hiAuto.GetPixel(106, 53).A > 0, "auto badge ring uses the specified radius and center height");
            }
        }
        private static void TestUiCompactStateAndTheme()
        {
            UiCompactPalette light = UiCompactPalette.Light;
            UiCompactPalette dark = UiCompactPalette.Dark;
            Check(light.Background.ToArgb() == Color.FromArgb(0xFB, 0xFD, 0xFF).ToArgb(), "compact light background color");
            Check(light.Text.ToArgb() == Color.FromArgb(0x15, 0x22, 0x2B).ToArgb(), "compact light text color");
            Check(light.Muted.ToArgb() == Color.FromArgb(0x5C, 0x6F, 0x7A).ToArgb(), "compact light muted color");
            Check(light.Line.ToArgb() == Color.FromArgb(0xE2, 0xE5, 0xE8).ToArgb(), "compact light line color");
            Check(light.Accent.ToArgb() == Color.FromArgb(0x0D, 0x94, 0x88).ToArgb(), "compact light accent color");
            Check(dark.Background.ToArgb() == Color.FromArgb(0x13, 0x19, 0x1F).ToArgb(), "compact dark background color");
            Check(dark.Text.ToArgb() == Color.FromArgb(0xEA, 0xF2, 0xF5).ToArgb(), "compact dark text color");
            Check(dark.Muted.ToArgb() == Color.FromArgb(0x8F, 0xA3, 0xAE).ToArgb(), "compact dark muted color");
            Check(dark.Line.ToArgb() == Color.FromArgb(0x2B, 0x30, 0x35).ToArgb(), "compact dark line color");

            DateTime now = new DateTime(2026, 12, 30, 12, 0, 0);
            ControllerSnapshot s = new ControllerSnapshot();
            s.Online = true;
            s.State = PurifierState.Cool;
            s.SlowTemp = 63.4;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on";
            s.LastStatus["mode"] = "auto";
            s.LastStatus["favorite_level"] = 9;
            s.LastStatus["aqi"] = 18;
            s.LastStatus["temp_dec"] = "246";
            s.LastStatus["humidity"] = "45";
            s.LastStatus["filter1_life"] = 82; s.StatusAgeSeconds = 0;
            UiCompactState state = UiCompactState.Build(s, now);
            Check(state.Online && state.PowerKnown && state.PowerOn, "compact state reflects online power");
            Check(state.TempValue == "63°" && state.TempLabel == "CPU 温度", "compact state maps CPU temperature as the big number");
            Check(state.BottomLine == "PM2.5 18 优 · 24.6°C · 45% · 滤芯 82%", "compact state maps PM2.5, room, humidity and filter in the bottom summary");
            Check(state.ControlText == "自动温控中" && state.ControlDetail == "正在自动调节", "compact state exposes control state and detail");
            Check(state.PowerText == "关电源" && state.LevelSummary == "自动调节" && string.IsNullOrEmpty(state.TempHint), "compact state exposes action label, level summary and empty temp hint when healthy");
            Check(state.Pm25Text == "PM2.5 18 优" && state.RoomText == "室温 24.6°C" && state.HumidityText == "湿度 45%" && state.FilterText == "滤芯 82%", "compact state maps labelled secondary readings");
            Check(state.RingFraction > 0.05 && state.RingFraction <= 1.0, "compact state exposes ring fraction for online control");
            s.LastStatus["f1_hour"] = 3500;
            state = UiCompactState.Build(s, now);
            Check(state.BottomLine == "PM2.5 18 优 · 24.6°C · 45% · 滤芯 82%（119天）", "compact bottom line appends filter remaining days in parentheses");
            Check(state.FilterText == "滤芯 82%（119天）", "compact filter text keeps remaining days for the tooltip");
            s.LastStatus["f1_hour"] = null;
            Check(state.Mode == UiPurifierMode.Auto && state.Level == 0, "compact state hides the level in automatic mode");
            Check(state.ControlsEnabled && state.PowerEnabled && !state.Dimmed, "compact state enables controls when online and on");
            Check(state.LevelText == "自动", "compact state labels device auto mode on the slider");
            s.LastStatus["mode"] = "silent";
            state = UiCompactState.Build(s, now);
            Check(state.LevelText == "静音" && state.Level == 0, "compact state labels sleep mode as 静音 without a stale level");
            s.LastStatus["mode"] = "favorite";
            state = UiCompactState.Build(s, now);
            Check(state.LevelText == null && state.Level == 9, "compact state shows the numeric level in favourite mode");
            s.LastStatus["mode"] = "auto";
            state = UiCompactState.Build(s, now);

            s.LastStatus["temp_dec"] = "240";
            state = UiCompactState.Build(s, now);
            Check(state.BottomLine == "PM2.5 18 优 · 24°C · 45% · 滤芯 82%", "compact state removes .0 from integer room temperature");

            s.SlowTemp = 103.6;
            state = UiCompactState.Build(s, now);
            Check(state.TempValue == "104°", "compact state renders three digit CPU temperature");
            s.SlowTemp = -5.5;
            state = UiCompactState.Build(s, now);
            Check(state.TempValue == "-6°", "compact state rounds negative CPU temperature away from zero");
            s.SlowTemp = null;
            state = UiCompactState.Build(s, now);
            Check(state.TempValue == "--", "compact state falls back to placeholder without CPU temperature");
            s.SlowTemp = 63.4;

            s.ManualOverride = true;
            s.ManualPending = true;
            state = UiCompactState.Build(s, now);
            Check(state.ManualOverride && state.ManualText == "恢复中…", "compact state exposes pending manual restore entry");
            s.ManualPending = false;
            state = UiCompactState.Build(s, now);
            Check(state.ManualText == "恢复自动" && state.ControlText == "手动控制中" && state.ControlDetail == "自动温控已暂停", "compact state exposes active manual control and restore action");

            s.ManualOverride = false;
            s.IsPaused = true;
            s.HoldUntil = now.AddMinutes(25);
            state = UiCompactState.Build(s, now);
            Check(state.ControlText == "已暂停" && state.ControlDetail == "25 分钟后恢复", "compact state exposes pause state and automatic resume");
            s.IsPaused = false;
            s.HoldUntil = DateTime.MinValue;
            s.IsBoosting = true;
            s.BoostUntil = now.AddMinutes(10);
            state = UiCompactState.Build(s, now);
            Check(state.ControlText == "强风助推中" && state.ControlDetail == "10 分钟后结束", "compact state exposes boost state and automatic end");
            s.IsBoosting = false;
            s.BoostUntil = DateTime.MinValue;
            s.GameActive = true;
            s.GameName = "Test Game";
            state = UiCompactState.Build(s, now);
            Check(state.ControlText == "游戏锁" && state.ControlDetail == "Test Game", "compact state exposes game lock");
            s.GameActive = false;
            s.GameName = null;

            s.Online = false;
            state = UiCompactState.Build(s, now);
            Check(state.StatusText == "离线 · 重连" && state.ReconnectClickable && state.Dimmed && !state.ControlsEnabled, "compact state offline fallback");
            Check(state.RingFraction == 0.0, "compact ring shows no fill when offline");
            Check(state.ControlText == "设备离线" && state.ControlDetail == "正在重试连接" && state.TempHint == "设备离线", "compact state explains offline control and temperature");
            Check(state.PowerText == "电源" && state.LevelSummary == "不可调节", "compact state disables power and level labels while offline");

            s.Online = true;
            s.ManualOverride = false;
            s.ManualPending = false;
            s.LastStatus["power"] = "off";
            state = UiCompactState.Build(s, now);
            Check(state.PowerKnown && !state.PowerOn && state.PowerEnabled && !state.ControlsEnabled && state.Dimmed, "compact state power off disables modes but allows power button");
            Check(state.StatusText == "已关闭" && state.TempValue == "--" && state.BottomLine == "PM2.5 -- · -- · -- · 滤芯 --", "compact state power off shows closed and placeholders");
            Check(state.ControlText == "设备已关闭" && state.ControlDetail == "电源已关闭，自动控制暂停" && state.TempHint == "电源已关闭", "compact state explains power-off control and temperature");
            Check(state.PowerText == "开电源", "compact state labels the power-on action");

            s.LastStatus["power"] = "on";
            s.StatusAgeSeconds = UiViewRules.StatusFreshSeconds + 5;
            state = UiCompactState.Build(s, now);
            Check(state.Dimmed && !state.ControlsEnabled && state.TempValue == "--" && state.BottomLine == "PM2.5 -- · -- · -- · 滤芯 --", "compact state stale data falls back to placeholders");

            s.StatusAgeSeconds = -1;
            state = UiCompactState.Build(s, now);
            Check(!state.Dimmed && state.ControlsEnabled && state.TempValue != "--", "compact state keeps last status as placeholder while a command invalidates the cache");

            s.LastStatus = null;
            state = UiCompactState.Build(s, now);
            Check(state.TempValue == "--" && state.BottomLine == "PM2.5 -- · -- · -- · 滤芯 --", "compact state missing data fallbacks");
            Check(state.ControlText == "等待设备状态" && state.TempHint == "正在等待读数", "compact state explains missing device status");

            Rectangle work = new Rectangle(0, 0, 1920, 1040);
            Point placed = UiCompactPlacement.BottomRight(work, new Size(300, 168), 8);
            Check(placed == new Point(1612, 864), "compact window anchors above taskbar bottom right");
            Point tiny = UiCompactPlacement.BottomRight(new Rectangle(10, 20, 200, 100), new Size(300, 168), 8);
            Check(tiny == new Point(10, 20), "compact window clamps into tiny work area");
        }

        private static void TestUiCompactLevelSlider()
        {
            Check(UiCompactLevelSlider.MinimumLevel == 0 && UiCompactLevelSlider.MaximumLevel == 17, "compact slider range is real 0-17");
            Check(Math.Abs(UiCompactLevelSlider.LevelToFraction(0)) < 0.0001f && Math.Abs(UiCompactLevelSlider.LevelToFraction(17) - 1f) < 0.0001f, "compact slider endpoint fractions");
            Check(UiCompactLevelSlider.FractionToLevel(0f) == 0 && UiCompactLevelSlider.FractionToLevel(1f) == 17, "compact slider fraction endpoints");
            Check(UiCompactLevelSlider.FractionToLevel(0.5f) == 9, "compact slider rounds midpoint to level 9");
            Check(UiCompactLevelSlider.FractionToLevel(-2f) == 0 && UiCompactLevelSlider.FractionToLevel(2f) == 17, "compact slider fraction clamps");

            using (UiCompactLevelSlider slider = new UiCompactLevelSlider())
            {
                slider.SetPalette(UiCompactPalette.Light);
                int commits = 0;
                int last = -1;
                slider.ValueCommitted += delegate(object sender, EventArgs e) { commits++; last = slider.Value; };
                slider.SetInitialValue(5);
                Check(slider.Value == 5 && commits == 0, "compact slider initial value does not commit");
                slider.Value = 40;
                Check(slider.Value == 17, "compact slider value clamps");
                slider.Nudge(1);
                Check(slider.Value == 17 && commits == 0, "compact slider nudge at maximum does not commit");
                slider.Value = 16;
                slider.Nudge(1);
                Check(slider.Value == 17 && commits == 1 && last == 17, "compact slider nudge commits once");
                slider.Enabled = false;
                slider.Value = 4;
                slider.Nudge(-1);
                Check(slider.Value == 4 && commits == 1, "disabled compact slider ignores nudge");
            }
        }

        private static void TestUiCompactFormShell()
        {
            Check(UiCompactForm.LogicalWidth == 300 && UiCompactForm.LogicalHeight == 310,
                "compact form logical size");
            using (UiCompactForm form = new UiCompactForm())
            {
                UiCompactState state = new UiCompactState();
                state.Online = true; state.PowerKnown = true; state.PowerOn = true;
                state.ControlsEnabled = true; state.PowerEnabled = true;
                state.Mode = UiPurifierMode.Favorite; state.Level = 11;
                state.StatusText = "在线"; state.TempValue = "45°"; state.TempLabel = "CPU 温度";
                state.ControlText = "自动温控中"; state.ControlDetail = "正在自动调节";
                state.PowerText = "关电源"; state.LevelSummary = "11 / 17 档";
                state.BottomLine = "PM2.5 12 优 · 24°C · 48% · 滤芯 76%";
                form.UpdateState(state);
                Check(form.FavoriteButton.Selected && !form.SleepButton.Selected && !form.AutoButton.Selected, "compact form binds mode selection");
                Check(form.SleepButton.Text == "睡眠" && form.FavoriteButton.Text == "最爱" && form.AutoButton.Text == "自动", "compact mode buttons have visible Chinese labels");
                Check(string.IsNullOrEmpty(form.PowerButton.Text) && form.PowerButton.AccessibleName == "关闭净化器电源", "compact power action shows an icon with accessible text");
                Check(form.LevelSlider.Value == 11 && form.LevelSlider.Enabled && form.LevelSlider.Dimmed && form.LevelSlider.ValueVisible, "compact form dims the slider in auto control but keeps it adjustable");
                Check(form.SleepButton.Dimmed && form.FavoriteButton.Dimmed && form.AutoButton.Dimmed, "compact form dims mode buttons in auto control");
                state.ManualOverride = true; state.ManualText = "恢复自动"; state.ControlText = "手动控制中"; state.ControlDetail = "自动温控已暂停";
                form.UpdateState(state);
                Check(form.LevelSlider.Value == 11 && form.LevelSlider.Enabled && !form.LevelSlider.Dimmed, "compact form lights the slider after switching to manual control");
                Check(!form.SleepButton.Dimmed && !form.FavoriteButton.Dimmed && !form.AutoButton.Dimmed, "compact form lights mode buttons after switching to manual control");
                Check(form.SleepButton.Enabled && form.FavoriteButton.Enabled && form.AutoButton.Enabled, "compact form enables mode buttons when online");
                Check(form.ManualButton.Text == "恢复自动" && form.ManualButton.AccessibleName == "恢复自动温控", "compact form exposes manual restore action");
                Check(form.View == UiCompactView.Control, "compact form starts in control view");
                form.LayoutControls();
                Check(form.LevelSlider.Left == 44 && form.LevelSlider.Width == 194, "compact slider sits between the level label and readout");
                Check(form.LevelSlider.Top == 199 && form.LevelSlider.Height == 26, "compact slider sits below the mode row");
                Check(form.SleepButton.Left == 12 && form.SleepButton.Top == 165 && form.FavoriteButton.Left == 104 && form.AutoButton.Left == 196, "compact mode buttons align in a three-column row");
                Check(form.PowerButton.Top == 10 && form.PowerButton.Right <= 300, "compact power action fits in the header");
                Check(form.GamesButton.Text == "游戏规则" && form.GamesButton.AccessibleName == "游戏规则", "compact game entry has visible and accessible text");
                Check(form.SettingsButton.Text == "连接与设置" && form.SettingsButton.AccessibleName == "连接与设置", "compact settings entry has visible and accessible text");
                Check(form.AutostartButton.Text == "开机自启" && form.AutostartButton.AccessibleName == "开机自启", "compact autostart entry has visible and accessible text");
                Check(form.GamesButton.Top > form.LevelSlider.Bottom && form.SettingsButton.Top > form.LevelSlider.Bottom && form.AutostartButton.Top > form.LevelSlider.Bottom, "secondary entries sit below primary controls");
                Check(form.AutostartButton.Left >= form.GamesButton.Right && form.AutostartButton.Right <= form.SettingsButton.Left, "autostart entry sits between games and settings in the footer");
                Check(form.StatusButton.Left >= 60 && form.StatusButton.Left <= 90 && form.StatusButton.Top == 10 && form.StatusButton.Right < form.PowerButton.Left, "status capsule sits next to the brand title at top-left");
                Check(form.ManualButton.Top >= 100 && form.ManualButton.Bottom <= 150, "manual restore action stays inside the ring");
                Check(form.StatusButton.TabIndex == 0 && form.PowerButton.TabIndex == 1 && form.ManualButton.TabIndex == 2 &&
                      form.SleepButton.TabIndex == 3 && form.FavoriteButton.TabIndex == 4 && form.AutoButton.TabIndex == 5 &&
                      form.LevelSlider.TabIndex == 6 && form.GamesButton.TabIndex == 7 && form.AutostartButton.TabIndex == 8 && form.SettingsButton.TabIndex == 9,
                    "compact tab order follows visual hierarchy");
                form.SetAutostart(true);
                Check(form.AutostartButton.Text == "开机自启 开" && form.AutostartButton.AccessibleName.Contains("已开启"), "autostart entry shows enabled state");
                form.SetAutostart(false);
                Check(form.AutostartButton.Text == "开机自启 关" && form.AutostartButton.AccessibleName.Contains("已关闭"), "autostart entry shows disabled state");

                UiCompactState offState = new UiCompactState();
                offState.StatusText = "离线 · 重连";
                form.UpdateState(offState);
                Check(!form.SleepButton.Enabled && !form.FavoriteButton.Enabled && !form.AutoButton.Enabled && !form.LevelSlider.Enabled, "compact form disables device controls offline");
                Check(string.IsNullOrEmpty(form.PowerButton.Text) && !form.PowerButton.Enabled, "compact form disables power action when status is unknown");
                form.UpdateState(state);

                state.FilterValue = "82%"; state.FilterDays = 119;
                form.UpdateState(state);
                FieldInfo filterField = typeof(UiCompactForm).GetField("_filterHotspot", BindingFlags.Instance | BindingFlags.NonPublic);
                Label filterLabel = filterField == null ? null : filterField.GetValue(form) as Label;
                Check(filterLabel != null && filterLabel.Text == "82% 119天", "compact filter cell shows remaining days");

                using (Form settingsHost = new Form())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-32000, -32000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
                    form.ShowSettingsView(settingsHost);
                    Check(form.View == UiCompactView.Settings && settingsHost.Parent == form && !settingsHost.TopLevel, "settings view opens inside the compact window");
                    Check(!form.AutostartButton.Visible, "autostart entry is hidden outside the control view");
                    form.ShowControlView();
                    Check(form.View == UiCompactView.Control, "settings view returns to the control view in place");
                    Check(form.AutostartButton.Visible, "autostart entry returns with the control view");
                    form.Hide();
                }

                form.UpdateState(state);
                form.ShowGameListView();
                Check(form.IsGameListView && form.View == UiCompactView.GameList, "compact form switches to game list in place");
                Check(form.ClientSize.Height == UiCompactForm.LogicalHeight, "game list keeps the main window height");
                List<GameRule> rules = new List<GameRule>();
                rules.Add(GameRuleCodec.CreateRule("cs2.exe", "CS2", true, 6));
                rules.Add(GameRuleCodec.CreateRule("eldenring.exe", "Elden Ring", false, 5));
                form.SetGameRules(rules, new string[] { "cs2.exe" });
                using (Bitmap bmp = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                    Check(bmp.Width == form.Width && bmp.Height == form.Height, "compact game list renders offscreen");
                }
                form.ShowControlView();
                Check(form.View == UiCompactView.Control && !form.IsGameListView && form.ClientSize.Height == UiCompactForm.LogicalHeight, "compact form returns to control view with the same height");

                int hides = 0;
                form.HideRequested += delegate { hides++; };
                form.Dismiss();
                Check(hides == 1 && !form.Visible, "compact form dismiss raises hide request and hides");
            }
        }
        private static void TestUiCompactResponsiveLayout()
        {
            float oldScale = UiCompactDraw.ScaleOverride;
            DateTime now = new DateTime(2026, 12, 31, 12, 0, 0);
            try
            {
                foreach (float scale in new float[] { 1f, 1.25f, 1.5f })
                {
                    foreach (bool light in new bool[] { true, false })
                    {
                        UiCompactDraw.ScaleOverride = scale;
                        ControllerSnapshot s = new ControllerSnapshot();
                        s.Online = true; s.SlowTemp = 62.4;
                        s.LastStatus = new Dictionary<string, object>();
                        s.LastStatus["power"] = "on"; s.LastStatus["mode"] = "auto";
                        s.LastStatus["favorite_level"] = 8; s.LastStatus["aqi"] = 18;
                        s.LastStatus["temp_dec"] = "246"; s.LastStatus["humidity"] = 45;
                        s.LastStatus["filter1_life"] = 82; s.StatusAgeSeconds = 0;
                        using (UiCompactForm form = new UiCompactForm())
                        {
                            form.SetThemeOverride(light);
                            form.UpdateState(UiCompactState.Build(s, now));
                            form.StartPosition = FormStartPosition.Manual;
                            form.Location = new Point(-32000, -32000);
                            form.ShowInTaskbar = false;
                            form.Show();
                            Application.DoEvents();
                            Check(form.Width == (int)Math.Round(UiCompactForm.LogicalWidth * scale) &&
                                  form.Height == (int)Math.Round(UiCompactForm.LogicalHeight * scale),
                                "compact window scales for DPI " + scale);
                            foreach (Control control in new Control[] { form.PowerButton, form.StatusButton, form.SleepButton,
                                form.FavoriteButton, form.AutoButton, form.LevelSlider, form.ManualButton, form.GamesButton, form.AutostartButton, form.SettingsButton })
                            {
                                Check(control.Left >= 0 && control.Top >= 0 && control.Right <= form.ClientSize.Width && control.Bottom <= form.ClientSize.Height,
                                    "compact control stays inside client area at DPI " + scale + ": " + control.AccessibleName);
                            }
                            using (Bitmap bmp = new Bitmap(form.Width, form.Height))
                            {
                                form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                                Check(bmp.GetPixel(form.Width / 2, form.Height - 2).A == 255, "compact surface renders at DPI " + scale);
                            }
                            form.Hide();
                        }
                    }
                }
            }
            finally
            {
                UiCompactDraw.ScaleOverride = oldScale;
            }
        }
        private static List<GameRule> CloneRules(IList<GameRule> rules)
        {
            List<GameRule> copy = new List<GameRule>();
            for (int i = 0; i < rules.Count; i++) copy.Add(rules[i].Clone());
            return copy;
        }

        private static void TestDialogOwnerResolution()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string cfgPath = Path.Combine(dir, "config.json");
                File.WriteAllText(cfgPath, "{}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(cfgPath);
                Controller ctl = new Controller(cfg);
                CredentialStore store = new CredentialStore(Path.Combine(dir, "credentials.dat"));
                using (UiCompactForm host = new UiCompactForm())
                using (SettingsForm settings = new SettingsForm(cfg, ctl, store, 0))
                {
                    settings.TopLevel = false;
                    host.Controls.Add(settings);
                    MethodInfo dialogOwner = typeof(SettingsForm).GetMethod("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(dialogOwner != null && dialogOwner.Invoke(settings, null) == host, "embedded settings dialogs are owned by the top-level main window");
                    host.Controls.Remove(settings);
                    Check(dialogOwner.Invoke(settings, null) == settings, "standalone settings dialogs keep themselves as owner");
                }
                using (UiCompactForm form = new UiCompactForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-32000, -32000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
                    MethodInfo resolve = typeof(UiMessageBox).GetMethod("ResolveOwner", BindingFlags.NonPublic | BindingFlags.Static);
                    Form owner = resolve == null ? null : resolve.Invoke(null, null) as Form;
                    Check(owner != null && owner.Visible && owner.TopLevel, "message box owner resolves to a visible top-level window when ActiveForm is unavailable");
                    form.Hide();
                }
                // Application.OpenForms / ActiveForm 是进程级共享的：别的线程上的可见窗口（SessionWatch 监听窗）不能当 owner。
                Form foreign = null;
                ManualResetEvent foreignReady = new ManualResetEvent(false);
                Thread foreignThread = new Thread(delegate()
                {
                    Form f = new Form();
                    f.FormBorderStyle = FormBorderStyle.None;
                    f.ShowInTaskbar = false;
                    f.StartPosition = FormStartPosition.Manual;
                    f.Location = new Point(-32000, -32000);
                    f.Size = new Size(2, 2);
                    f.Text = "PurifierControlOpenWatchTest";
                    f.Shown += delegate { foreign = f; foreignReady.Set(); };
                    Application.Run(f);
                });
                foreignThread.IsBackground = true;
                foreignThread.SetApartmentState(ApartmentState.STA);
                foreignThread.Start();
                try
                {
                    Check(foreignReady.WaitOne(5000) && foreign != null, "foreign thread window is visible for the owner check");
                    MethodInfo resolve = typeof(UiMessageBox).GetMethod("ResolveOwner", BindingFlags.NonPublic | BindingFlags.Static);
                    Form resolved = resolve == null ? null : resolve.Invoke(null, null) as Form;
                    Check(resolved != foreign && (resolved == null || !resolved.InvokeRequired),
                        "message box owner skips visible top-level windows created on other threads");
                }
                finally
                {
                    Form closing = foreign;
                    if (closing != null) { try { closing.BeginInvoke(new Action(delegate { closing.Close(); })); } catch { } }
                    foreignThread.Join(3000);
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
        private static void TestUiCompactTrayMenu()
        {
            using (UiCompactTrayMenuForm menu = new UiCompactTrayMenuForm())
            {
                Check(menu.GamesButton.Text == "游戏名单" && menu.DetailsButton.Text == "运行详情" && menu.SettingsButton.Text == "设置" && menu.ExitButton.Text == "退出", "compact tray menu exposes list, details, settings and exit");
                menu.LayoutControls();
                Check(menu.SettingsButton.Top == 71 && menu.SettingsButton.Height == 32 && menu.ExitButton.Top == 104 && menu.ClientSize.Height == 144, "settings and exit menu fit the four-item tray layout");
                foreach (Control control in menu.Controls)
                {
                    Check((control.Text ?? "").IndexOf("日志", StringComparison.Ordinal) < 0, "compact tray menu has no log entry");
                    Check((control.Text ?? "").IndexOf("开机自启", StringComparison.Ordinal) < 0, "compact tray menu no longer exposes autostart");
                }
            }
            UiTheme.ApplyCompactPalette(UiCompactPalette.Light);
            Check(UiTheme.Surface.ToArgb() == UiCompactPalette.Light.Background.ToArgb() && UiTheme.Text.ToArgb() == UiCompactPalette.Light.Text.ToArgb(), "legacy dialogs share compact light palette");
            UiTheme.ApplyCompactPalette(UiCompactPalette.Dark);
            Check(UiTheme.Surface.ToArgb() == UiCompactPalette.Dark.Background.ToArgb() && UiTheme.Line.ToArgb() == UiCompactPalette.Dark.Line.ToArgb(), "legacy dialogs share compact dark palette");
        }
        private static void TestUiCompactGameViews()
        {
            using (UiCompactForm form = new UiCompactForm())
            {
                List<GameRule> rules = new List<GameRule>();
                rules.Add(GameRuleCodec.CreateRule("cs2.exe", "CS2", true, 6));
                rules.Add(GameRuleCodec.CreateRule("valorant.exe", "Valorant", true, 5));
                rules.Add(GameRuleCodec.CreateRule("eldenring.exe", "艾尔登法环", false, 4));

                int saves = 0;
                List<GameRule> last = null;
                bool lastNoFocus = true;
                bool allowSave = true;
                form.SetGameRules(rules, new string[] { "cs2.exe" });
                form.SetGameSettings(true, delegate(IList<GameRule> updated, bool noFocus, out string error)
                {
                    saves++;
                    last = CloneRules(updated);
                    lastNoFocus = noFocus;
                    if (!allowSave) { error = "simulated save failure"; return false; }
                    error = null;
                    return true;
                });
                form.ShowGameListView();
                Check(form.IsGameListView, "compact form opens interactive game list");
                form.CreateControl();
                AccessibleObject accessible = form.AccessibilityObject;
                bool foundRow = false, foundSwitch = false;
                for (int i = 0; i < accessible.GetChildCount(); i++)
                {
                    AccessibleObject child = accessible.GetChild(i);
                    if (child == null) continue;
                    if (child.Name == "CS2") foundRow = true;
                    if (child.Name == "CS2 启用开关") foundSwitch = true;
                }
                Check(foundRow && foundSwitch, "game rows and switches expose accessible names");

                form.ShowAddGameView();
                Check(form.View == UiCompactView.AddGame && !form.ProcessBox.ReadOnly, "add view opens editable process field");
                Check(form.ClientSize.Height == UiCompactForm.LogicalHeight, "add game view keeps the main window height");
                form.ProcessBox.Text = " hearthstone.exe ";
                form.DisplayBox.Text = "炉石传说";
                form.EditLevelSlider.Value = 6;
                form.SaveGameForm();
                Check(saves == 1 && form.View == UiCompactView.GameList, "successful add returns to game list");
                Check(last.Count == 4 && last[3].ProcessName == "hearthstone.exe" && last[3].DisplayName == "炉石传说" && last[3].Enabled && last[3].Level == 6, "add game saves default enabled rule with selected level");

                int before = saves;
                form.ShowAddGameView();
                form.ProcessBox.Text = "   ";
                form.SaveGameForm();
                Check(saves == before && form.View == UiCompactView.AddGame && form.HasGameError, "empty process is blocked inline");

                form.ProcessBox.Text = "CS2";
                form.DisplayBox.Text = "Duplicate";
                form.SaveGameForm();
                Check(saves == before && form.View == UiCompactView.AddGame && form.HasGameError, "duplicate process is blocked inline");

                form.ProcessBox.Text = "valid.exe";
                form.DisplayBox.Text = new string('名', 41);
                form.SaveGameForm();
                Check(saves == before && form.View == UiCompactView.AddGame && form.HasGameError, "overlong display name is blocked inline");
                form.DisplayBox.Text = "Valid";
                form.ProcessBox.Text = new string('a', 65);
                form.SaveGameForm();
                Check(saves == before && form.View == UiCompactView.AddGame && form.HasGameError, "overlong process name is blocked inline");

                form.ShowGameListView();
                form.ShowEditGameView(0);
                Check(form.View == UiCompactView.EditGame && form.ProcessBox.ReadOnly && form.DisplayBox.Text == "CS2", "edit view prefills and locks process name");
                Check(form.ClientSize.Height == UiCompactForm.LogicalHeight, "edit game view keeps the main window height");
                form.DisplayBox.Text = "Counter-Strike 2";
                form.EditLevelSlider.Value = 8;
                form.SaveGameForm();
                Check(form.View == UiCompactView.GameList && last[0].DisplayName == "Counter-Strike 2" && last[0].Level == 8 && last[0].Enabled, "edit saves display name and level while preserving enabled");

                before = saves;
                form.ToggleGameEnabled(0);
                Check(saves == before + 1 && !last[0].Enabled, "row toggle immediately saves disabled state");

                allowSave = false;
                before = saves;
                form.ToggleGameEnabled(0);
                Check(saves == before + 1 && form.HasGameError, "failed toggle keeps view and reports error");
                allowSave = true;
                form.ToggleGameEnabled(1);
                Check(last[0].Enabled == false, "failed toggle rolls the row state back");
                Check(saves == before + 2 && !last[1].Enabled, "next toggle uses rolled back state");

                allowSave = false;
                before = saves;
                form.ShowAddGameView();
                form.ProcessBox.Text = "newgame.exe";
                form.DisplayBox.Text = "New Game";
                form.SaveGameForm();
                Check(saves == before + 1 && form.View == UiCompactView.AddGame && form.HasGameError, "failed add save stays on form with inline error");
                allowSave = true;

                form.ShowGameListView();
                before = saves;
                form.RequestRemoveGame(2);
                form.ConfirmRemoveGame();
                Check(saves == before + 1 && last.Count == 3, "inline confirm removes a game atomically");

                allowSave = false;
                form.ToggleNoFocus();
                Check(form.NoFocusSwitch.Checked && form.HasGameError, "failed no-focus save rolls the switch back");
                allowSave = true;
                before = saves;
                form.ToggleNoFocus();
                Check(saves == before + 1 && !lastNoFocus && !form.NoFocusSwitch.Checked, "no-focus switch saves globally");
            }
            using (UiCompactForm tall = new UiCompactForm())
            {
                List<GameRule> many = new List<GameRule>();
                for (int i = 0; i < 9; i++) many.Add(GameRuleCodec.CreateRule("game" + i + ".exe", "游戏" + i, true, i + 1));
                tall.SetGameRules(many, new string[0]);
                tall.ShowGameListView();
                MethodInfo rowAt = typeof(UiCompactForm).GetMethod("RowAt", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(tall.ClientSize.Height == UiCompactForm.LogicalHeight, "tall game list keeps the main window height");
                Check((int)rowAt.Invoke(tall, new object[] { new Point(150, 48 + 6 * 32 + 8) }) == 6,
                    "game list hit-tests seven rows in the main-window-height view");
                Check((int)rowAt.Invoke(tall, new object[] { new Point(150, 48 + 7 * 32 + 8) }) == -1,
                    "game list hit-test ends above the footer");
            }
        }
        private static void TestUiCompactProcessPicker()
        {
            List<UiProcessEntry> raw = new List<UiProcessEntry>();
            raw.Add(new UiProcessEntry { Name = "chrome", WorkingSet64 = 300L * 1024 * 1024 });
            raw.Add(new UiProcessEntry { Name = "chrome", WorkingSet64 = 200L * 1024 * 1024 });
            raw.Add(new UiProcessEntry { Name = "eldenring", WorkingSet64 = 800L * 1024 * 1024 });
            raw.Add(new UiProcessEntry { Name = "cs2", WorkingSet64 = 1024L * 1024 * 1024 });
            raw.Add(new UiProcessEntry { Name = "notepad", WorkingSet64 = 5L * 1024 * 1024 });
            raw.Add(new UiProcessEntry { Name = "bad|name", WorkingSet64 = 900L * 1024 * 1024 });

            List<UiProcessEntry> built = UiProcessPicker.Build(raw, new List<string> { "cs2.exe" });
            Check(built.Count == 3, "process picker excludes rules already in the game list and invalid names");
            Check(built[0].Name == "eldenring" && built[0].WorkingSet64 == 800L * 1024 * 1024, "process picker sorts by memory descending");
            Check(built[1].Name == "chrome" && built[1].WorkingSet64 == 500L * 1024 * 1024, "process picker merges same-name processes by summing memory");
            Check(built[2].Name == "notepad" && built[1].ExeName == "chrome.exe", "process picker keeps lighter processes and exposes exe names");

            List<UiProcessEntry> filtered = UiProcessPicker.Filter(built, "NOTE");
            Check(filtered.Count == 1 && filtered[0].Name == "notepad", "process picker filters case-insensitively");
            Check(UiProcessPicker.Filter(built, "chrome.exe").Count == 1, "process picker search accepts the displayed exe name");
            Check(UiProcessPicker.Filter(built, "  ").Count == built.Count, "blank process query keeps all entries");

            Check(UiProcessPicker.FormatMemory(1288490188L) == "1.2 GB", "process picker formats gigabytes with one decimal");
            Check(UiProcessPicker.FormatMemory(268435456L) == "256 MB", "process picker formats megabytes");
            Check(UiProcessPicker.FormatMemory(524288L) == "512 KB", "process picker formats kilobytes");

            List<UiProcessEntry> tie = new List<UiProcessEntry>();
            tie.Add(new UiProcessEntry { Name = "b", WorkingSet64 = 100 });
            tie.Add(new UiProcessEntry { Name = "A", WorkingSet64 = 100 });
            Check(UiProcessPicker.Build(tie, null)[0].Name == "A", "process picker breaks memory ties by name");

            using (UiCompactForm form = new UiCompactForm())
            {
                List<GameRule> rules = new List<GameRule>();
                rules.Add(GameRuleCodec.CreateRule("cs2.exe", "CS2", true, 6));
                form.SetGameRules(rules, new string[0]);
                int sourceCalls = 0;
                form.SetProcessSource(delegate { sourceCalls++; return raw; });
                int saves = 0;
                List<GameRule> saved = null;
                form.SetGameSettings(true, delegate(IList<GameRule> updated, bool noFocus, out string error)
                {
                    saves++;
                    saved = CloneRules(updated);
                    error = null;
                    return true;
                });

                form.ShowGameListView();
                form.ShowAddGameView();
                Check(form.PickProcessButton.Text == "选择" && form.PickProcessButton.AccessibleName == "选择进程", "add view exposes the process picker entry");

                form.ShowPickProcessView();
                Check(form.View == UiCompactView.PickProcess && sourceCalls == 1, "process picker snapshots running processes once per open");
                Check(form.ProcessView.Count == 3 && form.ProcessView[0].Name == "eldenring", "process picker view lists memory-sorted candidates");
                Check(form.ProcessSearchBox.AccessibleName == "搜索进程" && form.ManualInputButton.Text == "手动输入", "process picker shows search box and manual entry");
                form.CreateControl();
                AccessibleObject pickAcc = form.AccessibilityObject;
                bool pickRowFound = false;
                bool pickRowDescribed = false;
                for (int i = 0; i < pickAcc.GetChildCount(); i++)
                {
                    AccessibleObject child = pickAcc.GetChild(i);
                    if (child != null && child.Name == "eldenring.exe") { pickRowFound = true; if (child.Description == "800 MB") pickRowDescribed = true; }
                }
                Check(pickRowFound && pickRowDescribed, "process picker rows expose accessible names and memory");

                form.ProcessSearchBox.Text = "note";
                Check(form.ProcessView.Count == 1 && form.ProcessView[0].Name == "notepad", "process picker search filters as user types");
                form.ProcessSearchBox.Text = "zzz";
                Check(form.ProcessView.Count == 0, "process picker shows empty result for unmatched search");
                form.ProcessSearchBox.Text = "";

                form.PickProcessAt(1);
                Check(form.View == UiCompactView.AddGame && form.ProcessBox.Text == "chrome.exe" && form.DisplayBox.Text == "chrome", "picking a process fills process and display names");
                form.SaveGameForm();
                Check(saves == 1 && form.View == UiCompactView.GameList && saved.Count == 2 && saved[1].ProcessName == "chrome.exe" && saved[1].DisplayName == "chrome" && saved[1].Level == 4, "picked process saves as a new game rule");

                form.ShowAddGameView();
                form.DisplayBox.Text = "我的浏览器";
                form.ShowPickProcessView();
                form.PickProcessAt(0);
                Check(form.DisplayBox.Text == "我的浏览器" && form.ProcessBox.Text == "eldenring.exe", "picking a process keeps an already typed display name");

                form.ShowPickProcessView();
                form.ReturnToAddGameFromPicker(true);
                Check(form.View == UiCompactView.AddGame, "manual input returns to the add view");

                form.ShowGameListView();
                form.ShowEditGameView(0);
                Check(form.View == UiCompactView.EditGame && form.ProcessBox.ReadOnly, "edit view does not offer the process picker");

                form.SetProcessSource(delegate { return new List<UiProcessEntry>(); });
                form.ShowAddGameView();
                form.ShowPickProcessView();
                Check(form.ProcessView.Count == 0, "empty process snapshot shows empty picker");
            }
            using (UiCompactForm tall = new UiCompactForm())
            {
                List<UiProcessEntry> entries = new List<UiProcessEntry>();
                for (int i = 0; i < 12; i++) entries.Add(new UiProcessEntry { Name = "p" + i, WorkingSet64 = 1000000 - i * 1000 });
                tall.SetProcessSource(delegate { return entries; });
                tall.ShowAddGameView();
                tall.ShowPickProcessView();
                MethodInfo rowAt = typeof(UiCompactForm).GetMethod("ProcessRowAt", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(tall.ClientSize.Height == UiCompactForm.LogicalHeight, "process picker keeps the main window height");
                Check((int)rowAt.Invoke(tall, new object[] { new Point(150, 66 + 7 * 23 + 8) }) == 7,
                    "process picker hit-tests eight rows in the main-window-height view");
                Check((int)rowAt.Invoke(tall, new object[] { new Point(150, 66 + 8 * 23 + 8) }) == -1,
                    "process picker hit-test ends above the footer");
            }
        }

        private static void TestUiTextContrast()
        {
            Color disabledBack = Color.FromArgb(0xEA, 0xF2, 0xF8);
            Check(ContrastRatio(UiTheme.DisabledText, disabledBack) >= 4.5, "disabled button text contrast");
            Check(ContrastRatio(UiTheme.DisabledText, UiTheme.PanelRight) >= 4.5, "disabled wind text contrast");
            Check(ContrastRatio(UiTheme.Muted, UiTheme.PanelLeft) >= 4.5, "muted text on left panel contrast");
            Check(ContrastRatio(UiTheme.Muted, UiTheme.PanelRight) >= 4.5, "muted text on right panel contrast");
            Check(ContrastRatio(Color.White, UiTheme.Primary) >= 4.5, "primary button text contrast");
        }

        private static double ChannelLuminance(byte value)
        {
            double c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        private static double Luminance(Color c)
        {
            return 0.2126 * ChannelLuminance(c.R) + 0.7152 * ChannelLuminance(c.G) + 0.0722 * ChannelLuminance(c.B);
        }

        private static double ContrastRatio(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            double hi = Math.Max(la, lb), lo = Math.Min(la, lb);
            return (hi + 0.05) / (lo + 0.05);
        }

        private static void TestUiPopupPlacement()
        {
            Rectangle work = new Rectangle(0, 0, 1920, 1080);
            Rectangle r = UiViewRules.ClampPopup(new Rectangle(1700, 900, 318, 338), work);
            Check(r.Right <= work.Right && r.Bottom <= work.Bottom && r.Left >= 0 && r.Top >= 0, "bottom right clamped");
            r = UiViewRules.ClampPopup(new Rectangle(-200, -100, 224, 164), work);
            Check(r.Left == 0 && r.Top == 0, "top left clamped");
            r = UiViewRules.TrayMenuBounds(new Point(1850, 1010), new Size(180, 118), work, 8);
            Check(r.Right == 1858 && r.Bottom == 1002, "tray menu anchors beside cursor using final height");
            r = UiViewRules.TrayMenuBounds(new Point(40, 30), new Size(180, 118), work, 8);
            Check(r.Top == 38, "tray menu flips below cursor near top edge");
            Point centered = UiViewRules.CenterIn(new Rectangle(200, 100, 800, 600), new Size(400, 300), work);
            Check(centered == new Point(400, 250), "dialog center follows owner bounds");
            using (UiConfirmDialog confirm = new UiConfirmDialog("确认", "测试消息", true, false))
            {
                confirm.PrepareToShow(null);
                Check(confirm.ClientSize.Width == 400 && confirm.ClientSize.Height == 200, "confirm dialog keeps its original proportions");
            }
            using (UiConfirmDialog exitConfirm = new UiConfirmDialog("退出确认", "测试消息", false, false))
            {
                exitConfirm.PrepareToShow(null);
                Check(exitConfirm.CancelButton != null && ((Control)exitConfirm.CancelButton).Text == "取消", "non-danger confirm keeps Esc as cancel");
            }
            using (UiDetailsDialog details = new UiDetailsDialog(new UiMainView()))
            {
                details.PrepareToShow(null);
                Check(details.ClientSize.Width == 300 && details.ClientSize.Height == 300, "details dialog matches the main window size");
                Check(details.TopMost && !details.ShowInTaskbar, "details dialog is a top-most tray popup without a taskbar button");
                details.ShowPopup(false);
                Check(details.Visible, "details dialog shows near the tray without a modal owner");
                Rectangle detailsWork = Screen.FromPoint(Cursor.Position).WorkingArea;
                Check(details.Location == UiCompactPlacement.BottomRight(detailsWork, details.Size, 8),
                    "details popup docks to the bottom-right corner like the main window");
                details.Close();
            }
        }

        private static void TestConfigReloadAndRecovery()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"n\":1}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                Check(cfg.GetInt("n", 0) == 1, "initial config read");

                File.WriteAllText(path, "{\"n\":2}", Encoding.UTF8);
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(2));
                string error;
                Check(cfg.ReloadIfChanged(out error) && error == null, "changed config reloads");
                Check(cfg.GetInt("n", 0) == 2, "reloaded value applied");
                Check(!cfg.ReloadIfChanged(out error) && error == null, "unchanged config is skipped");

                File.WriteAllText(path, "{ broken", Encoding.UTF8);
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(4));
                Check(!cfg.ReloadIfChanged(out error) && !string.IsNullOrEmpty(error), "invalid reload reports error");
                Check(cfg.GetInt("n", 0) == 2, "invalid reload keeps last valid config");

                File.WriteAllText(path, "{ broken", Encoding.UTF8);
                File.WriteAllText(path + ".bak", "{\"n\":7}", Encoding.UTF8);
                AppConfig recovered = new AppConfig(path);
                Check(recovered.GetInt("n", 0) == 7, "corrupt config falls back to backup");
                Check(!string.IsNullOrEmpty(recovered.LoadWarning), "fallback warning recorded");
                Check(File.Exists(path + ".invalid"), "corrupt config backed up");

                string fakeToken = "00112233445566778899aabbccddeeff";
                File.WriteAllText(path, "{\"secret\":\"" + fakeToken + "\",\"broken\"", Encoding.UTF8);
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(6));
                Check(!cfg.ReloadIfChanged(out error) && !string.IsNullOrEmpty(error) && !error.Contains(fakeToken),
                    "invalid reload error does not echo config text");
                AppConfig invalidCfg = new AppConfig(path);
                Check(invalidCfg.LoadWarning != null && !invalidCfg.LoadWarning.Contains(fakeToken),
                    "invalid config load warning does not echo config text");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static bool ContainsIgnoreCase(string[] items, string value)
        {
            if (items == null || value == null) return false;
            for (int i = 0; i < items.Length; i++)
                if (string.Equals(items[i], value, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void TestGameRuleCodec()
        {
            List<string> dirs = new List<string>();
            try
            {
                string path = TempFile("config.json");
                dirs.Add(Path.GetDirectoryName(path));
                File.WriteAllText(path, "{\"games\":{\"processes\":[\"cs2.exe\",\"VALORANT\"],\"noFocusWhileGameRunning\":false}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                List<GameRule> rules = GameRuleCodec.Load(cfg);
                Check(rules.Count == 2, "legacy processes load as rules");
                Check(rules[0].ProcessName == "cs2.exe" && rules[0].DisplayName == "cs2" && rules[0].Enabled && rules[0].Level == 4, "legacy process migrates to enabled default level 4 rule");
                Check(rules[1].DisplayName == "VALORANT", "legacy display name derives from process name");
                Check(!GameRuleCodec.NoFocusWhileGameRunning(cfg), "no-focus setting reads existing value");

                rules[0].Level = 9;
                rules[1].Enabled = false;
                rules.Add(GameRuleCodec.CreateRule("黑神话.exe", "黑神话", true, 99));
                string error;
                Check(GameRuleCodec.SaveTransactional(cfg, rules, true, out error) && error == null, "rules save transaction succeeds");
                AppConfig reloaded = new AppConfig(path);
                List<GameRule> saved = GameRuleCodec.Load(reloaded);
                Check(saved.Count == 3 && saved[0].Level == 9 && !saved[1].Enabled && saved[2].Level == 17 && saved[2].DisplayName == "黑神话", "rules round trip, enabled and clamp");
                string[] mirror = reloaded.GetStrArray("games.processes");
                Check(mirror.Length == 2 && mirror[0] == "cs2.exe" && mirror[1] == "黑神话.exe", "legacy processes mirror contains enabled rules only");
                Check(GameRuleCodec.NoFocusWhileGameRunning(reloaded), "no-focus setting saved");

                Check(GameRuleCodec.GetProcessValidationError("CS2", new string[] { "cs2.exe" }) == "该进程已在名单中", "process duplicate ignores case and .exe");
                Check(!string.IsNullOrEmpty(GameRuleCodec.GetDisplayNameValidationError(new string('名', 41))), "display name length is validated");
                Check(!string.IsNullOrEmpty(GameRuleCodec.GetDisplayNameValidationError("a\nb")), "display name control characters are rejected");

                string badPath = TempFile("config.json");
                dirs.Add(Path.GetDirectoryName(badPath));
                File.WriteAllText(badPath, "{\"games\":{\"rules\":[{\"process\":\"cs2.exe\",\"level\":-5},{\"process\":\"bad/name\",\"level\":8},{\"process\":\"CS2\",\"level\":7},{\"process\":\"valorant.exe\",\"displayName\":\"Valorant\",\"enabled\":false,\"level\":11}]}}", Encoding.UTF8);
                List<GameRule> parsed = GameRuleCodec.Load(new AppConfig(badPath));
                Check(parsed.Count == 2 && parsed[0].Level == 0 && !parsed[1].Enabled && parsed[1].Level == 11 && parsed[1].DisplayName == "Valorant", "invalid rules skipped, duplicates deduped and levels clamped");

                string defaultPath = TempFile("config.json");
                dirs.Add(Path.GetDirectoryName(defaultPath));
                File.WriteAllText(defaultPath, "{}", Encoding.UTF8);
                Check(GameRuleCodec.NoFocusWhileGameRunning(new AppConfig(defaultPath)), "no-focus default is true");

                string failPath = TempFile("config.json");
                string failDir = Path.GetDirectoryName(failPath);
                File.WriteAllText(failPath, "{\"games\":{\"processes\":[\"cs2.exe\"]}}", Encoding.UTF8);
                AppConfig failCfg = new AppConfig(failPath);
                List<GameRule> failRules = GameRuleCodec.Load(failCfg);
                failRules[0].Level = 10;
                Directory.Delete(failDir, true);
                string saveError;
                bool savedOk = GameRuleCodec.SaveTransactional(failCfg, failRules, false, out saveError);
                Check(!savedOk && !string.IsNullOrEmpty(saveError), "save failure is reported");
                List<GameRule> restored = GameRuleCodec.Load(failCfg);
                Check(restored.Count == 1 && restored[0].Level == 4 && GameRuleCodec.NoFocusWhileGameRunning(failCfg), "failed save restores rules and no-focus setting in memory");
            }
            finally
            {
                for (int i = 0; i < dirs.Count; i++) { try { Directory.Delete(dirs[i], true); } catch { } }
            }
        }

        private static void TestGameDetectorRules()
        {
            string path = TempFile("config.json");
            try
            {
                string first = Process.GetCurrentProcess().ProcessName;
                string second = null;
                Process[] processes = Process.GetProcesses();
                try
                {
                    for (int i = 0; i < processes.Length; i++)
                    {
                        string name = null;
                        try { name = processes[i].ProcessName; } catch { }
                        if (!string.IsNullOrEmpty(name) && !string.Equals(name, first, StringComparison.OrdinalIgnoreCase))
                        {
                            second = name;
                            break;
                        }
                    }
                }
                finally
                {
                    for (int i = 0; i < processes.Length; i++) { try { processes[i].Dispose(); } catch { } }
                }
                Check(!string.IsNullOrEmpty(second), "found two running process names");

                File.WriteAllText(path, "{}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                List<GameRule> rules = new List<GameRule>();
                rules.Add(GameRuleCodec.CreateRule(second + ".exe", "", true, 7));
                rules.Add(GameRuleCodec.CreateRule(first + ".exe", "", true, 6));
                rules.Add(GameRuleCodec.CreateRule("not-running-zzz.exe", "", true, 5));
                string error;
                Check(GameRuleCodec.SaveTransactional(cfg, rules, true, out error), "save detector rules");

                GameDetector detector = new GameDetector();
                detector.Configure(cfg);
                string hit = detector.Check();
                Check(string.Equals(hit, second + ".exe", StringComparison.OrdinalIgnoreCase), "first enabled running rule wins");
                Check(detector.ActiveRule != null && detector.ActiveRule.Level == 7, "active rule exposes target level");
                string[] running = detector.RunningProcesses;
                Check(running.Length == 2 && ContainsIgnoreCase(running, second + ".exe") && ContainsIgnoreCase(running, first + ".exe"), "running set contains enabled configured processes");

                rules[0].Enabled = false;
                Check(GameRuleCodec.SaveTransactional(cfg, rules, true, out error), "disable first rule");
                detector.Configure(cfg);
                hit = detector.Check();
                Check(string.Equals(hit, first + ".exe", StringComparison.OrdinalIgnoreCase), "disabled rule is skipped");

                rules[0].Enabled = false;
                rules[1].Enabled = false;
                Check(GameRuleCodec.SaveTransactional(cfg, rules, true, out error), "disable all rules");
                detector.Configure(cfg);
                Check(detector.Check() == null && detector.ActiveRule == null, "disabled rules produce no active game");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestControllerGameHotLevel()
        {
            Check(GameRuleCodec.ResolveHotLevel(GameRuleCodec.CreateRule("cs2.exe", "", true, 7), false, -1, 4) == 7, "active game rule supplies hot level");
            Check(GameRuleCodec.ResolveHotLevel(null, true, 7, 4) == 7, "cooldown keeps last game target level");
            Check(GameRuleCodec.ResolveHotLevel(null, false, 7, 4) == 4, "after cooldown returns fallback level");

            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"favoriteLevel\":4,\"lowLevel\":1},\"games\":{\"processes\":[]}}", Encoding.UTF8);
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                    Check(client.Connect(), "game hot fake handshake");
                    Controller ctl = new Controller(new AppConfig(path));
                    FieldInfo deviceField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo write = typeof(Controller).GetMethod("WriteDeviceState", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(PurifierState), typeof(int) }, null);
                    Check(deviceField != null && write != null, "game hot write seam exists");
                    deviceField.SetValue(ctl, client);
                    ctl.Online = true;
                    write.Invoke(ctl, new object[] { PurifierState.Hot, 7 });
                    Check(device.LastMethod == "set_level_favorite" && device.LastParams.Contains("7"), "game hot state writes rule target level");

                    MethodInfo get = typeof(Controller).GetMethod("GetDeviceState", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(Dictionary<string, object>), typeof(int) }, null);
                    Check(get != null, "game hot state read seam exists");
                    Dictionary<string, object> status = new Dictionary<string, object>();
                    status["power"] = "on"; status["mode"] = "favorite"; status["favorite_level"] = 7;
                    Check((string)get.Invoke(ctl, new object[] { status, 7 }) == "hot", "matching rule target level is recognized as hot");
                    Check((string)get.Invoke(ctl, new object[] { status, 4 }) == "drift", "non-matching target level still detects drift");
                    status["favorite_level"] = 4;
                    Check((string)get.Invoke(ctl, new object[] { status, 7 }) == "drift", "game target mismatch triggers device update instead of false hot");
                    ctl.StopSilent();
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static void TestTemp2GameCooldown()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"gameCooldownSec\":10,\"sampleIntervalSec\":1}}", Encoding.UTF8);
                PolicyEngine policy = new PolicyEngine();
                policy.DecideTwoState(new AppConfig(path), 70, 70, 20, 10, "cs2.exe");
                Check(policy.GameCooldownUntil > PolicyEngine.MonotonicSec() + 5, "temp2 game lock publishes shared cooldown timestamp");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static void TestCustomTempCurve()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                TempCurvePoint[] defaults = TempCurve.Load(cfg);
                Check(defaults.Length == 4 && defaults[0].TempC == 50 && defaults[0].Level == 1 &&
                      defaults[3].TempC == 80 && defaults[3].Level == 8, "missing custom curve falls back to defaults");
                Check(TempCurve.Evaluate(defaults, 40) == 1 && TempCurve.Evaluate(defaults, 50) == 1, "curve clamps below the lowest point");
                Check(TempCurve.Evaluate(defaults, 59.9) == 1 && TempCurve.Evaluate(defaults, 60) == 2, "curve switches at the configured temperature");
                Check(TempCurve.Evaluate(defaults, 75) == 4 && TempCurve.Evaluate(defaults, 95) == 8, "curve clamps above the highest point");

                TempCurve.Write(cfg, new TempCurvePoint[] { new TempCurvePoint(45, 2), new TempCurvePoint(55, 5), new TempCurvePoint(65, 9) });
                cfg.Save();
                TempCurvePoint[] loaded = TempCurve.Load(new AppConfig(path));
                Check(loaded.Length == 3 && loaded[0].TempC == 45 && loaded[1].Level == 5 && loaded[2].Level == 9,
                    "custom curve round-trips through config");

                string error;
                Check(!TempCurve.Validate(new TempCurvePoint[] { new TempCurvePoint(60, 2), new TempCurvePoint(60, 3) }, out error) && error.Contains("从低到高"),
                    "duplicate curve temperatures are rejected");
                Check(!TempCurve.Validate(new TempCurvePoint[] { new TempCurvePoint(60, 2), new TempCurvePoint(50, 3) }, out error),
                    "descending curve temperatures are rejected");

                string curvePath = Path.Combine(Path.GetDirectoryName(path), "curve.json");
                File.WriteAllText(curvePath, "{\"control\":{\"strategy\":\"custom\",\"sampleIntervalSec\":1,\"customConfirmSec\":0," +
                    "\"customCurve\":[{\"temp\":50,\"level\":2},{\"temp\":70,\"level\":7}]}}", Encoding.UTF8);
                AppConfig curveCfg = new AppConfig(curvePath);
                PolicyEngine policy = new PolicyEngine();
                PolicyDecision cold = policy.DecideCustomCurve(curveCfg, 45.0, null);
                Check(cold.State == PurifierState.Hot && cold.TargetLevel == 2 && cold.Reason.Contains("→ 2 档"), "custom curve picks the level for cold cpu");
                PolicyDecision hot = policy.DecideCustomCurve(curveCfg, 75.0, null);
                Check(hot.TargetLevel == 7, "custom curve jumps to the higher level when temperature crosses a point");
                PolicyDecision noTemp = policy.DecideCustomCurve(curveCfg, null, null);
                Check(noTemp.TargetLevel < 0, "custom curve without cpu temperature keeps the previous decision");
                PolicyDecision game = policy.DecideCustomCurve(curveCfg, 45.0, "cs2.exe");
                Check(game.State == PurifierState.Hot && game.ForceNow && game.TargetLevel < 0, "custom curve still honors the game lock");

                string slowPath = Path.Combine(Path.GetDirectoryName(path), "curve-slow.json");
                File.WriteAllText(slowPath, "{\"control\":{\"sampleIntervalSec\":1,\"customConfirmSec\":5," +
                    "\"customCurve\":[{\"temp\":50,\"level\":2},{\"temp\":70,\"level\":7}]}}", Encoding.UTF8);
                AppConfig slowCfg = new AppConfig(slowPath);
                PolicyEngine slow = new PolicyEngine();
                Check(slow.DecideCustomCurve(slowCfg, 45.0, null).TargetLevel == 2, "custom curve initial level applies immediately");
                int early = 0;
                for (int i = 0; i < 4; i++) if (slow.DecideCustomCurve(slowCfg, 75.0, null).TargetLevel == 2) early++;
                Check(early == 4, "custom curve holds the previous level during the confirmation window");
                Check(slow.DecideCustomCurve(slowCfg, 75.0, null).TargetLevel == 7, "custom curve switches after the confirmation window");

                using (CustomCurveForm dlg = new CustomCurveForm(defaults, UiCompactPalette.Light))
                {
                    Check(dlg.ClientSize.Width == 300 && dlg.ClientSize.Height == 300, "curve editor matches the main window size");
                    Check(dlg.Chart != null && dlg.Chart.Points.Length == 4, "curve editor exposes four draggable curve points");
                    dlg.Chart.MovePoint(1, 3, 62);
                    Check(dlg.Chart.Points[1].Level == 3 && (int)dlg.Chart.Points[1].TempC == 62, "curve point moves to the dragged level and temperature");
                    dlg.Chart.MovePoint(0, 5, 45);
                    Check(dlg.Chart.Points[0].Level == 2, "curve point level is clamped between its neighbours");
                    dlg.Chart.MovePoint(0, 1, 45);
                    Check(dlg.Chart.Points[0].Level == 1 && (int)dlg.Chart.Points[0].TempC == 45, "curve point returns to a valid position");
                    Check(dlg.Confirm() && dlg.Points[1].Level == 3, "curve editor accepts valid edits");
                    Check(dlg.ReadoutLabel.Text.Contains("第 1 点") && dlg.ReadoutLabel.Text.Contains("45°C → 1 档"), "curve editor shows the selected point readout");
                }

                Controller ctl = new Controller(curveCfg);
                Check(ctl.GetSnapshot().ActiveStrategy == "custom", "controller reports the custom strategy");
                ctl.StopSilent();
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }        private static void TestGameDetectorNormalization()
        {
            string path = TempFile("config.json");
            try
            {
                string own = Process.GetCurrentProcess().ProcessName;
                string json = "{\"games\":{\"checkIntervalSec\":1,\"processes\":[\".exe\",\"" + own.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"]}}";
                File.WriteAllText(path, json, Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                GameDetector detector = new GameDetector();
                detector.Configure(cfg);
                string hit = detector.Check();
                Check(string.Equals(hit, own, StringComparison.OrdinalIgnoreCase), "normalized names stay aligned");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestConfigConcurrency()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"device\":{\"ip\":\"127.0.0.1\"},\"n\":0}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                Exception error = null;
                Thread writer = new Thread(delegate()
                {
                    try
                    {
                        for (int i = 0; i < 80; i++)
                        {
                            cfg.Set("device.ip", "127.0.0." + (i % 200 + 1));
                            cfg.Set("n", i);
                            cfg.Save();
                        }
                    }
                    catch (Exception ex) { error = ex; }
                });
                Thread reader = new Thread(delegate()
                {
                    try
                    {
                        for (int i = 0; i < 2000; i++) { cfg.GetStr("device.ip", ""); cfg.GetInt("n", -1); }
                    }
                    catch (Exception ex) { error = ex; }
                });
                writer.Start(); reader.Start();
                writer.Join(); reader.Join();
                Check(error == null, error == null ? "no exception" : error.ToString());
                object root = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(path, Encoding.UTF8));
                Check(root is Dictionary<string, object>, "saved JSON remains valid");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestControllerCommands()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path,
                    "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":true,\"sampleIntervalSec\":1," +
                    "\"manualHoldMinutes\":10,\"favoriteLevel\":4,\"lowLevel\":1,\"gameCooldownSec\":10}," +
                    "\"games\":{\"processes\":[]}}", Encoding.UTF8);
                Controller ctl = new Controller(new AppConfig(path));
                MethodInfo apply = typeof(Controller).GetMethod("ApplyQueuedCommands",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Check(apply != null, "queue processor exists");
                ctl.PauseMinutes(1);
                Check(!ctl.GetSnapshot().IsPaused, "pause is queued");
                apply.Invoke(ctl, null);
                Check(ctl.GetSnapshot().IsPaused, "pause applied by control thread");
                ctl.ResumeControl();
                apply.Invoke(ctl, null);
                Check(!ctl.GetSnapshot().IsPaused, "resume applied");
                ctl.BoostMinutes(1);
                apply.Invoke(ctl, null);
                Check(ctl.GetSnapshot().IsBoosting, "boost applied");
                ctl.CancelBoost();
                apply.Invoke(ctl, null);
                Check(!ctl.GetSnapshot().IsBoosting, "boost cancel applied");

                Exception error = null;
                Thread t1 = new Thread(delegate()
                {
                    try { for (int i = 0; i < 500; i++) { ctl.TogglePause(); ctl.GetSnapshot(); } }
                    catch (Exception ex) { error = ex; }
                });
                Thread t2 = new Thread(delegate()
                {
                    try { for (int i = 0; i < 500; i++) { ctl.BoostMinutes(1); ctl.CancelBoost(); ctl.GetSnapshot(); } }
                    catch (Exception ex) { error = ex; }
                });
                t1.Start(); t2.Start(); t1.Join(); t2.Join();
                Check(error == null, error == null ? "concurrent command calls stay synchronized" : error.ToString());
                apply.Invoke(ctl, null);

                ctl.ManualSetMode("silent");
                ControllerSnapshot manual = ctl.GetSnapshot();
                Check(manual.ManualOverride && manual.ManualPending, "manual command enters persistent manual state");
                AppConfig persistedCfg = new AppConfig(path);
                Check(persistedCfg.GetBool("control.manualOverride", false), "manual state persisted to config");
                Controller reloaded = new Controller(persistedCfg);
                ControllerSnapshot restored = reloaded.GetSnapshot();
                Check(restored.ManualOverride && !restored.ManualPending, "manual state survives controller reload");
                reloaded.ResumeAutomaticControl();
                Check(!reloaded.GetSnapshot().ManualOverride, "restore auto clears manual state");
                Check(reloaded.ManualSuppressUntil > PolicyEngine.MonotonicSec() + 10, "restore grants automatic takeover window");
                Check(!new AppConfig(path).GetBool("control.manualOverride", true), "restore auto clears persisted flag");
                ctl.ResumeAutomaticControl();
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestHungChildTimeout()
        {
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"Start-Sleep -Seconds 5\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            Stopwatch sw = Stopwatch.StartNew();
            using (Process p = Process.Start(psi))
            {
                string output;
                bool ok = Sensors.TryReadProcessOutput(p, 150, out output);
                sw.Stop();
                Check(!ok, "hung process reported as timeout");
                Check(sw.ElapsedMilliseconds < 2200, "wait is bounded");
                try { Check(p.HasExited, "hung child was terminated"); }
                catch (InvalidOperationException) { /* exited and no user handle remains */ }
            }
        }

        private static void TestMiIo(string mode, Action<MiIoClient> body)
        {
            using (FakeDevice device = new FakeDevice(mode, 180))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                try
                {
                    Check(client.Connect(), "handshake");
                    body(client);
                }
                finally { client.Close(); }
            }
        }

        private static void TestMiIoRejectsWrongDidAndStaleReplies()
        {
            using (FakeDevice device = new FakeDevice("wrongdid", 180))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                try
                {
                    Check(client.Connect(), "wrong-did handshake");
                    bool failed = false;
                    try { client.GetProp(new[] { "power" }); } catch (IOException) { failed = true; }
                    Check(failed, "response with wrong device id is rejected");
                }
                finally { client.Close(); }
            }
            using (FakeDevice device = new FakeDevice("stalets", 180))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                try
                {
                    Check(client.Connect(), "stale-ts handshake");
                    bool failed = false;
                    try { client.GetProp(new[] { "power" }); } catch (IOException) { failed = true; }
                    Check(failed, "non-empty response with an old timestamp is rejected");
                }
                finally { client.Close(); }
            }
            using (FakeDevice device = new FakeDevice("sentstampminus1", 180))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                try
                {
                    Check(client.Connect(), "sentstamp-minus-one handshake");
                    Check(client.GetProp(new[] { "power" })["power"].ToString() == "on", "response at sentStamp - 1 is accepted");
                }
                finally { client.Close(); }
            }
        }

        private static void TestMiIoRandomMessageId()
        {
            MiIoClient a = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 100);
            MiIoClient b = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 100);
            FieldInfo f = typeof(MiIoClient).GetField("_messageId", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(f != null, "message id seam exists");
            int ida = (int)f.GetValue(a), idb = (int)f.GetValue(b);
            Check(ida >= 1 && ida <= 0x40000000 && idb >= 1 && idb <= 0x40000000 && ida != idb, "initial transaction id is randomized");
            a.Close(); b.Close();
        }

        private static void TestManualCommandExecution()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":false,\"sampleIntervalSec\":1,\"favoriteLevel\":4,\"lowLevel\":1},\"games\":{\"processes\":[]}}", Encoding.UTF8);
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                    Check(client.Connect(), "manual fake handshake");
                    Controller ctl = new Controller(new AppConfig(path));
                    FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo step = typeof(Controller).GetMethod("StepManualControl", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(devField != null && step != null, "manual control hooks exist");
                    devField.SetValue(ctl, client); ctl.Online = true;
                    Dictionary<string, object> status = new Dictionary<string, object>();
                    status["power"] = "on"; status["mode"] = "silent"; status["favorite_level"] = 4;
                    ctl.ManualSetPower(false);
                    bool handled = (bool)step.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec(), status });
                    Check(handled && device.LastMethod == "set_power" && device.LastParams.Contains("off"), "manual power command routed to device");
                    Check(ctl.GetSnapshot().ManualOverride && ctl.GetSnapshot().ManualPending, "manual command waits for device confirmation");
                    status["power"] = "off"; step.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec(), status });
                    Check(!ctl.GetSnapshot().ManualPending, "matching device state clears pending confirmation");
                    status["power"] = "on"; status["mode"] = "favorite"; status["favorite_level"] = 4;
                    ctl.ManualSetFavoriteLevel(7);
                    step.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec(), status });
                    Check(device.LastMethod == "set_level_favorite" && device.LastParams.Contains("7"), "manual favorite level routed to device");
                    status["favorite_level"] = 7; step.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec(), status });
                    Check(!ctl.GetSnapshot().ManualPending, "favorite level confirmation clears pending");
                    ctl.ResumeAutomaticControl();
                    ctl.StopSilent();
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestManualControlSamplesTemperature()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":true,\"sampleIntervalSec\":1,\"manualOverride\":true},\"games\":{\"processes\":[]}}", Encoding.UTF8);
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                    Check(client.Connect(), "manual sampling fake handshake");
                    Controller ctl = new Controller(new AppConfig(path));
                    FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo cycle = typeof(Controller).GetMethod("Cycle", BindingFlags.Instance | BindingFlags.NonPublic);
                    Type st = typeof(Sensors);
                    FieldInfo lastCpu = st.GetField("_lastCpu", BindingFlags.Static | BindingFlags.NonPublic);
                    FieldInfo lastCpuMono = st.GetField("_lastCpuMono", BindingFlags.Static | BindingFlags.NonPublic);
                    FieldInfo cpuBackoff = st.GetField("_cpuBackoffAt", BindingFlags.Static | BindingFlags.NonPublic);
                    FieldInfo smiBackoff = st.GetField("_smiBackoffAt", BindingFlags.Static | BindingFlags.NonPublic);
                    MethodInfo mono = st.GetMethod("NowMono", BindingFlags.Static | BindingFlags.NonPublic);
                    Check(devField != null && cycle != null && lastCpu != null && lastCpuMono != null && cpuBackoff != null && smiBackoff != null && mono != null,
                        "manual sampling seams exist");
                    object oldCpu = lastCpu.GetValue(null);
                    object oldCpuMono = lastCpuMono.GetValue(null);
                    object oldCpuBackoff = cpuBackoff.GetValue(null);
                    object oldSmiBackoff = smiBackoff.GetValue(null);
                    try
                    {
                        double now = (double)mono.Invoke(null, null);
                        lastCpu.SetValue(null, (double?)55.0);
                        lastCpuMono.SetValue(null, now);
                        cpuBackoff.SetValue(null, now + 300);
                        smiBackoff.SetValue(null, now + 300);
                        devField.SetValue(ctl, client);
                        ctl.Online = true;
                        cycle.Invoke(ctl, null);
                        ControllerSnapshot snap = ctl.GetSnapshot();
                        Check(snap.ManualOverride, "controller stays in manual override during the sampled cycle");
                        Check(snap.CpuTemp.HasValue && snap.SlowTemp.HasValue, "manual control keeps sampling temperature for the main window ring");
                    }
                    finally
                    {
                        lastCpu.SetValue(null, oldCpu);
                        lastCpuMono.SetValue(null, oldCpuMono);
                        cpuBackoff.SetValue(null, oldCpuBackoff);
                        smiBackoff.SetValue(null, oldSmiBackoff);
                    }
                    ctl.StopSilent();
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestControllerStatusCacheRefresh()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":true,\"statusCacheSec\":3,\"sampleIntervalSec\":1,\"favoriteLevel\":4,\"lowLevel\":1},\"games\":{\"processes\":[]}}", Encoding.UTF8);
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                    Check(client.Connect(), "status cache fake handshake");
                    Controller ctl = new Controller(new AppConfig(path));
                    FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo monoField = typeof(Controller).GetField("_lastStatusMono", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo cycle = typeof(Controller).GetMethod("Cycle", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(devField != null && monoField != null && cycle != null, "status cache seams exist");
                    devField.SetValue(ctl, client);
                    ctl.Online = true;

                    cycle.Invoke(ctl, null);
                    int req1 = device.Requests;
                    Check(req1 >= 1, "first cycle reads status from device");
                    double t1 = (double)monoField.GetValue(ctl);
                    Check(t1 != double.NegativeInfinity, "first cycle records status time");

                    Thread.Sleep(50);
                    cycle.Invoke(ctl, null);
                    Check(device.Requests == req1, "cycle inside cache window hits cache without device read");
                    Check((double)monoField.GetValue(ctl) == t1, "cache hit does not move LastStatusTime");

                    monoField.SetValue(ctl, PolicyEngine.MonotonicSec() - 10);
                    cycle.Invoke(ctl, null);
                    Check(device.Requests > req1, "expired status cache re-reads device status");

                    ctl.StopSilent();
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestTwoStateWithoutTemperatureBasis()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"gameCooldownSec\":10},\"games\":{\"processes\":[]}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                PolicyEngine policy = new PolicyEngine();
                PolicyDecision gameDecision = policy.DecideTwoState(cfg, null, null, null, null, "cs2.exe");
                Check(gameDecision.State == PurifierState.Hot && gameDecision.ForceNow, "two-state without temperature still locks hot for game");

                string fanPath = Path.Combine(Path.GetDirectoryName(path), "fan.json");
                File.WriteAllText(fanPath, "{\"control\":{\"strategy\":\"fan\"}}", Encoding.UTF8);
                Controller legacyFan = new Controller(new AppConfig(fanPath));
                Check(legacyFan.GetSnapshot().ActiveStrategy == "temp2", "removed fan strategy falls back to default two-state strategy");
                legacyFan.StopSilent();
                Check(!Controller.SkipWithoutTemperature(null, "cs2.exe", false, false, gameDecision), "game-lock decision is not skipped without temperature");
                PolicyDecision plain = new PolicyDecision { State = PurifierState.Cool, Source = "temp2", ForceNow = false };
                Check(Controller.SkipWithoutTemperature(null, null, false, false, plain), "no temperature and no basis is skipped");
                Check(!Controller.SkipWithoutTemperature(50.0, null, false, false, plain), "temperature present is not skipped");
                Check(!Controller.SkipWithoutTemperature(null, null, true, false, plain), "game cooldown keeps decision without temperature");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestManualResetDeferredToControlThread()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":true,\"sampleIntervalSec\":1,\"manualHoldMinutes\":10,\"favoriteLevel\":4,\"lowLevel\":1},\"games\":{\"processes\":[]}}", Encoding.UTF8);
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                    Check(client.Connect(), "deferred reset fake handshake");
                    Controller ctl = new Controller(new AppConfig(path));
                    FieldInfo policyField = typeof(Controller).GetField("_policy", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo cycle = typeof(Controller).GetMethod("Cycle", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(policyField != null && devField != null && cycle != null, "deferred reset seams exist");
                    PolicyEngine policy = (PolicyEngine)policyField.GetValue(ctl);

                    policy.HotSeconds = 5;
                    ctl.ResumeAutomaticControl();
                    Check(policy.HotSeconds == 5, "UI-thread resume does not reset policy inline");

                    devField.SetValue(ctl, client);
                    ctl.Online = true;
                    cycle.Invoke(ctl, null);
                    Check(policy.HotSeconds == 0, "control-thread cycle applies the pending policy reset");
                    ctl.StopSilent();
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestConfiguredLevelsClamped()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"favoriteLevel\":18,\"lowLevel\":-2}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                Check(Controller.ConfiguredLevel(cfg, "control.favoriteLevel", 4) == 17, "favoriteLevel above 17 clamps to 17");
                Check(Controller.ConfiguredLevel(cfg, "control.lowLevel", 2) == 0, "lowLevel below 0 clamps to 0");
                Controller ctl = new Controller(cfg);
                Check(ctl.StateText(PurifierState.Hot).Contains("（17 档）"), "hot state text uses clamped favoriteLevel");
                Check(ctl.StateText(PurifierState.Low).Contains("（0 档）"), "low state text uses clamped lowLevel");
                Dictionary<string, object> status = new Dictionary<string, object>();
                status["power"] = "on"; status["mode"] = "favorite"; status["favorite_level"] = 17;
                MethodInfo get = typeof(Controller).GetMethod("GetDeviceState", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(get != null && (string)get.Invoke(ctl, new object[] { status, 17 }) == "hot", "clamped hot level matches device level 17");
                ctl.StopSilent();
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static void TestSensorsStaleCpuExpires()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"sensors\":{\"staleTimeoutSec\":60,\"cpuCacheSec\":2,\"gpuCacheSec\":2}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                Type st = typeof(Sensors);
                FieldInfo lastCpu = st.GetField("_lastCpu", BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo lastCpuMono = st.GetField("_lastCpuMono", BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo backoff = st.GetField("_cpuBackoffAt", BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo mono = st.GetMethod("NowMono", BindingFlags.Static | BindingFlags.NonPublic);
                Check(lastCpu != null && lastCpuMono != null && backoff != null && mono != null, "sensors stale seams exist");
                object oldCpu = lastCpu.GetValue(null);
                object oldMono = lastCpuMono.GetValue(null);
                object oldBackoff = backoff.GetValue(null);
                try
                {
                    double now = (double)mono.Invoke(null, null);
                    lastCpu.SetValue(null, (double?)55.0);
                    lastCpuMono.SetValue(null, now - 1000);
                    backoff.SetValue(null, now + 300);
                    TempSnapshot expired = Sensors.GetSnapshot(cfg, true, 1, 1);
                    Check(!expired.Cpu.HasValue && expired.CpuSource == "unavailable", "stale cpu temperature expires after staleTimeoutSec");

                    lastCpu.SetValue(null, (double?)55.0);
                    lastCpuMono.SetValue(null, now - 10);
                    backoff.SetValue(null, now + 300);
                    TempSnapshot fresh = Sensors.GetSnapshot(cfg, true, 1, 1);
                    Check(fresh.Cpu.HasValue && fresh.CpuSource == "cache", "cpu temperature within staleTimeoutSec falls back to cache");
                }
                finally
                {
                    lastCpu.SetValue(null, oldCpu);
                    lastCpuMono.SetValue(null, oldMono);
                    backoff.SetValue(null, oldBackoff);
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestMonotonicClockFields()
        {
            Type st = typeof(Sensors);
            Check(st.GetField("_lastCpuTime", BindingFlags.Static | BindingFlags.NonPublic) == null &&
                  st.GetField("_lastCpuMono", BindingFlags.Static | BindingFlags.NonPublic) != null,
                  "sensors cache age uses monotonic clock");
            Type gd = typeof(GameDetector);
            Check(gd.GetField("_lastCheck", BindingFlags.Instance | BindingFlags.NonPublic) == null &&
                  gd.GetField("_lastCheckMono", BindingFlags.Instance | BindingFlags.NonPublic) != null,
                  "game detector cache age uses monotonic clock");
        }
        private static void TestConfigTransientReadDoesNotOverwrite()
        {
            string path = TempFile("config.json");
            try
            {
                string original = "{\"device\":{\"ip\":\"1.2.3.4\"},\"keep\":\"yes\"}";
                File.WriteAllText(path, original, Encoding.UTF8);
                AppConfig cfg;
                using (FileStream hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    cfg = new AppConfig(path);
                }
                Check(cfg.LoadWarning != null, "locked config reports load warning");
                bool saveFailed = false;
                try { cfg.Save(); }
                catch (InvalidOperationException) { saveFailed = true; }
                Check(saveFailed, "save refuses to overwrite unread config");
                Check(File.ReadAllText(path, Encoding.UTF8) == original, "original config content preserved");

                string err;
                Check(cfg.ReloadIfChanged(out err), "reload succeeds after lock released");
                Check(cfg.GetStr("device.ip", "") == "1.2.3.4", "reloaded config values visible");
                cfg.Set("x", 1);
                cfg.Save();
                Check(File.Exists(path + ".bak"), "save after successful reload produces backup");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestConfigReloadRetriesSameStamp()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"n\":1}", Encoding.UTF8);
                DateTime t0 = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
                File.SetLastWriteTimeUtc(path, t0);
                AppConfig cfg = new AppConfig(path);
                Check(cfg.GetInt("n", 0) == 1, "initial value loaded");

                DateTime t1 = t0.AddSeconds(5);
                File.WriteAllText(path, "{ broken", Encoding.UTF8);
                File.SetLastWriteTimeUtc(path, t1);
                string err;
                Check(!cfg.ReloadIfChanged(out err) && !string.IsNullOrEmpty(err), "broken reload reports error");
                Check(cfg.GetInt("n", 0) == 1, "broken reload keeps previous value");

                File.WriteAllText(path, "{\"n\":2}", Encoding.UTF8);
                File.SetLastWriteTimeUtc(path, t1);
                Check(cfg.ReloadIfChanged(out err) && cfg.GetInt("n", 0) == 2, "same-stamp reload retries and succeeds after file fixed");
                Check(!cfg.ReloadIfChanged(out err) && err == null, "unchanged stamp is skipped quietly");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static void TestAppPathResolution()
        {
            string local = Path.Combine("C:\\", "Users", "Example", "AppData", "Local");
            string expectedRoot = Path.Combine(local, "PurifierControlOpen");
            string root = AppPaths.ResolveRoot(local);
            Check(root == expectedRoot, "user data root is under LOCALAPPDATA");
            Check(AppPaths.ConfigPath(root) == Path.Combine(expectedRoot, "config.json"), "config path uses user data root");
            Check(AppPaths.LogDirectory(root) == Path.Combine(expectedRoot, "logs"), "log path uses user data root");
            Check(AppPaths.CredentialsPath(root) == Path.Combine(expectedRoot, "credentials.dat"), "credential path uses user data root");
            bool emptyRejected = false;
            try { AppPaths.ResolveRoot("   "); }
            catch (InvalidOperationException) { emptyRejected = true; }
            Check(emptyRejected, "empty LocalApplicationData is rejected instead of falling back");

            string tempRoot = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                AppPaths.EnsureRoot(tempRoot);
                Check(Directory.Exists(tempRoot), "ensure root creates the user data directory");
            }
            finally { try { Directory.Delete(tempRoot, true); } catch { } }

            string blockedRoot = Path.Combine(Path.GetTempPath(), "PurifierControlOpenBlocked-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(blockedRoot);
                File.WriteAllText(Path.Combine(blockedRoot, "logs"), "not-a-directory");
                bool blockedRejected = false;
                try { AppPaths.EnsureRoot(blockedRoot); }
                catch { blockedRejected = true; }
                Check(blockedRejected, "unusable log path makes the user data directory fail explicitly");
            }
            finally { try { Directory.Delete(blockedRoot, true); } catch { } }
        }
        private static void TestXiaomiCloudProtocolVectors()
        {
            byte[] prefix = new byte[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            Check(XiaomiCloudProtocol.CreateNonce(0x01020304L * 60L, prefix) == "AAECAwQFBgcBAgME", "nonce layout matches vector");
            string deviceA = XiaomiCloudProtocol.NewDeviceId();
            string deviceB = XiaomiCloudProtocol.NewDeviceId();
            Check(deviceA.Length == 32 && Regex.IsMatch(deviceA, "^[0-9a-f]{32}$") && deviceA != deviceB, "device id is 32 lowercase hex chars and random");
            Check(XiaomiCloudProtocol.StsClientSign("123", "abc") == Base64Sha1Text("nonce=123&abc"), "STS clientSign matches nonce/security format");
            byte[] rc4 = XiaomiCloudProtocol.Rc4Drop1024(new byte[] { 1, 2, 3, 4, 5 }, new byte[16]);
            Check(HexOfBytes(rc4) == "30abbcc7" + "c20b0160" + "9f23ee2d" + "5f6bb7df", "RFC 6229 RC4-drop1024 vector");
            bool emptyKeyRejected = false;
            try { XiaomiCloudProtocol.Rc4Drop1024(new byte[0], new byte[] { 1 }); }
            catch (ArgumentException) { emptyKeyRejected = true; }
            Check(emptyKeyRejected, "empty RC4 key is rejected");

            const string security = "AAECAwQFBgcICQoLDA0ODw==";
            const string nonce = "AAECAwQFBgcICQoL";
            const string signedNonce = "Nz6YMO70n75ITJeXTWpiyXXLp6IBZ0yT0/hEJB0FDOg=";
            string dataGet = "{\"params\":[{\"did\":\"123456789\",\"siid\":2,\"piid\":1}],\"datasource\":2}";
            byte[] key;
            Dictionary<string, string> fields = XiaomiCloudProtocol.BuildRequestFields(
                "POST", "/miotspec/prop/get", dataGet, security, nonce, false, out key);
            Check(Convert.ToBase64String(key) == signedNonce, "signed nonce matches OpenSSL vector");
            Check(fields["data"] == "Gjcp2tvQQivbG8/E8HqKAtVic7Vl3m7eJN4PRHasMxt7d4iptv+TlHMzSNXZSGTUjOjAxzv3Ay6jv7ezliAm4GY=", "encrypted data matches OpenSSL vector");
            Check(fields["rc4_hash__"] == "CVkoweTWZD/Kd+XP+XCkK6EaEt4QmTiBWYFEQA==", "encrypted RC4 hash matches vector");
            Check(fields["signature"] == "lMu6C27dyYaNwTazzWVCD6poU7Y=", "final signature matches vector");
            Check(fields["ssecurity"] == security && fields["_nonce"] == nonce, "request fields carry security and nonce");
            string responsePlain = XiaomiCloudProtocol.DecodeResponse(key,
                "Gjc61M3UDWLJDbbNt22WCoN6a98szz6CdssNX2WyIlwnKNuzte+TlHAzSNXZSGeF87SLyj6hWGzg6Ka/l2c+6Cvevi8ZXOq8RU6DAV1xtQFh");
            Check(responsePlain == "{\"code\":0,\"result\":[{\"did\":\"123456789\",\"siid\":2,\"piid\":1,\"code\":0,\"value\":true}]}", "response decryption matches vector");
            Array.Clear(key, 0, key.Length);

            string dataUtf8 = "{\"params\":[{\"did\":\"synthetic-device\",\"siid\":3,\"piid\":7,\"value\":\"测试\"}]}";
            fields = XiaomiCloudProtocol.BuildRequestFields("POST", "/miotspec/prop/set", dataUtf8, security, nonce, false, out key);
            Check(fields["data"] == "Gjcp2tvQQivbG8/E8HqKAtVic/cugy6Dd51eHnnkdB57fYmpoO/M32o+A4vIXnfZuK2GgWC0Tn+6q6mlliAm8P1HF7HXpb2kOgk=", "UTF-8 data encryption matches vector");
            Check(fields["rc4_hash__"] == "EURr9+bdADCjaczRl1yBHL5rMMY/jGyFetp+QA==", "UTF-8 RC4 hash matches vector");
            Check(fields["signature"] == "LCmVl44F3JOPEtkN0kUVZDw7RcI=", "UTF-8 signature matches vector");
            Array.Clear(key, 0, key.Length);

            const string continuousSecurity = "AAAAAAAAAAAAAAAAAAAAAA==";
            const string continuousNonce = "AAECAwQFBgcAAAAB";
            const string continuousSigned = "/b4Dx72XRYpoTirqu2CpJq622eW/ehJiDeRavaQ6DsE=";
            string continuousData = "{\"fetch_share\":true,\"limit\":300}";
            fields = XiaomiCloudProtocol.BuildRequestFields("POST", "/v2/homeroom/gethome_merged", continuousData, continuousSecurity, continuousNonce, true, out key);
            Check(Convert.ToBase64String(key) == continuousSigned, "continuous signed nonce matches Java vector");
            Dictionary<string, string> preHash = new Dictionary<string, string>();
            preHash["data"] = continuousData;
            Check(XiaomiCloudProtocol.Signature("POST", "/v2/homeroom/gethome_merged", key, preHash) == "7JerD1cvGMFxpRm5cAGQTOjtdc8=", "plain rc4_hash matches vector");
            Check(fields["data"] == "rZYErFIKp4Ng1UA/DySKJSl5PqwB/2qnBumg/O/NaaM=", "continuous cipher data matches vector");
            Check(fields["rc4_hash__"] == "E6ZkkJKWCmM6TzYdS8sQmBSKd9zXD33mcYCU3w==", "continuous cipher hash matches vector");
            Check(fields["signature"] == "30v3KGs80IFrZEAfDDxX0V8iySE=", "continuous signature matches vector");
            Array.Clear(key, 0, key.Length);

            string getData = "{\"owner_uid\":123,\"home_id\":[456]}";
            fields = XiaomiCloudProtocol.BuildRequestFields("GET", "/v2/home/get_union_order", getData, continuousSecurity, continuousNonce, true, out key);
            Check(fields["data"] == "rZYNvkgMvYNm1EVvUDeCYncuM+9O9lyjC7+4nejIb4NZ", "GET continuous data matches vector");
            Check(fields["rc4_hash__"] == "pVCxpv5QIBhTXwB4rB/uPfMA+8wjfdR5m+rWNw==", "GET continuous hash matches vector");
            Check(fields["signature"] == "xsaCPti4Fv73fHGqgrgoGYbZoNM=", "GET continuous signature matches vector");
            Dictionary<string, string> getPreHash = new Dictionary<string, string>();
            getPreHash["data"] = getData;
            Check(XiaomiCloudProtocol.Signature("GET", "/v2/home/get_union_order", key, getPreHash) == "IQSpY95eQ/eC5bCJ80vOcjFlxF4=", "GET plain hash matches vector");
            string getSignature = fields["signature"];
            Array.Clear(key, 0, key.Length);
            fields = XiaomiCloudProtocol.BuildRequestFields("POST", "/v2/home/get_union_order", getData, continuousSecurity, continuousNonce, true, out key);
            Check(fields["signature"] != getSignature, "GET and POST signatures are distinct");
            Array.Clear(key, 0, key.Length);

            string queryPath = "/appliance/washer/log/list?limit=20&did=fixture-123&startTime=1790000000000&endTime=1790086399000";
            fields = XiaomiCloudProtocol.BuildRequestFields("POST", queryPath, null, continuousSecurity, continuousNonce, true, out key);
            Check(fields.Count == 4 && !fields.ContainsKey("data"), "absent data is omitted before signatures");
            Check(fields["rc4_hash__"] == "ncxb+mgnuYhB9FMbWFDTNANvAuJt6mCAXu3h+w==", "null-data hash matches vector");
            Check(fields["signature"] == "6Q6+MeYdyCGkRfXnceHdyX4Y9hU=", "query path signature strips query string");
            Dictionary<string, string> bareFields = XiaomiCloudProtocol.BuildRequestFields("POST", "/appliance/washer/log/list", null, continuousSecurity, continuousNonce, true, out key);
            Check(bareFields["signature"] == fields["signature"] && bareFields["rc4_hash__"] == fields["rc4_hash__"], "encoded path matches bare path");
            Array.Clear(key, 0, key.Length);

            bool badMethodRejected = false;
            try { XiaomiCloudProtocol.BuildRequestFields("DELETE", "/v2/test", null, continuousSecurity, continuousNonce, true, out key); }
            catch (ArgumentException) { badMethodRejected = true; }
            Check(badMethodRejected, "unsupported method is rejected");
            bool badNonceRejected = false;
            try { XiaomiCloudProtocol.CreateNonce(0, new byte[7]); }
            catch (ArgumentException) { badNonceRejected = true; }
            Check(badNonceRejected, "nonce prefix length is validated");
        }

        private static string Base64Sha1Text(string text)
        {
            using (SHA1 sha = SHA1.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }

        private static string HexOfBytes(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        private static void TestXiaomiQrLoginFlow()
        {
            const string qrUrl = "https://account.xiaomi.com/qr.png";
            const string lpUrl = "https://account.xiaomi.com/lp?ticket=1";
            const string loginJson = "&&&START&&&" + "{\"code\":0,\"qr\":\"https://account.xiaomi.com/qr.png\",\"lp\":\"https://account.xiaomi.com/lp?ticket=1\",\"timeout\":180}";
            long now = 1800000000L;
            int pollCount = 0;
            bool stsChecked = false;
            FakeXiaomiTransport fake = new FakeXiaomiTransport();
            fake.Handler = delegate(XiaomiHttpRequest req)
            {
                if (req.Url.StartsWith("https://account.xiaomi.com/longPolling/loginUrl", StringComparison.Ordinal))
                    return JsonHttp(200, loginJson);
                if (req.Url == qrUrl) return ImageHttp(new byte[] { 1, 2, 3, 4 }, "image/png");
                if (req.Url == lpUrl)
                {
                    pollCount++;
                    if (pollCount == 1) return JsonHttp(200, "{\"code\":0}");
                    return JsonHttp(200, "{\"code\":0,\"location\":\"https://sts.api.mijia.tech/sts?ticket=abc\",\"ssecurity\":\"AAECAwQFBgcICQoLDA0ODw==\",\"nonce\":123,\"userId\":123456,\"cUserId\":\"c-user\"}");
                }
                if (req.Url.StartsWith("https://sts.api.mijia.tech/sts", StringComparison.Ordinal))
                {
                    stsChecked = req.Url.Contains("clientSign=") && req.Url.Contains("_userIdNeedEncrypt=true") && req.Url.Contains("ticket=abc");
                    XiaomiHttpResponse response = new XiaomiHttpResponse();
                    response.StatusCode = 302;
                    response.Cookies.Add(new KeyValuePair<string, string>("mijia_serviceToken", "service-token"));
                    response.Cookies.Add(new KeyValuePair<string, string>("serviceToken", "fallback-token"));
                    return response;
                }
                throw new InvalidOperationException("unexpected request");
            };
            using (XiaomiQrLogin login = new XiaomiQrLogin(fake, delegate { return now; }))
            {
                XiaomiQrChallenge challenge = login.Start();
                Check(challenge.DeviceId.Length == 32 && Regex.IsMatch(challenge.DeviceId, "^[0-9a-f]{32}$"), "login creates a 32-hex device id");
                Check(fake.Cookies.ContainsKey("account.xiaomi.com|deviceId") && fake.Cookies["account.xiaomi.com|deviceId"] == challenge.DeviceId, "device id cookie is set for account host");
                Check(challenge.QrImageBytes.Length == 4 && challenge.QrContentType == "image/png" && challenge.ExpiresAtUnix == now + 180, "QR image and expiry are returned");
                Check(fake.Requests.Count == 2 && fake.Requests[0].Url.StartsWith("https://account.xiaomi.com/longPolling/loginUrl", StringComparison.Ordinal), "login fetches QR endpoint then image");
                string ua = fake.Requests[0].UserAgent ?? "";
                Check(ua.StartsWith("PurifierControlOpen/", StringComparison.Ordinal) && !ua.Contains(challenge.DeviceId), "user agent hides raw installation device id");

                XiaomiQrPollResult pending = login.PollOnce(challenge, CancellationToken.None);
                Check(pending.State == XiaomiQrPollState.Pending && pending.Session == null, "poll returns pending before scan confirmation");
                XiaomiQrPollResult success = login.PollOnce(challenge, CancellationToken.None);
                Check(success.State == XiaomiQrPollState.Success && success.Session != null, "poll returns session after scan confirmation");
                Check(stsChecked, "STS request appends clientSign and _userIdNeedEncrypt");
                Check(success.Session.UserId == "123456" && success.Session.CUserId == "c-user" &&
                      success.Session.Security == "AAECAwQFBgcICQoLDA0ODw==" && success.Session.ServiceToken == "service-token" &&
                      success.Session.DeviceId == challenge.DeviceId, "session chooses mijia_serviceToken and keeps login fields");
                Check(success.Session.ToString().IndexOf("service-token", StringComparison.Ordinal) < 0 &&
                      success.Session.ToString().IndexOf("123456", StringComparison.Ordinal) < 0, "session ToString redacts secrets");
                success.Session.Dispose();
                Check(!success.Session.IsValid && success.Session.UserId.Length == 0, "disposing session clears fields");
            }
            bool disposedRejected = false;
            try
            {
                // Re-open a session to confirm disposed login state cannot be reused.
                using (XiaomiQrLogin login = new XiaomiQrLogin(fake, delegate { return now; }))
                {
                    XiaomiQrChallenge challenge = login.Start();
                    login.Dispose();
                    login.PollOnce(challenge, CancellationToken.None);
                }
            }
            catch (ObjectDisposedException) { disposedRejected = true; }
            Check(disposedRejected, "disposed login rejects further polling");

            int fallbackPoll = 0;
            FakeXiaomiTransport fallbackFake = new FakeXiaomiTransport();
            fallbackFake.Handler = delegate(XiaomiHttpRequest req)
            {
                if (req.Url.StartsWith("https://account.xiaomi.com/longPolling/loginUrl", StringComparison.Ordinal)) return JsonHttp(200, loginJson);
                if (req.Url == qrUrl) return ImageHttp(new byte[] { 9, 9 }, "image/png");
                if (req.Url == lpUrl)
                {
                    fallbackPoll++;
                    if (fallbackPoll == 1) return JsonHttp(200, "{\"code\":0,\"location\":\"https://sts.api.mijia.tech/sts\",\"ssecurity\":\"AAECAwQFBgcICQoLDA0ODw==\",\"nonce\":\"123\",\"userId\":\"123456\",\"cUserId\":\"c-user\"}");
                    return JsonHttp(200, "{\"code\":0}");
                }
                if (req.Url.StartsWith("https://sts.api.mijia.tech/sts", StringComparison.Ordinal))
                {
                    XiaomiHttpResponse response = new XiaomiHttpResponse();
                    response.StatusCode = 302;
                    response.Cookies.Add(new KeyValuePair<string, string>("serviceToken", "fallback-token"));
                    return response;
                }
                throw new InvalidOperationException("unexpected request");
            };
            using (XiaomiQrLogin login = new XiaomiQrLogin(fallbackFake, delegate { return now; }))
            {
                XiaomiQrChallenge challenge = login.Start();
                XiaomiQrPollResult success = login.PollOnce(challenge, CancellationToken.None);
                Check(success.State == XiaomiQrPollState.Success && success.Session.ServiceToken == "fallback-token", "serviceToken cookie is used as fallback");
                success.Session.Dispose();
            }

            long expiryNow = 1800000000L;
            bool polledAfterExpiry = false;
            FakeXiaomiTransport expiryFake = new FakeXiaomiTransport();
            expiryFake.Handler = delegate(XiaomiHttpRequest req)
            {
                if (req.Url.StartsWith("https://account.xiaomi.com/longPolling/loginUrl", StringComparison.Ordinal)) return JsonHttp(200, loginJson);
                if (req.Url == qrUrl) return ImageHttp(new byte[] { 1 }, "image/png");
                polledAfterExpiry = true;
                return JsonHttp(200, "{\"code\":0}");
            };
            using (XiaomiQrLogin login = new XiaomiQrLogin(expiryFake, delegate { return expiryNow; }))
            {
                XiaomiQrChallenge challenge = login.Start();
                expiryNow += 181;
                XiaomiQrPollResult expired = login.PollOnce(challenge, CancellationToken.None);
                Check(expired.State == XiaomiQrPollState.Expired && !polledAfterExpiry, "expired QR is not polled");
            }

            int verifyPoll = 0;
            FakeXiaomiTransport verifyFake = new FakeXiaomiTransport();
            verifyFake.Handler = delegate(XiaomiHttpRequest req)
            {
                if (req.Url.StartsWith("https://account.xiaomi.com/longPolling/loginUrl", StringComparison.Ordinal)) return JsonHttp(200, loginJson);
                if (req.Url == qrUrl) return ImageHttp(new byte[] { 1 }, "image/png");
                if (req.Url == lpUrl)
                {
                    verifyPoll++;
                    return JsonHttp(200, verifyPoll == 1 ? "{\"code\":0,\"securityStatus\":16}" : "{\"code\":0}");
                }
                throw new InvalidOperationException("unexpected request");
            };
            bool verificationRequired = false;
            using (XiaomiQrLogin login = new XiaomiQrLogin(verifyFake, delegate { return now; }))
            {
                XiaomiQrChallenge challenge = login.Start();
                try { login.PollOnce(challenge, CancellationToken.None); }
                catch (XiaomiCloudException ex) { verificationRequired = ex.Kind == XiaomiCloudErrorKind.VerificationRequired; }
                CancellationTokenSource cancelled = new CancellationTokenSource();
                cancelled.Cancel();
                bool cancelledRejected = false;
                try { login.PollOnce(challenge, cancelled.Token); }
                catch (OperationCanceledException) { cancelledRejected = true; }
                Check(cancelledRejected, "cancelled poll is rejected before network");
            }
            Check(verificationRequired, "securityStatus requires phone verification");

            string[] malformedPayloads = new string[] { "{\"code\":0,\"securityStatus\":\"invalid\"}", "{\"code\":0,\"securityStatus\":null}" };
            bool malformedStatusRejected = true;
            for (int badIndex = 0; badIndex < malformedPayloads.Length; badIndex++)
            {
                string malformedPayload = malformedPayloads[badIndex];
                FakeXiaomiTransport malformedStatus = new FakeXiaomiTransport();
                malformedStatus.Handler = delegate(XiaomiHttpRequest req)
                {
                    if (req.Url.StartsWith("https://account.xiaomi.com/longPolling/loginUrl", StringComparison.Ordinal)) return JsonHttp(200, loginJson);
                    if (req.Url == qrUrl) return ImageHttp(new byte[] { 1 }, "image/png");
                    if (req.Url == lpUrl) return JsonHttp(200, malformedPayload);
                    throw new InvalidOperationException("unexpected request");
                };
                bool thisRejected = false;
                using (XiaomiQrLogin login = new XiaomiQrLogin(malformedStatus, delegate { return now; }))
                {
                    XiaomiQrChallenge challenge = login.Start();
                    try { login.PollOnce(challenge, CancellationToken.None); }
                    catch (XiaomiCloudException ex) { thisRejected = ex.Kind == XiaomiCloudErrorKind.Protocol; }
                }
                if (!thisRejected) malformedStatusRejected = false;
            }
            Check(malformedStatusRejected, "malformed securityStatus fails closed as protocol error");

            FakeXiaomiTransport unsafeQr = new FakeXiaomiTransport();
            unsafeQr.Handler = delegate(XiaomiHttpRequest req)
            {
                return JsonHttp(200, "{\"code\":0,\"qr\":\"https://evil.example/qr.png\",\"lp\":\"https://account.xiaomi.com/lp\",\"timeout\":180}");
            };
            bool unsafeRejected = false;
            using (XiaomiQrLogin login = new XiaomiQrLogin(unsafeQr, delegate { return now; }))
            {
                try { login.Start(); }
                catch (XiaomiCloudException ex) { unsafeRejected = ex.Kind == XiaomiCloudErrorKind.Protocol; }
            }
            Check(unsafeRejected, "untrusted QR host is rejected");

            FakeXiaomiTransport unsafeRedirect = new FakeXiaomiTransport();
            unsafeRedirect.Handler = delegate(XiaomiHttpRequest req)
            {
                XiaomiHttpResponse response = new XiaomiHttpResponse();
                response.StatusCode = 302;
                response.Headers["Location"] = "https://account.xiaomi.com.evil.org/x";
                return response;
            };
            bool redirectRejected = false;
            using (XiaomiQrLogin login = new XiaomiQrLogin(unsafeRedirect, delegate { return now; }))
            {
                try { login.Start(); }
                catch (XiaomiCloudException ex) { redirectRejected = ex.Kind == XiaomiCloudErrorKind.Protocol; }
            }
            Check(redirectRejected, "untrusted redirect is rejected");
            FakeXiaomiTransport cancelledTransport = new FakeXiaomiTransport();
            cancelledTransport.Handler = delegate(XiaomiHttpRequest req) { throw new InvalidOperationException("network should not be called"); };
            CancellationTokenSource startCancel = new CancellationTokenSource();
            startCancel.Cancel();
            bool startCancelled = false;
            using (XiaomiQrLogin login = new XiaomiQrLogin(cancelledTransport, delegate { return now; }))
            {
                try { login.Start(startCancel.Token); }
                catch (OperationCanceledException) { startCancelled = true; }
            }
            Check(startCancelled && cancelledTransport.Requests.Count == 0, "cancelled login start rejects before network");

            Check(!XiaomiCloudUrlPolicy.IsAllowed(new Uri("http://account.xiaomi.com/")) &&
                  XiaomiCloudUrlPolicy.IsAllowed(new Uri("https://sts.api.mijia.tech/sts")) &&
                  XiaomiCloudUrlPolicy.IsAllowed(new Uri("https://img.account.mi.com/x")) &&
                  !XiaomiCloudUrlPolicy.IsAllowed(new Uri("https://account.xiaomi.com./x")), "HTTPS host policy is enforced");
        }

        private static void TestXiaomiCloudDirectoryFlow()
        {
            XiaomiCloudSession session = new XiaomiCloudSession("1001", "AAECAwQFBgcICQoLDA0ODw==", "service-token", "c-user", "0123456789abcdef0123456789abcdef");
            int deviceListCalls = 0;
            FakeXiaomiTransport fake = new FakeXiaomiTransport();
            string page1 = @"{
              ""device_info"":[
                {""did"":""101"",""name"":""客厅净化器"",""model"":""zhimi.airpurifier.ma4"",""localip"":""192.0.2.30"",""token"":""00112233445566778899aabbccddeeff"",""isOnline"":true},
                {""did"":""102"",""name"":""卧室净化器"",""model"":""xiaomi.airp.mb3"",""localip"":"""",""token"":"""",""isOnline"":0},
                {""did"":""103"",""name"":""加湿器"",""model"":""zhimi.humidifier.ca4"",""localip"":""192.0.2.32"",""token"":""00112233445566778899aabbccddeeff"",""isOnline"":true},
                {""did"":""104"",""name"":""净水器"",""model"":""xiaomi.waterpuri.lx32"",""localip"":""192.0.2.33"",""token"":""00112233445566778899aabbccddeeff"",""isOnline"":true}
              ],""has_more"":true,""max_did"":""next-1""}";
            string page2 = @"{
              ""device_info"":[
                {""did"":""101"",""name"":""重复净化器"",""model"":""zhimi.airpurifier.ma4"",""localip"":""192.0.2.30"",""token"":""00112233445566778899aabbccddeeff"",""isOnline"":true},
                {""did"":""105"",""name"":""书房净化器"",""model"":""zhimi.airpurifier.mb3"",""localip"":""192.0.2.31"",""token"":""ffffffffffffffffffffffffffffffff"",""isOnline"":1}
              ],""has_more"":false}";
            fake.Handler = delegate(XiaomiHttpRequest req)
            {
                if (req.Url.EndsWith("/v2/homeroom/gethome_merged", StringComparison.Ordinal))
                    return JsonHttp(200, "{\"code\":0,\"result\":{\"homelist\":[{\"id\":10,\"uid\":1001,\"name\":\"我的家\"},{\"id\":20,\"uid\":2002,\"name\":\"共享家\"}],\"share_home_list\":[{\"id\":30,\"uid\":2002,\"name\":\"共享\"}]}}");
                if (req.Url.EndsWith("/v2/home/home_device_list", StringComparison.Ordinal))
                {
                    deviceListCalls++;
                    return CloudJsonResponse(req, deviceListCalls == 1 ? page1 : page2, true);
                }
                throw new InvalidOperationException("unexpected request");
            };
            using (XiaomiCloudDirectory directory = new XiaomiCloudDirectory(fake))
            {
                List<XiaomiImportDevice> devices = directory.LoadPurifiers(session);
                Check(devices.Count == 3, "directory returns only own purifier devices");
                XiaomiImportDevice living = devices.Find(delegate(XiaomiImportDevice d) { return d.Name == "客厅净化器"; });
                XiaomiImportDevice study = devices.Find(delegate(XiaomiImportDevice d) { return d.Name == "书房净化器"; });
                XiaomiImportDevice bedroom = devices.Find(delegate(XiaomiImportDevice d) { return d.Name == "卧室净化器"; });
                Check(living != null && living.IsOnline && living.HasValidConnectionInfo && living.Address == "192.0.2.30" &&
                      living.Token == "00112233445566778899aabbccddeeff" && living.HomeName == "我的家", "valid purifier extracts localip and token");
                Check(study != null && study.IsOnline && study.HasValidConnectionInfo, "airp family is recognized as purifier");
                Check(bedroom != null && !bedroom.IsOnline && !bedroom.HasValidConnectionInfo, "missing ip/token stays selectable but invalid");
                Check(devices[devices.Count - 1].Name == "卧室净化器", "offline devices sort last");
                Check(living.ToString().IndexOf(living.Token, StringComparison.Ordinal) < 0 &&
                      living.ToString().IndexOf(living.Address, StringComparison.Ordinal) < 0, "device ToString hides token and address");
            }
            Check(deviceListCalls == 2 && fake.Requests.Count == 3, "shared home is skipped and device pages are read");
            Check(fake.Requests[0].Url == "https://core.api.mijia.tech/app/v2/homeroom/gethome_merged", "CN mijia host and path are used");
            Check(fake.Requests[0].Headers.ContainsKey("MIOT-ENCRYPT-ALGORITHM") && fake.Requests[0].Headers["MIOT-ENCRYPT-ALGORITHM"] == "ENCRYPT-RC4" &&
                  fake.Requests[0].Headers.ContainsKey("x-xiaomi-protocal-flag-cli"), "cloud request carries protocol headers");
            Check(fake.Requests[0].Headers["Cookie"].Contains("userId=1001") && fake.Requests[0].Headers["Cookie"].Contains("serviceToken=service-token") &&
                  fake.Requests[0].Headers["Cookie"].Contains("PassportDeviceId=" + session.DeviceId), "cloud request builds session cookie header");
            Check(fake.Requests[0].UserAgent.StartsWith("PurifierControlOpen/", StringComparison.Ordinal) &&
                  !fake.Requests[0].UserAgent.Contains(session.DeviceId), "cloud user agent hides raw device id");
            Check(fake.Requests[0].Body.Contains("ssecurity=") && fake.Requests[0].Body.Contains("_nonce="), "cloud request sends signed form fields");
            Dictionary<string, object> mergedPayload = DecryptedRequestData(fake.Requests[0]);
            Check(!XiaomiJson.Bool(mergedPayload, "fetch_share", true) && !XiaomiJson.Bool(mergedPayload, "fetch_share_dev", true), "home request does not ask for shared homes or devices");
            Dictionary<string, object> devicePayload = DecryptedRequestData(fake.Requests[1]);
            Check(XiaomiJson.Long(devicePayload, "home_id", 0) == 10 && XiaomiJson.Long(devicePayload, "home_owner", 0) == 1001, "device list request uses own home only");
            Check(XiaomiCloudDirectory.IsPurifierModel("zhimi.airpurifier.ma4") && XiaomiCloudDirectory.IsPurifierModel("xiaomi.airp.mb3") &&
                  XiaomiCloudDirectory.IsPurifierModel("airp.x1") && !XiaomiCloudDirectory.IsPurifierModel("xiaomi.waterpuri.lx32") &&
                  !XiaomiCloudDirectory.IsPurifierModel("zhimi.humidifier.ca4") && !XiaomiCloudDirectory.IsPurifierModel("roidmi.carairpuri.pro") &&
                  !XiaomiCloudDirectory.IsPurifierModel("msj.f_washer.m2") && !XiaomiCloudDirectory.IsPurifierModel(""), "purifier model filter covers positives and exclusions");

            FakeXiaomiTransport fallbackFake = new FakeXiaomiTransport();
            fallbackFake.Handler = delegate(XiaomiHttpRequest req)
            {
                if (req.Url.EndsWith("/v2/homeroom/gethome_merged", StringComparison.Ordinal)) return JsonHttp(200, "{\"code\":5}");
                if (req.Url.EndsWith("/v2/homeroom/gethome", StringComparison.Ordinal))
                    return JsonHttp(200, "{\"code\":0,\"result\":{\"homelist\":[{\"id\":10,\"uid\":1001,\"name\":\"备用家\"}]}}");
                if (req.Url.EndsWith("/v2/home/home_device_list", StringComparison.Ordinal))
                    return CloudJsonResponse(req, "{\"device_info\":[{\"did\":\"201\",\"name\":\"备用净化器\",\"model\":\"zhimi.airpurifier.ma2\",\"localip\":\"192.0.2.40\",\"token\":\"0123456789abcdef0123456789abcdef\",\"isOnline\":true}],\"has_more\":false}", false);
                throw new InvalidOperationException("unexpected request");
            };
            using (XiaomiCloudDirectory directory = new XiaomiCloudDirectory(fallbackFake))
            {
                List<XiaomiImportDevice> devices = directory.LoadPurifiers(session);
                Check(devices.Count == 1 && devices[0].Name == "备用净化器", "gethome fallback returns devices");
            }
            Check(fallbackFake.Requests.Count == 3 && fallbackFake.Requests[1].Url.EndsWith("/v2/homeroom/gethome", StringComparison.Ordinal), "gethome_merged failure falls back to gethome");

            bool invalidSessionRejected = false;
            try
            {
                using (XiaomiCloudDirectory directory = new XiaomiCloudDirectory(new FakeXiaomiTransport()))
                    directory.LoadPurifiers(new XiaomiCloudSession("", "", "", "", ""));
            }
            catch (XiaomiCloudException ex) { invalidSessionRejected = ex.Kind == XiaomiCloudErrorKind.SessionExchange; }
            Check(invalidSessionRejected, "invalid session is rejected before cloud calls");
            FakeXiaomiTransport cancelledDirectoryTransport = new FakeXiaomiTransport();
            cancelledDirectoryTransport.Handler = delegate(XiaomiHttpRequest req) { throw new InvalidOperationException("network should not be called"); };
            CancellationTokenSource loadCancel = new CancellationTokenSource();
            loadCancel.Cancel();
            bool loadCancelled = false;
            using (XiaomiCloudDirectory directory = new XiaomiCloudDirectory(cancelledDirectoryTransport))
            {
                try { directory.LoadPurifiers(session, loadCancel.Token); }
                catch (OperationCanceledException) { loadCancelled = true; }
            }
            Check(loadCancelled && cancelledDirectoryTransport.Requests.Count == 0, "cancelled device load rejects before network");
            session.Dispose();
            Check(!session.IsValid, "cloud session clears after import flow finishes");
        }

        private static XiaomiHttpResponse JsonHttp(int status, string json)
        {
            XiaomiHttpResponse response = new XiaomiHttpResponse();
            response.StatusCode = status;
            response.ContentType = "application/json";
            response.Body = Encoding.UTF8.GetBytes(json ?? "");
            return response;
        }

        private static XiaomiHttpResponse ImageHttp(byte[] bytes, string contentType)
        {
            XiaomiHttpResponse response = new XiaomiHttpResponse();
            response.StatusCode = 200;
            response.ContentType = contentType;
            response.Body = bytes ?? new byte[0];
            return response;
        }

        private static XiaomiHttpResponse CloudJsonResponse(XiaomiHttpRequest request, string resultJson, bool encrypted)
        {
            string json = "{\"code\":0,\"result\":" + resultJson + "}";
            if (!encrypted) return JsonHttp(200, json);
            string security = FormValue(request.Body, "ssecurity");
            string nonce = FormValue(request.Body, "_nonce");
            byte[] key = XiaomiCloudProtocol.SignedNonce(security, nonce);
            try
            {
                byte[] cipher = XiaomiCloudProtocol.Rc4Drop1024(key, Encoding.UTF8.GetBytes(json));
                return JsonHttp(200, Convert.ToBase64String(cipher));
            }
            finally { Array.Clear(key, 0, key.Length); }
        }

        private static Dictionary<string, object> DecryptedRequestData(XiaomiHttpRequest request)
        {
            string body = request.Body ?? "";
            string security = FormValue(body, "ssecurity");
            string nonce = FormValue(body, "_nonce");
            string encrypted = FormValue(body, "data");
            if (encrypted.Length == 0) return new Dictionary<string, object>();
            byte[] key = XiaomiCloudProtocol.SignedNonce(security, nonce);
            try
            {
                byte[] cipher = Convert.FromBase64String(encrypted);
                byte[] plain = XiaomiCloudProtocol.Rc4Drop1024(key, cipher);
                return XiaomiJson.ParseObject(Encoding.UTF8.GetString(plain));
            }
            finally { Array.Clear(key, 0, key.Length); }
        }

        private static string FormValue(string body, string name)
        {
            string[] parts = (body ?? "").Split('&');
            for (int i = 0; i < parts.Length; i++)
            {
                int eq = parts[i].IndexOf('=');
                if (eq <= 0) continue;
                if (WebUtility.UrlDecode(parts[i].Substring(0, eq)) == name)
                    return WebUtility.UrlDecode(parts[i].Substring(eq + 1));
            }
            return "";
        }

        private static void TestUnifiedConnectionDefaultsToScan()
        {
            FakeXiaomiImportService scan = NewScanService("00112233445566778899aabbccddeeff", "192.0.2.30");
            using (ManualResetEvent gate = new ManualResetEvent(false))
            {
                scan.PollGate = gate;
                using (ConnectionWizardForm form = NewUnifiedWizard(new ConnectionTester(), scan))
                {
                    ShowOffscreen(form);
                    Check(WaitUntil(delegate { return form.ScanPanel.UiState == XiaomiImportUiState.WaitingForScan; }, 3000), "unified connection opens directly into scan flow");
                    Check(form.Mode == ConnectionWizardMode.Scan && form.ScanPanel.Visible && !form.AddressBox.Visible && !form.TokenBox.Visible && !form.DeviceList.Visible,
                        "scan is default and manual token fields stay hidden");
                    Check(form.HeaderTitleLabel.Text == "扫码连接净化器" && form.HeaderSubtitleLabel.Text.Contains("米家 App"),
                        "scan page owns the main heading and instruction");
                    Check(form.LaterButton.Text == "稍后设置" && form.LaterButton.Enabled,
                        "later action remains available from scan page");
                    Check(form.ModeSwitchButton.Text == "使用设备令牌手动连接" && form.ModeSwitchButton.Visible && form.ModeSwitchButton.Enabled,
                        "manual token entry is exposed as secondary action");
                    Check(form.ConnectButton.Text == "刷新二维码" && form.ConnectButton.Enabled &&
                          ((UiPillButton)form.ConnectButton).Kind == UiButtonKind.Secondary,
                        "waiting QR refresh is a secondary action");
                    Check(form.RememberCheckBox.Visible && form.RememberCheckBox.Checked &&
                          form.ScanPanel.QrPicture.Image != null && form.ScanPanel.QrHalo.Visible,
                        "QR and remember option are visible in scan default");
                    Check(form.ActiveControl == form.ScanPanel || form.ActiveControl == form.ConnectButton,
                        "default focus enters scan area instead of later action");
                    gate.Set();
                    Check(WaitUntil(delegate { return form.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "scan device list becomes ready");
                    Check(form.ConnectButton.Text == "验证并连接" && !form.ConnectButton.Enabled &&
                          ((UiPillButton)form.ConnectButton).Kind == UiButtonKind.Primary,
                        "primary verify action waits for a valid device selection");
                    form.ScanPanel.DeviceList.SelectedIndex = 0;
                    Application.DoEvents();
                    Check(form.ConnectButton.Text == "验证并连接" && form.ConnectButton.Enabled,
                        "selecting a valid scanned device enables primary verify");
                    form.Close();
                }
                scan.PollGate = null;
            }
        }

        private static void TestUnifiedScanVerificationAndSave()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    string token = FakeDevice.TokenHex;
                    ConnectionTester tester = new ConnectionTester(delegate(string ip, string tok, int timeoutMs)
                    {
                        return new MiIoClient("127.0.0.1", tok, timeoutMs, device.Port);
                    });

                    string savedPath = Path.Combine(dir, "credentials.dat");
                    CredentialStore store = new CredentialStore(savedPath);
                    FakeXiaomiImportService scan1 = NewScanService(token, "127.0.0.1");
                    using (ConnectionWizardForm wizard = NewUnifiedWizard(tester, scan1))
                    {
                        ShowOffscreen(wizard);
                        Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "scan list ready for local verify");
                        wizard.ScanPanel.DeviceList.SelectedIndex = 0;
                        Application.DoEvents();
                        wizard.ConnectButton.PerformClick();
                        Check(WaitUntil(delegate { return wizard.Connection != null; }, 3000), "scan primary action runs local UDP read-only test");
                        Check(wizard.DialogResult == DialogResult.OK && wizard.Connection.Address == "127.0.0.1" &&
                              wizard.Connection.Token == token && wizard.Connection.DeviceId == FakeDevice.DeviceId,
                            "verified scan connection closes wizard with device connection");
                        if (wizard.DialogResult == DialogResult.OK && wizard.RememberConnection) store.Save(wizard.Connection);
                        DeviceConnection saved = store.Load();
                        Check(saved != null && saved.Address == "127.0.0.1" && saved.Token == token && saved.DeviceId == FakeDevice.DeviceId,
                            "remembered scan connection saves through existing DPAPI path");
                    }

                    string noSavePath = Path.Combine(dir, "no-save.dat");
                    CredentialStore noSaveStore = new CredentialStore(noSavePath);
                    FakeXiaomiImportService scan2 = NewScanService(token, "127.0.0.1");
                    using (ConnectionWizardForm wizard = NewUnifiedWizard(tester, scan2))
                    {
                        ShowOffscreen(wizard);
                        Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "second scan list becomes ready");
                        wizard.RememberCheckBox.Checked = false;
                        wizard.ScanPanel.DeviceList.SelectedIndex = 0;
                        Application.DoEvents();
                        wizard.ConnectButton.PerformClick();
                        Check(WaitUntil(delegate { return wizard.Connection != null; }, 3000), "scan verify succeeds with remember unchecked");
                        if (wizard.DialogResult == DialogResult.OK && wizard.RememberConnection) noSaveStore.Save(wizard.Connection);
                        Check(!File.Exists(noSavePath), "unchecked remember keeps scan connection session-only");
                    }

                    UdpClient closed = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                    int unusedPort = ((IPEndPoint)closed.Client.LocalEndPoint).Port;
                    closed.Close();
                    ConnectionTester failingTester = new ConnectionTester(delegate(string ip, string tok, int timeoutMs)
                    {
                        return new MiIoClient("127.0.0.1", tok, timeoutMs, unusedPort);
                    });
                    string failPath = Path.Combine(dir, "fail.dat");
                    CredentialStore failStore = new CredentialStore(failPath);
                    FakeXiaomiImportService scan3 = NewScanService(token, "127.0.0.1");
                    using (ConnectionWizardForm wizard = NewUnifiedWizard(failingTester, scan3))
                    {
                        ShowOffscreen(wizard);
                        Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "third scan list becomes ready");
                        wizard.ScanPanel.DeviceList.SelectedIndex = 0;
                        Application.DoEvents();
                        wizard.ConnectButton.PerformClick();
                        Check(WaitUntil(delegate
                        {
                            return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready && wizard.ConnectButton.Enabled &&
                                wizard.ConnectButton.Text == "重试验证";
                        }, 3000), "failed scan local test keeps selection and offers retry");
                        if (wizard.DialogResult == DialogResult.OK && wizard.RememberConnection && wizard.Connection != null) failStore.Save(wizard.Connection);
                        Check(wizard.Connection == null && wizard.DialogResult != DialogResult.OK && !File.Exists(failPath),
                            "failed scan local test neither closes nor saves credentials");
                        Check(wizard.StatusLabel.Text.Length > 0 && wizard.ModeSwitchButton.Enabled,
                            "failed scan local test reports error and keeps manual fallback available");
                    }
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        private static void TestUnifiedModeSwitchAndManualFallback()
        {
            const string token = "00112233445566778899aabbccddeeff";
            FakeXiaomiImportService scan = NewScanService(token, "192.0.2.30");
            List<DiscoveryCandidate> discovered = new List<DiscoveryCandidate>();
            discovered.Add(new DiscoveryCandidate("192.0.2.99", 0x01020304L));
            using (ConnectionWizardForm wizard = NewUnifiedWizard(new ConnectionTester(), scan, delegate(int timeoutMs) { return discovered; }))
            {
                ShowOffscreen(wizard);
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "scan device ready before switching to manual");
                wizard.ScanPanel.DeviceList.SelectedIndex = 0;
                Application.DoEvents();
                int resetsBefore = scan.ResetCalls;
                wizard.ModeSwitchButton.PerformClick();
                Application.DoEvents();
                Check(wizard.Mode == ConnectionWizardMode.Manual && !wizard.ScanPanel.Visible && wizard.AddressBox.Visible &&
                      wizard.TokenBox.Visible && wizard.DeviceList.Visible && wizard.RescanButton.Visible,
                    "secondary action reveals complete manual token mode");
                Check(wizard.HeaderTitleLabel.Text == "手动连接净化器" && wizard.HeaderSubtitleLabel.Text.Contains("32 位设备令牌"),
                    "manual mode changes heading and instruction");
                Check(wizard.AddressBox.Text == "192.0.2.30" && wizard.TokenBox.Text == token &&
                      wizard.TokenBox.UseSystemPasswordChar && wizard.ScanPanel.SelectedDevice == null,
                    "selected scan device prefills manual fields, masks token and clears scan selection");
                Check(scan.ResetCalls > resetsBefore && wizard.ModeSwitchButton.Text == "返回扫码登录",
                    "switching to manual clears scan session and labels return action");
                Check(WaitUntilManualIdle(wizard), "manual discovery finishes so return action becomes available");
                Check(wizard.AddressBox.Text == "192.0.2.30" && wizard.TokenBox.Text == token &&
                      wizard.DeviceList.Items.Count == 1,
                    "automatic discovery does not overwrite scan-prefilled address or unpaired token");
                wizard.DeviceList.SelectedIndex = 0;
                Application.DoEvents();
                Check(wizard.AddressBox.Text == "192.0.2.99", "user can still choose a discovered candidate to replace the address");
                int startsBefore = scan.StartCalls;
                wizard.ModeSwitchButton.PerformClick();
                Application.DoEvents();
                Check(wizard.Mode == ConnectionWizardMode.Scan && wizard.ScanPanel.Visible && !wizard.AddressBox.Visible,
                    "return action switches back to scan page");
                Check(wizard.HeaderTitleLabel.Text == "扫码连接净化器" && wizard.ModeSwitchButton.Text == "使用设备令牌手动连接",
                    "return action restores scan-first heading and secondary manual label");
                Check(WaitUntil(delegate { return scan.StartCalls == startsBefore + 1 && (wizard.ScanPanel.UiState == XiaomiImportUiState.Ready || wizard.ScanPanel.UiState == XiaomiImportUiState.WaitingForScan); }, 3000),
                    "returning to scan starts a fresh QR flow");
                wizard.Close();
            }

            FakeXiaomiImportService invalidScan = new FakeXiaomiImportService();
            invalidScan.QrBytes = MakeQrPng();
            invalidScan.PollMode = "success";
            invalidScan.Devices.Add(new XiaomiImportDevice("信息不全净化器", "zhimi.airpurifier.ma4", "", "", false, "我的家"));
            using (ConnectionWizardForm wizard = NewUnifiedWizard(new ConnectionTester(), invalidScan))
            {
                ShowOffscreen(wizard);
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "invalid device scan list ready");
                wizard.ScanPanel.DeviceList.SelectedIndex = 0;
                Application.DoEvents();
                Check(!wizard.ConnectButton.Enabled, "incomplete scan device disables verify");
                wizard.ModeSwitchButton.PerformClick();
                Application.DoEvents();
                Check(wizard.Mode == ConnectionWizardMode.Manual && wizard.AddressBox.Text.Length == 0 && wizard.TokenBox.Text.Length == 0,
                    "incomplete scan device is not prefilled into manual form");
                wizard.Close();
            }

            FakeXiaomiImportService pending = new FakeXiaomiImportService();
            pending.QrBytes = MakeQrPng();
            using (ManualResetEvent gate = new ManualResetEvent(false))
            {
                pending.PollGate = gate;
                using (ConnectionWizardForm wizard = NewUnifiedWizard(new ConnectionTester(), pending))
                {
                    ShowOffscreen(wizard);
                    Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.WaitingForScan; }, 3000), "pending scan opened for close cleanup");
                    wizard.Close();
                    Application.DoEvents();
                    Check(wizard.ScanPanel.SelectedDevice == null && pending.ResetCalls > 0 && wizard.Connection == null,
                        "closing scan window clears QR/session and does not connect");
                }
            }
        }

        private static void TestUnifiedScanStatesAndRetry()
        {
            const string token = "00112233445566778899aabbccddeeff";
            FakeXiaomiImportService expired = new FakeXiaomiImportService();
            expired.QrBytes = MakeQrPng();
            expired.PollMode = "expired";
            using (ConnectionWizardForm wizard = NewUnifiedWizard(new ConnectionTester(), expired))
            {
                ShowOffscreen(wizard);
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Expired; }, 3000), "expired poll enters expired scan state");
                Check(wizard.ScanPanel.ContentTitleLabel.Text == "二维码已过期" && wizard.ConnectButton.Text == "刷新二维码" &&
                      wizard.ConnectButton.Enabled && wizard.ModeSwitchButton.Enabled,
                    "expired scan state explains retry and keeps manual fallback");
                expired.PollMode = "success";
                expired.Devices.Add(new XiaomiImportDevice("书房净化器", "zhimi.airpurifier.mb3", "192.0.2.31", token, true, "家"));
                int starts = expired.StartCalls;
                wizard.ConnectButton.PerformClick();
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "refresh after expired QR loads devices");
                Check(expired.StartCalls == starts + 1, "refresh starts a new QR login");
                wizard.Close();
            }

            FakeXiaomiImportService verification = new FakeXiaomiImportService();
            verification.QrBytes = MakeQrPng();
            verification.StartFailure = new XiaomiCloudException(XiaomiCloudErrorKind.VerificationRequired, "需要验证");
            using (ConnectionWizardForm wizard = NewUnifiedWizard(new ConnectionTester(), verification))
            {
                ShowOffscreen(wizard);
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Error; }, 3000), "verification failure enters scan error state");
                Check(wizard.ScanPanel.ContentTitleLabel.Text.Contains("手机") && wizard.ConnectButton.Text == "重试" &&
                      wizard.ConnectButton.Enabled && wizard.ScanPanel.ContentBodyLabel.AccessibleRole == AccessibleRole.Alert &&
                      wizard.StatusLabel.AccessibleRole == AccessibleRole.Alert,
                    "verification error is announced and retryable");
                verification.StartFailure = null;
                verification.PollMode = "success";
                verification.Devices.Add(new XiaomiImportDevice("书房净化器", "zhimi.airpurifier.mb3", "192.0.2.31", token, true, "家"));
                wizard.ConnectButton.PerformClick();
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Ready; }, 3000), "retry after verification error reaches device list");
                wizard.Close();
            }

            FakeXiaomiImportService empty = new FakeXiaomiImportService();
            empty.QrBytes = MakeQrPng();
            empty.PollMode = "success";
            using (ConnectionWizardForm wizard = NewUnifiedWizard(new ConnectionTester(), empty))
            {
                ShowOffscreen(wizard);
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Empty; }, 3000), "empty account enters scan empty state");
                Check(wizard.ScanPanel.ContentTitleLabel.Text == "未找到净化器设备" &&
                      wizard.ConnectButton.Text == "重新扫码" && wizard.ConnectButton.Enabled &&
                      wizard.ModeSwitchButton.Enabled,
                    "empty scan state teaches rescan and manual fallback");
                wizard.Close();
            }

            FakeXiaomiImportService noticeScan = NewScanService("00112233445566778899aabbccddeeff", "192.0.2.30");
            using (ManualResetEvent noticeGate = new ManualResetEvent(false))
            {
                noticeScan.PollGate = noticeGate;
                using (ConnectionWizardForm wizard = new ConnectionWizardForm(new ConnectionTester(), "已保存的连接信息无法读取，请重新录入设备令牌。",
                    UiCompactPalette.Light, delegate(int timeoutMs) { return new List<DiscoveryCandidate>(); }, noticeScan))
                {
                    ShowOffscreen(wizard);
                    Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.WaitingForScan; }, 3000), "notice scan reaches waiting state");
                    Check(wizard.HeaderSubtitleLabel.Text.Contains("无法读取"), "credential failure notice remains visible after scan window opens");
                    wizard.Close();
                }
            }

            FakeXiaomiImportService oversized = new FakeXiaomiImportService();
            oversized.QrBytes = MakeBlankPng(1100, 1100);
            using (ConnectionWizardForm wizard = NewUnifiedWizard(new ConnectionTester(), oversized))
            {
                ShowOffscreen(wizard);
                Check(WaitUntil(delegate { return wizard.ScanPanel.UiState == XiaomiImportUiState.Error; }, 3000), "oversized QR image is rejected before decode");
                Check(!wizard.ScanPanel.QrHalo.Visible && wizard.ScanPanel.QrPicture.Image == null && wizard.ConnectButton.Text == "重试",
                    "oversized QR is not displayed in unified scan page");
                wizard.Close();
            }
        }

        private static bool WaitUntilManualIdle(ConnectionWizardForm wizard)
        {
            return WaitUntil(delegate { return wizard.ModeSwitchButton.Enabled && !wizard.RescanButton.Text.Contains("正在扫描"); }, 3000);
        }

        private static FakeXiaomiImportService NewScanService(string token, string address)
        {
            FakeXiaomiImportService service = new FakeXiaomiImportService();
            service.QrBytes = MakeQrPng();
            service.PollMode = "success";
            service.Devices.Add(new XiaomiImportDevice("客厅净化器", "zhimi.airpurifier.ma4", address, token, true, "我的家"));
            return service;
        }

        private static ConnectionWizardForm NewUnifiedWizard(ConnectionTester tester, IXiaomiImportService scanService)
        {
            return NewUnifiedWizard(tester, scanService, delegate(int timeoutMs) { return new List<DiscoveryCandidate>(); });
        }

        private static ConnectionWizardForm NewUnifiedWizard(ConnectionTester tester, IXiaomiImportService scanService,
            Func<int, List<DiscoveryCandidate>> discover)
        {
            return new ConnectionWizardForm(tester, null, UiCompactPalette.Light, discover, scanService);
        }

        private static void ShowOffscreen(Form form)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-32000, -32000);
            form.ShowInTaskbar = false;
            form.Show();
            Application.DoEvents();
        }

        private static bool WaitUntil(Func<bool> condition, int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                if (condition()) return true;
                Thread.Sleep(10);
            }
            Application.DoEvents();
            return condition();
        }

        private static byte[] MakeQrPng()
        {
            using (Bitmap bitmap = new Bitmap(96, 96))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                using (SolidBrush brush = new SolidBrush(Color.Black))
                {
                    graphics.FillRectangle(brush, 10, 10, 24, 24);
                    graphics.FillRectangle(brush, 62, 10, 24, 24);
                    graphics.FillRectangle(brush, 10, 62, 24, 24);
                    graphics.FillRectangle(brush, 62, 62, 24, 24);
                    graphics.FillRectangle(brush, 38, 38, 20, 20);
                }
                using (MemoryStream stream = new MemoryStream())
                {
                    bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                    return stream.ToArray();
                }
            }
        }

        private static byte[] MakeBlankPng(int width, int height)
        {
            using (Bitmap bitmap = new Bitmap(width, height))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                using (MemoryStream stream = new MemoryStream())
                {
                    bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                    return stream.ToArray();
                }
            }
        }

        private static void TestCredentialStoreProtectsConnection()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "credentials.dat");
            try
            {
                CredentialStore store = new CredentialStore(path);
                DeviceConnection original = new DeviceConnection("192.0.2.10", "0123456789abcdef0123456789abcdef", 42, "test.model");
                store.Save(original);
                byte[] raw = File.ReadAllBytes(path);
                string leaked = Encoding.ASCII.GetString(raw);
                Check(raw.Length > 0, "credential file exists");
                Check(!leaked.Contains(original.Token), "DPAPI file does not expose token text");
                Check(!leaked.Contains(original.Address), "DPAPI file does not expose address text");
                DeviceConnection loaded = store.Load();
                Check(loaded != null && loaded.Address == original.Address && loaded.Token == original.Token &&
                      loaded.DeviceId == original.DeviceId && loaded.Model == original.Model, "credential round-trip preserves connection");

                DeviceConnection moved = loaded.WithAddress("192.0.2.11");
                store.Save(moved);
                Check(store.Load().Address == "192.0.2.11", "credential replacement is atomic and readable");
                store.Delete();
                Check(!File.Exists(path), "delete removes credential file");
                File.WriteAllBytes(path, new byte[] { 1, 2, 3, 4, 5 });
                bool corruptRejected = false;
                try { store.Load(); }
                catch (InvalidDataException) { corruptRejected = true; }
                Check(corruptRejected, "corrupt credential file is rejected instead of returning plaintext");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        private static void TestConnectionTesterValidationAndSuccess()
        {
            ConnectionTester tester = new ConnectionTester();
            ConnectionTestResult addressResult = tester.Test("not-an-ip", "0123456789abcdef0123456789abcdef", 100);
            Check(!addressResult.Success && addressResult.FailureKind == ConnectionTestFailureKind.Address, "invalid address is rejected before network");
            ConnectionTestResult tokenResult = tester.Test("127.0.0.1", "not-a-token", 100);
            Check(!tokenResult.Success && tokenResult.FailureKind == ConnectionTestFailureKind.Token, "invalid token is rejected before network");

            using (FakeDevice device = new FakeDevice("normal", 180))
            {
                ConnectionTester fake = new ConnectionTester(delegate(string ip, string token, int timeoutMs)
                {
                    return new MiIoClient("127.0.0.1", token, timeoutMs, device.Port);
                });
                ConnectionTestResult ok = fake.Test("127.0.0.1", FakeDevice.TokenHex, 250);
                Check(ok.Success && ok.Connection != null, "readable device passes connection test");
                Check(ok.Connection.DeviceId > 0 && ok.Connection.Token == FakeDevice.TokenHex, "connection test records device id and normalized token");
                Check(ok.Connection.Model == "test.model" && device.FirstMethod == "miIO.info",
                    "connection test reads device model info first");
                Check(!device.SawWriteMethod, "connection test never sends write commands");

                ConnectionTestResult timedOut = fake.Test("127.0.0.1", "ffffffffffffffffffffffffffffffff", 180);
                Check(!timedOut.Success && timedOut.FailureKind == ConnectionTestFailureKind.Timeout, "silent response after handshake is reported as timeout");
                Check(!timedOut.Message.Contains("127.0.0.1") && !timedOut.Message.Contains("ffffffff"), "timeout message hides address and token");
            }
            using (FakeDevice device = new FakeDevice("error", 180))
            {
                ConnectionTester fake = new ConnectionTester(delegate(string ip, string token, int timeoutMs)
                {
                    return new MiIoClient("127.0.0.1", token, timeoutMs, device.Port);
                });
                ConnectionTestResult rejected = fake.Test("127.0.0.1", FakeDevice.TokenHex, 250);
                Check(!rejected.Success && rejected.FailureKind == ConnectionTestFailureKind.TokenRejected, "device error response is reported as rejected token or incompatible protocol");
            }
            UdpClient closed = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            int unusedPort = ((IPEndPoint)closed.Client.LocalEndPoint).Port;
            closed.Close();
            ConnectionTester unavailable = new ConnectionTester(delegate(string ip, string token, int timeoutMs)
            {
                return new MiIoClient("127.0.0.1", token, timeoutMs, unusedPort);
            });
            ConnectionTestResult noResponse = unavailable.Test("127.0.0.1", FakeDevice.TokenHex, 150);
            Check(!noResponse.Success && noResponse.FailureKind == ConnectionTestFailureKind.Device, "unreachable handshake is reported as no response");
        }

        private static void TestConnectionTesterMiotModels()
        {
            using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
            {
                ConnectionTester tester = new ConnectionTester(delegate(string ip, string tok, int timeoutMs)
                {
                    return new MiIoClient("127.0.0.1", tok, timeoutMs, device.Port);
                });
                ConnectionTestResult ok = tester.Test("127.0.0.1", FakeMiotDevice.TokenHex, 300);
                Check(ok.Success && ok.Connection != null, "supported MIoT model passes connection test");
                Check(ok.Connection.Model == "zhimi.airp.mb5" && ok.Connection.DeviceId == FakeMiotDevice.DeviceId, "MIoT connection records model and device id");
                Check(device.FirstMethod == "miIO.info" && device.LastMethod == "get_properties" && !device.SawWriteMethod, "MIoT connection test reads info then get_properties without writes");
                string[] okMethods = device.MethodLog();
                Check(okMethods.Length == 2 && okMethods[0] == "miIO.info" && okMethods[1] == "get_properties", "MIoT connection test sends only miIO.info and one get_properties");
            }
            using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb4a"))
            {
                ConnectionTester tester = new ConnectionTester(delegate(string ip, string tok, int timeoutMs)
                {
                    return new MiIoClient("127.0.0.1", tok, timeoutMs, device.Port);
                });
                ConnectionTestResult result = tester.Test("127.0.0.1", FakeMiotDevice.TokenHex, 300);
                Check(!result.Success && result.Connection == null && result.FailureKind == ConnectionTestFailureKind.UnsupportedModel, "3C model is rejected as unsupported");
                Check(result.Message.Contains("暂不支持档位控制") && result.Message.Contains("zhimi.airp.mb4a"), "3C rejection message names the model and reason");
                Check(device.LastMethod == "miIO.info" && !device.SawWriteMethod, "3C rejection happens before any property request or write");
                Check(device.MethodLog().Length == 1, "3C rejection sends only miIO.info");
            }
            using (FakeMiotDevice device = new FakeMiotDevice("future.airp.x9"))
            {
                ConnectionTester tester = new ConnectionTester(delegate(string ip, string tok, int timeoutMs)
                {
                    return new MiIoClient("127.0.0.1", tok, timeoutMs, device.Port);
                });
                ConnectionTestResult result = tester.Test("127.0.0.1", FakeMiotDevice.TokenHex, 300);
                Check(!result.Success && result.Connection == null && result.FailureKind == ConnectionTestFailureKind.UnsupportedModel, "unknown MIoT model is reported as unsupported after probe");
                Check(result.Message.Contains("暂未适配") && result.Message.Contains("future.airp.x9"), "unknown MIoT message names the model");
                Check(!device.SawWriteMethod, "unknown MIoT model never receives writes");
                string[] unknownMethods = device.MethodLog();
                Check(unknownMethods.Length == 3 && unknownMethods[0] == "miIO.info" && unknownMethods[1] == "get_prop" && unknownMethods[2] == "get_properties", "unknown model falls back to legacy read then MIoT probe");
            }
            MethodInfo scanMessage = typeof(ConnectionWizardForm).GetMethod("ScanVerificationFailureMessage", BindingFlags.NonPublic | BindingFlags.Static);
            ConnectionTestResult unsupported = ConnectionTestResult.Fail(ConnectionTestFailureKind.UnsupportedModel, "该型号（x）暂未适配。");
            Check(scanMessage != null && (string)scanMessage.Invoke(null, new object[] { unsupported }) == "该型号（x）暂未适配。", "scan verification surfaces unsupported model message");
        }
        private static void TestControllerMiotFavoriteLevelClamp()
        {
            string path = TempFile("config.json");
            string dir = Path.GetDirectoryName(path);
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":false,\"favoriteLevel\":16,\"lowLevel\":16},\"games\":{\"processes\":[]}}", Encoding.UTF8);
                using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
                {
                    MiIoClient client = new MiIoClient("127.0.0.1", FakeMiotDevice.TokenHex, 200, device.Port);
                    Check(client.Connect() && client.EnableMiot("zhimi.airp.mb5"), "miot controller handshake");
                    Controller ctl = new Controller(new AppConfig(path));
                    FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo write = typeof(Controller).GetMethod("WriteDeviceState", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(PurifierState), typeof(int) }, null);
                    MethodInfo get = typeof(Controller).GetMethod("GetDeviceState", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(Dictionary<string, object>), typeof(int) }, null);
                    MethodInfo clamp = typeof(Controller).GetMethod("ClampFavoriteLevel", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo step = typeof(Controller).GetMethod("StepManualControl", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(devField != null && write != null && get != null && clamp != null && step != null, "miot controller seams exist");
                    devField.SetValue(ctl, client);
                    ctl.Online = true;

                    Check((int)clamp.Invoke(ctl, new object[] { 16 }) == 14, "MIoT device clamps favorite target to 14");
                    write.Invoke(ctl, new object[] { PurifierState.Hot, 16 });
                    Check(Convert.ToInt32(device.GetValue(9, 5)) == 14, "hot write with level 16 sends clamped 14 over MIoT");
                    MethodInfo stateText = typeof(Controller).GetMethod("StateText", BindingFlags.Instance | BindingFlags.Public, null, new Type[] { typeof(PurifierState) }, null);
                    Check(stateText != null && ((string)stateText.Invoke(ctl, new object[] { PurifierState.Hot })).Contains("（14 档）"), "state text shows the clamped favorite level");
                    Dictionary<string, object> status = new Dictionary<string, object>();
                    status["power"] = "on"; status["mode"] = "favorite"; status["favorite_level"] = 14;
                    Check((string)get.Invoke(ctl, new object[] { status, 14 }) == "hot", "device level 14 is recognized as hot against clamped target");
                    status["favorite_level"] = 16;
                    Check((string)get.Invoke(ctl, new object[] { status, 14 }) == "drift", "unclamped device value would still drift");

                    write.Invoke(ctl, new object[] { PurifierState.Low, 16 });
                    Check(Convert.ToInt32(device.GetValue(9, 5)) == 14, "low write clamps configured lowLevel to 14");

                    status["favorite_level"] = 14;
                    ctl.ManualSetFavoriteLevel(16);
                    Check(ctl.GetSnapshot().ManualTargetFavoriteLevel == 14, "manual favorite target clamps to 14");
                    step.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec(), status });
                    Check(Convert.ToInt32(device.GetValue(9, 5)) == 14, "manual favorite write uses clamped 14");
                    Check(ctl.GetSnapshot().ManualPending, "manual command waits for clamped confirmation");
                    step.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec(), status });
                    Check(!ctl.GetSnapshot().ManualPending, "clamped device status confirms manual command");
                    ctl.StopSilent();

                    string lowPath = Path.Combine(dir, "config-low.json");
                    File.WriteAllText(lowPath, "{\"control\":{\"strategy\":\"temp2\",\"favoriteLevel\":4,\"lowLevel\":16}}", Encoding.UTF8);
                    DeviceConnection miotConnection = new DeviceConnection("127.0.0.1", FakeMiotDevice.TokenHex, FakeMiotDevice.DeviceId, "zhimi.airp.mb5");
                    Controller lowCtl = new Controller(new AppConfig(lowPath), miotConnection, null);
                    MethodInfo lowGet = typeof(Controller).GetMethod("GetDeviceState", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(Dictionary<string, object>), typeof(int) }, null);
                    Dictionary<string, object> lowStatus = new Dictionary<string, object>();
                    lowStatus["power"] = "on"; lowStatus["mode"] = "favorite"; lowStatus["favorite_level"] = 14;
                    Check((string)lowGet.Invoke(lowCtl, new object[] { lowStatus, 4 }) == "low", "clamped low level from saved MIoT model is recognized as low");
                    lowCtl.StopSilent();
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        private static void TestControllerMiotModelPlumbing()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string cfgPath = Path.Combine(dir, "config.json");
                File.WriteAllText(cfgPath, "{\"control\":{\"strategy\":\"temp2\"}}", Encoding.UTF8);
                using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
                {
                    DeviceConnection connection = new DeviceConnection("127.0.0.1", FakeMiotDevice.TokenHex, FakeMiotDevice.DeviceId, "zhimi.airp.mb5");
                    Controller ctl = new Controller(new AppConfig(cfgPath), connection, null);
                    ctl.DeviceClientFactory = delegate(string ip, string token, int timeoutMs)
                    {
                        return new MiIoClient("127.0.0.1", token, timeoutMs, device.Port);
                    };
                    MethodInfo ensure = typeof(Controller).GetMethod("EnsureConnected", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(ensure != null, "ensure connected seam exists");
                    bool connected = (bool)ensure.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec() });
                    Check(connected && ctl.Online, "controller reconnects to MIoT device using saved model");
                    FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    MiIoClient client = (MiIoClient)devField.GetValue(ctl);
                    Check(client != null && client.IsMiot && client.MaxFavoriteLevel == 14, "controller creates a MIoT client for saved MIoT model");
                    Dictionary<string, object> st = client.GetProp(new string[] { "power", "mode", "favorite_level" });
                    Check(Convert.ToString(st["power"]) == "on" && Convert.ToString(st["mode"]) == "favorite" && Convert.ToInt32(st["favorite_level"]) == 5, "controller status read uses MIoT translation");
                    MethodInfo verify = typeof(Controller).GetMethod("VerifyRediscoveredCandidate", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(verify != null, "rediscovery verify seam exists");
                    Check((bool)verify.Invoke(ctl, new object[] { "127.0.0.1", FakeMiotDevice.DeviceId }), "rediscovery probe reads power over MIoT for saved model");
                    Check(!(bool)verify.Invoke(ctl, new object[] { "127.0.0.1", FakeMiotDevice.DeviceId + 1 }), "rediscovery probe rejects a different device id");
                    ctl.StopSilent();
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
        private static void TestConnectionWizardInlineValidation()
        {
            using (ConnectionWizardForm form = new ConnectionWizardForm(new ConnectionTester(), "已保存的连接信息无法读取，请重新录入设备令牌。"))
            {
                Check(form.ScanPanel.TabIndex == 0 && form.DeviceList.TabIndex == 1 && form.RescanButton.TabIndex == 2 &&
                      form.AddressBox.TabIndex == 3 && form.TokenHelpButton.TabIndex == 4 && form.TokenBox.TabIndex == 5 &&
                      form.RememberCheckBox.TabIndex == 6 && form.ModeSwitchButton.TabIndex == 7 &&
                      form.LaterButton.TabIndex == 8 && form.ConnectButton.TabIndex == 9,
                      "wizard tab order starts with scan page and keeps secondary manual controls after it");
                Check(form.ModeSwitchButton.Text == "使用设备令牌手动连接" &&
                      form.ModeSwitchButton.AccessibleName.Contains("手动连接"),
                      "wizard exposes manual token entry as secondary action");
                Check(form.TokenHelpButton.AccessibleName.Contains("获取设备地址") &&
                      form.TokenHelpButton.Text.Contains("如何获取"),
                      "wizard exposes a token and address help entry");
                using (ConnectionGuideForm guide = form.CreateConnectionGuide())
                {
                    string guideText = "";
                    foreach (Control control in guide.StepsPanel.Controls) guideText += control.Text + "\n";
                    Check(guide.ClientSize.Height >= 500 && guide.CloseButton.AccessibleName.Contains("关闭"),
                        "connection guide is a readable modal-sized help form");
                    Check(guideText.Contains("IPv4") && guideText.Contains("32 位设备令牌") &&
                          guideText.Contains("第三方工具") && guideText.Contains("不是小米官方产品") &&
                          guideText.Contains("UDP 54321"),
                          "connection guide covers address, token, unofficial tool warning and troubleshooting");
                    Check(guide.Controls.Contains(guide.DownloadPageButton) && guide.DownloadPageButton.Text == "打开官方下载页" &&
                          guide.DownloadPageButton.TabIndex == 1 && guide.CloseButton.TabIndex == 2,
                        "connection guide adds a download page button before close in tab order");
                    Check(guide.DownloadPageButton.AccessibleDescription.Contains("浏览器") &&
                          guide.DownloadPageButton.AccessibleDescription.Contains("不自动下载"),
                        "download page button explains it only opens the browser");
                    Check(guideText.Contains("打开官方下载页") && guideText.Contains("不会自动下载"),
                        "connection guide explains the download button does not download or run anything");
                    string openedUrl = null;
                    using (ConnectionGuideForm probe = new ConnectionGuideForm(UiCompactPalette.Light,
                        delegate(string url) { openedUrl = url; return true; }))
                    {
                        bool opened = probe.OpenDownloadPage();
                        Check(opened && openedUrl == ConnectionGuideForm.TokenToolReleasesUrl,
                            "download page button hands only the fixed third-party releases URL to the browser");
                    }
                    Check(ConnectionGuideForm.TokenToolReleasesUrl ==
                          "https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest",
                        "download page URL stays on the third-party project's official HTTPS releases page");
                }
                Check(form.RememberCheckBox.Checked && form.RememberConnection,
                    "wizard remembers connections by default");
                Check(form.RememberCheckBox.AccessibleDescription.Contains("DPAPI"),
                    "remember option explains DPAPI scope");
                form.RememberCheckBox.Checked = false;
                Check(!form.RememberConnection, "unchecking remember option keeps connection session-only");
                form.RememberCheckBox.Checked = true;
                Check(form.TokenBox.UseSystemPasswordChar, "token input is masked");
                ContextMenuStrip tokenMenu = form.TokenBox.ContextMenuStrip;
                bool hasCopy = false, hasPaste = false;
                if (tokenMenu != null) foreach (ToolStripItem item in tokenMenu.Items) { if (item.Text == "复制" || item.Text == "剪切") hasCopy = true; if (item.Text == "粘贴") hasPaste = true; }
                Check(!hasCopy && hasPaste, "token context menu allows paste but not copy or cut");
                KeyEventArgs ctrlC = new KeyEventArgs(Keys.Control | Keys.C);
                MethodInfo onKeyDown = typeof(Control).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(onKeyDown != null, "key handler seam exists");
                onKeyDown.Invoke(form.TokenBox, new object[] { ctrlC });
                Check(ctrlC.Handled && ctrlC.SuppressKeyPress, "Ctrl+C is blocked for token field");
                Check(form.HeaderSubtitleLabel.Text.Contains("无法读取"), "saved credential notice is shown in the connection header");

                form.AddressBox.Text = "not-an-ip";
                form.TokenBox.Text = "abc";
                string address;
                string token;
                bool prepared = form.PrepareTest(out address, out token);
                Check(!prepared, "invalid wizard fields block connection test");
                Check(form.AddressErrorLabel.Text.Contains("IPv4"), "address error is shown inline");
                Check(form.TokenErrorLabel.Text.Contains("32"), "token error is shown inline");
                Check(form.AddressBox.Text == "not-an-ip" && form.TokenBox.Text == "abc", "failed validation keeps entered values");

                form.AddressBox.Text = "192.0.2.50";
                form.TokenBox.Text = "00112233445566778899aabbccddeeff";
                Check(form.StatusLabel.Text.Length == 0, "editing fields clears stale validation summary");
                prepared = form.PrepareTest(out address, out token);
                Check(prepared && address == "192.0.2.50" && token == "00112233445566778899aabbccddeeff", "valid wizard fields produce trimmed values");
                Check(form.AddressErrorLabel.Text.Length == 0 && form.TokenErrorLabel.Text.Length == 0, "valid fields clear inline errors");
            }
        }

        private static void TestProbeReportRedaction()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\"}}", Encoding.UTF8);
                string token = "00112233445566778899aabbccddeeff";
                DeviceConnection connection = new DeviceConnection("10.1.2.3", token, 0, "");
                Controller ctl = new Controller(new AppConfig(path), connection, null);
                string report = ctl.ProbeReport();
                Check(!report.Contains(connection.Address), "probe report hides device address");
                Check(!report.Contains(token), "probe report hides device token");
                Check(report.Contains("不显示"), "probe report explains that connection details are hidden");
                string redacted = AppLog.Redact("path C:\\Users\\Example\\AppData\\Local token " + token + " ip 192.0.2.44");
                Check(redacted.Contains("%USERPROFILE%") && !redacted.Contains("Example") && !redacted.Contains(token) &&
                      redacted.Contains("[redacted-token]") && redacted.Contains("[redacted-ip]") && !redacted.Contains("192.0.2.44"),
                      "central log redaction strips user paths, tokens and IPv4 addresses");
                ctl.StopSilent();
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static byte[] BuildDiscoveryReply(long deviceId)
        {
            byte[] reply = new byte[32];
            reply[0] = 0x21; reply[1] = 0x31; reply[2] = 0x00; reply[3] = 32;
            reply[8] = (byte)(deviceId >> 24); reply[9] = (byte)(deviceId >> 16);
            reply[10] = (byte)(deviceId >> 8); reply[11] = (byte)deviceId;
            reply[12] = 0x11; reply[13] = 0x22; reply[14] = 0x33; reply[15] = 0x44;
            return reply;
        }

        private static void TestLanDiscoveryReplyParsing()
        {
            IPAddress remote = IPAddress.Parse("192.0.2.44");
            DiscoveryCandidate candidate;
            byte[] good = BuildDiscoveryReply(0x01020304L);
            Check(LanDiscovery.TryParseReply(good, remote, out candidate), "valid discovery reply parses");
            Check(candidate != null && candidate.Address == "192.0.2.44" && candidate.DeviceId == 0x01020304L,
                "candidate exposes address and device id");
            byte[] badMagic = (byte[])good.Clone();
            badMagic[0] = 0;
            Check(!LanDiscovery.TryParseReply(badMagic, remote, out candidate) && candidate == null,
                "invalid magic is rejected");
            byte[] badLength = (byte[])good.Clone();
            badLength[2] = 0; badLength[3] = 31;
            Check(!LanDiscovery.TryParseReply(badLength, remote, out candidate), "declared length mismatch is rejected");
            byte[] zeroDevice = BuildDiscoveryReply(0);
            Check(!LanDiscovery.TryParseReply(zeroDevice, remote, out candidate), "zero device id is rejected");
        }

        private static void TestLanDiscoveryLoopbackCandidate()
        {
            UdpClient server = null;
            UdpClient client = null;
            Thread responder = null;
            try
            {
                server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                int port = ((IPEndPoint)server.Client.LocalEndPoint).Port;
                server.Client.ReceiveTimeout = 1000;
                responder = new Thread(delegate()
                {
                    try
                    {
                        IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                        byte[] request = server.Receive(ref from);
                        if (request != null && request.Length == 32 && request[0] == 0x21 && request[1] == 0x31)
                        {
                            byte[] reply = BuildDiscoveryReply(0x01020304L);
                            server.Send(reply, reply.Length, new IPEndPoint(from.Address, from.Port));
                        }
                    }
                    catch { }
                });
                responder.IsBackground = true;
                responder.Start();
                client = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                List<DiscoveryCandidate> found = LanDiscovery.DiscoverCore(client,
                    new IPEndPoint(IPAddress.Loopback, port), 600, 1, 0);
                responder.Join(1500);
                Check(found.Count == 1 && found[0].Address == "127.0.0.1" && found[0].DeviceId == 0x01020304L,
                    "one-shot UDP discovery collects loopback candidate");
            }
            finally
            {
                if (responder != null) responder.Join(500);
                if (client != null) client.Close();
                if (server != null) server.Close();
            }
        }

        private static void TestLanDiscoveryRetriesLostPacket()
        {
            UdpClient probe = null;
            UdpClient client = null;
            Thread responder = null;
            try
            {
                probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                int port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
                probe.Close();
                probe = null;
                responder = new Thread(delegate()
                {
                    Thread.Sleep(250);
                    UdpClient lateServer = null;
                    try
                    {
                        lateServer = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
                        lateServer.Client.ReceiveTimeout = 1500;
                        IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                        byte[] request = lateServer.Receive(ref from);
                        if (request != null && request.Length == 32 && request[0] == 0x21 && request[1] == 0x31)
                        {
                            byte[] reply = BuildDiscoveryReply(0x01020304L);
                            lateServer.Send(reply, reply.Length, new IPEndPoint(from.Address, from.Port));
                        }
                    }
                    catch { }
                    finally { if (lateServer != null) lateServer.Close(); }
                });
                responder.IsBackground = true;
                responder.Start();
                client = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                List<DiscoveryCandidate> found = LanDiscovery.DiscoverCore(client,
                    new IPEndPoint(IPAddress.Loopback, port), 900, 3, 0);
                responder.Join(1500);
                Check(found.Count == 1 && found[0].Address == "127.0.0.1" && found[0].DeviceId == 0x01020304L,
                    "discovery resends hello after an initial lost packet");
            }
            finally
            {
                if (responder != null) responder.Join(500);
                if (client != null) client.Close();
                if (probe != null) probe.Close();
            }
        }
        private static void TestLanDiscoveryBroadcastTargets()
        {
            Check(LanDiscovery.GetBroadcastAddress(IPAddress.Parse("192.168.10.23"), IPAddress.Parse("255.255.255.0")).ToString() == "192.168.10.255",
                "slash-24 broadcast address is derived");
            Check(LanDiscovery.GetBroadcastAddress(IPAddress.Parse("10.20.35.7"), IPAddress.Parse("255.255.240.0")).ToString() == "10.20.47.255",
                "non-octet subnet mask broadcast is derived");
            Check(LanDiscovery.GetBroadcastAddress(IPAddress.Parse("192.168.10.23"), IPAddress.Parse("255.255.255.255")) == null,
                "slash-32 mask has no subnet broadcast");
            List<IPEndPoint> targets = LanDiscovery.BuildBroadcastTargets();
            Check(targets.Exists(delegate(IPEndPoint p) { return p.Address.Equals(IPAddress.Broadcast); }),
                "discovery always includes the limited broadcast address");
            bool checkedInterface = false;
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (UnicastIPAddressInformation unicast in ni.GetIPProperties().UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily != AddressFamily.InterNetwork || unicast.IPv4Mask == null) continue;
                    IPAddress broadcast = LanDiscovery.GetBroadcastAddress(unicast.Address, unicast.IPv4Mask);
                    if (broadcast == null) continue;
                    checkedInterface = true;
                    Check(targets.Exists(delegate(IPEndPoint p) { return p.Address.Equals(broadcast); }),
                        "discovery includes each active IPv4 interface subnet broadcast");
                }
            }
            if (!checkedInterface)
                Console.WriteLine("[INFO] no active non-loopback IPv4 interface on this machine");
        }

        private static void TestLanDiscoveryMultipleTargets()
        {
            UdpClient probe = null;
            UdpClient client = null;
            Thread responder = null;
            ManualResetEvent ready = new ManualResetEvent(false);
            try
            {
                probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                int port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
                probe.Close();
                probe = null;
                responder = new Thread(delegate()
                {
                    UdpClient server = null;
                    try
                    {
                        server = new UdpClient(new IPEndPoint(IPAddress.Parse("127.0.0.2"), port));
                        server.Client.ReceiveTimeout = 1000;
                        ready.Set();
                        IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                        byte[] request = server.Receive(ref from);
                        if (request != null && request.Length == 32 && request[0] == 0x21 && request[1] == 0x31)
                        {
                            byte[] reply = BuildDiscoveryReply(0x01020304L);
                            server.Send(reply, reply.Length, new IPEndPoint(from.Address, from.Port));
                        }
                    }
                    catch { }
                    finally { if (server != null) server.Close(); }
                });
                responder.IsBackground = true;
                responder.Start();
                ready.WaitOne(1000);
                client = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                List<IPEndPoint> targets = new List<IPEndPoint>();
                targets.Add(new IPEndPoint(IPAddress.Loopback, port));
                targets.Add(new IPEndPoint(IPAddress.Parse("127.0.0.2"), port));
                List<DiscoveryCandidate> found = LanDiscovery.DiscoverCore(client, targets, 700, 1, 0);
                responder.Join(1500);
                Check(found.Count == 1 && found[0].Address == "127.0.0.2" && found[0].DeviceId == 0x01020304L,
                    "multi-target discovery collects a reply from any target interface");
            }
            finally
            {
                ready.Close();
                if (responder != null) responder.Join(500);
                if (client != null) client.Close();
                if (probe != null) probe.Close();
            }
        }
        private static void TestWizardDiscoverySelection()
        {
            List<DiscoveryCandidate> candidates = new List<DiscoveryCandidate>();
            candidates.Add(new DiscoveryCandidate("192.0.2.10", 0xCAFEBABEL));
            candidates.Add(new DiscoveryCandidate("192.0.2.11", 0xDEADBEEFL));
            using (ConnectionWizardForm form = new ConnectionWizardForm(new ConnectionTester(), null, UiCompactPalette.Light,
                delegate { return candidates; }))
            {
                form.ApplyDiscoveryResults(candidates);
                Check(form.DeviceList.Items.Count == 2, "wizard lists all disclosed candidates");
                Check(form.AddressBox.Text == "192.0.2.10", "first candidate fills an empty address field");
                form.DeviceList.SelectedIndex = 1;
                Check(form.AddressBox.Text == "192.0.2.11", "selecting another candidate replaces the address");
                Check(form.DeviceList.Items[0].ToString().Contains("192.0.2.10") && !form.DeviceList.Items[0].ToString().ToLowerInvariant().Contains("cafebabe"),
                    "candidate display text shows address without device id");
                form.ApplyDiscoveryResults(new List<DiscoveryCandidate>());
                Check(form.AddressBox.Text == "192.0.2.11", "empty rescan keeps manually entered or selected address");
                Check(form.DiscoveryStatusLabel.Text.Contains("未自动发现"), "empty rescan explains manual address fallback");
            }
        }

        private static void TestControllerRediscoveryUpdatesAddress()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string cfgPath = Path.Combine(dir, "config.json");
                File.WriteAllText(cfgPath, "{\"control\":{\"strategy\":\"temp2\"}}", Encoding.UTF8);
                CredentialStore store = new CredentialStore(Path.Combine(dir, "credentials.dat"));
                DeviceConnection original = new DeviceConnection("192.0.2.10", "00112233445566778899aabbccddeeff", 0x12345678L, "");
                store.Save(original);
                long seenDeviceId = 0;
                Controller ctl = new Controller(new AppConfig(cfgPath), original, store,
                    delegate(long expected, int timeoutMs) { seenDeviceId = expected; return "192.0.2.77"; });
                bool verifyOk = true;
                long verifiedDeviceId = 0;
                ctl.VerifyRediscoveredCandidateHook = delegate(string address, string token, long expected)
                {
                    verifiedDeviceId = expected;
                    return verifyOk;
                };
                FieldInfo offlineField = typeof(Controller).GetField("_offlineSince", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo startedField = typeof(Controller).GetField("_startedAt", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo lastDiscoverField = typeof(Controller).GetField("_lastDiscoverAt", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo rediscover = typeof(Controller).GetMethod("TryRediscover", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(offlineField != null && startedField != null && lastDiscoverField != null && rediscover != null, "address rediscovery seams exist");
                double now = PolicyEngine.MonotonicSec();
                offlineField.SetValue(ctl, now - 1000);
                startedField.SetValue(ctl, now - 1000);
                lastDiscoverField.SetValue(ctl, double.NegativeInfinity);
                rediscover.Invoke(ctl, new object[] { now });
                Check(seenDeviceId == 0x12345678L, "rediscovery searches for saved device id");
                Check(verifiedDeviceId == 0x12345678L, "rediscovery verifies the candidate address with the token before persisting");
                Check(ctl.Connection.Address == "192.0.2.77", "rediscovery updates runtime address");
                Check(store.Load().Address == "192.0.2.77", "rediscovery updates encrypted address atomically");
                Check(!File.ReadAllText(cfgPath, Encoding.UTF8).Contains("192.0.2.77"), "rediscovery does not write address to config");
                verifyOk = false;
                ctl.SetConnection(original.WithAddress("192.0.2.10"), false);
                offlineField.SetValue(ctl, now - 1000); startedField.SetValue(ctl, now - 1000); lastDiscoverField.SetValue(ctl, double.NegativeInfinity);
                rediscover.Invoke(ctl, new object[] { now });
                Check(ctl.Connection.Address == "192.0.2.10", "unverified rediscovery candidate is rejected");
                Check(store.Load().Address == "192.0.2.77", "rejected rediscovery candidate is not persisted");
                verifyOk = true;
                ctl.SetConnection(original.WithAddress("192.0.2.10"), false);
                FieldInfo deviceField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(deviceField != null, "device seam exists for rediscovery fallback");
                deviceField.SetValue(ctl, new MiIoClient("127.0.0.1", original.Token, 100));
                offlineField.SetValue(ctl, now - 1000); startedField.SetValue(ctl, now - 1000); lastDiscoverField.SetValue(ctl, double.NegativeInfinity);
                rediscover.Invoke(ctl, new object[] { now });
                Check(ctl.Connection.Address == "192.0.2.77", "failed client with unknown id still rediscovers saved device id");
                MethodInfo saveConnection = typeof(Controller).GetMethod("TrySaveConnection", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(saveConnection != null, "connection persistence seam exists");
                ctl.PersistConnection = false;
                ctl.SetConnection(original.WithAddress("192.0.2.99"), false);
                saveConnection.Invoke(ctl, null);
                Check(store.Load().Address == "192.0.2.77", "session-only connection cannot be written by rediscovery refresh");
                ctl.PersistConnection = true;
                Check(Controller.IsExpectedDevice(original, 0x12345678L) && !Controller.IsExpectedDevice(original, 0x87654321L) &&
                      Controller.IsExpectedDevice(new DeviceConnection("192.0.2.10", original.Token, 0, ""), 0x87654321L),
                      "saved device id rejects a different device; legacy unknown id can bind");
                ctl.StopSilent();
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
        private static void TestCompactConnectionStateAndSettingsEntry()
        {
            DateTime now = new DateTime(2026, 12, 31, 12, 0, 0);
            ControllerSnapshot offline = new ControllerSnapshot();
            UiCompactState state = UiCompactState.Build(offline, now, false);
            Check(state.StatusText == "未连接" && !state.ConnectionConfigured && state.ReconnectClickable,
                "unconfigured offline state points user to settings");
            Check(state.ControlText == "尚未连接设备" && state.ControlDetail == "点击“连接与设置”开始" && state.TempHint == "连接后显示温度",
                "unconfigured state explains the connection entry");

            using (UiCompactForm form = new UiCompactForm())
            {
                form.SetThemeOverride(true);
                form.SetConnectionConfigured(false);
                form.UpdateState(offline, now);
                form.LayoutControls();
                Check(form.SettingsButton.Text == "连接与设置", "main window exposes visible settings link");
                Check(form.SettingsButton.Top >= form.LevelSlider.Bottom && form.SettingsButton.Right <= 300,
                    "settings link fits in the secondary action row");

                int settingsClicks = 0;
                int reconnectClicks = 0;
                int autostartClicks = 0;
                form.SettingsClicked += delegate { settingsClicks++; };
                form.ReconnectClicked += delegate { reconnectClicks++; };
                form.AutostartClicked += delegate { autostartClicks++; };
                bool oldAllow = Program.AllowClose;
                Program.AllowClose = true;
                try
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-32000, -32000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
                    form.StatusButton.PerformClick();
                    form.SettingsButton.PerformClick();
                    form.AutostartButton.PerformClick();
                    Application.DoEvents();
                }
                finally
                {
                    try { form.Hide(); } catch { }
                    Program.AllowClose = oldAllow;
                }
                Check(settingsClicks == 2 && reconnectClicks == 0, "unconfigured status and settings link open settings, not reconnect");
                Check(autostartClicks == 1, "autostart link in the main window raises its click event");
            }
        }

        private static void TestControllerSetConnection()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\"},\"lifecycle\":{\"powerOffAtShutdown\":true}}", Encoding.UTF8);
                Controller ctl = new Controller(new AppConfig(path));
                DeviceConnection connection = new DeviceConnection("192.0.2.10", "00112233445566778899aabbccddeeff", 7, "");
                ctl.SetConnection(connection, false);
                FieldInfo ipField = typeof(SessionWatch).GetField("_ip", BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo tokenField = typeof(SessionWatch).GetField("_token", BindingFlags.Static | BindingFlags.NonPublic);
                Check(ctl.Connection == connection && !ctl.GetSnapshot().Online, "runtime connection is replaced without starting a test thread");
                ControllerSnapshot connectedSnapshot = ctl.GetSnapshot();
                Check(connectedSnapshot.HasConnection && connectedSnapshot.ActiveStrategy == "temp2", "snapshot carries connection and active strategy state");
                Check(ipField != null && (string)ipField.GetValue(null) == connection.Address, "session watch follows runtime connection address");
                Check(tokenField != null && (string)tokenField.GetValue(null) == connection.Token, "session watch follows runtime connection token");
                ctl.SetConnection(null, false);
                Check(ctl.Connection == null && (string)ipField.GetValue(null) == "" && (string)tokenField.GetValue(null) == "",
                    "removing connection clears runtime endpoint and session watch");
                Check(!ctl.GetSnapshot().HasConnection, "snapshot clears connection state after unbind");
                ctl.StopSilent();
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestSettingsFormAdvancedSettings()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Controller ctl = null;
            try
            {
                string cfgPath = Path.Combine(dir, "config.json");
                File.WriteAllText(cfgPath,
                    "{\"control\":{\"strategy\":\"temp2\",\"tempOnC\":68,\"tempOffC\":64,\"stHighOnC\":72,\"stLowOnC\":66}," +
                    "\"lifecycle\":{\"powerOffAtShutdown\":true,\"retryIntervalSec\":30},\"logging\":{\"keepDays\":14}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(cfgPath);
                ctl = new Controller(cfg);
                CredentialStore store = new CredentialStore(Path.Combine(dir, "credentials.dat"));
                using (SettingsForm form = new SettingsForm(cfg, ctl, store, new ConnectionTester(), UiCompactPalette.Light, 1))
                {
                    Check(form.ClientSize.Width == 300 && form.ClientSize.Height == 300, "settings form matches the main window size");
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-32000, -32000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
                    form.PlaceBottomRight();
                    Application.DoEvents();
                    Rectangle settingsWork = Screen.FromPoint(Cursor.Position).WorkingArea;
                    Check(form.Location == UiCompactPlacement.BottomRight(settingsWork, form.Size, 8), "settings window docks to the bottom-right corner like the main window");
                    Check(form.ActiveTab == 1 && form.SaveButton.Visible, "advanced tab shows its save action");
                    form.ShowTab(0);
                    Check(!form.SaveButton.Visible, "connection tab hides advanced save action");
                    form.ShowTab(1);
                    Check(form.StrategyBox.Items.Count >= 3, "advanced settings offer supported strategies");
                    Check(form.HighThresholdBox.Value == 68m && form.LowThresholdBox.Value == 64m, "advanced settings load current two-state thresholds");
                    Check(form.ShutdownPowerOffBox.Checked && form.RetryIntervalBox.Value == 30m && form.LogKeepDaysBox.Value == 14m,
                        "advanced settings load lifecycle and log defaults");

                    form.HighThresholdBox.Value = 70m;
                    form.LowThresholdBox.Value = 63m;
                    form.ShutdownPowerOffBox.Checked = false;
                    form.RetryIntervalBox.Value = 45m;
                    form.LogKeepDaysBox.Value = 7m;
                    Check(form.SaveAdvancedSettings(), "valid advanced settings save succeeds");
                    AppConfig persisted = new AppConfig(cfgPath);
                    Check(persisted.GetNum("control.tempOnC", 0) == 70 && persisted.GetNum("control.tempOffC", 0) == 63,
                        "thresholds persist for current simple strategy");
                    Check(!persisted.GetBool("lifecycle.powerOffAtShutdown", true) &&
                          persisted.GetInt("lifecycle.retryIntervalSec", 0) == 45 && persisted.GetInt("logging.keepDays", 0) == 7,
                          "lifecycle and log settings persist");

                    form.LowThresholdBox.Value = 70m;
                    Check(!form.SaveAdvancedSettings() && form.AdvancedStatusLabel.Text.Contains("大于"),
                        "threshold order is validated before saving");
                    AppConfig unchanged = new AppConfig(cfgPath);
                    Check(unchanged.GetNum("control.tempOffC", 0) == 63, "invalid threshold edit does not overwrite saved value");

                    form.LowThresholdBox.Value = 60m;
                    int customIndex = -1;
                    int legacyItemCount = 0;
                    for (int i = 0; i < form.StrategyBox.Items.Count; i++)
                    {
                        string itemText = form.StrategyBox.Items[i].ToString();
                        if (itemText.Contains("自定义")) customIndex = i;
                        if (itemText.Contains("风扇桥接") || itemText.Contains("经典两态")) legacyItemCount++;
                    }
                    Check(customIndex >= 0, "custom curve strategy is offered");
                    Check(legacyItemCount == 0, "fan bridge and legacy two-state strategies are removed from the list");
                    form.StrategyBox.SelectedIndex = customIndex;
                    Check(form.CurveSummaryLabel.Visible && form.EditCurveButton.Visible &&
                          !form.HighThresholdBox.Visible && !form.LowThresholdBox.Visible,
                        "custom strategy shows the curve editor instead of thresholds");
                    form.ApplyCurvePoints(new TempCurvePoint[] {
                        new TempCurvePoint(45, 1), new TempCurvePoint(55, 3),
                        new TempCurvePoint(65, 6), new TempCurvePoint(75, 10) });
                    form.RetryIntervalBox.Value = 31m;
                    Check(form.SaveAdvancedSettings(), "custom strategy settings save succeeds");
                    AppConfig customCfg = new AppConfig(cfgPath);
                    TempCurvePoint[] savedCurve = TempCurve.Load(customCfg);
                    Check(customCfg.GetStr("control.strategy", "") == "custom" && savedCurve.Length == 4 &&
                          savedCurve[0].TempC == 45 && savedCurve[0].Level == 1 &&
                          savedCurve[3].TempC == 75 && savedCurve[3].Level == 10,
                          "custom curve persists under control.customCurve");
                    Check(form.AdvancedStatusLabel.Text.Contains("重启"), "strategy change reports restart requirement");
                }

                string emptyPath = Path.Combine(dir, "empty.json");
                File.WriteAllText(emptyPath, "{}", Encoding.UTF8);
                AppConfig emptyCfg = new AppConfig(emptyPath);
                Controller emptyCtl = new Controller(emptyCfg);
                try
                {
                    using (SettingsForm emptyForm = new SettingsForm(emptyCfg, emptyCtl, store, new ConnectionTester(), UiCompactPalette.Light, 1))
                    {
                        Check(emptyForm.StrategyBox.SelectedItem.ToString().Contains("两态温控"),
                            "empty config uses the controller's default two-state strategy");
                        Check(emptyForm.HighThresholdBox.Value == 68m && emptyForm.LowThresholdBox.Value == 64m,
                            "empty config loads two-state threshold defaults");
                        emptyForm.HighThresholdBox.Value = 74m;
                        emptyForm.LowThresholdBox.Value = 65m;
                        emptyForm.RetryIntervalBox.Value = 41m;
                        emptyForm.LogKeepDaysBox.Value = 10m;
                        using (FileStream hold = new FileStream(emptyPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            Check(!emptyForm.SaveAdvancedSettings() && emptyForm.AdvancedStatusLabel.Text.Contains("恢复"),
                                "failed config save reports rollback");
                        }
                        Check(emptyCfg.Get("control.strategy", null) == null && emptyCfg.Get("control.tempOnC", null) == null &&
                              emptyCfg.Get("control.tempOffC", null) == null && emptyCfg.Get("lifecycle.retryIntervalSec", null) == null &&
                              emptyCfg.Get("logging.keepDays", null) == null &&
                              emptyCfg.GetNum("control.tempOnC", 68) == 68 && emptyCfg.GetInt("logging.keepDays", 14) == 14,
                              "failed save restores in-memory config values");
                        Check(emptyForm.SaveAdvancedSettings(), "same settings save after config becomes writable");
                        AppConfig savedEmpty = new AppConfig(emptyPath);
                        Check(savedEmpty.GetStr("control.strategy", "") == "temp2" &&
                              savedEmpty.GetNum("control.tempOnC", 0) == 74 && savedEmpty.GetNum("control.tempOffC", 0) == 65,
                              "two-state thresholds persist under their own keys");
                    }
                }
                finally { emptyCtl.StopSilent(); }
            }
            finally
            {
                if (ctl != null) ctl.StopSilent();
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        private static void TestSettingsFormConnectionLifecycle()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Controller ctl = null;
            try
            {
                string cfgPath = Path.Combine(dir, "config.json");
                File.WriteAllText(cfgPath, "{\"control\":{\"strategy\":\"temp2\"}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(cfgPath);
                CredentialStore store = new CredentialStore(Path.Combine(dir, "credentials.dat"));
                ctl = new Controller(cfg);
                using (SettingsForm form = new SettingsForm(cfg, ctl, store, new ConnectionTester(), UiCompactPalette.Light, 0))
                {
                    Check(form.ConnectionSummaryLabel.Text.Contains("尚未连接") && form.ChangeDeviceButton.Text == "连接设备",
                        "connection tab explains empty connection state");
                    Check(!form.TestConnectionButton.Enabled && !form.UnbindButton.Enabled,
                        "connection actions are disabled when no device is bound");

                    DeviceConnection connection = new DeviceConnection("192.0.2.10", "00112233445566778899aabbccddeeff", 8, "test.model");
                    store.Save(connection);
                    ctl.SetConnection(connection, false);
                    form.ShowTab(0);
                    Check(form.ConnectionSummaryLabel.Text.Contains("192.0.2.10") && form.ConnectionSummaryLabel.Text.Contains("test.model") && form.ConnectionSummaryLabel.Text.Contains("未验证") && form.ConnectionSummaryLabel.Text.Contains("离线"),
                        "connection tab shows address, model as unverified and online state");
                    Check(form.TestConnectionButton.Enabled && form.UnbindButton.Enabled && form.ChangeDeviceButton.Text == "更换设备",
                        "bound connection enables test, change and unbind actions");

                    DeviceConnection ephemeral = new DeviceConnection("192.0.2.20", "ffffffffffffffffffffffffffffffff", 9, "other.model");
                    store.Save(connection);
                    form.BindConnection(ephemeral, false);
                    Check(ctl.Connection == ephemeral && ctl.PersistConnection == false && store.Load().Address == "192.0.2.10",
                        "session-only binding keeps previous encrypted credentials untouched");
                    Check(form.ConnectionSummaryLabel.Text.Contains("仅本次运行（未保存）"),
                        "connection tab marks session-only binding");
                    Check(form.ConnectionStatusLabel.Text.Contains("仅本次运行有效"),
                        "connection status explains session-only binding");

                    DeviceConnection remembered = new DeviceConnection("192.0.2.30", "0123456789abcdef0123456789abcdef", 10, "saved.model");
                    form.BindConnection(remembered, true);
                    Check(ctl.Connection == remembered && ctl.PersistConnection && store.Load().Address == "192.0.2.30",
                        "remembered binding writes DPAPI credential and enables persistence");

                    form.DetachConnection();
                    Check(ctl.Connection == null && store.Load() == null, "detach removes runtime and encrypted connection");
                    Check(form.ConnectionSummaryLabel.Text.Contains("尚未连接") && !form.TestConnectionButton.Enabled && !form.UnbindButton.Enabled,
                        "detach refreshes connection tab state");
                }
            }
            finally
            {
                if (ctl != null) ctl.StopSilent();
                try { Directory.Delete(dir, true); } catch { }
            }
        }
        private static string FindRepoFile(string relative)
        {
            string dir = Environment.CurrentDirectory;
            for (int i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
            {
                string candidate = Path.Combine(dir, relative);
                if (File.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        private static void TestProgramUiExitCondition()
        {
            string program = FindRepoFile(Path.Combine("src", "Program.cs"));
            string watch = FindRepoFile(Path.Combine("src", "SessionWatch.cs"));
            if (program == null || watch == null) { Check(true, "source files not found from current directory"); return; }
            string programText = File.ReadAllText(program, Encoding.UTF8);
            Check(!programText.Contains("|| SessionWatch.SessionEnding"), "ui timer no longer exits on SessionEnding");
            Check(programText.Contains("if (_exitRequested)"), "ui timer exits only on explicit exit request");
            Check(programText.Contains("if (connection == null)") && !programText.Contains("connection == null && !hidden"),
                  "missing connection opens wizard even on hidden autostart");
            Check(!programText.Contains("SystemEvents.SessionEnding"), "program does not subscribe to the session-ending query phase");
            string watchText = File.ReadAllText(watch, Encoding.UTF8);
            int iFlag = watchText.IndexOf("SessionEnding = true;", StringComparison.Ordinal);
            int iSend = watchText.IndexOf("SendPowerOffFast(", StringComparison.Ordinal);
            int iExit = watchText.IndexOf("HardExit();", iSend, StringComparison.Ordinal);
            Check(iFlag >= 0 && iSend > iFlag && iExit > iSend, "power-off still runs before hard exit");
        }

        private static void TestSessionWatchUpdateEndpoint()
        {
            SessionWatch.UpdateEndpoint("10.0.0.9", "token-test-xyz", false);
            Type t = typeof(SessionWatch);
            FieldInfo ip = t.GetField("_ip", BindingFlags.Static | BindingFlags.NonPublic);
            FieldInfo token = t.GetField("_token", BindingFlags.Static | BindingFlags.NonPublic);
            FieldInfo enabled = t.GetField("_powerOffEnabled", BindingFlags.Static | BindingFlags.NonPublic);
            Check(ip != null && token != null && enabled != null, "session watch endpoint seams exist");
            Check((string)ip.GetValue(null) == "10.0.0.9", "session watch endpoint ip updated");
            Check((string)token.GetValue(null) == "token-test-xyz", "session watch endpoint token updated");
            Check((bool)enabled.GetValue(null) == false, "session watch power-off flag updated");
            SessionWatch.UpdateEndpoint("10.0.0.9", "token-test-xyz", false, 0, "zhimi.airp.mb5");
            FieldInfo model = t.GetField("_model", BindingFlags.Static | BindingFlags.NonPublic);
            Check(model != null && (string)model.GetValue(null) == "zhimi.airp.mb5", "session watch connection model updated");
            SessionWatch.UpdateEndpoint("", "", true);
        }

        private static void TestControllerReloadSyncsSessionWatch()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"device\":{\"ip\":\"192.0.2.99\",\"token\":\"ffffffffffffffffffffffffffffffff\"},\"lifecycle\":{\"powerOffAtShutdown\":true},\"control\":{\"strategy\":\"temp2\"}}", Encoding.UTF8);
                DeviceConnection connection = new DeviceConnection("10.1.2.3", "0123456789abcdef0123456789abcdef", 0, "");
                Controller ctl = new Controller(new AppConfig(path), connection, null);
                ctl.ReloadConfig();
                FieldInfo ipField = typeof(SessionWatch).GetField("_ip", BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo tokenField = typeof(SessionWatch).GetField("_token", BindingFlags.Static | BindingFlags.NonPublic);
                Check(ipField != null && (string)ipField.GetValue(null) == "10.1.2.3", "runtime connection is synced to session watch, not config device.ip");
                Check(tokenField != null && (string)tokenField.GetValue(null) == "0123456789abcdef0123456789abcdef", "runtime token is synced to session watch, not config device.token");
                Check(!File.ReadAllText(path, Encoding.UTF8).Contains("10.1.2.3"), "controller reload does not copy connection into config");
                ctl.StopSilent();
                DeviceConnection miotConnection = new DeviceConnection("10.1.2.3", "0123456789abcdef0123456789abcdef", 0, "zhimi.airp.mb5");
                Controller miotCtl = new Controller(new AppConfig(path), miotConnection, null);
                miotCtl.ReloadConfig();
                FieldInfo modelField = typeof(SessionWatch).GetField("_model", BindingFlags.Static | BindingFlags.NonPublic);
                Check(modelField != null && (string)modelField.GetValue(null) == "zhimi.airp.mb5", "controller reload syncs MIoT model to session watch");
                miotCtl.StopSilent();
                SessionWatch.UpdateEndpoint("", "", true);
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static void TestDryRunDefaultsToAutoControl()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\"}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                Controller ctl = new Controller(cfg);
                try
                {
                    Check(!ctl.DryRun && !ctl.GetSnapshot().DryRun, "config without control.dryRun auto-controls after connecting");
                }
                finally { ctl.StopSilent(); }

                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":true}}", Encoding.UTF8);
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(2));
                AppConfig shadowCfg = new AppConfig(path);
                Controller shadow = new Controller(shadowCfg);
                try
                {
                    Check(shadow.DryRun, "explicit control.dryRun=true still selects shadow mode");
                    File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\"}}", Encoding.UTF8);
                    File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(4));
                    string error;
                    bool reloaded = shadowCfg.ReloadIfChanged(out error);
                    shadow.ReloadConfig();
                    Check(reloaded && error == null && !shadow.DryRun, "reloading a config without control.dryRun restores auto control");
                }
                finally { shadow.StopSilent(); }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static void TestMiIoErrorResponseAdvancesStamp()
        {
            using (FakeDevice device = new FakeDevice("error", 180))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                try
                {
                    Check(client.Connect(), "error-response handshake");
                    long before = client.DeviceTimestamp;
                    bool failed = false;
                    try { client.SetPower(true); } catch (IOException) { failed = true; }
                    Check(failed, "device error response surfaces as IOException");
                    Check(client.DeviceTimestamp > before, "error response advances device timestamp");
                }
                finally { client.Close(); }
            }
        }

        private static void TestPowerOffFastValidatesAck()
        {
            string logPath = TempFile("session-hook.log");
            string dir = Path.GetDirectoryName(logPath);
            try
            {
                using (FakeDevice device = new FakeDevice("garbage", 180))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeDevice.TokenHex, true, logPath, device.Port, FakeDevice.DeviceId);
                }
                string log = File.ReadAllText(logPath);
                Check(log.Contains("power-off failed"), "garbage replies never count as power-off success");
                Check(!log.Contains("power-off ok"), "garbage replies do not log ok");

                string log2 = Path.Combine(dir, "session-hook2.log");
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeDevice.TokenHex, true, log2, device.Port, FakeDevice.DeviceId);
                }
                string logOk = File.ReadAllText(log2);
                Check(logOk.Contains("power-off ok"), "valid ack logs power-off ok");
                Check(!logOk.Contains("power-off failed"), "valid ack does not log failure");
                Check(!logOk.Contains(FakeDevice.TokenHex) && !logOk.Contains("did=") && !logOk.Contains("127.0.0.1"), "power-off log omits token, device id and address");

                string log3 = Path.Combine(dir, "session-hook3.log");
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeDevice.TokenHex, true, log3, device.Port, 0x11111111L);
                }
                string logWrongDid = File.ReadAllText(log3);
                Check(logWrongDid.Contains("power-off failed") && !logWrongDid.Contains("power-off ok"), "power-off handshake rejects a device id that does not match the bound device");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        private static void TestMiotPowerOffFast()
        {
            string logPath = TempFile("session-hook.log");
            string dir = Path.GetDirectoryName(logPath);
            try
            {
                using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeMiotDevice.TokenHex, true, logPath, device.Port, FakeMiotDevice.DeviceId, "zhimi.airp.mb5");
                    string log = File.ReadAllText(logPath);
                    Check(log.Contains("power-off ok"), "MIoT power-off ack logs ok");
                    Check(device.LastMethod == "set_properties", "MIoT power-off uses set_properties");
                    Check(Convert.ToBoolean(device.GetValue(2, 1)) == false, "MIoT power-off writes power false");
                    Check(!log.Contains(FakeMiotDevice.TokenHex) && !log.Contains("127.0.0.1"), "MIoT power-off log omits token and address");
                }
                string log2 = Path.Combine(dir, "session-hook2.log");
                using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeMiotDevice.TokenHex, true, log2, device.Port, 0x11111111L, "zhimi.airp.mb5");
                    string logWrong = File.Exists(log2) ? File.ReadAllText(log2) : "";
                    Check(!logWrong.Contains("power-off ok") && logWrong.Contains("power-off failed"), "MIoT power-off rejects a different device id");
                    Check(Convert.ToBoolean(device.GetValue(2, 1)) == true, "rejected MIoT power-off sends no write");
                }
                string log3 = Path.Combine(dir, "session-hook3.log");
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeDevice.TokenHex, true, log3, device.Port, FakeDevice.DeviceId, "");
                    Check(File.ReadAllText(log3).Contains("power-off ok"), "legacy power-off still works with empty model");
                }
                string log4 = Path.Combine(dir, "session-hook4.log");
                using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
                {
                    device.OmitResult = true;
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeMiotDevice.TokenHex, true, log4, device.Port, FakeMiotDevice.DeviceId, "zhimi.airp.mb5");
                    string logNoAck = File.Exists(log4) ? File.ReadAllText(log4) : "";
                    Check(logNoAck.Contains("power-off failed") && !logNoAck.Contains("power-off ok"), "MIoT power-off without result ack is rejected");
                    Check(Convert.ToBoolean(device.GetValue(2, 1)) == true, "rejected MIoT power-off leaves device value unchanged");
                }
                string log5 = Path.Combine(dir, "session-hook5.log");
                using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb4a"))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeMiotDevice.TokenHex, true, log5, device.Port, FakeMiotDevice.DeviceId, "zhimi.airp.mb4a");
                    string logMb4 = File.Exists(log5) ? File.ReadAllText(log5) : "";
                    Check(logMb4.Contains("skipped") && !logMb4.Contains("power-off ok"), "unsupported 3C model skips power-off");
                    Check(device.FirstMethod == null && Convert.ToBoolean(device.GetValue(2, 1)) == true, "unsupported 3C model receives no packet");
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
        private static void TestRediscoverSkippedWithoutKnownDeviceId()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\"},\"device\":{\"ip\":\"127.0.0.1\",\"token\":\"0123456789abcdef0123456789abcdef\"}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                DeviceConnection connection = new DeviceConnection("127.0.0.1", "0123456789abcdef0123456789abcdef", 0, "");
                Controller ctl = new Controller(cfg, connection, null);
                FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo offlineField = typeof(Controller).GetField("_offlineSince", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo lastDiscoverField = typeof(Controller).GetField("_lastDiscoverAt", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo startedField = typeof(Controller).GetField("_startedAt", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo rediscover = typeof(Controller).GetMethod("TryRediscover", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(devField != null && offlineField != null && lastDiscoverField != null && startedField != null && rediscover != null, "rediscover seams exist");
                devField.SetValue(ctl, new MiIoClient("127.0.0.1", "0123456789abcdef0123456789abcdef", 100));
                offlineField.SetValue(ctl, PolicyEngine.MonotonicSec() - 1000);
                startedField.SetValue(ctl, PolicyEngine.MonotonicSec() - 1000);
                lastDiscoverField.SetValue(ctl, double.NegativeInfinity);
                Stopwatch sw = Stopwatch.StartNew();
                rediscover.Invoke(ctl, new object[] { PolicyEngine.MonotonicSec() });
                sw.Stop();
                Check(sw.ElapsedMilliseconds < 200, "broadcast discovery skipped while device id is unknown");
                Check(cfg.GetStr("device.ip", "") == "127.0.0.1", "unknown device id does not rewrite configured ip");
                ctl.StopSilent();
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }












        private static void TestWizardFailureFocusAndCopy()
        {
            using (ConnectionWizardForm form = new ConnectionWizardForm(new ConnectionTester(), null, UiCompactPalette.Light,
                delegate(int timeoutMs) { return new List<DiscoveryCandidate>(); }))
            {
                form.Show();
                Application.DoEvents();
                form.SwitchToManualMode();
                Check(WaitUntilManualIdle(form), "manual mode becomes idle before failure focus checks");
                form.TokenBox.Text = "00112233445566778899aabbccddeeff";
                MethodInfo finish = typeof(ConnectionWizardForm).GetMethod("FinishTest", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(finish != null, "wizard finish seam exists");

                form.ActiveControl = form.AddressBox;
                form.TokenBox.SelectionStart = 0;
                form.TokenBox.SelectionLength = 0;
                finish.Invoke(form, new object[] { ConnectionTestResult.Fail(ConnectionTestFailureKind.Timeout, "读取超时，请检查网络。") });
                Application.DoEvents();
                Check(form.ActiveControl != form.TokenBox, "timeout keeps focus away from the token field");
                Check(form.TokenBox.SelectionLength == 0, "timeout does not select the token text");

                form.ActiveControl = form.AddressBox;
                finish.Invoke(form, new object[] { ConnectionTestResult.Fail(ConnectionTestFailureKind.TokenRejected, "设备拒绝了令牌。") });
                Application.DoEvents();
                Check(form.ActiveControl == form.TokenBox, "token rejection focuses the token field");
                Check(form.TokenBox.SelectionLength == form.TokenBox.TextLength, "token rejection selects the token text");
            }
        }

        private static void TestUserFacingCopyFixes()
        {
            string appFormsFile = FindRepoFile(Path.Combine("src", "AppForms.cs"));
            string compactFile = FindRepoFile(Path.Combine("src", "CompactUi.cs"));
            Check(appFormsFile != null && compactFile != null, "copy source files found");
            string appFormsText = File.ReadAllText(appFormsFile, Encoding.UTF8);
            string compactText = File.ReadAllText(compactFile, Encoding.UTF8);
            Check(!appFormsText.Contains("点关闭或最小化") && appFormsText.Contains("点窗口外") && appFormsText.Contains("Esc"),
                "tray hide hint describes the real ways to hide the window");
            Check(!compactText.Contains("运行时不抢焦点") && compactText.Contains("游戏时小窗不切回桌面"),
                "no-focus switch uses plain-language wording");

            using (UiCompactForm form = new UiCompactForm())
            {
                Check(form.NoFocusSwitch.AccessibleName == "游戏时小窗不切回桌面",
                    "no-focus switch accessible name uses the plain wording");
            }
        }


        private static void TestSnapshotExposesMonotonicStatusAge()
        {
            string path = TempFile("config.json");
            double fake = 5000.0;
            PolicyEngine.MonotonicSecOverride = delegate { return fake; };
            try
            {
                File.WriteAllText(path, "{}", Encoding.UTF8);
                Controller ctl = new Controller(new AppConfig(path));
                FieldInfo monoField = typeof(Controller).GetField("_lastStatusMono", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(monoField != null, "monotonic status age seam exists");
                monoField.SetValue(ctl, 4900.0);
                Check(Math.Abs(ctl.GetSnapshot().StatusAgeSeconds - 100.0) < 0.01,
                    "snapshot exposes status age from the monotonic clock");
                monoField.SetValue(ctl, double.NegativeInfinity);
                Check(ctl.GetSnapshot().StatusAgeSeconds == -1, "invalidated status reports no age");
            }
            finally
            {
                PolicyEngine.MonotonicSecOverride = null;
                try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { }
            }
        }

        private static void TestThemeSwitchReappliesToneColors()
        {
            DateTime now = new DateTime(2026, 12, 30, 12, 0, 0);
            ControllerSnapshot s = new ControllerSnapshot();
            s.Online = true; s.State = PurifierState.Cool; s.SlowTemp = 62.0;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on"; s.LastStatus["mode"] = "auto"; s.LastStatus["favorite_level"] = 6;
            s.StatusAgeSeconds = 0;
            UiCompactState st = UiCompactState.Build(s, now);
            using (UiCompactForm form = new UiCompactForm())
            {
                form.SetThemeOverride(true);
                form.UpdateState(st);
                Color lightPill = form.StatusButton.PillFill;
                form.SetThemeOverride(false);
                Color darkPill = form.StatusButton.PillFill;
                Check(lightPill.ToArgb() != darkPill.ToArgb(),
                    "theme switch re-applies tone colors without a state change");
            }
        }

        private static void TestRunningGamesUpdateIsStable()
        {
            using (UiCompactForm form = new UiCompactForm())
            {
                form.ShowGameListView();
                form.UpdateRunningGames(new string[] { "cs2.exe" });
                FieldInfo gamesField = typeof(UiCompactForm).GetField("_runningGames", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(gamesField != null, "running games seam exists");
                IList<string> games = (IList<string>)gamesField.GetValue(form);
                form.UpdateRunningGames(new string[] { "CS2.exe" });
                Check(games.Count == 1 && games[0] == "cs2.exe",
                    "unchanged running games keep the cached list without rebuilding");
                form.UpdateRunningGames(new string[] { "cs2.exe", "valorant.exe" });
                Check(games.Count == 2 && games[1] == "valorant.exe", "changed running games replace the cached list");
            }
        }

        private static void TestConfigTryCommitIsTransactional()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"a\":1,\"keep\":\"yes\"}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                string error;
                bool ok = cfg.TryCommit(delegate(AppConfig c)
                {
                    c.Set("a", 2);
                    c.Set("b", "x");
                }, out error);
                Check(ok && error == null && cfg.GetInt("a", 0) == 2 && cfg.GetStr("b", "") == "x",
                    "transactional commit applies and saves changes");
                AppConfig reread = new AppConfig(path);
                Check(reread.GetInt("a", 0) == 2 && reread.GetStr("b", "") == "x", "transactional commit writes to disk");
                bool failed = cfg.TryCommit(delegate(AppConfig c)
                {
                    c.Set("a", 99);
                    throw new InvalidOperationException("boom");
                }, out error);
                Check(!failed && !string.IsNullOrEmpty(error), "transactional commit reports a failed update");
                Check(cfg.GetInt("a", 0) == 2 && new AppConfig(path).GetInt("a", 0) == 2,
                    "failed transactional commit leaves memory and disk unchanged");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestLogKeepDaysAppliesOnReload()
        {
            string path = TempFile("config.json");
            FieldInfo keep = typeof(AppLog).GetField("_keepDays", BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                Check(keep != null, "log keepDays seam exists");
                int before = (int)keep.GetValue(null);
                try
                {
                    File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\"},\"logging\":{\"keepDays\":30}}", Encoding.UTF8);
                    Controller ctl = new Controller(new AppConfig(path));
                    ctl.ReloadConfig();
                    Check((int)keep.GetValue(null) == 30, "logging.keepDays change applies immediately on reload");
                    ctl.StopSilent();
                }
                finally { keep.SetValue(null, before); }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestSettingsStatusResetsAfterEdit()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Controller ctl = null;
            try
            {
                string cfgPath = Path.Combine(dir, "config.json");
                File.WriteAllText(cfgPath,
                    "{\"control\":{\"strategy\":\"temp2\",\"tempOnC\":68,\"tempOffC\":64}," +
                    "\"lifecycle\":{\"powerOffAtShutdown\":true,\"retryIntervalSec\":30},\"logging\":{\"keepDays\":14}}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(cfgPath);
                ctl = new Controller(cfg);
                CredentialStore store = new CredentialStore(Path.Combine(dir, "credentials.dat"));
                using (SettingsForm form = new SettingsForm(cfg, ctl, store, new ConnectionTester(), UiCompactPalette.Light, 1))
                {
                    Check(form.SaveAdvancedSettings() && form.AdvancedStatusLabel.Text.Contains("已保存"), "save shows success status");
                    form.RetryIntervalBox.Value = 44m;
                    Check(!form.AdvancedStatusLabel.Text.Contains("已保存") && form.AdvancedStatusLabel.Text.Contains("未保存"),
                        "editing after save clears the stale success hint");
                }
            }
            finally
            {
                if (ctl != null) ctl.StopSilent();
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        private static void TestMainWindowAccessibilitySummary()
        {
            DateTime now = new DateTime(2026, 12, 30, 12, 0, 0);
            ControllerSnapshot s = new ControllerSnapshot();
            s.Online = true; s.State = PurifierState.Cool; s.SlowTemp = 62.0;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on"; s.LastStatus["mode"] = "favorite"; s.LastStatus["favorite_level"] = 6;
            s.StatusAgeSeconds = 0;
            UiCompactState st = UiCompactState.Build(s, now);
            using (UiCompactForm form = new UiCompactForm())
            {
                form.UpdateState(st);
                string desc = form.AccessibleDescription ?? "";
                Check(desc.Contains("62°"), "form accessible description includes the CPU temperature");
                Check(desc.Contains("6 档"), "form accessible description includes the current level");
                Check(desc.Contains("最爱模式"), "form accessible description includes the current mode");
                Check(form.FavoriteButton.AccessibleDescription != null && form.FavoriteButton.AccessibleDescription.Contains("已选中"),
                    "selected mode button exposes its selected state");
                Check(form.SleepButton.AccessibleDescription != null && !form.SleepButton.AccessibleDescription.Contains("已选中"),
                    "unselected mode button does not claim selection");
                Check(form.LevelSlider.AccessibleName != null && form.LevelSlider.AccessibleName.Contains("6 档"),
                    "level slider accessible name reports the current level");
            }
        }

        private static void TestConfirmAndDetailsAccessibility()
        {
            using (UiConfirmDialog dlg = new UiConfirmDialog("解除绑定确认", "解除绑定会删除本机保存的设备地址和令牌。", false, true))
            {
                string desc = dlg.AccessibilityObject.Description ?? "";
                Check(desc.Contains("解除绑定会删除本机保存的设备地址和令牌"), "confirm dialog exposes its message to assistive technology");
            }
            UiMainView v = new UiMainView();
            v.StrategyText = "两态温控"; v.OnlineText = "在线"; v.CpuTempText = "62.4"; v.CpuLoadText = "27"; v.GearText = "6 档";
            using (UiDetailsDialog details = new UiDetailsDialog(v))
            {
                string desc = details.AccessibilityObject.Description ?? "";
                Check(desc.Contains("两态温控") && desc.Contains("62.4") && desc.Contains("6 档"),
                    "details dialog exposes its snapshot content to assistive technology");
            }
        }

        private static void TestGameSubviewsKeepStateOnDismissAndEscape()
        {
            using (UiCompactForm form = new UiCompactForm())
            {
                MethodInfo keyDown = typeof(UiCompactForm).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(keyDown != null, "compact form key handler seam exists");
                form.ShowGameListView();
                form.ShowAddGameView();
                form.ProcessBox.Text = "note.exe";
                form.DisplayBox.Text = "Note";
                form.ShowPickProcessView();
                Check(form.View == UiCompactView.PickProcess, "picker opened from the add view");

                keyDown.Invoke(form, new object[] { new KeyEventArgs(Keys.Escape) });
                Check(form.View == UiCompactView.AddGame && form.ProcessBox.Text == "note.exe" && form.DisplayBox.Text == "Note",
                    "escape returns from the picker to the add form without losing input");

                form.Dismiss();
                Check(form.View == UiCompactView.AddGame && form.ProcessBox.Text == "note.exe" && form.DisplayBox.Text == "Note",
                    "dismissing a subview keeps the view and the typed input");

                keyDown.Invoke(form, new object[] { new KeyEventArgs(Keys.Escape) });
                Check(form.View == UiCompactView.GameList, "escape returns from the add form to the game list");
                keyDown.Invoke(form, new object[] { new KeyEventArgs(Keys.Escape) });
                Check(form.View == UiCompactView.Control, "escape returns from the game list to the control view");

                form.ShowGameListView();
                form.ShowAddGameView();
                form.ProcessBox.Text = "keep.exe";
                form.Dismiss();
                Check(form.View == UiCompactView.AddGame && form.ProcessBox.Text == "keep.exe",
                    "subview stays intact after dismiss");
            }
        }

        private static void TestShowMainKeepsGameSubview()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                Controller ctl = new Controller(cfg);
                AppUi ui = new AppUi(ctl, cfg, Path.GetDirectoryName(path), "test", null);
                try
                {
                    ui.ShowMain();
                    FieldInfo formField = typeof(AppUi).GetField("_form", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(formField != null, "app ui form seam exists");
                    UiCompactForm form = (UiCompactForm)formField.GetValue(ui);
                    form.ShowGameListView();
                    form.ShowAddGameView();
                    form.ProcessBox.Text = "x.exe";
                    form.Dismiss();
                    ui.ShowMain();
                    Check(form.View == UiCompactView.AddGame && form.ProcessBox.Text == "x.exe",
                        "show main keeps a preserved game subview instead of resetting to control");
                }
                finally { ui.Dispose(); ctl.StopSilent(); }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestCurveChartKeyboardSelectsPoints()
        {
            using (TempCurveChart chart = new TempCurveChart(UiCompactPalette.Light))
            {
                chart.SetPoints(TempCurve.CreateDefaults());
                MethodInfo key = typeof(Control).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(key != null, "curve keyboard seam exists");
                Check(chart.SelectedIndex == 0, "curve chart starts on the first point");
                key.Invoke(chart, new object[] { new KeyEventArgs(Keys.PageDown) });
                Check(chart.SelectedIndex == 1, "PageDown selects the next curve point");
                key.Invoke(chart, new object[] { new KeyEventArgs(Keys.Right) });
                Check(chart.Points[1].Level == 3, "arrow keys move the newly selected curve point");
                Check(chart.AccessibleDescription != null && chart.AccessibleDescription.Contains("第 2 点") && chart.AccessibleDescription.Contains("60"),
                    "curve accessibility follows the selected point");
                key.Invoke(chart, new object[] { new KeyEventArgs(Keys.PageUp) });
                Check(chart.SelectedIndex == 0, "PageUp selects the previous curve point");
                key.Invoke(chart, new object[] { new KeyEventArgs(Keys.PageUp) });
                Check(chart.SelectedIndex == 0, "selection clamps at the first point");
                for (int i = 0; i < 5; i++) key.Invoke(chart, new object[] { new KeyEventArgs(Keys.PageDown) });
                Check(chart.SelectedIndex == 3, "selection clamps at the last point");
            }
        }

        private static void TestCompactFormSkipsUnchangedState()
        {
            DateTime now = new DateTime(2026, 12, 30, 12, 0, 0);
            ControllerSnapshot s = new ControllerSnapshot();
            s.Online = true; s.State = PurifierState.Cool; s.SlowTemp = 63.4;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on"; s.LastStatus["mode"] = "auto"; s.LastStatus["favorite_level"] = 9;
            s.StatusAgeSeconds = 0;
            using (UiCompactForm form = new UiCompactForm())
            {
                FieldInfo stateField = typeof(UiCompactForm).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(stateField != null, "compact form state seam exists");
                form.UpdateState(s, now);
                object applied = stateField.GetValue(form);
                Check(applied != null, "compact form stores the first state");
                form.UpdateState(s, now);
                Check(object.ReferenceEquals(stateField.GetValue(form), applied), "unchanged snapshot state is not re-applied");
                s.SlowTemp = 70.0;
                form.UpdateState(s, now);
                Check(!object.ReferenceEquals(stateField.GetValue(form), applied), "changed snapshot state is re-applied");
            }
        }

        private static void TestThemeLookupsAreCached()
        {
            FieldInfo paletteCache = typeof(UiCompactPalette).GetField("_appsLightThemeCache", BindingFlags.Static | BindingFlags.NonPublic);
            Check(paletteCache != null, "palette theme cache seam exists");
            UiCompactPalette.InvalidateThemeCache();
            bool actual = UiCompactPalette.ReadAppsLightTheme();
            paletteCache.SetValue(null, actual ? 0 : 1);
            Check(UiCompactPalette.ReadAppsLightTheme() == !actual, "app theme lookup is served from the cache");
            UiCompactPalette.InvalidateThemeCache();
            Check(UiCompactPalette.ReadAppsLightTheme() == actual, "invalidating the theme cache re-reads the system setting");

            FieldInfo trayCache = typeof(UiTrayIconRenderer).GetField("_lightTaskbarCache", BindingFlags.Static | BindingFlags.NonPublic);
            Check(trayCache != null, "tray theme cache seam exists");
            UiTrayIconRenderer.InvalidateThemeCache();
            bool taskbar = UiTrayIconRenderer.IsLightTaskbar();
            trayCache.SetValue(null, taskbar ? 0 : 1);
            Check(UiTrayIconRenderer.IsLightTaskbar() == !taskbar, "taskbar theme lookup is served from the cache");
            UiTrayIconRenderer.InvalidateThemeCache();
            Check(UiTrayIconRenderer.IsLightTaskbar() == taskbar, "invalidating the taskbar cache re-reads the system setting");
        }

        private static void TestFontFamiliesEnumeratedOnce()
        {
            string uiKitFile = FindRepoFile(Path.Combine("src", "UiKit.cs"));
            if (uiKitFile != null)
            {
                string text = File.ReadAllText(uiKitFile, Encoding.UTF8);
                int count = Regex.Matches(text, "new InstalledFontCollection\\(\\)").Count;
                Check(count == 1, "installed fonts are enumerated only once");
            }
            Check(!string.IsNullOrEmpty(UiTheme.Font(10f, FontStyle.Regular).FontFamily.Name), "theme fonts still resolve after single enumeration");
        }

        private static bool IsRegionDisposed(Region region)
        {
            using (Bitmap bmp = new Bitmap(4, 4))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                try { region.GetBounds(g); return false; }
                catch (ArgumentException) { return true; }
                catch (ObjectDisposedException) { return true; }
            }
        }

        private static void TestFormDisposeReleasesRegion()
        {
            UiCompactForm form = new UiCompactForm();
            Region r1 = new Region(new Rectangle(0, 0, 10, 10));
            form.Region = r1;
            form.Dispose();
            Check(IsRegionDisposed(r1), "compact form dispose releases its Region");

            UiCompactTrayMenuForm menu = new UiCompactTrayMenuForm();
            Region r2 = new Region(new Rectangle(0, 0, 10, 10));
            menu.Region = r2;
            menu.Dispose();
            Check(IsRegionDisposed(r2), "tray menu dispose releases its Region");

            UiDetailsDialog details = new UiDetailsDialog(new UiMainView());
            Region r3 = new Region(new Rectangle(0, 0, 10, 10));
            details.Region = r3;
            details.Dispose();
            Check(IsRegionDisposed(r3), "details dialog dispose releases its Region");
        }

        private static void TestCompactStateStructuredFields()
        {
            DateTime now = new DateTime(2026, 12, 30, 12, 0, 0);
            ControllerSnapshot s = new ControllerSnapshot();
            s.Online = true;
            s.State = PurifierState.Cool;
            s.SlowTemp = 63.4;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on";
            s.LastStatus["mode"] = "auto";
            s.LastStatus["favorite_level"] = 9;
            s.LastStatus["aqi"] = 18;
            s.LastStatus["temp_dec"] = "246";
            s.LastStatus["humidity"] = "45";
            s.LastStatus["filter1_life"] = 82;
            s.LastStatus["f1_hour"] = 3500;
            s.StatusAgeSeconds = 0;
            UiCompactState st = UiCompactState.Build(s, now);
            Check(st.Tone == UiCompactTone.Accent && !st.Paused && !st.Boosting && !st.GameLocked,
                "healthy auto state exposes structured accent tone flags");
            Check(st.Pm25Value == "18 优" && st.RoomValue == "24.6°C" && st.HumidityValue == "45%" &&
                  st.FilterValue == "82%" && st.FilterDays == 119,
                "structured metric values are exposed without parsing display text");

            s.IsPaused = true; s.HoldUntil = now.AddMinutes(25);
            st = UiCompactState.Build(s, now);
            Check(st.Paused && st.RemainMinutes == 25 && st.Tone == UiCompactTone.Accent, "paused state exposes structured remain minutes");

            s.IsPaused = false; s.HoldUntil = DateTime.MinValue;
            s.IsBoosting = true; s.BoostUntil = now.AddMinutes(10);
            st = UiCompactState.Build(s, now);
            Check(st.Boosting && st.RemainMinutes == 10 && st.Tone == UiCompactTone.Warning, "boosting state exposes warning tone and remain minutes");

            using (UiCompactForm form = new UiCompactForm())
            {
                form.UpdateState(st);
                MethodInfo capsule = typeof(UiCompactForm).GetMethod("CapsuleText", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo tone = typeof(UiCompactForm).GetField("_toneSolid", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(capsule != null && tone != null, "compact form tone and capsule seams exist");
                string capsuleBefore = (string)capsule.Invoke(form, null);
                Color toneBefore = (Color)tone.GetValue(form);
                st.ControlText = "自动温控中";
                st.ControlDetail = "改写的文案";
                form.UpdateState(st);
                Check((string)capsule.Invoke(form, null) == "强风 · 10分" && capsuleBefore == "强风 · 10分", "capsule text no longer depends on display copy");
                Check(toneBefore.ToArgb() == ((Color)tone.GetValue(form)).ToArgb(), "tone no longer depends on display copy");
            }

            s.IsBoosting = false; s.BoostUntil = DateTime.MinValue;
            s.GameActive = true; s.GameName = "Test Game";
            st = UiCompactState.Build(s, now);
            Check(st.GameLocked && st.Tone == UiCompactTone.GameLock, "game lock exposes structured game-lock tone");

            s.GameActive = false; s.GameName = null;
            s.Online = false;
            st = UiCompactState.Build(s, now);
            Check(st.Tone == UiCompactTone.Error, "offline state exposes structured error tone");
        }

        private static void TestGameDetectorScanDoesNotBlockSnapshot()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{}", Encoding.UTF8);
                AppConfig gdCfg = new AppConfig(path);
                List<GameRule> gdRules = new List<GameRule>();
                gdRules.Add(GameRuleCodec.CreateRule("nonexistent-game-xyz.exe", "", true, 6));
                string gdError;
                GameRuleCodec.SaveTransactional(gdCfg, gdRules, true, out gdError);
                GameDetector gd = new GameDetector();
                gd.Configure(gdCfg);
                ManualResetEventSlim inScan = new ManualResetEventSlim(false);
                ManualResetEventSlim release = new ManualResetEventSlim(false);
                GameDetector.ProcessScanHook = delegate { inScan.Set(); release.Wait(3000); };
                try
                {
                    Thread scanner = new Thread(delegate() { gd.Check(); });
                    scanner.IsBackground = true;
                    scanner.Start();
                    Check(inScan.Wait(3000), "game detector entered the process scan");
                    Stopwatch waitSw = Stopwatch.StartNew();
                    string[] running = gd.RunningProcesses;
                    waitSw.Stop();
                    Check(waitSw.ElapsedMilliseconds < 1000, "RunningProcesses does not wait for an in-progress process scan");
                    Check(running != null, "RunningProcesses returns a snapshot while scanning");
                    release.Set();
                    Check(scanner.Join(3000), "game detector scan finishes");
                }
                finally { GameDetector.ProcessScanHook = null; release.Set(); }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestSensorProbeBackoff()
        {
            Check(Sensors.CpuProbeBackoffSeconds(false) >= 300 && Sensors.CpuProbeBackoffSeconds(false) <= 600,
                "missing thermal counters back off five to ten minutes");
            Check(Sensors.CpuProbeBackoffSeconds(true) <= 60, "existing thermal counters keep a short retry delay");
            double successDelay = Sensors.NextSmiProbeAt(1000, true) - 1000;
            double failDelay = Sensors.NextSmiProbeAt(1000, false) - 1000;
            Check(successDelay >= 30 && successDelay <= 60, "successful nvidia-smi fallback probes back off 30-60 seconds");
            Check(failDelay >= 30 && failDelay <= 60, "failed nvidia-smi fallback probes back off 30-60 seconds");
            string sensorsFile = FindRepoFile(Path.Combine("src", "Sensors.cs"));
            if (sensorsFile != null)
            {
                string text = File.ReadAllText(sensorsFile, Encoding.UTF8);
                Check(!text.Contains("_smiBackoffAt = 0;"), "nvidia-smi success no longer resets the probe backoff to zero");
            }
        }

        private static void TestAppLogRedactionCoversRedirectedPaths()
        {
            string user = Environment.UserName;
            string redirected = "D:\\Profiles\\" + user + "\\PurifierControlOpen\\config.json";
            string unc = "\\\\fileserver\\users\\" + user + "\\share\\log.txt";
            string r1 = AppLog.Redact("failed " + redirected);
            Check(!r1.Contains(user), "redirected profile path hides the user name");
            string r2 = AppLog.Redact("failed " + unc);
            Check(!r2.Contains(user), "UNC path hides the user name");
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string r3 = AppLog.Redact("failed " + profile + "\\x.txt");
            Check(profile.Length == 0 || r3.Contains("%USERPROFILE%"), "profile directory is replaced with placeholder");
        }

        private static void TestConfigSaveErrorOmitsFullPath()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"keep\":\"yes\"}", Encoding.UTF8);
                AppConfig cfg;
                using (FileStream hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    cfg = new AppConfig(path);
                }
                string message = null;
                try { cfg.Save(); } catch (InvalidOperationException ex) { message = ex.Message; }
                Check(message != null && !message.Contains("config.json") && !message.Contains(Path.GetDirectoryName(path)),
                    "save refusal message does not embed the full config path");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestAbandonedMutexIsTreatedAsOwned()
        {
            using (Mutex m = new Mutex(false, "Local\\PurifierControlOpen_TestAbandon_" + Guid.NewGuid().ToString("N")))
            {
                Thread owner = new Thread(delegate() { m.WaitOne(); });
                owner.Start();
                owner.Join();
                bool owned = Program.AcquireSingleInstanceMutex(m);
                Check(owned, "abandoned mutex counts as acquired instead of a second instance");
                if (owned) Program.ReleaseMutexQuietly(m);
            }
        }

        private static void TestReleaseMutexAllowsNewOwner()
        {
            using (Mutex m = new Mutex(false, "Local\\PurifierControlOpen_TestRelease_" + Guid.NewGuid().ToString("N")))
            {
                Check(Program.AcquireSingleInstanceMutex(m), "first instance acquires the mutex");
                int before = 0;
                Thread blocked = new Thread(delegate() { before = m.WaitOne(0, false) ? 1 : 0; if (before == 1) m.ReleaseMutex(); });
                blocked.Start(); blocked.Join();
                Check(before == 0, "second instance is blocked while the first owns the mutex");
                Program.ReleaseMutexQuietly(m);
                int after = 0;
                Thread next = new Thread(delegate() { after = m.WaitOne(0, false) ? 1 : 0; if (after == 1) m.ReleaseMutex(); });
                next.Start(); next.Join();
                Check(after == 1, "released mutex can be acquired by a new instance");
            }
        }

        private static void TestControllerUsesMonotonicDeadlines()
        {
            Type t = typeof(Controller);
            string[] fields = { "_lastApplyAt", "_lastConnectAttempt", "_lastDiscoverAt", "_lastOfflineLogAt", "_lastNoTempWarnAt", "_lastTsRefresh", "_startedAt", "_offlineSince", "_lastDebugStatusAt", "_lastShadowLogAt", "_manualConfirmSince", "_lastManualAttemptAt", "_lastManualErrorAt", "HoldUntil", "BoostUntil", "ManualSuppressUntil" };
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo f = t.GetField(fields[i], BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Check(f != null && f.FieldType == typeof(double), fields[i] + " is a monotonic double deadline");
            }
            FieldInfo gc = typeof(PolicyEngine).GetField("GameCooldownUntil", BindingFlags.Instance | BindingFlags.Public);
            Check(gc != null && gc.FieldType == typeof(double), "policy game cooldown uses monotonic seconds");
            FieldInfo last = typeof(PolicyEngine).GetField("LastDecisionAt", BindingFlags.Instance | BindingFlags.Public);
            Check(last != null && last.FieldType == typeof(double), "policy decision interval uses monotonic seconds");
        }

        private static void TestMonotonicDeadlinesFollowInjectedClock()
        {
            string path = TempFile("config.json");
            double fake = 5000.0;
            PolicyEngine.MonotonicSecOverride = delegate { return fake; };
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"sampleIntervalSec\":1,\"gameCooldownSec\":10}}", Encoding.UTF8);
                Controller ctl = new Controller(new AppConfig(path));
                MethodInfo apply = typeof(Controller).GetMethod("ApplyQueuedCommands", BindingFlags.Instance | BindingFlags.NonPublic);
                ctl.PauseMinutes(10);
                apply.Invoke(ctl, null);
                Check(ctl.GetSnapshot().IsPaused, "pause starts on the injected monotonic clock");
                fake += 601;
                Check(!ctl.GetSnapshot().IsPaused, "pause expiry follows the monotonic clock, not the wall clock");
                ctl.BoostMinutes(5);
                apply.Invoke(ctl, null);
                Check(ctl.GetSnapshot().IsBoosting, "boost starts on the injected monotonic clock");
                fake += 301;
                Check(!ctl.GetSnapshot().IsBoosting, "boost expiry follows the monotonic clock");

                PolicyEngine policy = new PolicyEngine();
                AppConfig cfg = new AppConfig(path);
                policy.DecideTwoState(cfg, 70, 70, 20, 10, "cs2.exe");
                Check(policy.GameCooldownUntil > fake && policy.GameCooldownUntil <= fake + 10.001, "game cooldown is a monotonic deadline");
                fake += 11;
                Check(!(fake < policy.GameCooldownUntil), "game cooldown is expired on the monotonic clock");
            }
            finally
            {
                PolicyEngine.MonotonicSecOverride = null;
                try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { }
            }
        }

        private static void TestConfigNumericValueValidation()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path,
                    "{\"n\":{\"nan\":\"NaN\",\"inf\":\"Infinity\",\"ninf\":\"-Infinity\",\"ok\":12.5,\"huge\":1e30,\"tiny\":\"-1e30\"}}",
                    Encoding.UTF8);
                AppConfig cfg = new AppConfig(path);
                Check(cfg.GetNum("n.nan", 7) == 7, "NaN config number falls back to default");
                Check(cfg.GetNum("n.inf", 7) == 7 && cfg.GetNum("n.ninf", 7) == 7, "infinite config numbers fall back to default");
                Check(cfg.GetNum("n.ok", 7) == 12.5, "finite config number still parses");
                Check(cfg.GetInt("n.huge", 5) == 5 && cfg.GetInt("n.tiny", 5) == 5, "out-of-range config integers fall back to default");
                Check(cfg.GetInt("n.nan", 5) == 5, "NaN config integer falls back to default");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestCustomCurveRejectsNonFinite()
        {
            TempCurvePoint[] pts = TempCurve.CreateDefaults();
            string error;
            pts[1].TempC = double.NaN;
            Check(!TempCurve.Validate(pts, out error), "NaN curve point is rejected by validation");
            pts = TempCurve.CreateDefaults();
            pts[0].TempC = double.PositiveInfinity;
            Check(!TempCurve.Validate(pts, out error), "infinite curve point is rejected by validation");

            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path,
                    "{\"control\":{\"customCurve\":[{\"temp\":\"NaN\",\"level\":1},{\"temp\":60,\"level\":2},{\"temp\":70,\"level\":4},{\"temp\":80,\"level\":8}]}}",
                    Encoding.UTF8);
                TempCurvePoint[] loaded = TempCurve.Load(new AppConfig(path));
                bool anyBad = false;
                for (int i = 0; i < loaded.Length; i++) if (double.IsNaN(loaded[i].TempC) || double.IsInfinity(loaded[i].TempC)) anyBad = true;
                Check(!anyBad && loaded.Length == 3, "curve loader skips non-finite points");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestHugeSampleIntervalDoesNotKillControlLoop()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"sampleIntervalSec\":2147484}}", Encoding.UTF8);
                Controller ctl = new Controller(new AppConfig(path));
                try
                {
                    ctl.Start();
                    Thread.Sleep(300);
                    ctl.PauseMinutes(1);
                    bool paused = false;
                    for (int i = 0; i < 40 && !paused; i++)
                    {
                        Thread.Sleep(50);
                        paused = ctl.GetSnapshot().IsPaused;
                    }
                    Check(paused, "huge sampleIntervalSec does not overflow the wait timeout and kill the control loop");
                }
                finally { ctl.StopSilent(); }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestHiddenRefreshReloadsTransientConfig()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":false}}", Encoding.UTF8);
                AppConfig cfg;
                using (FileStream hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    cfg = new AppConfig(path);
                    Check(cfg.LoadWarning != null, "temporarily unreadable config warns and falls back");
                }
                Check(cfg.GetStr("control.strategy", "missing") == "missing", "unreadable config falls back to defaults until reload");
                Controller ctl = new Controller(cfg);
                try
                {
                    AppUi ui = new AppUi(ctl, cfg, Path.GetDirectoryName(path), "test", null);
                    try
                    {
                        ui.Refresh();
                        Check(cfg.GetStr("control.strategy", "missing") == "temp2", "hidden refresh reloads config once it becomes readable");
                        Check(cfg.GetBool("control.dryRun", true) == false, "reloaded config values are applied");
                    }
                    finally { ui.Dispose(); }
                }
                finally { ctl.StopSilent(); }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestSessionWatchConfirmedEndingOnly()
        {
            string program = FindRepoFile(Path.Combine("src", "Program.cs"));
            string watch = FindRepoFile(Path.Combine("src", "SessionWatch.cs"));
            if (program == null || watch == null) { Check(true, "source files not found from current directory"); return; }
            string programText = File.ReadAllText(program, Encoding.UTF8);
            Check(!programText.Contains("SystemEvents.SessionEnding") && !programText.Contains("TriggerPowerOff"),
                "program does not power off during the session-ending query phase");
            string watchText = File.ReadAllText(watch, Encoding.UTF8);
            Check(watchText.Contains("if (!ending) return;") && watchText.Contains("TriggerPowerOff(\"WM_ENDSESSION\")"),
                "only confirmed WM_ENDSESSION triggers power-off");
            MethodInfo handle = typeof(SessionWatch).GetMethod("Handle", BindingFlags.Static | BindingFlags.NonPublic);
            Check(handle != null, "session watch handle seam exists");
            bool before = SessionWatch.SessionEnding;
            handle.Invoke(null, new object[] { false });
            Check(SessionWatch.SessionEnding == before, "unconfirmed session ending does not raise the shutdown flag");
        }

        private static void TestDeviceWriteGateSerializesShutdownPowerOff()
        {
            string logPath = TempFile("session-hook.log");
            try
            {
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    int done = 0;
                    Thread worker = null;
                    lock (MiIoClient.DeviceWriteGate)
                    {
                        worker = new Thread(delegate()
                        {
                            MiIoClient.SendPowerOffFast("127.0.0.1", FakeDevice.TokenHex, true, logPath, device.Port, FakeDevice.DeviceId);
                            Volatile.Write(ref done, 1);
                        });
                        worker.IsBackground = true;
                        worker.Start();
                        Thread.Sleep(300);
                        Check(Volatile.Read(ref done) == 0, "power-off waits for an in-flight device write");
                    }
                    Check(worker.Join(5000), "power-off completes after the device write gate is released");
                    Check(Volatile.Read(ref done) == 1 && File.ReadAllText(logPath).Contains("power-off ok"),
                        "power-off is sent after the device write gate is released");
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(logPath), true); } catch { } }
        }

        private static void TestControllerWriteRespectsShutdownFence()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"dryRun\":false}}", Encoding.UTF8);
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                    Check(client.Connect(), "shutdown fence handshake");
                    Controller ctl = new Controller(new AppConfig(path));
                    FieldInfo devField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo write = typeof(Controller).GetMethod("WriteDeviceState", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(devField != null && write != null, "shutdown fence seams exist");
                    devField.SetValue(ctl, client);
                    ctl.Online = true;
                    bool oldEnding = SessionWatch.SessionEnding;
                    int requestsBefore = device.Requests;
                    SessionWatch.SessionEnding = true;
                    try
                    {
                        object r = write.Invoke(ctl, new object[] { PurifierState.Hot, 4 });
                        Check(r is bool && !(bool)r, "device write is skipped once shutdown is confirmed");
                        Check(device.Requests == requestsBefore, "no device packet is sent after the shutdown fence is raised");
                    }
                    finally { SessionWatch.SessionEnding = oldEnding; }
                    ctl.StopSilent();
                }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestControllerStopTimeoutSingleLoop()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"sampleIntervalSec\":1},\"lifecycle\":{\"retryIntervalSec\":30}}", Encoding.UTF8);
                ManualResetEventSlim entered = new ManualResetEventSlim(false);
                ManualResetEventSlim release = new ManualResetEventSlim(false);
                int calls = 0;
                Func<long, int, string> discover = delegate(long did, int ms)
                {
                    Interlocked.Increment(ref calls);
                    entered.Set();
                    release.Wait(5000);
                    return null;
                };
                DeviceConnection connection = new DeviceConnection("192.0.2.10", "00112233445566778899aabbccddeeff", 7, "");
                Controller ctl = new Controller(new AppConfig(path), connection, null, discover);
                ctl.StopJoinTimeoutMs = 200;
                FieldInfo startedAt = typeof(Controller).GetField("_startedAt", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo offlineSince = typeof(Controller).GetField("_offlineSince", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo lastDiscover = typeof(Controller).GetField("_lastDiscoverAt", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo loopField = typeof(Controller).GetField("_loop", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(startedAt != null && offlineSince != null && lastDiscover != null && loopField != null, "control loop seams exist");
                startedAt.SetValue(ctl, PolicyEngine.MonotonicSec() - 400);
                offlineSince.SetValue(ctl, PolicyEngine.MonotonicSec() - 400);
                ctl.Start();
                Check(entered.Wait(3000), "control loop enters blocking rediscovery");
                Stopwatch sw = Stopwatch.StartNew();
                ctl.StopSilent();
                sw.Stop();
                Check(sw.ElapsedMilliseconds < 2000, "stop returns within bounded timeout while old loop is still busy");
                ctl.Start();
                Thread.Sleep(200);
                Check(Volatile.Read(ref calls) == 1, "no second control loop starts while old loop is still stopping");
                release.Set();
                for (int i = 0; i < 120 && loopField.GetValue(ctl) != null; i++) Thread.Sleep(50);
                Check(loopField.GetValue(ctl) == null, "old control loop exits after its blocking call returns");
                lastDiscover.SetValue(ctl, double.NegativeInfinity);
                ctl.ResumePendingStart();
                bool restarted = false;
                for (int i = 0; i < 60 && !restarted; i++)
                {
                    if (Volatile.Read(ref calls) >= 2) restarted = true;
                    else Thread.Sleep(50);
                }
                Check(restarted, "pending start launches a new control loop after the old loop exits");
                ctl.StopSilent();
                for (int i = 0; i < 120 && loopField.GetValue(ctl) != null; i++) Thread.Sleep(50);
                Check(loopField.GetValue(ctl) == null, "last control loop stops cleanly");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestControllerCommandsWakeLoop()
        {
            string path = TempFile("config.json");
            try
            {
                File.WriteAllText(path, "{\"control\":{\"strategy\":\"temp2\",\"sampleIntervalSec\":30}}", Encoding.UTF8);
                Controller ctl = new Controller(new AppConfig(path));
                try
                {
                    ctl.Start();
                    Thread.Sleep(300);
                    ctl.PauseMinutes(5);
                    bool paused = false;
                    for (int i = 0; i < 40 && !paused; i++)
                    {
                        Thread.Sleep(50);
                        paused = ctl.GetSnapshot().IsPaused;
                    }
                    Check(paused, "pause command wakes the waiting control loop without waiting a full sample interval");
                }
                finally { ctl.StopSilent(); }
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }

        private static void TestUpdateCheckParsing()
        {
            Check(UpdateCheck.IsNewerVersion("v1.0.1", "1.0.0"), "patch release is newer");
            Check(!UpdateCheck.IsNewerVersion("v1.0.0", "1.0.0"), "same version is not newer");
            Check(!UpdateCheck.IsNewerVersion("v0.9.9", "1.0.0"), "older version is not newer");
            Check(UpdateCheck.IsNewerVersion("v1.10.0", "1.9.9"), "version parts compare numerically");
            Check(UpdateCheck.IsNewerVersion("v2.0", "1.9.9"), "shorter tag is padded with zeros");
            Check(!UpdateCheck.IsNewerVersion("not-a-version", "1.0.0") && !UpdateCheck.IsNewerVersion("", "1.0.0") && !UpdateCheck.IsNewerVersion(null, "1.0.0"),
                "unparseable tags never report an update");
            Check(!UpdateCheck.IsNewerVersion("v1.2.3.4", "1.0.0"), "four-part version is rejected");
            Check(UpdateCheck.NormalizeVersion("v1.2.3-beta") == "1.2.3", "prerelease suffix is ignored for display");

            string location = "https://github.com/zeling-summer/purifier-control-open/releases/tag/v1.2.3";
            UpdateInfo newer = UpdateCheck.ParseLatestRelease(location, "1.0.0");
            Check(newer.Ok && newer.UpdateAvailable && newer.LatestVersion == "1.2.3", "latest release redirect reports a newer version");
            Check(newer.ReleaseUrl == location, "release url comes from the redirect location");
            UpdateInfo same = UpdateCheck.ParseLatestRelease(location, "1.2.3");
            Check(same.Ok && !same.UpdateAvailable, "same latest version is not an update");
            UpdateInfo missing = UpdateCheck.ParseLatestRelease(null, "1.0.0");
            Check(!missing.Ok, "missing release location is a failed check");
            UpdateInfo foreign = UpdateCheck.ParseLatestRelease("https://example.com/foo/releases/tag/v1.2.3", "1.0.0");
            Check(!foreign.Ok, "foreign release location is a failed check");
            UpdateInfo badTag = UpdateCheck.ParseLatestRelease("https://github.com/zeling-summer/purifier-control-open/releases/tag/not-a-version", "1.0.0");
            Check(!badTag.Ok, "non-version tag is a failed check");
        }

        private static void TestAutoUpdateCheckSchedule()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Action<string, Action<UpdateInfo>> previous = UpdateCheck.AsyncCheckHook;
            int calls = 0;
            try
            {
                UpdateCheck.AsyncCheckHook = delegate(string version, Action<UpdateInfo> done) { calls++; };
                string onPath = Path.Combine(dir, "on.json");
                File.WriteAllText(onPath, "{}", Encoding.UTF8);
                AppConfig onCfg = new AppConfig(onPath);
                Controller onCtl = new Controller(onCfg);
                AppUi onUi = new AppUi(onCtl, onCfg, dir, "test", null);
                try
                {
                    for (int i = 0; i < 14; i++) onUi.TickUpdateCheck();
                    Check(calls == 0, "auto update check waits for the startup delay");
                    onUi.TickUpdateCheck();
                    Check(calls == 1, "auto update check triggers once after the countdown");
                    for (int i = 0; i < 30; i++) onUi.TickUpdateCheck();
                    Check(calls == 1, "auto update check does not repeat");
                }
                finally { onUi.Dispose(); onCtl.StopSilent(); }

                calls = 0;
                string offPath = Path.Combine(dir, "off.json");
                File.WriteAllText(offPath, "{\"update\":{\"autoCheck\":false}}", Encoding.UTF8);
                AppConfig offCfg = new AppConfig(offPath);
                Controller offCtl = new Controller(offCfg);
                AppUi offUi = new AppUi(offCtl, offCfg, dir, "test", null);
                try
                {
                    for (int i = 0; i < 40; i++) offUi.TickUpdateCheck();
                    Check(calls == 0, "update.autoCheck=false skips the automatic check");
                }
                finally { offUi.Dispose(); offCtl.StopSilent(); }
            }
            finally
            {
                UpdateCheck.AsyncCheckHook = previous;
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        private static void TestSettingsUpdateCheckButton()
        {
            string dir = Path.Combine(Path.GetTempPath(), "PurifierControlOpenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Controller ctl = null;
            try
            {
                string cfgPath = Path.Combine(dir, "config.json");
                File.WriteAllText(cfgPath, "{}", Encoding.UTF8);
                AppConfig cfg = new AppConfig(cfgPath);
                ctl = new Controller(cfg);
                CredentialStore store = new CredentialStore(Path.Combine(dir, "credentials.dat"));
                using (SettingsForm form = new SettingsForm(cfg, ctl, store, new ConnectionTester(), UiCompactPalette.Light, 0))
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-32000, -32000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
                    Check(form.CheckUpdateButton != null && form.CheckUpdateButton.Text == "检查更新", "settings form exposes a check-update button");
                    Check(form.CheckUpdateButton.Visible, "check-update button is visible on the connection tab");
                    form.ShowTab(1);
                    Application.DoEvents();
                    Check(form.CheckUpdateButton.Visible, "check-update button stays visible on the advanced tab");
                    Check(form.CheckUpdateButton.TabIndex < form.SaveButton.TabIndex && form.CheckUpdateButton.TabIndex < form.CloseButton.TabIndex,
                        "check-update tab order comes before save and close");
                }
            }
            finally
            {
                if (ctl != null) ctl.StopSilent();
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        private sealed class FakeXiaomiImportService : IXiaomiImportService
        {
            public int StartCalls;
            public int PollCalls;
            public int LoadCalls;
            public int ResetCalls;
            public ManualResetEvent PollGate;
            public string PollMode = "success";
            public XiaomiCloudException StartFailure;
            public XiaomiCloudException PollFailure;
            public byte[] QrBytes = new byte[] { 1, 2, 3 };
            public readonly List<XiaomiImportDevice> Devices = new List<XiaomiImportDevice>();
            public XiaomiCloudSession LastLoadedSession;

            public XiaomiQrChallenge Start(CancellationToken cancellationToken)
            {
                if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                StartCalls++;
                if (StartFailure != null) throw StartFailure;
                return new XiaomiQrChallenge("0123456789abcdef0123456789abcdef", QrBytes, "image/png",
                    (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds + 180,
                    "https://account.xiaomi.com/lp");
            }

            public XiaomiQrPollResult PollOnce(XiaomiQrChallenge challenge, CancellationToken cancellationToken)
            {
                PollCalls++;
                if (PollGate != null)
                {
                    while (!PollGate.WaitOne(10))
                    {
                        if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                    }
                }
                if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                if (PollFailure != null) throw PollFailure;
                if (PollMode == "expired") return XiaomiQrPollResult.Expired();
                if (PollMode == "pending") return XiaomiQrPollResult.Pending();
                return XiaomiQrPollResult.Success(new XiaomiCloudSession("123456", "AAECAwQFBgcICQoLDA0ODw==", "service-token", "c-user", challenge.DeviceId));
            }

            public List<XiaomiImportDevice> LoadPurifiers(XiaomiCloudSession session, CancellationToken cancellationToken)
            {
                if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                LoadCalls++;
                LastLoadedSession = session;
                List<XiaomiImportDevice> copy = new List<XiaomiImportDevice>();
                for (int i = 0; i < Devices.Count; i++) copy.Add(Devices[i]);
                return copy;
            }

            public void Reset() { ResetCalls++; }
            public void Dispose() { }
        }

        private sealed class FakeXiaomiTransport : IXiaomiHttpTransport
        {
            public readonly List<XiaomiHttpRequest> Requests = new List<XiaomiHttpRequest>();
            public readonly Dictionary<string, string> Cookies = new Dictionary<string, string>(StringComparer.Ordinal);
            public Func<XiaomiHttpRequest, XiaomiHttpResponse> Handler;

            public XiaomiHttpResponse Send(XiaomiHttpRequest request, CancellationToken cancellationToken)
            {
                if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                Requests.Add(request);
                if (Handler == null) throw new InvalidOperationException("test handler missing");
                return Handler(request);
            }

            public void SetCookie(string host, string name, string value)
            {
                Cookies[host + "|" + name] = value;
            }

            public void Dispose() { }
        }

        private static void TestMiotPurifierCatalog()
        {
            string[] supported = new string[]
            {
                "zhimi.airpurifier.ma4", "zhimi.airpurifier.mb3", "zhimi.airpurifier.mb3a", "zhimi.airp.mb3a",
                "zhimi.airpurifier.va1", "zhimi.airpurifier.vb2",
                "zhimi.airp.mb5", "zhimi.airp.mb5a", "zhimi.airp.va2", "zhimi.airp.vb4",
                "zhimi.airpurifier.rma1", "zhimi.airp.rmb1", "zhimi.airpurifier.za1"
            };
            for (int i = 0; i < supported.Length; i++)
            {
                MiotPurifierProfile p = MiotPurifierCatalog.Resolve(supported[i]);
                Check(p != null && p.Supported && p.MaxFavoriteLevel == 14 && p.GetProperty("power") != null &&
                      p.GetProperty("mode") != null && p.GetProperty("favorite_level") != null &&
                      p.GetProperty("temperature") != null && p.GetProperty("humidity") != null && p.GetProperty("aqi") != null &&
                      p.GetProperty("motor_speed") != null && p.GetProperty("filter_life_remaining") != null &&
                      p.GetProperty("filter_hours_used") != null, "supported MIoT model exposes full mapping: " + supported[i]);
                Check(MiotPurifierCatalog.MaxFavoriteLevelForModel(supported[i]) == 14, "supported MIoT max favorite level: " + supported[i]);
            }
            MiotPurifierProfile mb4 = MiotPurifierCatalog.Resolve("zhimi.airp.mb4a");
            Check(mb4 != null && !mb4.Supported && mb4.GetProperty("favorite_level") == null, "3C MB4 model is recognised but unsupported");
            MiotPurifierProfile mb4b = MiotPurifierCatalog.Resolve("zhimi.airpurifier.mb4");
            Check(mb4b != null && !mb4b.Supported, "3C mb4 variant is unsupported");
            MiotPurifierProfile spaced = MiotPurifierCatalog.Resolve("  ZHIMI.AIRP.MB5 ");
            Check(spaced != null && spaced.Family == "VA2", "catalog trims and lowercases model");
            Check(MiotPurifierCatalog.Resolve("zhimi.airpurifier.m2") == null && MiotPurifierCatalog.Resolve("") == null && MiotPurifierCatalog.Resolve(null) == null, "legacy and empty models are not MIoT");
            Check(MiotPurifierCatalog.MaxFavoriteLevelForModel("zhimi.airpurifier.m2") == 17 && MiotPurifierCatalog.MaxFavoriteLevelForModel("unknown.model") == 17, "legacy and unknown models keep level max 17");

            MiotProperty pwr = MiotPurifierCatalog.Resolve("zhimi.airpurifier.ma4").GetProperty("power");
            MiotProperty fav = MiotPurifierCatalog.Resolve("zhimi.airpurifier.ma4").GetProperty("favorite_level");
            Check(pwr.Siid == 2 && pwr.Piid == 2 && fav.Siid == 10 && fav.Piid == 10, "A family power 2/2 and favorite_level 10/10");
            MiotProperty va2Fav = MiotPurifierCatalog.Resolve("zhimi.airp.mb5").GetProperty("favorite_level");
            MiotProperty va2Left = MiotPurifierCatalog.Resolve("zhimi.airp.va2").GetProperty("filter_left_time");
            Check(va2Fav.Siid == 9 && va2Fav.Piid == 5 && va2Left.Siid == 4 && va2Left.Piid == 4, "VA2 favorite_level 9/5 and filter_left_time 4/4");
            MiotProperty vb4Motor = MiotPurifierCatalog.Resolve("zhimi.airp.vb4").GetProperty("motor_speed");
            Check(vb4Motor.Siid == 9 && vb4Motor.Piid == 1, "VB4 motor_speed 9/1");
            MiotProperty rma1Fav = MiotPurifierCatalog.Resolve("zhimi.airpurifier.rma1").GetProperty("favorite_level");
            MiotProperty rmb1Fav = MiotPurifierCatalog.Resolve("zhimi.airp.rmb1").GetProperty("favorite_level");
            Check(rma1Fav.Siid == 9 && rma1Fav.Piid == 2 && rmb1Fav.Siid == 9 && rmb1Fav.Piid == 11, "RMA1 favorite_level 9/2 and RMB1 9/11");
            MiotProperty za1Motor = MiotPurifierCatalog.Resolve("zhimi.airpurifier.za1").GetProperty("motor_speed");
            MiotProperty za1Mode = MiotPurifierCatalog.Resolve("zhimi.airpurifier.za1").GetProperty("mode");
            Check(za1Motor.Siid == 10 && za1Motor.Piid == 11 && za1Mode.Siid == 2 && za1Mode.Piid == 5, "ZA1 motor_speed 10/11 and mode 2/5");
            Check(MiotPurifierCatalog.Resolve("zhimi.airpurifier.ma4").GetProperty("filter_left_time") == null, "A family has no filter_left_time");

            string[] allModels = new string[]
            {
                "zhimi.airpurifier.ma4", "zhimi.airpurifier.mb3", "zhimi.airpurifier.mb3a", "zhimi.airp.mb3a",
                "zhimi.airpurifier.va1", "zhimi.airpurifier.vb2", "zhimi.airpurifier.mb4", "zhimi.airp.mb4a",
                "zhimi.airp.mb5", "zhimi.airp.mb5a", "zhimi.airp.va2", "zhimi.airp.vb4",
                "zhimi.airpurifier.rma1", "zhimi.airp.rmb1", "zhimi.airpurifier.za1"
            };
            string[] allFamilies = new string[]
            {
                "A", "A", "A", "A", "A", "A", "MB4", "MB4", "VA2", "VA2", "VA2", "VB4", "RMA1", "RMB1", "ZA1"
            };
            for (int i = 0; i < allModels.Length; i++)
            {
                MiotPurifierProfile profile = MiotPurifierCatalog.Resolve(allModels[i]);
                Check(profile != null && profile.Family == allFamilies[i] && profile.Supported == (allFamilies[i] != "MB4"), "catalog family for " + allModels[i]);
            }

            string[] core = new string[] { "power", "mode", "favorite_level", "temperature", "humidity", "aqi", "motor_speed", "filter_life_remaining", "filter_hours_used" };
            CheckMiotMap("zhimi.airpurifier.ma4", core, new int[] { 2, 2, 10, 3, 3, 3, 10, 4, 4 }, new int[] { 2, 5, 10, 8, 7, 6, 8, 3, 5 });
            CheckMiotMap("zhimi.airp.mb5", core, new int[] { 2, 2, 9, 3, 3, 3, 9, 4, 4 }, new int[] { 1, 4, 5, 7, 1, 4, 1, 1, 3 });
            CheckMiotMap("zhimi.airp.vb4", core, new int[] { 2, 2, 9, 3, 3, 3, 9, 4, 4 }, new int[] { 1, 4, 5, 7, 1, 4, 1, 1, 3 });
            CheckMiotMap("zhimi.airpurifier.rma1", core, new int[] { 2, 2, 9, 3, 3, 3, 9, 4, 4 }, new int[] { 1, 4, 2, 7, 1, 4, 1, 1, 3 });
            CheckMiotMap("zhimi.airp.rmb1", core, new int[] { 2, 2, 9, 3, 3, 3, 9, 4, 4 }, new int[] { 1, 4, 11, 7, 1, 4, 1, 1, 3 });
            CheckMiotMap("zhimi.airpurifier.za1", core, new int[] { 2, 2, 10, 3, 3, 3, 10, 4, 4 }, new int[] { 1, 5, 10, 8, 7, 6, 11, 3, 5 });
            string[] leftFamilies = new string[] { "zhimi.airp.mb5", "zhimi.airp.vb4", "zhimi.airpurifier.rma1", "zhimi.airp.rmb1" };
            for (int i = 0; i < leftFamilies.Length; i++)
            {
                MiotProperty left = MiotPurifierCatalog.Resolve(leftFamilies[i]).GetProperty("filter_left_time");
                Check(left != null && left.Siid == 4 && left.Piid == 4, "4-series family exposes filter_left_time 4/4: " + leftFamilies[i]);
            }
            Check(MiotPurifierCatalog.Resolve("zhimi.airpurifier.za1").GetProperty("filter_left_time") == null, "ZA1 family has no filter_left_time");
            Check(MiotPurifierCatalog.Resolve("zhimi.airp.mb4a").GetProperty("power") == null && MiotPurifierCatalog.Resolve("zhimi.airp.mb4a").GetProperty("mode") == null, "3C profile exposes no readable property mapping");
        }

        private static void CheckMiotMap(string model, string[] names, int[] siids, int[] piids)
        {
            MiotPurifierProfile profile = MiotPurifierCatalog.Resolve(model);
            Check(profile != null, "mapping model resolves: " + model);
            for (int i = 0; i < names.Length; i++)
            {
                MiotProperty property = profile.GetProperty(names[i]);
                Check(property != null && property.Siid == siids[i] && property.Piid == piids[i], "mapping " + model + " " + names[i]);
            }
        }

        private static void TestMiotValueConversion()
        {
            Check(MiotPurifierCatalog.ToLegacyPower(true) == "on" && MiotPurifierCatalog.ToLegacyPower(false) == "off", "bool power converts to on/off");
            Check(MiotPurifierCatalog.ToLegacyPower("on") == "on" && MiotPurifierCatalog.ToLegacyPower("off") == "off" && MiotPurifierCatalog.ToLegacyPower("bad") == null && MiotPurifierCatalog.ToLegacyPower(null) == null, "power strings tolerated, invalid null");
            Check(MiotPurifierCatalog.ToLegacyMode(0) == "auto" && MiotPurifierCatalog.ToLegacyMode(1) == "silent" && MiotPurifierCatalog.ToLegacyMode(2) == "favorite" && MiotPurifierCatalog.ToLegacyMode(3) == "fan" && MiotPurifierCatalog.ToLegacyMode(9) == null && MiotPurifierCatalog.ToLegacyMode(null) == null, "mode enum converts to legacy strings");
            Check(MiotPurifierCatalog.ToLegacyMode(2.6) == null && MiotPurifierCatalog.ToLegacyMode("2.4") == null, "non-integer mode values are not rounded into an enum value");
            Check(MiotPurifierCatalog.ToModeCode("auto") == 0 && MiotPurifierCatalog.ToModeCode("silent") == 1 && MiotPurifierCatalog.ToModeCode("favorite") == 2, "three app modes convert to MIoT codes");
            bool threw = false;
            try { MiotPurifierCatalog.ToModeCode("fan"); } catch (ArgumentException) { threw = true; }
            Check(threw, "raw fan mode is read-only and rejected as a write target");
            threw = false;
            try { MiotPurifierCatalog.ToModeCode("turbo"); } catch (ArgumentException) { threw = true; }
            Check(threw, "unknown mode string is rejected");
            Check((int)MiotPurifierCatalog.ToLegacyTempDec(22.3) == 223 && (int)MiotPurifierCatalog.ToLegacyTempDec(22) == 220 && (int)MiotPurifierCatalog.ToLegacyTempDec(22.25) == 222 && MiotPurifierCatalog.ToLegacyTempDec("bad") == null, "temperature converts to legacy temp_dec with default rounding");
            Check((int)MiotPurifierCatalog.ToLegacyInt(45.4) == 45 && (int)MiotPurifierCatalog.ToLegacyInt(45.5) == 46 && (int)MiotPurifierCatalog.ToLegacyInt("12") == 12 && MiotPurifierCatalog.ToLegacyInt("x") == null && MiotPurifierCatalog.ToLegacyInt(true) == null, "legacy int conversion rounds and rejects invalid");
            Check((int)MiotPurifierCatalog.ToLegacyFilterHours(45, 1915, null) == 3482, "filter total hours estimated from used hours and remaining percent");
            Check((int)MiotPurifierCatalog.ToLegacyFilterHours(45, 1915, 65) == 3467, "filter total hours prefers device left-time days");
            Check(MiotPurifierCatalog.ToLegacyFilterHours(100, 100, null) == null && MiotPurifierCatalog.ToLegacyFilterHours(0, 100, null) == null && MiotPurifierCatalog.ToLegacyFilterHours(null, null, null) == null, "filter hours stay null when inputs are unusable");
        }
        private static void TestMiotClientReadsLegacyShapedStatus()
        {
            using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeMiotDevice.TokenHex, 200, device.Port);
                try
                {
                    Check(client.Connect(), "miot handshake");
                    Check(!client.IsMiot && client.MaxFavoriteLevel == 17, "client is legacy until a supported model is enabled");
                    Check(!client.EnableMiot("zhimi.airp.mb4a") && !client.EnableMiot("unknown.model"), "unsupported and unknown models do not enable MIoT");
                    Check(!client.IsMiot && client.MaxFavoriteLevel == 17, "failed enable keeps legacy mode");
                    Check(client.EnableMiot("  ZHIMI.AIRP.MB5 "), "supported model enables MIoT");
                    Check(client.IsMiot && client.MaxFavoriteLevel == 14, "MIoT max favorite level is 14");
                    Dictionary<string, object> st = client.GetProp(new[] { "power", "mode", "favorite_level", "temp_dec", "humidity", "aqi", "motor1_speed", "filter1_life", "f1_hour" });
                    Check(Convert.ToString(st["power"]) == "on", "MIoT power becomes on");
                    Check(Convert.ToString(st["mode"]) == "favorite", "MIoT mode enum becomes favorite");
                    Check(Convert.ToInt32(st["favorite_level"]) == 5, "MIoT favorite_level stays int");
                    Check(Convert.ToInt32(st["temp_dec"]) == 223, "MIoT temperature becomes temp_dec x10");
                    Check(Convert.ToInt32(st["humidity"]) == 45, "MIoT humidity reads");
                    Check(Convert.ToInt32(st["aqi"]) == 18, "MIoT aqi reads");
                    Check(Convert.ToInt32(st["motor1_speed"]) == 1200, "MIoT motor_speed becomes motor1_speed");
                    Check(Convert.ToInt32(st["filter1_life"]) == 80, "MIoT filter_life_remaining becomes filter1_life");
                    Check(Convert.ToInt32(st["f1_hour"]) == 900, "MIoT filter days convert to legacy f1_hour");
                    Check(device.LastMethod == "get_properties" && !device.SawWriteMethod, "status read uses get_properties without writes");
                    string[] readMethods = device.MethodLog();
                    Check(readMethods.Length == 1 && readMethods[0] == "get_properties", "status read sends exactly one batched get_properties request");
                }
                finally { client.Close(); }
            }
        }

        private static void TestMiotClientWritesAndClamps()
        {
            using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeMiotDevice.TokenHex, 200, device.Port);
                try
                {
                    Check(client.Connect() && client.EnableMiot("zhimi.airp.mb5"), "miot client connected");
                    client.SetPower(false);
                    Check(Convert.ToBoolean(device.GetValue(2, 1)) == false, "SetPower writes power false");
                    client.SetPower(true);
                    Check(Convert.ToBoolean(device.GetValue(2, 1)) == true, "SetPower writes power true");
                    client.SetMode("silent");
                    Check(Convert.ToInt32(device.GetValue(2, 4)) == 1, "SetMode silent writes mode 1");
                    client.SetMode("favorite");
                    Check(Convert.ToInt32(device.GetValue(2, 4)) == 2, "SetMode favorite writes mode 2");
                    client.SetLevel(16);
                    Check(Convert.ToInt32(device.GetValue(9, 5)) == 14, "SetLevel clamps to MIoT max 14");
                    client.SetLevel(3);
                    Check(Convert.ToInt32(device.GetValue(9, 5)) == 3, "SetLevel writes in-range level");
                    Check(device.LastMethod == "set_properties" && device.SawWriteMethod, "writes use set_properties");
                    int before = device.WriteLog().Length;
                    bool threw = false;
                    try { client.SetMode("turbo"); } catch (ArgumentException) { threw = true; }
                    Check(threw && device.WriteLog().Length == before, "unknown mode is rejected before sending");
                }
                finally { client.Close(); }
            }
        }

        private static void TestMiotClientErrorSemantics()
        {
            using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeMiotDevice.TokenHex, 200, device.Port);
                try
                {
                    Check(client.Connect() && client.EnableMiot("zhimi.airp.mb5"), "miot client connected for errors");
                    device.ReadResultCode = -4001;
                    Dictionary<string, object> st = client.GetProp(new[] { "power", "aqi" });
                    Check(st.ContainsKey("power") && st["power"] == null && st["aqi"] == null, "property error code yields null values without throwing");
                    Check(client.ProbeMiotDeviceInformation(), "property result object proves MIoT protocol even when code is nonzero");
                    device.ReadResultCode = 0;
                    device.ReadResultOverride = "[]";
                    Check(!client.ProbeMiotDeviceInformation(), "empty result array does not prove MIoT protocol");
                    device.ReadResultOverride = null;

                    device.WriteResultCode = -4001;
                    bool writeThrew = false;
                    try { client.SetPower(false); } catch (IOException ex) { writeThrew = ex.Message.Contains("设备返回错误"); }
                    Check(writeThrew, "write property error surfaces as device error");
                    Check(Convert.ToBoolean(device.GetValue(2, 1)) == true, "failed write does not change device value");
                    device.WriteResultCode = 0;

                    string[] malformedWrites = new string[] { "[]", "[null]", "[{}]", "[{\"code\":\"bad\"}]" };
                    for (int i = 0; i < malformedWrites.Length; i++)
                    {
                        device.WriteResultOverride = malformedWrites[i];
                        bool malformedThrew = false;
                        try { client.SetPower(false); } catch (IOException ex) { malformedThrew = ex.Message.Contains("设备返回错误"); }
                        Check(malformedThrew, "malformed MIoT write result is rejected: " + malformedWrites[i]);
                    }
                    device.WriteResultOverride = null;

                    device.OmitResult = true;
                    bool readThrew = false;
                    try { client.GetProp(new[] { "power" }); } catch (IOException) { readThrew = true; }
                    Check(readThrew, "missing result array fails the read");
                    device.OmitResult = false;
                }
                finally { client.Close(); }
            }
        }

        private static void TestMiotProbeAndLegacyRegression()
        {
            using (FakeMiotDevice device = new FakeMiotDevice("zhimi.airp.mb5"))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeMiotDevice.TokenHex, 200, device.Port);
                try
                {
                    Check(client.Connect(), "miot probe handshake");
                    Check(client.ProbeMiotDeviceInformation(), "device answering get_properties 1/2 is detected as MIoT");
                }
                finally { client.Close(); }
            }
            using (FakeDevice device = new FakeDevice("normal", 180))
            {
                MiIoClient client = new MiIoClient("127.0.0.1", FakeDevice.TokenHex, 180, device.Port);
                try
                {
                    Check(client.Connect(), "legacy probe handshake");
                    Check(!client.ProbeMiotDeviceInformation(), "legacy device is not misdetected as MIoT");
                    Dictionary<string, object> st = client.GetProp(new[] { "power" });
                    Check(Convert.ToString(st["power"]) == "on" && device.LastMethod == "get_prop", "legacy get_prop path is unchanged");
                }
                finally { client.Close(); }
            }
        }

        private sealed class FakeMiotDevice : IDisposable
        {
            public const string TokenHex = "00112233445566778899aabbccddeeff";
            public const long DeviceId = 0x12345678L;
            private readonly UdpClient _udp;
            private readonly Thread _thread;
            private readonly byte[] _token;
            private readonly byte[] _key;
            private readonly byte[] _iv;
            private readonly object _gate = new object();
            private readonly Dictionary<string, object> _values = new Dictionary<string, object>(StringComparer.Ordinal);
            private readonly List<string> _writes = new List<string>();
            private volatile bool _running;
            private readonly List<string> _methods = new List<string>();

            public readonly string Model;
            public volatile int ReadResultCode;
            public volatile int WriteResultCode;
            public volatile string ReadResultOverride;
            public volatile string WriteResultOverride;
            public volatile bool OmitResult;
            public volatile string LastMethod;
            public volatile string FirstMethod;
            public volatile bool SawWriteMethod;

            public int Port { get; private set; }

            public FakeMiotDevice(string model)
            {
                Model = model;
                _token = FakeDevice.ConvertHex(TokenHex);
                _key = FakeDevice.Md5(_token);
                _iv = FakeDevice.Md5(FakeDevice.Concat(_key, _token));
                // VA2 (zhimi.airp.mb5) 默认状态
                _values["1:2"] = model;
                _values["2:1"] = true;
                _values["2:4"] = 2;
                _values["2:5"] = 1;
                _values["3:1"] = 45;
                _values["3:4"] = 18;
                _values["3:7"] = 22.3;
                _values["4:1"] = 80;
                _values["4:3"] = 500;
                _values["4:4"] = 30;
                _values["9:1"] = 1200;
                _values["9:5"] = 5;
                _udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                Port = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
                _running = true;
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Start();
            }

            public object GetValue(int siid, int piid)
            {
                lock (_gate)
                {
                    object value;
                    return _values.TryGetValue(siid + ":" + piid, out value) ? value : null;
                }
            }

            public string[] WriteLog()
            {
                lock (_gate) return _writes.ToArray();
            }

            public string[] MethodLog()
            {
                lock (_gate) return _methods.ToArray();
            }

            private void Loop()
            {
                while (_running)
                {
                    try
                    {
                        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = _udp.Receive(ref remote);
                        if (data.Length == 32 && data[0] == 0x21 && data[1] == 0x31)
                        {
                            Send(FakeDevice.Hello(1000), remote);
                            continue;
                        }
                        long ts = FakeDevice.Be32(data, 12);
                        string text = Decode(data);
                        Handle(text, ts, remote);
                    }
                    catch (SocketException) { if (!_running) return; }
                    catch (ObjectDisposedException) { return; }
                    catch { }
                }
            }

            private string Decode(byte[] packet)
            {
                using (Aes aes = Aes.Create())
                {
                    aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    aes.Key = _key; aes.IV = _iv;
                    byte[] cipher = new byte[packet.Length - 32];
                    Array.Copy(packet, 32, cipher, 0, cipher.Length);
                    byte[] plain;
                    using (ICryptoTransform t = aes.CreateDecryptor()) plain = t.TransformFinalBlock(cipher, 0, cipher.Length);
                    return Encoding.UTF8.GetString(plain).Replace("\0", "").Trim();
                }
            }

            private void Handle(string text, long ts, IPEndPoint remote)
            {
                Dictionary<string, object> req = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>;
                if (req == null) return;
                int id = Convert.ToInt32(req["id"]);
                string method = Convert.ToString(req["method"]);
                object[] ps = req.ContainsKey("params") ? req["params"] as object[] : null;
                LastMethod = method;
                if (FirstMethod == null) FirstMethod = method;
                lock (_gate) _methods.Add(method);
                if (method.StartsWith("set_", StringComparison.Ordinal)) SawWriteMethod = true;
                if (method == "miIO.info")
                {
                    Send(Response(id, ts, "{\"model\":\"" + Model + "\"}"), remote);
                    return;
                }
                if (method == "get_properties")
                {
                    SendGet(id, ts, ps, remote);
                    return;
                }
                if (method == "set_properties")
                {
                    SendSet(id, ts, ps, remote);
                    return;
                }
                Send(ErrorResponse(id, ts, -32601), remote);
            }

            private void SendGet(int id, long ts, object[] ps, IPEndPoint remote)
            {
                if (OmitResult) { Send(Response(id, ts, null), remote); return; }
                string overrideJson = ReadResultOverride;
                if (overrideJson != null) { Send(Response(id, ts, overrideJson), remote); return; }
                StringBuilder sb = new StringBuilder("[");
                int n = 0;
                if (ps != null)
                {
                    for (int i = 0; i < ps.Length; i++)
                    {
                        Dictionary<string, object> p = ps[i] as Dictionary<string, object>;
                        if (p == null) continue;
                        int siid = Convert.ToInt32(p["siid"]);
                        int piid = Convert.ToInt32(p["piid"]);
                        string did = Convert.ToString(p["did"]);
                        object value = null;
                        int code = ReadResultCode;
                        if (code == 0)
                        {
                            lock (_gate)
                            {
                                if (!_values.TryGetValue(siid + ":" + piid, out value)) code = -4001;
                            }
                        }
                        if (n++ > 0) sb.Append(',');
                        sb.Append("{\"did\":\"").Append(did).Append("\",\"siid\":").Append(siid).Append(",\"piid\":").Append(piid)
                            .Append(",\"code\":").Append(code).Append(",\"value\":").Append(SerializeValue(value)).Append('}');
                    }
                }
                sb.Append(']');
                Send(Response(id, ts, sb.ToString()), remote);
            }

            private void SendSet(int id, long ts, object[] ps, IPEndPoint remote)
            {
                if (OmitResult) { Send(Response(id, ts, null), remote); return; }
                string overrideJson = WriteResultOverride;
                if (overrideJson != null) { Send(Response(id, ts, overrideJson), remote); return; }
                StringBuilder sb = new StringBuilder("[");
                int n = 0;
                if (ps != null)
                {
                    for (int i = 0; i < ps.Length; i++)
                    {
                        Dictionary<string, object> p = ps[i] as Dictionary<string, object>;
                        if (p == null) continue;
                        int siid = Convert.ToInt32(p["siid"]);
                        int piid = Convert.ToInt32(p["piid"]);
                        string did = Convert.ToString(p["did"]);
                        object value = p.ContainsKey("value") ? p["value"] : null;
                        int code = WriteResultCode;
                        lock (_gate)
                        {
                            if (code == 0) _values[siid + ":" + piid] = value;
                            _writes.Add(siid + ":" + piid + "=" + Convert.ToString(value));
                        }
                        if (n++ > 0) sb.Append(',');
                        sb.Append("{\"did\":\"").Append(did).Append("\",\"siid\":").Append(siid).Append(",\"piid\":").Append(piid)
                            .Append(",\"code\":").Append(code).Append('}');
                    }
                }
                sb.Append(']');
                Send(Response(id, ts, sb.ToString()), remote);
            }

            private static string SerializeValue(object value)
            {
                if (value == null) return "null";
                if (value is bool) return (bool)value ? "true" : "false";
                if (value is int) return ((int)value).ToString(CultureInfo.InvariantCulture);
                if (value is long) return ((long)value).ToString(CultureInfo.InvariantCulture);
                if (value is double) return ((double)value).ToString("R", CultureInfo.InvariantCulture);
                if (value is decimal) return ((decimal)value).ToString(CultureInfo.InvariantCulture);
                return "\"" + Convert.ToString(value, CultureInfo.InvariantCulture).Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            }

            private byte[] Response(int id, long ts, string resultJson)
            {
                string json = resultJson == null
                    ? "{\"id\":" + id.ToString(CultureInfo.InvariantCulture) + "}"
                    : "{\"id\":" + id.ToString(CultureInfo.InvariantCulture) + ",\"result\":" + resultJson + "}";
                return MiIoClient.BuildPacket(json, _token, _key, _iv, DeviceId, ts);
            }

            private byte[] ErrorResponse(int id, long ts, int code)
            {
                string json = "{\"id\":" + id.ToString(CultureInfo.InvariantCulture) + ",\"error\":{\"code\":" + code.ToString(CultureInfo.InvariantCulture) + ",\"message\":\"error\"}}";
                return MiIoClient.BuildPacket(json, _token, _key, _iv, DeviceId, ts);
            }

            private void Send(byte[] packet, IPEndPoint remote) { _udp.Send(packet, packet.Length, remote); }

            public void Dispose()
            {
                _running = false;
                try { _udp.Close(); } catch { }
                try { _thread.Join(1000); } catch { }
            }
        }
        private sealed class FakeDevice : IDisposable
        {
            public const string TokenHex = "00112233445566778899aabbccddeeff";
            public const long DeviceId = 0x12345678L;
            private readonly UdpClient _udp;
            private readonly Thread _thread;
            private readonly string _mode;
            private readonly int _timeoutMs;
            private readonly byte[] _token;
            private readonly byte[] _key;
            private readonly byte[] _iv;
            private volatile bool _running;
            public volatile string LastMethod;
            public volatile string LastParams;
            public volatile string FirstMethod;
            public volatile bool SawWriteMethod;
            private int _requests;

            public int Port { get; private set; }
            public int Requests { get { return Thread.VolatileRead(ref _requests); } }

            public FakeDevice(string mode, int timeoutMs)
            {
                _mode = mode;
                _timeoutMs = timeoutMs;
                _token = ConvertHex(TokenHex);
                _key = Md5(_token);
                _iv = Md5(Concat(_key, _token));
                _udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                Port = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
                _running = true;
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Start();
            }

            private void Loop()
            {
                while (_running)
                {
                    try
                    {
                        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = _udp.Receive(ref remote);
                        if (data.Length == 32 && data[0] == 0x21 && data[1] == 0x31)
                        {
                            Send(Hello(1000), remote);
                            continue;
                        }
                        int id = RequestId(data);
                        long ts = Be32(data, 12);
                        int n = Interlocked.Increment(ref _requests);
                        if (_mode == "delayed" && n == 1)
                        {
                            IPEndPoint delayed = remote;
                            new Thread(delegate()
                            {
                                try { Thread.Sleep(_timeoutMs * 3); Send(Response(id, ts, "[\"on\"]"), delayed); } catch { }
                            }).Start();
                        }
                        else if (_mode == "normal" && LastMethod == "miIO.info") Send(Response(id, ts, "{\"model\":\"test.model\"}"), remote);
                        else if (_mode == "malformed" && n == 1) Send(new byte[48], remote);
                        else if (_mode == "error") Send(ErrorResponse(id, ts), remote);
                        else if (_mode == "garbage") Send(new byte[48], remote);
                        else if (_mode == "wrong") { Send(Response(id + 500, ts, "[\"off\"]"), remote); Send(Response(id, ts, "[\"on\"]"), remote); }
                        else if (_mode == "empty") Send(MiIoClient.BuildPacket("", _token, _key, _iv, DeviceId, ts), remote);
                        else if (_mode == "staleempty") { Send(MiIoClient.BuildPacket("", _token, _key, _iv, DeviceId, ts - 20), remote); Send(Response(id, ts, "[\"on\"]"), remote); }
                        else if (_mode == "wrongdid") Send(ResponseWithDid(id, ts, "[\"on\"]", DeviceId + 1), remote);
                        else if (_mode == "stalets") Send(Response(id, ts - 20, "[\"on\"]"), remote);
                        else if (_mode == "sentstampminus1") Send(Response(id, ts - 1, "[\"on\"]"), remote);
                        else Send(Response(id, ts, "[\"on\"]"), remote);
                    }
                    catch (SocketException) { if (!_running) return; }
                    catch (ObjectDisposedException) { return; }
                    catch { }
                }
            }

            private byte[] Response(int id, long ts, string result)
            {
                return MiIoClient.BuildPacket("{\"id\":" + id.ToString() + ",\"result\":" + result + "}", _token, _key, _iv, DeviceId, ts);
            }

            private byte[] ResponseWithDid(int id, long ts, string result, long did)
            {
                return MiIoClient.BuildPacket("{\"id\":" + id.ToString() + ",\"result\":" + result + "}", _token, _key, _iv, did, ts);
            }

            private byte[] ErrorResponse(int id, long ts)
            {
                return MiIoClient.BuildPacket("{\"id\":" + id.ToString() + ",\"error\":{\"code\":-1,\"message\":\"boom\"}}", _token, _key, _iv, DeviceId, ts);
            }

            internal static byte[] Hello(long ts)
            {
                byte[] b = new byte[32];
                b[0] = 0x21; b[1] = 0x31; b[2] = 0x00; b[3] = 0x20;
                WriteBe32(b, 8, DeviceId); WriteBe32(b, 12, ts);
                return b;
            }

            private int RequestId(byte[] packet)
            {
                using (Aes aes = Aes.Create())
                {
                    aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    aes.Key = _key; aes.IV = _iv;
                    byte[] cipher = new byte[packet.Length - 32];
                    Array.Copy(packet, 32, cipher, 0, cipher.Length);
                    byte[] plain;
                    using (ICryptoTransform t = aes.CreateDecryptor()) plain = t.TransformFinalBlock(cipher, 0, cipher.Length);
                    string text = Encoding.UTF8.GetString(plain).Replace("\0", "").Trim();
                    Match method = Regex.Match(text, "\"method\"\\s*:\\s*\"([^\"]+)\"");
                    if (method.Success)
                    {
                        LastMethod = method.Groups[1].Value;
                        if (FirstMethod == null) FirstMethod = LastMethod;
                        if (LastMethod.StartsWith("set_", StringComparison.Ordinal)) SawWriteMethod = true;
                    }
                    Match pm = Regex.Match(text, "\"params\"\\s*:\\s*(\\[[^\\]]*\\])");
                    if (pm.Success) LastParams = pm.Groups[1].Value;
                    Match m = Regex.Match(text, "\"id\"\\s*:\\s*(\\d+)");
                    if (!m.Success) throw new IOException("request id missing");
                    return int.Parse(m.Groups[1].Value);
                }
            }

            private void Send(byte[] packet, IPEndPoint remote) { _udp.Send(packet, packet.Length, remote); }
            internal static long Be32(byte[] b, int o) { return ((long)b[o] << 24) | ((long)b[o + 1] << 16) | ((long)b[o + 2] << 8) | b[o + 3]; }
            internal static void WriteBe32(byte[] b, int o, long v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
            internal static byte[] ConvertHex(string s) { byte[] b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16); return b; }
            internal static byte[] Md5(byte[] b) { using (MD5 m = MD5.Create()) return m.ComputeHash(b); }
            internal static byte[] Concat(byte[] a, byte[] b) { byte[] c = new byte[a.Length + b.Length]; Array.Copy(a, 0, c, 0, a.Length); Array.Copy(b, 0, c, a.Length, b.Length); return c; }

            public void Dispose()
            {
                _running = false;
                try { _udp.Close(); } catch { }
                try { _thread.Join(1000); } catch { }
            }
        }
    }
}
