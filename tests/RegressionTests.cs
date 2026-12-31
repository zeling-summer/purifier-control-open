using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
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
            Run("ui compact form shell", TestUiCompactFormShell);
            Run("ui compact game views", TestUiCompactGameViews);
            Run("ui compact process picker", TestUiCompactProcessPicker);
            Run("ui text contrast", TestUiTextContrast);
            Run("ui popup placement", TestUiPopupPlacement);
            Run("config concurrent access", TestConfigConcurrency);
            Run("config reload and recovery", TestConfigReloadAndRecovery);
            Run("app data path resolution", TestAppPathResolution);
            Run("credential store protects connection", TestCredentialStoreProtectsConnection);
            Run("connection tester validates and connects", TestConnectionTesterValidationAndSuccess);
            Run("connection wizard inline validation", TestConnectionWizardInlineValidation);
            Run("lan discovery reply parsing", TestLanDiscoveryReplyParsing);
            Run("lan discovery loopback candidate", TestLanDiscoveryLoopbackCandidate);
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
            Run("controller queued commands", TestControllerCommands);
            Run("manual command executes on control path", TestManualCommandExecution);
            Run("sensor helper terminates a hung child", TestHungChildTimeout);
            Run("miIO normal response", delegate { TestMiIo("normal", delegate(MiIoClient c) { Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "power result"); }); });
            Run("miIO ignores wrong transaction id", delegate { TestMiIo("wrong", delegate(MiIoClient c) { Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "matched response"); }); });
            Run("miIO accepts empty ACK", delegate { TestMiIo("empty", delegate(MiIoClient c) { c.SetPower(true); }); });
            Run("miIO ignores stale empty ACK", delegate { TestMiIo("staleempty", delegate(MiIoClient c) { Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "fresh response"); }); });
            Run("miIO rejects empty ACK for get_prop", delegate { TestMiIo("empty", delegate(MiIoClient c) { bool failed = false; try { c.GetProp(new[] { "power" }); } catch (IOException) { failed = true; } Check(failed, "get_prop requires a result array"); }); });
            Run("miIO retires socket after timeout", delegate { TestMiIo("delayed", delegate(MiIoClient c) { bool failed = false; try { c.GetProp(new[] { "power" }); } catch { failed = true; } Check(failed, "first call times out"); Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "second call gets a fresh response"); }); });
            Run("miIO retires socket after malformed packet", delegate { TestMiIo("malformed", delegate(MiIoClient c) { bool failed = false; try { c.GetProp(new[] { "power" }); } catch { failed = true; } Check(failed, "first call fails"); Check(c.GetProp(new[] { "power" })["power"].ToString() == "on", "second call reconnects"); }); });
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
            Run("miIO error response advances stamp", TestMiIoErrorResponseAdvancesStamp);
            Run("power-off fast validates ack", TestPowerOffFastValidatesAck);
            Run("gcu fan bridge split packets", TestGcuFanBridgeSplitPackets);
            Run("gcu fan bridge multi-byte length", TestGcuFanBridgeMultiByteLength);
            Run("rediscover skipped without known device id", TestRediscoverSkippedWithoutKnownDeviceId);
            Run("ui compact tray menu", TestUiCompactTrayMenu);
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

        private static string TempFile(string name)
        {
            string dir = Path.Combine(Path.GetTempPath(), "MiPurifierNextTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, name);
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
            Check(v.RingFraction > 0.9, "boost ring state");
            s.IsBoosting = false; s.Online = false;
            v = UiViewRules.Build(s, now);
            Check(v.StatusText.StartsWith("设备离线") && v.StatusTone == UiTone.Danger, "offline status");
            s.Online = true; s.State = PurifierState.Cool; s.SlowTemp = 63.4; s.CpuTemp = 72.0; s.GpuTemp = 65.0;
            s.CpuLoad = 32; s.GpuLoad = 18;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["power"] = "on"; s.LastStatus["filter1_life"] = 82; s.LastStatus["f1_hour"] = 3500; s.LastStatus["aqi"] = 18; s.LastStatus["humidity"] = 45;
            s.LastStatus["temp_dec"] = "246"; s.LastStatus["mode"] = "silent"; s.LastStatus["favorite_level"] = 4;
            s.LastStatus["motor1_speed"] = "352"; s.LastStatusTime = DateTime.Now;
            UiDataInput data = new UiDataInput();
            data.StrategyText = "两态温控"; data.HighThresholdText = "68°C"; data.LowThresholdText = "64°C"; data.FanLinkText = "30%";
            v = UiViewRules.Build(s, now, data, true);
            Check(v.ControlText == "自动温控中" && v.ControlDetailText == "正在自动调节", "run control summary");
            Check(v.StrategyText == "两态温控" && v.FanLinkText == "30%", "run strategy and fan link");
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
            Check(UiViewRules.TrayMenuItems.Length == 5 && UiViewRules.TrayMenuItems[0] == "游戏名单" && UiViewRules.TrayMenuItems[1] == "运行详情" && UiViewRules.TrayMenuItems[2] == "设置" && UiViewRules.TrayMenuItems[3] == "开机自启" && UiViewRules.TrayMenuItems[4] == "退出", "tray menu has five actions including settings without logs");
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
            s.LastStatusTime = DateTime.MinValue;
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "未同步", "sync text before first status");
            s.LastStatusTime = now.AddSeconds(-20);
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "刚刚", "sync text under a minute");
            s.LastStatusTime = now.AddMinutes(-5);
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "5 分钟前", "sync text minutes");
            s.LastStatusTime = now.AddHours(-3);
            v = UiViewRules.Build(s, now, data, true);
            Check(v.SyncText == "3 小时前", "sync text hours");
            UiMainView aged = v;
            s.LastStatusTime = now.AddSeconds(-10);
            UiMainView fresh = UiViewRules.Build(s, now, data, true);
            Check(!fresh.OverviewSameAs(aged) && !fresh.DeviceSameAs(aged), "sync text participates in page change detection");
            Check(fresh.RunSameAs(aged), "sync text does not invalidate the run page");

            s.SlowTemp = 69.2; s.CpuTemp = 72.0; s.GpuTemp = 54.0;
            s.LastStatus = new Dictionary<string, object>();
            s.LastStatus["mode"] = "favorite"; s.LastStatus["favorite_level"] = 4;
            s.LastStatus["motor1_speed"] = "352"; s.LastStatusTime = DateTime.Now; s.LastStatus["power"] = "on";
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
            s.LastStatus["mode"] = "silent"; s.LastStatusTime = DateTime.Now;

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
            s.LastStatusTime = DateTime.Now.AddSeconds(-(UiViewRules.StatusFreshSeconds + 5));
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
            Check(light.Background.ToArgb() == Color.FromArgb(0xF7, 0xF6, 0xF2).ToArgb(), "compact light background color");
            Check(light.Text.ToArgb() == Color.FromArgb(0x22, 0x23, 0x24).ToArgb(), "compact light text color");
            Check(light.Muted.ToArgb() == Color.FromArgb(0x5F, 0x61, 0x65).ToArgb(), "compact light muted color");
            Check(light.Line.ToArgb() == Color.FromArgb(0xE2, 0xE0, 0xDA).ToArgb(), "compact light line color");
            Check(dark.Background.ToArgb() == Color.FromArgb(0x18, 0x18, 0x17).ToArgb(), "compact dark background color");
            Check(dark.Text.ToArgb() == Color.FromArgb(0xEA, 0xE8, 0xE2).ToArgb(), "compact dark text color");
            Check(dark.Muted.ToArgb() == Color.FromArgb(0xA8, 0xA6, 0x9F).ToArgb(), "compact dark muted color");
            Check(dark.Line.ToArgb() == Color.FromArgb(0x2D, 0x2D, 0x2B).ToArgb(), "compact dark line color");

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
            s.LastStatus["filter1_life"] = 82; s.LastStatusTime = now;
            UiCompactState state = UiCompactState.Build(s, now);
            Check(state.Online && state.PowerKnown && state.PowerOn, "compact state reflects online power");
            Check(state.TempValue == "63°" && state.TempLabel == "CPU 温度", "compact state maps CPU temperature as the big number");
            Check(state.BottomLine == "PM2.5 18 优 · 24.6°C · 45% · 滤芯 82%", "compact state maps PM2.5, room, humidity and filter in the bottom summary");
            s.LastStatus["f1_hour"] = 3500;
            state = UiCompactState.Build(s, now);
            Check(state.BottomLine == "PM2.5 18 优 · 24.6°C · 45% · 滤芯 82%（119天）", "compact bottom line appends filter remaining days in parentheses");
            s.LastStatus["f1_hour"] = null;
            Check(state.Mode == UiPurifierMode.Auto && state.Level == 9, "compact state maps mode and level");
            Check(state.ControlsEnabled && state.PowerEnabled && !state.Dimmed, "compact state enables controls when online and on");
            Check(state.LevelText == "自动", "compact state labels device auto mode on the slider");
            s.LastStatus["mode"] = "silent";
            state = UiCompactState.Build(s, now);
            Check(state.LevelText == "静音" && state.Level == 9, "compact state labels sleep mode as 静音 while keeping the synced level");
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
            Check(state.ManualOverride && state.ManualText.Contains("恢复"), "compact state exposes manual restore entry");

            s.Online = false;
            state = UiCompactState.Build(s, now);
            Check(state.StatusText == "离线 · 重连" && state.ReconnectClickable && state.Dimmed && !state.ControlsEnabled, "compact state offline fallback");

            s.Online = true;
            s.ManualOverride = false;
            s.ManualPending = false;
            s.LastStatus["power"] = "off";
            state = UiCompactState.Build(s, now);
            Check(state.PowerKnown && !state.PowerOn && state.PowerEnabled && !state.ControlsEnabled && state.Dimmed, "compact state power off disables modes but allows power button");
            Check(state.StatusText == "已关闭" && state.TempValue == "--" && state.BottomLine == "PM2.5 -- · -- · -- · 滤芯 --", "compact state power off shows closed and placeholders");

            s.LastStatus["power"] = "on";
            s.LastStatusTime = now.AddSeconds(-(UiViewRules.StatusFreshSeconds + 5));
            state = UiCompactState.Build(s, now);
            Check(state.Dimmed && !state.ControlsEnabled && state.TempValue == "--" && state.BottomLine == "PM2.5 -- · -- · -- · 滤芯 --", "compact state stale data falls back to placeholders");

            s.LastStatusTime = DateTime.MinValue;
            state = UiCompactState.Build(s, now);
            Check(!state.Dimmed && state.ControlsEnabled && state.TempValue != "--", "compact state keeps last status as placeholder while a command invalidates the cache");

            s.LastStatus = null;
            state = UiCompactState.Build(s, now);
            Check(state.TempValue == "--" && state.BottomLine == "PM2.5 -- · -- · -- · 滤芯 --", "compact state missing data fallbacks");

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
            Check(UiCompactForm.LogicalWidth == 300 && UiCompactForm.LogicalHeight == 168, "compact form logical size");
            using (UiCompactForm form = new UiCompactForm())
            {
                UiCompactState state = new UiCompactState();
                state.Online = true; state.PowerKnown = true; state.PowerOn = true;
                state.ControlsEnabled = true; state.PowerEnabled = true;
                state.Mode = UiPurifierMode.Favorite; state.Level = 11;
                state.StatusText = "在线"; state.TempValue = "45°"; state.TempLabel = "CPU 温度";
                state.BottomLine = "PM2.5 12 优 · 24°C · 48% · 滤芯 76%";
                form.UpdateState(state);
                Check(form.FavoriteButton.Selected && !form.SleepButton.Selected && !form.AutoButton.Selected, "compact form binds mode selection");
                Check(form.LevelSlider.Value == 11 && form.LevelSlider.Enabled && form.LevelSlider.Dimmed && form.LevelSlider.ValueVisible, "compact form dims the slider in auto control but keeps it adjustable");
                state.ManualOverride = true;
                form.UpdateState(state);
                Check(form.LevelSlider.Value == 11 && form.LevelSlider.Enabled && !form.LevelSlider.Dimmed, "compact form lights the slider after switching to manual control");
                Check(form.SleepButton.Enabled && form.FavoriteButton.Enabled && form.AutoButton.Enabled, "compact form enables mode buttons when online");
                Check(form.View == UiCompactView.Control, "compact form starts in control view");
                form.LayoutControls();
                Check(form.LevelSlider.Left == 0 && form.LevelSlider.Width == form.Width, "compact slider spans the full compact window width");
                Check(form.LevelSlider.Top + form.LevelSlider.Height <= 146, "compact slider stays above the bottom summary line");
                Check(form.SleepButton.Left == 103 && form.SleepButton.Top == 84 && form.FavoriteButton.Left == 137 && form.AutoButton.Left == 171, "compact mode buttons are centered below the temperature caption");

                UiCompactState offState = new UiCompactState();
                offState.StatusText = "离线 · 重连";
                form.UpdateState(offState);
                Check(!form.SleepButton.Enabled && !form.FavoriteButton.Enabled && !form.AutoButton.Enabled && !form.LevelSlider.Enabled, "compact form disables device controls offline");
                form.UpdateState(state);

                form.ShowGameListView();
                Check(form.IsGameListView && form.View == UiCompactView.GameList, "compact form switches to game list in place");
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
                Check(form.View == UiCompactView.Control && !form.IsGameListView, "compact form returns to control view");

                int hides = 0;
                form.HideRequested += delegate { hides++; };
                form.Dismiss();
                Check(hides == 1 && !form.Visible, "compact form dismiss raises hide request and hides");
            }
        }
        private static List<GameRule> CloneRules(IList<GameRule> rules)
        {
            List<GameRule> copy = new List<GameRule>();
            for (int i = 0; i < rules.Count; i++) copy.Add(rules[i].Clone());
            return copy;
        }

        private static void TestUiCompactTrayMenu()
        {
            using (UiCompactTrayMenuForm menu = new UiCompactTrayMenuForm())
            {
                Check(menu.GamesButton.Text == "游戏名单" && menu.DetailsButton.Text == "运行详情" && menu.SettingsButton.Text == "设置" && menu.ExitButton.Text == "退出", "compact tray menu exposes list, details, settings and exit");
                menu.SetAutostart(true);
                Check(menu.AutostartButton.Text.Contains("开"), "autostart menu shows enabled state");
                menu.SetAutostart(false);
                Check(menu.AutostartButton.Text.Contains("关"), "autostart menu shows disabled state");
                menu.LayoutControls();
                Check(menu.SettingsButton.Top == 71 && menu.SettingsButton.Height == 32 && menu.ClientSize.Height == 177, "settings menu fits the five-item tray layout");
                foreach (Control control in menu.Controls) Check((control.Text ?? "").IndexOf("日志", StringComparison.Ordinal) < 0, "compact tray menu has no log entry");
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
                Check(policy.GameCooldownUntil > DateTime.Now.AddSeconds(5), "temp2 game lock publishes shared cooldown timestamp");
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private static void TestGameDetectorNormalization()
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
                    "\"manualHoldMinutes\":10,\"favoriteLevel\":4,\"lowLevel\":1,\"gameCooldownSec\":10," +
                    "\"fanStaleSec\":20},\"games\":{\"processes\":[]}}", Encoding.UTF8);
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
                Check(reloaded.ManualSuppressUntil > DateTime.Now.AddSeconds(10), "restore grants automatic takeover window");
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
                    bool handled = (bool)step.Invoke(ctl, new object[] { DateTime.Now, status });
                    Check(handled && device.LastMethod == "set_power" && device.LastParams.Contains("off"), "manual power command routed to device");
                    Check(ctl.GetSnapshot().ManualOverride && ctl.GetSnapshot().ManualPending, "manual command waits for device confirmation");
                    status["power"] = "off"; step.Invoke(ctl, new object[] { DateTime.Now, status });
                    Check(!ctl.GetSnapshot().ManualPending, "matching device state clears pending confirmation");
                    status["power"] = "on"; status["mode"] = "favorite"; status["favorite_level"] = 4;
                    ctl.ManualSetFavoriteLevel(7);
                    step.Invoke(ctl, new object[] { DateTime.Now, status });
                    Check(device.LastMethod == "set_level_favorite" && device.LastParams.Contains("7"), "manual favorite level routed to device");
                    status["favorite_level"] = 7; step.Invoke(ctl, new object[] { DateTime.Now, status });
                    Check(!ctl.GetSnapshot().ManualPending, "favorite level confirmation clears pending");
                    ctl.ResumeAutomaticControl();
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
                    FieldInfo timeField = typeof(Controller).GetField("_lastStatusTime", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo cycle = typeof(Controller).GetMethod("Cycle", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(devField != null && timeField != null && cycle != null, "status cache seams exist");
                    devField.SetValue(ctl, client);
                    ctl.Online = true;

                    cycle.Invoke(ctl, null);
                    int req1 = device.Requests;
                    Check(req1 >= 1, "first cycle reads status from device");
                    DateTime t1 = (DateTime)timeField.GetValue(ctl);
                    Check(t1 != DateTime.MinValue, "first cycle records status time");

                    Thread.Sleep(50);
                    cycle.Invoke(ctl, null);
                    Check(device.Requests == req1, "cycle inside cache window hits cache without device read");
                    Check((DateTime)timeField.GetValue(ctl) == t1, "cache hit does not move LastStatusTime");

                    timeField.SetValue(ctl, DateTime.Now.AddSeconds(-10));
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
                Check(!Controller.SkipWithoutTemperature(null, false, "cs2.exe", false, false, gameDecision), "game-lock decision is not skipped without temperature");
                PolicyDecision plain = new PolicyDecision { State = PurifierState.Cool, Source = "temp2", ForceNow = false };
                Check(Controller.SkipWithoutTemperature(null, false, null, false, false, plain), "no temperature and no basis is skipped");
                Check(!Controller.SkipWithoutTemperature(50.0, false, null, false, false, plain), "temperature present is not skipped");
                Check(!Controller.SkipWithoutTemperature(null, false, null, true, false, plain), "game cooldown keeps decision without temperature");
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

        private static void TestConnectionWizardInlineValidation()
        {
            using (ConnectionWizardForm form = new ConnectionWizardForm(new ConnectionTester(), "已保存的连接信息无法读取，请重新录入设备令牌。"))
            {
                Check(form.DeviceList.TabIndex == 0 && form.RescanButton.TabIndex == 1 &&
                      form.AddressBox.TabIndex == 2 && form.TokenBox.TabIndex == 3 &&
                      form.ConnectButton.TabIndex == 4 && form.LaterButton.TabIndex == 5,
                      "wizard tab order follows discovery, field and action order");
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
                Check(form.StatusLabel.Text.Contains("无法读取"), "saved credential notice is shown on open");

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
                FieldInfo offlineField = typeof(Controller).GetField("_offlineSince", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo startedField = typeof(Controller).GetField("_startedAt", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo lastDiscoverField = typeof(Controller).GetField("_lastDiscoverAt", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo rediscover = typeof(Controller).GetMethod("TryRediscover", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(offlineField != null && startedField != null && lastDiscoverField != null && rediscover != null, "address rediscovery seams exist");
                DateTime now = DateTime.Now;
                offlineField.SetValue(ctl, now.AddSeconds(-1000));
                startedField.SetValue(ctl, now.AddSeconds(-1000));
                lastDiscoverField.SetValue(ctl, DateTime.MinValue);
                rediscover.Invoke(ctl, new object[] { now });
                Check(seenDeviceId == 0x12345678L, "rediscovery searches for saved device id");
                Check(ctl.Connection.Address == "192.0.2.77", "rediscovery updates runtime address");
                Check(store.Load().Address == "192.0.2.77", "rediscovery updates encrypted address atomically");
                Check(!File.ReadAllText(cfgPath, Encoding.UTF8).Contains("192.0.2.77"), "rediscovery does not write address to config");
                ctl.SetConnection(original.WithAddress("192.0.2.10"), false);
                FieldInfo deviceField = typeof(Controller).GetField("_device", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(deviceField != null, "device seam exists for rediscovery fallback");
                deviceField.SetValue(ctl, new MiIoClient("127.0.0.1", original.Token, 100));
                offlineField.SetValue(ctl, now.AddSeconds(-1000)); startedField.SetValue(ctl, now.AddSeconds(-1000)); lastDiscoverField.SetValue(ctl, DateTime.MinValue);
                rediscover.Invoke(ctl, new object[] { now });
                Check(ctl.Connection.Address == "192.0.2.77", "failed client with unknown id still rediscovers saved device id");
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
            Check(state.StatusText == "未连接 · 设置" && !state.ConnectionConfigured && state.ReconnectClickable,
                "unconfigured offline state points user to settings");

            using (UiCompactForm form = new UiCompactForm())
            {
                form.SetThemeOverride(true);
                form.SetConnectionConfigured(false);
                form.UpdateState(offline, now);
                form.LayoutControls();
                Check(form.SettingsButton.Text == "设置", "main window exposes visible settings link");
                Check(form.SettingsButton.Left >= form.AutoButton.Right && form.SettingsButton.Right <= 300,
                    "settings link fits beside mode controls");

                int settingsClicks = 0;
                int reconnectClicks = 0;
                form.SettingsClicked += delegate { settingsClicks++; };
                form.ReconnectClicked += delegate { reconnectClicks++; };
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
                    Application.DoEvents();
                }
                finally
                {
                    try { form.Hide(); } catch { }
                    Program.AllowClose = oldAllow;
                }
                Check(settingsClicks == 2 && reconnectClicks == 0, "unconfigured status and settings link open settings, not reconnect");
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
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-32000, -32000);
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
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
                    int fanIndex = -1;
                    for (int i = 0; i < form.StrategyBox.Items.Count; i++)
                        if (form.StrategyBox.Items[i].ToString().Contains("风扇桥接")) fanIndex = i;
                    Check(fanIndex >= 0, "fan bridge strategy is available");
                    form.StrategyBox.SelectedIndex = fanIndex;
                    form.HighThresholdBox.Value = 75m;
                    form.LowThresholdBox.Value = 65m;
                    form.RetryIntervalBox.Value = 31m;
                    Check(form.SaveAdvancedSettings(), "fan strategy settings save succeeds");
                    AppConfig fanCfg = new AppConfig(cfgPath);
                    Check(fanCfg.GetStr("control.strategy", "") == "fan" && fanCfg.GetNum("control.stHighOnC", 0) == 75 &&
                          fanCfg.GetNum("control.stLowOnC", 0) == 65, "fan strategy writes its own threshold keys");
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
                        Check(emptyForm.StrategyBox.SelectedItem.ToString().Contains("智能温控"),
                            "empty config uses the controller's default smart strategy");
                        Check(emptyForm.HighThresholdBox.Value == 72m && emptyForm.LowThresholdBox.Value == 66m,
                            "empty config loads smart-strategy threshold defaults");
                        emptyForm.HighThresholdBox.Value = 74m;
                        emptyForm.LowThresholdBox.Value = 65m;
                        emptyForm.RetryIntervalBox.Value = 41m;
                        emptyForm.LogKeepDaysBox.Value = 10m;
                        using (FileStream hold = new FileStream(emptyPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            Check(!emptyForm.SaveAdvancedSettings() && emptyForm.AdvancedStatusLabel.Text.Contains("恢复"),
                                "failed config save reports rollback");
                        }
                        Check(emptyCfg.GetStr("control.strategy", "") == "temp" &&
                              emptyCfg.GetNum("control.stHighOnC", 0) == 72 && emptyCfg.GetNum("control.stLowOnC", 0) == 66 &&
                              emptyCfg.GetInt("lifecycle.retryIntervalSec", 0) == 30 && emptyCfg.GetInt("logging.keepDays", 0) == 14,
                              "failed save restores in-memory config values");
                        Check(emptyForm.SaveAdvancedSettings(), "same settings save after config becomes writable");
                        AppConfig savedEmpty = new AppConfig(emptyPath);
                        Check(savedEmpty.GetStr("control.strategy", "") == "temp" &&
                              savedEmpty.GetNum("control.stHighOnC", 0) == 74 && savedEmpty.GetNum("control.stLowOnC", 0) == 65,
                              "smart-strategy thresholds persist under their own keys");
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
            Check(programText.Contains("SystemEvents.SessionEnding -= _sessionEndingHandler"), "session ending handler is unsubscribed on exit");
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
                SessionWatch.UpdateEndpoint("", "", true);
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
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeDevice.TokenHex, true, logPath, device.Port);
                }
                string log = File.ReadAllText(logPath);
                Check(log.Contains("power-off failed"), "garbage replies never count as power-off success");
                Check(!log.Contains("power-off ok"), "garbage replies do not log ok");

                string log2 = Path.Combine(dir, "session-hook2.log");
                using (FakeDevice device = new FakeDevice("normal", 180))
                {
                    MiIoClient.SendPowerOffFast("127.0.0.1", FakeDevice.TokenHex, true, log2, device.Port);
                }
                string logOk = File.ReadAllText(log2);
                Check(logOk.Contains("power-off ok"), "valid ack logs power-off ok");
                Check(!logOk.Contains("power-off failed"), "valid ack does not log failure");
                Check(!logOk.Contains(FakeDevice.TokenHex) && !logOk.Contains("did=") && !logOk.Contains("127.0.0.1"), "power-off log omits token, device id and address");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        private static byte[] BuildFanPublishPacket(string payload)
        {
            byte[] topic = Encoding.UTF8.GetBytes("System/FanInfo");
            byte[] body = Encoding.UTF8.GetBytes(payload);
            List<byte> list = new List<byte>();
            list.Add(0x30);
            int len = 2 + topic.Length + body.Length;
            do { byte d = (byte)(len % 128); len /= 128; if (len > 0) d |= 0x80; list.Add(d); } while (len > 0);
            list.Add((byte)(topic.Length >> 8)); list.Add((byte)(topic.Length & 0xFF));
            list.AddRange(topic); list.AddRange(body);
            return list.ToArray();
        }

        private static void TestGcuFanBridgeSplitPackets()
        {
            GcuFanBridge bridge = new GcuFanBridge();
            MethodInfo append = typeof(GcuFanBridge).GetMethod("AppendAndProcess", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(append != null, "gcu fan bridge buffer seam exists");
            byte[] pkt = BuildFanPublishPacket("{\"CpuFanDuty\":33,\"CpuFanRpm\":2073}");
            int cut = pkt.Length / 2;
            byte[] part1 = new byte[cut]; Array.Copy(pkt, 0, part1, 0, cut);
            byte[] part2 = new byte[pkt.Length - cut]; Array.Copy(pkt, cut, part2, 0, part2.Length);
            append.Invoke(bridge, new object[] { part1, cut });
            Check(bridge.CpuDuty == -1, "partial MQTT packet is not consumed");
            append.Invoke(bridge, new object[] { part2, part2.Length });
            Check(bridge.CpuDuty == 33 && bridge.CpuRpm == 2073, "MQTT packet split across reads parses after the rest arrives");
        }

        private static void TestGcuFanBridgeMultiByteLength()
        {
            GcuFanBridge bridge = new GcuFanBridge();
            MethodInfo append = typeof(GcuFanBridge).GetMethod("AppendAndProcess", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(append != null, "gcu fan bridge buffer seam exists");
            string payload = "{\"CpuFanDuty\":44,\"CpuFanRpm\":1500,\"Pad\":\"" + new string('x', 120) + "\"}";
            byte[] pkt = BuildFanPublishPacket(payload);
            Check(pkt.Length > 127, "fixture packet uses multi-byte MQTT length");
            append.Invoke(bridge, new object[] { pkt, pkt.Length });
            Check(bridge.CpuDuty == 44 && bridge.CpuRpm == 1500, "multi-byte MQTT remaining length parses");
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
                offlineField.SetValue(ctl, DateTime.Now.AddSeconds(-1000));
                startedField.SetValue(ctl, DateTime.Now.AddSeconds(-1000));
                lastDiscoverField.SetValue(ctl, DateTime.MinValue);
                Stopwatch sw = Stopwatch.StartNew();
                rediscover.Invoke(ctl, new object[] { DateTime.Now });
                sw.Stop();
                Check(sw.ElapsedMilliseconds < 200, "broadcast discovery skipped while device id is unknown");
                Check(cfg.GetStr("device.ip", "") == "127.0.0.1", "unknown device id does not rewrite configured ip");
                ctl.StopSilent();
            }
            finally { try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { } }
        }
        private sealed class FakeDevice : IDisposable
        {
            public const string TokenHex = "00112233445566778899aabbccddeeff";
            private const long DeviceId = 0x12345678L;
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
                        else if (_mode == "malformed" && n == 1) Send(new byte[48], remote);
                        else if (_mode == "error" && n == 1) Send(ErrorResponse(id, ts), remote);
                        else if (_mode == "garbage") Send(new byte[48], remote);
                        else if (_mode == "wrong") { Send(Response(id + 500, ts, "[\"off\"]"), remote); Send(Response(id, ts, "[\"on\"]"), remote); }
                        else if (_mode == "empty") Send(MiIoClient.BuildPacket("", _token, _key, _iv, DeviceId, ts), remote);
                        else if (_mode == "staleempty") { Send(MiIoClient.BuildPacket("", _token, _key, _iv, DeviceId, ts - 20), remote); Send(Response(id, ts, "[\"on\"]"), remote); }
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

            private byte[] ErrorResponse(int id, long ts)
            {
                return MiIoClient.BuildPacket("{\"id\":" + id.ToString() + ",\"error\":{\"code\":-1,\"message\":\"boom\"}}", _token, _key, _iv, DeviceId, ts);
            }

            private static byte[] Hello(long ts)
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
                    if (method.Success) LastMethod = method.Groups[1].Value;
                    Match pm = Regex.Match(text, "\"params\"\\s*:\\s*(\\[[^\\]]*\\])");
                    if (pm.Success) LastParams = pm.Groups[1].Value;
                    Match m = Regex.Match(text, "\"id\"\\s*:\\s*(\\d+)");
                    if (!m.Success) throw new IOException("request id missing");
                    return int.Parse(m.Groups[1].Value);
                }
            }

            private void Send(byte[] packet, IPEndPoint remote) { _udp.Send(packet, packet.Length, remote); }
            private static long Be32(byte[] b, int o) { return ((long)b[o] << 24) | ((long)b[o + 1] << 16) | ((long)b[o + 2] << 8) | b[o + 3]; }
            private static void WriteBe32(byte[] b, int o, long v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
            private static byte[] ConvertHex(string s) { byte[] b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16); return b; }
            private static byte[] Md5(byte[] b) { using (MD5 m = MD5.Create()) return m.ComputeHash(b); }
            private static byte[] Concat(byte[] a, byte[] b) { byte[] c = new byte[a.Length + b.Length]; Array.Copy(a, 0, c, 0, a.Length); Array.Copy(b, 0, c, a.Length, b.Length); return c; }

            public void Dispose()
            {
                _running = false;
                try { _udp.Close(); } catch { }
                try { _thread.Join(1000); } catch { }
            }
        }
    }
}
