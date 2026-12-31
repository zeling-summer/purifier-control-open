using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MiPurifierNext.Ui
{
    public enum UiTone { Neutral = 0, Success = 1, Warning = 2, Danger = 3 }
    public enum UiButtonKind { Primary = 0, Secondary = 1, Ghost = 2, Danger = 3 }

    public enum UiPurifierMode { Unknown = 0, Auto = 1, Sleep = 2, Favorite = 3, Other = 4 }

    public sealed class UiDataInput
    {
        public string StrategyText = "两态温控";
        public string HighThresholdText = "68°C";
        public string LowThresholdText = "64°C";
        public string FanLinkText = "--";
        public double AreaBase = 10.7;
        public double AreaStep = 1.26;
    }

    public sealed class UiMainView
    {
        public bool Online;
        public string TempText = "--";
        public string ModeText = "等待状态";
        public string StatusText = "正在连接";
        public UiTone StatusTone = UiTone.Neutral;
        public string PauseText = "暂停 30 分钟";
        public string BoostText = "强风助推 30 分钟";
        public bool PauseActive;
        public bool BoostActive;
        public double RingFraction = 0.32;

        public string ControlText = "正在连接";
        public string ControlDetailText = "";
        public string StrategyText = "--";
        public string GameLockText = "未触发";
        public string FanLinkText = "--";
        public string SlowValueText = "--";
        public string CpuTempText = "--";
        public string GpuTempText = "--";
        public string CpuLoadText = "--";
        public string GpuLoadText = "--";
        public string HighThresholdText = "--";
        public string LowThresholdText = "--";
        public string SyncText = "未同步";
        public string ModeSummaryText = "--";
        public string CpuDeltaText = "";
        public string GpuDeltaText = "";

        public string Pm25ValueText = "--";
        public string Pm25GradeText = "";
        public string FilterText = "--";
        public int FilterPercent = -1;
        public int FilterDays = -1;
        public string FilterDaysText = "";
        public string HumidityText = "--";
        public string RoomTempText = "--";
        public string OnlineText = "离线";
        public string DeviceModeText = "--";
        public string GearText = "--";
        public string RpmText = "--";
        public string DeviceBadgeText = "设备离线";
        public bool ManualOverride;
        public bool ManualPending;
        public int ManualTargetKind;
        public bool ManualTargetPowerOn;
        public string ManualTargetMode = "";
        public int ManualTargetFavoriteLevel = -1;
        public UiPurifierMode PurifierMode = UiPurifierMode.Unknown;
        public bool PurifierPowerKnown;
        public bool PurifierPowerOn;
        public int FavoriteLevel = -1;
        public string FavoriteAreaText = "--";
        public string PowerActionText = "开启";
        public bool GameActive;
        public string GameNameText = "";

        public bool OverviewSameAs(UiMainView o)
        {
            return o != null &&
                Online == o.Online &&
                string.Equals(TempText, o.TempText, StringComparison.Ordinal) &&
                string.Equals(ModeText, o.ModeText, StringComparison.Ordinal) &&
                string.Equals(StatusText, o.StatusText, StringComparison.Ordinal) &&
                StatusTone == o.StatusTone &&
                string.Equals(PauseText, o.PauseText, StringComparison.Ordinal) &&
                string.Equals(BoostText, o.BoostText, StringComparison.Ordinal) &&
                PauseActive == o.PauseActive && BoostActive == o.BoostActive &&
                Math.Abs(RingFraction - o.RingFraction) < 0.0001 &&
                string.Equals(SyncText, o.SyncText, StringComparison.Ordinal) &&
                string.Equals(ModeSummaryText, o.ModeSummaryText, StringComparison.Ordinal);
        }

        public bool RunSameAs(UiMainView o)
        {
            return o != null &&
                string.Equals(ControlText, o.ControlText, StringComparison.Ordinal) &&
                string.Equals(ControlDetailText, o.ControlDetailText, StringComparison.Ordinal) &&
                string.Equals(StrategyText, o.StrategyText, StringComparison.Ordinal) &&
                string.Equals(GameLockText, o.GameLockText, StringComparison.Ordinal) &&
                string.Equals(FanLinkText, o.FanLinkText, StringComparison.Ordinal) &&
                string.Equals(SlowValueText, o.SlowValueText, StringComparison.Ordinal) &&
                string.Equals(CpuTempText, o.CpuTempText, StringComparison.Ordinal) &&
                string.Equals(GpuTempText, o.GpuTempText, StringComparison.Ordinal) &&
                string.Equals(CpuLoadText, o.CpuLoadText, StringComparison.Ordinal) &&
                string.Equals(GpuLoadText, o.GpuLoadText, StringComparison.Ordinal) &&
                string.Equals(HighThresholdText, o.HighThresholdText, StringComparison.Ordinal) &&
                string.Equals(LowThresholdText, o.LowThresholdText, StringComparison.Ordinal) &&
                string.Equals(CpuDeltaText, o.CpuDeltaText, StringComparison.Ordinal) &&
                string.Equals(GpuDeltaText, o.GpuDeltaText, StringComparison.Ordinal);
        }

        public bool DeviceSameAs(UiMainView o)
        {
            return o != null &&
                string.Equals(Pm25ValueText, o.Pm25ValueText, StringComparison.Ordinal) &&
                string.Equals(Pm25GradeText, o.Pm25GradeText, StringComparison.Ordinal) &&
                string.Equals(FilterText, o.FilterText, StringComparison.Ordinal) &&
                FilterPercent == o.FilterPercent &&
                string.Equals(FilterDaysText, o.FilterDaysText, StringComparison.Ordinal) &&
                string.Equals(HumidityText, o.HumidityText, StringComparison.Ordinal) &&
                string.Equals(RoomTempText, o.RoomTempText, StringComparison.Ordinal) &&
                string.Equals(OnlineText, o.OnlineText, StringComparison.Ordinal) &&
                string.Equals(DeviceModeText, o.DeviceModeText, StringComparison.Ordinal) &&
                string.Equals(GearText, o.GearText, StringComparison.Ordinal) &&
                string.Equals(RpmText, o.RpmText, StringComparison.Ordinal) &&
                string.Equals(DeviceBadgeText, o.DeviceBadgeText, StringComparison.Ordinal) &&
                ManualOverride == o.ManualOverride && ManualPending == o.ManualPending &&
                ManualTargetKind == o.ManualTargetKind && ManualTargetPowerOn == o.ManualTargetPowerOn &&
                string.Equals(ManualTargetMode, o.ManualTargetMode, StringComparison.Ordinal) &&
                ManualTargetFavoriteLevel == o.ManualTargetFavoriteLevel &&
                PurifierMode == o.PurifierMode && PurifierPowerKnown == o.PurifierPowerKnown &&
                PurifierPowerOn == o.PurifierPowerOn && FavoriteLevel == o.FavoriteLevel &&
                string.Equals(FavoriteAreaText, o.FavoriteAreaText, StringComparison.Ordinal) &&
                string.Equals(PowerActionText, o.PowerActionText, StringComparison.Ordinal) &&
                string.Equals(SyncText, o.SyncText, StringComparison.Ordinal);
        }

        public bool SameAs(UiMainView o)
        {
            return o != null && GameActive == o.GameActive &&
                string.Equals(GameNameText, o.GameNameText, StringComparison.Ordinal) &&
                OverviewSameAs(o) && RunSameAs(o) && DeviceSameAs(o);
        }
    }

    public sealed class UiTrayPresentation
    {
        public bool UseDefaultIcon = true;
        public bool Dimmed;
        public int Temperature;
        public UiPurifierMode Mode = UiPurifierMode.Unknown;
        public string Tooltip = "等待状态";
    }
    public static class UiViewRules
    {
        public const int StatusFreshSeconds = 30;
        public static readonly string[] TrayMenuItems = new string[] { "游戏名单", "运行详情", "设置", "开机自启", "退出" };

        private static int RemainMinutes(DateTime now, DateTime until)
        {
            return Math.Max(1, (int)Math.Ceiling((until - now).TotalMinutes));
        }

        private static string ModeForSnapshot(ControllerSnapshot s)
        {
            if (s != null && s.LastStatus != null)
            {
                string power = MiIoClient.GetString(s.LastStatus, "power");
                if (string.Equals(power, "off", StringComparison.OrdinalIgnoreCase)) return "已关闭";
                string m = (MiIoClient.GetString(s.LastStatus, "mode") ?? "").Trim().ToLowerInvariant();
                if (m == "silent") return "睡眠模式";
                if (m == "auto") return "自动模式";
                if (m == "favorite") return "最爱模式";
            }
            if (s == null) return "等待状态";
            return s.State == PurifierState.Hot ? "强档模式" :
                   (s.State == PurifierState.Low ? "轻档模式" : "睡眠模式");
        }

        private static string Num(double? value, string suffix)
        {
            return value.HasValue ? value.Value.ToString("0.0", CultureInfo.InvariantCulture) + suffix : "--";
        }

        private static string SyncAgeText(DateTime last, DateTime now)
        {
            if (last == DateTime.MinValue) return "未同步";
            double sec = (now - last).TotalSeconds;
            if (sec < 0) sec = 0;
            if (sec < 60) return "刚刚";
            int min = (int)(sec / 60.0);
            if (min < 60) return min + " 分钟前";
            int hr = min / 60;
            if (hr < 24) return hr + " 小时前";
            return "已同步";
        }

        private static string JoinParts(params string[] parts)
        {
            string outText = "";
            for (int i = 0; i < parts.Length; i++)
            {
                string part = (parts[i] ?? "").Trim();
                if (part.Length == 0 || part == "--") continue;
                if (outText.Length > 0) outText += " · ";
                outText += part;
            }
            return outText.Length > 0 ? outText : "--";
        }

        private static string DeltaText(double? value, double? baseline)
        {
            if (!value.HasValue || !baseline.HasValue) return "";
            double d = value.Value - baseline.Value;
            if (Math.Abs(d) < 0.05) return "与慢中值持平";
            return (d > 0 ? "高于慢中值 " : "低于慢中值 ") + Math.Abs(d).ToString("0.0", CultureInfo.InvariantCulture) + "°C";
        }

        private static string Grade(int aqi)
        {
            if (aqi <= 35) return "优";
            if (aqi <= 75) return "良";
            if (aqi <= 115) return "轻度";
            if (aqi <= 150) return "中度";
            return "重度";
        }

        private static string DeviceMode(string mode)
        {
            if (string.IsNullOrEmpty(mode)) return "--";
            string m = mode.Trim().ToLowerInvariant();
            if (m == "silent") return "睡眠模式";
            if (m == "favorite") return "最爱模式";
            if (m == "auto") return "自动模式";
            if (m == "idle") return "待机";
            return mode;
        }

        public static UiMainView Build(ControllerSnapshot s, DateTime now)
        {
            return Build(s, now, null, true);
        }

        public static UiMainView Build(ControllerSnapshot s, DateTime now, UiDataInput data, bool includeDetails)
        {
            UiMainView v = new UiMainView();
            if (s == null) return v;
            data = data ?? new UiDataInput();
            v.Online = s.Online;
            v.ManualOverride = s.ManualOverride;
            v.ManualPending = s.ManualPending;
            v.ManualTargetKind = s.ManualTargetKind; v.ManualTargetPowerOn = s.ManualTargetPowerOn;
            v.ManualTargetMode = s.ManualTargetMode ?? ""; v.ManualTargetFavoriteLevel = s.ManualTargetFavoriteLevel;
            v.ModeText = ModeForSnapshot(s);
            v.TempText = s.SlowTemp.HasValue
                ? s.SlowTemp.Value.ToString("0.0", CultureInfo.InvariantCulture) : "--";
            v.SyncText = SyncAgeText(s.LastStatusTime, now);
            v.ControlText = "自动温控中";
            v.ControlDetailText = s.DryRun ? "只读影子模式" : "正在自动调节";
            if (s.IsPaused)
            {
                int m = RemainMinutes(now, s.HoldUntil);
                v.StatusText = "已暂停 · 剩 " + m + " 分";
                v.StatusTone = UiTone.Warning;
                v.PauseText = "恢复控制 · 剩 " + m + " 分";
                v.PauseActive = true;
                v.ControlText = "已暂停";
                v.ControlDetailText = "剩余 " + m + " 分钟";
            }
            else if (s.IsBoosting)
            {
                int m = RemainMinutes(now, s.BoostUntil);
                v.StatusText = "强风助推中 · 剩 " + m + " 分";
                v.StatusTone = UiTone.Warning;
                v.ControlText = "强风助推中";
                v.ControlDetailText = "剩余 " + m + " 分钟";
            }
            else if (s.GameActive && !string.IsNullOrEmpty(s.GameName))
            {
                v.StatusText = "游戏锁 · " + s.GameName;
                v.StatusTone = UiTone.Success;
                v.ControlText = "游戏锁";
                v.ControlDetailText = s.GameName;
            }
            else if (!s.Online)
            {
                v.StatusText = "设备离线 · 重试中";
                v.StatusTone = UiTone.Danger;
                v.ControlText = "设备离线";
                v.ControlDetailText = "正在重试连接";
            }
            else if (s.ManualOverride)
            {
                v.StatusText = s.ManualPending ? "正在应用手动命令" : "手动控制中";
                v.StatusTone = UiTone.Warning;
                v.ControlText = s.ManualPending ? "正在应用" : "手动控制中";
                v.ControlDetailText = s.ManualPending ? "等待设备确认" : "自动温控已暂停";
            }
            else if (s.DryRun)
            {
                v.StatusText = "在线";
                v.StatusTone = UiTone.Success;
                v.ControlText = "影子模式";
                v.ControlDetailText = "只读，不下发控制";
            }
            else
            {
                v.StatusText = "在线";
                v.StatusTone = UiTone.Success;
            }
            if (s.IsBoosting)
            {
                int m = RemainMinutes(now, s.BoostUntil);
                v.BoostText = "取消助推 · 剩 " + m + " 分";
                v.BoostActive = true;
            }
            if (s.IsBoosting) v.RingFraction = 0.94;
            else if (s.GameActive) v.RingFraction = 0.90;
            else if (s.State == PurifierState.Hot) v.RingFraction = 0.84;
            else if (s.State == PurifierState.Low) v.RingFraction = 0.58;
            else v.RingFraction = 0.32;

            v.StrategyText = data.StrategyText ?? "--";
            v.HighThresholdText = data.HighThresholdText ?? "--";
            v.LowThresholdText = data.LowThresholdText ?? "--";
            v.FanLinkText = data.FanLinkText ?? "--";
            v.GameLockText = (s.GameActive && !string.IsNullOrEmpty(s.GameName)) ? ("已命中 · " + s.GameName) : "未触发";
            v.GameActive = s.GameActive && !string.IsNullOrEmpty(s.GameName);
            v.GameNameText = s.GameName ?? "";
            v.SlowValueText = Num(s.SlowTemp, "°C");
            v.CpuTempText = Num(s.CpuTemp, "°C");
            v.GpuTempText = Num(s.GpuTemp, "°C");
            v.CpuLoadText = s.CpuLoad.HasValue ? s.CpuLoad.Value.ToString("0", CultureInfo.InvariantCulture) + "%" : "--";
            v.GpuLoadText = s.GpuLoad.HasValue ? s.GpuLoad.Value.ToString("0", CultureInfo.InvariantCulture) + "%" : "--";

            v.OnlineText = s.Online ? "在线" : "离线";
            v.DeviceBadgeText = s.Online ? "设备在线" : "设备离线";
            if (includeDetails)
            {
                Dictionary<string, object> st = s.LastStatus;
                if (s.Online && st != null)
                {
                    string power = MiIoClient.GetString(st, "power");
                    v.PurifierPowerKnown = !string.IsNullOrEmpty(power);
                    v.PurifierPowerOn = string.Equals(power, "on", StringComparison.OrdinalIgnoreCase);
                    v.PowerActionText = v.PurifierPowerOn ? "关闭" : "开启";
                    int fl = MiIoClient.GetInt(st, "filter1_life", -1);
                    if (fl >= 0) { v.FilterText = fl + "%"; v.FilterPercent = Math.Max(0, Math.Min(100, fl)); }
                    int fh = MiIoClient.GetInt(st, "f1_hour", -1);
                    if (v.FilterPercent >= 0 && fh > 0)
                    {
                        // 沿用设备整数百分比和全天运行口径，结果仅作预计。
                        v.FilterDays = v.FilterPercent * fh / 2400;
                        v.FilterDaysText = "预计还可使用 " + v.FilterDays + " 天";
                    }
                    int aqi = MiIoClient.GetInt(st, "aqi", -1);
                    if (aqi >= 0) { v.Pm25ValueText = aqi.ToString(CultureInfo.InvariantCulture); v.Pm25GradeText = Grade(aqi); }
                    int hum = MiIoClient.GetInt(st, "humidity", -1);
                    if (hum >= 0) v.HumidityText = hum + "%";
                    string ambS = MiIoClient.GetString(st, "temp_dec");
                    double amb;
                    if (!string.IsNullOrEmpty(ambS) && double.TryParse(ambS, NumberStyles.Float, CultureInfo.InvariantCulture, out amb))
                    {
                        if (amb > 100) amb = amb / 10.0;
                        v.RoomTempText = amb.ToString("0.0", CultureInfo.InvariantCulture) + "°C";
                    }
                    string rawMode = MiIoClient.GetString(st, "mode");
                    v.DeviceModeText = DeviceMode(rawMode);
                    string rawLower = (rawMode ?? "").Trim().ToLowerInvariant();
                    if (rawLower == "auto") v.PurifierMode = UiPurifierMode.Auto;
                    else if (rawLower == "silent") v.PurifierMode = UiPurifierMode.Sleep;
                    else if (rawLower == "favorite") v.PurifierMode = UiPurifierMode.Favorite;
                    else if (rawLower.Length > 0) v.PurifierMode = UiPurifierMode.Other;
                    int level = MiIoClient.GetInt(st, "favorite_level", -1);
                    v.FavoriteLevel = level;
                    if (string.Equals(rawMode, "silent", StringComparison.OrdinalIgnoreCase)) v.GearText = "静音";
                    else if (level >= 0) v.GearText = level + " 档";
                    if (level >= 0)
                        v.FavoriteAreaText = "约 " + (data.AreaBase + data.AreaStep * (level - 1)).ToString("0.0", CultureInfo.InvariantCulture) + "㎡";
                    if (s.ManualOverride)
                    {
                        if (!v.PurifierPowerOn) v.RingFraction = 0.0;
                        else if (v.PurifierMode == UiPurifierMode.Auto) v.RingFraction = 0.65;
                        else if (v.PurifierMode == UiPurifierMode.Favorite) v.RingFraction = 0.55 + 0.4 * Math.Max(0, Math.Min(17, level)) / 17.0;
                        else v.RingFraction = 0.32;
                    }
                    string rpm = MiIoClient.GetString(st, "motor1_speed");
                    if (!string.IsNullOrEmpty(rpm)) v.RpmText = rpm + " rpm";
                }
            }
            if (s.ManualOverride && s.ManualTargetKind != 0)
            {
                int tk = s.ManualTargetKind;
                if (tk == 1 || tk == 2)
                {
                    v.PurifierPowerKnown = true;
                    v.PurifierPowerOn = s.ManualTargetPowerOn;
                    v.PowerActionText = v.PurifierPowerOn ? "关闭" : "开启";
                    if (!v.PurifierPowerOn) v.ModeText = "已关闭";
                    else v.ModeText = v.PurifierMode == UiPurifierMode.Favorite ? "最爱模式" :
                                     (v.PurifierMode == UiPurifierMode.Auto ? "自动模式" : "睡眠模式");
                }
                else if (tk == 3)
                {
                    string tm = (s.ManualTargetMode ?? "").ToLowerInvariant();
                    if (tm == "auto") { v.PurifierMode = UiPurifierMode.Auto; v.ModeText = "自动模式"; v.DeviceModeText = "自动模式"; }
                    else if (tm == "silent") { v.PurifierMode = UiPurifierMode.Sleep; v.ModeText = "睡眠模式"; v.DeviceModeText = "睡眠模式"; v.GearText = "静音"; }
                    else if (tm == "favorite") { v.PurifierMode = UiPurifierMode.Favorite; v.ModeText = "最爱模式"; v.DeviceModeText = "最爱模式"; if (v.FavoriteLevel >= 0) v.GearText = v.FavoriteLevel + " 档"; }
                }
                else if (tk == 4)
                {
                    v.PurifierMode = UiPurifierMode.Favorite; v.ModeText = "最爱模式"; v.DeviceModeText = "最爱模式";
                    v.FavoriteLevel = s.ManualTargetFavoriteLevel;
                    v.GearText = v.FavoriteLevel + " 档";
                    v.FavoriteAreaText = "约 " + (data.AreaBase + data.AreaStep * (v.FavoriteLevel - 1)).ToString("0.0", CultureInfo.InvariantCulture) + "㎡";
                }
            }
            if (s.ManualOverride)
            {
                if (!v.PurifierPowerOn) v.RingFraction = 0.0;
                else if (v.PurifierMode == UiPurifierMode.Auto) v.RingFraction = 0.65;
                else if (v.PurifierMode == UiPurifierMode.Favorite) v.RingFraction = 0.55 + 0.4 * Math.Max(0, Math.Min(17, v.FavoriteLevel)) / 17.0;
                else v.RingFraction = 0.32;
            }
            string areaShort = v.FavoriteAreaText ?? "";
            if (areaShort.StartsWith("约 ", StringComparison.Ordinal)) areaShort = areaShort.Substring(2);
            v.ModeSummaryText = JoinParts(v.GearText, v.RpmText == "--" ? "" : "约 " + v.RpmText, areaShort);
            v.CpuDeltaText = DeltaText(s.CpuTemp, s.SlowTemp);
            v.GpuDeltaText = DeltaText(s.GpuTemp, s.SlowTemp);
            return v;
        }

        public static UiTrayPresentation BuildTrayPresentation(ControllerSnapshot s)
        {
            UiTrayPresentation p = new UiTrayPresentation();
            if (s == null) return p;
            bool degraded = false;
            if (!s.Online) { p.Tooltip = "设备离线 · --"; degraded = true; }
            else if (s.ManualPending) { p.Tooltip = "切换中 · --"; degraded = true; }
            else if (s.LastStatus == null || s.LastStatusTime == DateTime.MinValue ||
                (DateTime.Now - s.LastStatusTime).TotalSeconds > StatusFreshSeconds) { p.Tooltip = "等待状态"; degraded = true; }
            if (degraded)
            {
                // 掉线/切换中/等待：不换成应用图标，仍显示温度图标，只把整枚图标灰掉。
                UiPurifierMode dm = UiPurifierMode.Unknown;
                if (s.LastStatus != null)
                {
                    string dl = (MiIoClient.GetString(s.LastStatus, "mode") ?? "").Trim().ToLowerInvariant();
                    if (dl == "silent") dm = UiPurifierMode.Sleep;
                    else if (dl == "favorite") dm = UiPurifierMode.Favorite;
                    else if (dl == "auto") dm = UiPurifierMode.Auto;
                }
                if ((dm == UiPurifierMode.Sleep || dm == UiPurifierMode.Favorite || dm == UiPurifierMode.Auto) &&
                    s.SlowTemp.HasValue && !double.IsNaN(s.SlowTemp.Value) && !double.IsInfinity(s.SlowTemp.Value))
                {
                    p.Temperature = (int)Math.Round(s.SlowTemp.Value, MidpointRounding.AwayFromZero);
                    p.Mode = dm;
                    p.UseDefaultIcon = false;
                    p.Dimmed = true;
                }
                return p;
            }
            string power = MiIoClient.GetString(s.LastStatus, "power");
            if (string.Equals(power, "off", StringComparison.OrdinalIgnoreCase))
            {
                p.Tooltip = "已关闭";
                return p;
            }
            string rawMode = s.LastStatus == null ? null : MiIoClient.GetString(s.LastStatus, "mode");
            string rawLower = (rawMode ?? "").Trim().ToLowerInvariant();
            UiPurifierMode mode = UiPurifierMode.Unknown;
            string modeText = "等待状态";
            if (rawLower == "silent") { mode = UiPurifierMode.Sleep; modeText = "睡眠模式"; }
            else if (rawLower == "favorite") { mode = UiPurifierMode.Favorite; modeText = "最爱模式"; }
            else if (rawLower == "auto") { mode = UiPurifierMode.Auto; modeText = "自动模式"; }
            else if (rawLower.Length > 0) mode = UiPurifierMode.Other;
            if (mode == UiPurifierMode.Unknown || mode == UiPurifierMode.Other)
            {
                p.Tooltip = "等待状态";
                return p;
            }
            if (!s.SlowTemp.HasValue || double.IsNaN(s.SlowTemp.Value) || double.IsInfinity(s.SlowTemp.Value))
            {
                p.Tooltip = modeText + " · --";
                return p;
            }
            p.Temperature = (int)Math.Round(s.SlowTemp.Value, MidpointRounding.AwayFromZero);
            p.Mode = mode;
            p.UseDefaultIcon = false;
            p.Tooltip = modeText + " · " + p.Temperature.ToString(CultureInfo.InvariantCulture) + "°C";
            return p;
        }

        public static string BuildTrayTooltip(ControllerSnapshot s)
        {
            return BuildTrayPresentation(s).Tooltip;
        }

        public static string BuildTrayTooltip(UiMainView v)
        {
            if (v == null) return "等待状态";
            if (!v.Online) return "设备离线 · --";
            if (string.Equals(v.ModeText, "已关闭", StringComparison.Ordinal)) return "已关闭";
            if (v.PurifierMode == UiPurifierMode.Unknown || v.PurifierMode == UiPurifierMode.Other) return "等待状态";
            string mode;
            if (v.PurifierMode == UiPurifierMode.Sleep) mode = "睡眠模式";
            else if (v.PurifierMode == UiPurifierMode.Favorite) mode = "最爱模式";
            else mode = "自动模式";
            double temp;
            if (string.IsNullOrEmpty(v.TempText) || v.TempText == "--" ||
                !double.TryParse(v.TempText, NumberStyles.Float, CultureInfo.InvariantCulture, out temp))
                return mode + " · --";
            int rounded = (int)Math.Round(temp, MidpointRounding.AwayFromZero);
            return mode + " · " + rounded.ToString(CultureInfo.InvariantCulture) + "°C";
        }

        public static Rectangle ClampPopup(Rectangle desired, Rectangle workArea)
        {
            int x = desired.X;
            int y = desired.Y;
            if (x + desired.Width > workArea.Right) x = workArea.Right - desired.Width;
            if (y + desired.Height > workArea.Bottom) y = workArea.Bottom - desired.Height;
            if (x < workArea.Left) x = workArea.Left;
            if (y < workArea.Top) y = workArea.Top;
            return new Rectangle(x, y, desired.Width, desired.Height);
        }

        public static Rectangle TrayMenuBounds(Point cursor, Size size, Rectangle workArea, int gap)
        {
            int x = cursor.X - size.Width + gap;
            int y = cursor.Y - size.Height - gap;
            if (y < workArea.Top) y = cursor.Y + gap;
            return ClampPopup(new Rectangle(x, y, size.Width, size.Height), workArea);
        }

        public static Point CenterIn(Rectangle target, Size size, Rectangle workArea)
        {
            int x = target.Left + Math.Max(0, (target.Width - size.Width) / 2);
            int y = target.Top + Math.Max(0, (target.Height - size.Height) / 2);
            return ClampPopup(new Rectangle(x, y, size.Width, size.Height), workArea).Location;
        }
    }

    public static class UiTheme
    {
        public static Color Shell = Color.FromArgb(0xEA, 0xF2, 0xF8);
        public static Color Canvas = Color.FromArgb(0xEE, 0xF4, 0xF9);
        public static Color Surface = Color.FromArgb(0xFA, 0xFD, 0xFF);
        public static Color SurfaceMuted = Color.FromArgb(0xE8, 0xF2, 0xFA);
        public static Color Rail = Color.FromArgb(0xED, 0xF5, 0xFA);
        public static Color PanelLeft = Color.FromArgb(0xF3, 0xF9, 0xFD);
        public static Color PanelRight = Color.FromArgb(0xED, 0xF5, 0xFB);
        public static Color PanelList = Color.FromArgb(0xF7, 0xFB, 0xFE);
        public static Color GlassButton = Color.FromArgb(0xF8, 0xFC, 0xFE);
        public static Color GlassActive = Color.FromArgb(0xE5, 0xF3, 0xFE);
        public static Color NavHover = Color.FromArgb(0xE5, 0xF0, 0xFA);
        public static Color Hover = Color.FromArgb(0xE9, 0xF3, 0xFB);
        public static Color Pressed = Color.FromArgb(0xD9, 0xEA, 0xF7);
        public static Color Text = Color.FromArgb(0x24, 0x34, 0x46);
        public static Color Text2 = Color.FromArgb(0x33, 0x4A, 0x5F);
        public static Color Muted = Color.FromArgb(0x52, 0x6A, 0x80);
        public static Color Subtle = Color.FromArgb(0x60, 0x78, 0x8E);
        public static Color DisabledText = Color.FromArgb(0x50, 0x66, 0x7B);
        public static Color Line = Color.FromArgb(0xD3, 0xE1, 0xED);
        public static Color LineSoft = Color.FromArgb(0xE3, 0xEE, 0xF6);
        public static Color LineStrong = Color.FromArgb(0xB9, 0xCE, 0xE0);
        public static Color Primary = Color.FromArgb(0x25, 0x6B, 0x9D);
        public static Color PrimaryHover = Color.FromArgb(0x1D, 0x5D, 0x8B);
        public static Color PrimaryPressed = Color.FromArgb(0x18, 0x4E, 0x75);
        public static Color Accent = Color.FromArgb(0x5E, 0x9F, 0xD2);
        public static Color AccentText = Color.FromArgb(0x1F, 0x4F, 0x75);
        public static Color AccentSoft = Color.FromArgb(0xE2, 0xF1, 0xFD);
        public static Color Sky = Color.FromArgb(0x75, 0xAF, 0xDF);
        public static Color Mint = Color.FromArgb(0x58, 0xBF, 0xA8);
        public static Color Online = Color.FromArgb(0x1C, 0x6C, 0x58);
        public static Color OnlineDot = Color.FromArgb(0x48, 0xB9, 0x9A);
        public static Color Warning = Color.FromArgb(0x85, 0x55, 0x12);
        public static Color WarningDot = Color.FromArgb(0xD4, 0x9A, 0x3A);
        public static Color WarningSoft = Color.FromArgb(0xFA, 0xF1, 0xE2);
        public static Color Danger = Color.FromArgb(0xA7, 0x3F, 0x43);
        public static Color DangerHover = Color.FromArgb(0x8D, 0x30, 0x34);
        public static Color DangerSoft = Color.FromArgb(0xFB, 0xEC, 0xEC);
        public static Color Focus = Color.FromArgb(0x1F, 0x6F, 0xA8);
        public static Color Track = Color.FromArgb(0xD9, 0xE7, 0xF2);

        public static void ApplyCompactPalette(UiCompactPalette palette)
        {
            if (palette == null) return;
            Color bg = palette.Background;
            Color fg = palette.Text;
            Color muted = palette.Muted;
            Color line = palette.Line;
            Shell = bg; Canvas = bg; Surface = bg; SurfaceMuted = bg; Rail = bg;
            PanelLeft = bg; PanelRight = bg; PanelList = bg; GlassButton = bg; GlassActive = bg;
            NavHover = bg; Hover = bg; Pressed = bg;
            Text = fg; Text2 = fg; Muted = muted; Subtle = muted; DisabledText = muted;
            Line = line; LineSoft = line; LineStrong = line;
            Primary = fg; PrimaryHover = fg; PrimaryPressed = fg;
            Accent = muted; AccentText = fg; AccentSoft = bg;
            Sky = muted; Mint = palette.StatusDot; Online = palette.StatusDot; OnlineDot = palette.StatusDot;
            Warning = muted; WarningDot = muted; WarningSoft = bg;
            Danger = palette.Error; DangerHover = palette.Error; DangerSoft = bg;
            Focus = fg; Track = line;
        }
        private static readonly Dictionary<int, Font> FontCache = new Dictionary<int, Font>();
        private static readonly Dictionary<int, Font> NumCache = new Dictionary<int, Font>();
        private static readonly Dictionary<int, Font> LightNumCache = new Dictionary<int, Font>();
        private static readonly object FontLock = new object();
        private static readonly string UiFamily = PickFamily("Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "Arial");
        private static readonly string NumFamily = PickFamily("Bahnschrift", "Segoe UI Variable Display", "Segoe UI", "Arial");
        private static readonly string LightNumFamily = PickFamily("Bahnschrift Light", "Segoe UI Light", "Bahnschrift", "Segoe UI", "Arial");

        private static string PickFamily(params string[] names)
        {
            try
            {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    for (int n = 0; n < names.Length; n++)
                        for (int i = 0; i < fonts.Families.Length; i++)
                            if (string.Equals(fonts.Families[i].Name, names[n], StringComparison.OrdinalIgnoreCase))
                                return names[n];
                }
            }
            catch { }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        private static int PixelSize(float pixel)
        {
            // GDI 点阵只在整数像素高度下最清晰：小字号抬 1–1.5px，再统一取整到整数像素。
            float p = Math.Max(6f, pixel);
            if (p <= 10.6f) p += 1f;
            else if (p <= 25.6f) p += 0.5f;
            return (int)Math.Floor(p + 0.5f);
        }

        private static Font GetCachedFont(Dictionary<int, Font> cache, string family, float pixel, FontStyle style)
        {
            int px = PixelSize(pixel);
            int key = (px << 8) | (int)style;
            lock (FontLock)
            {
                Font f;
                if (!cache.TryGetValue(key, out f))
                {
                    f = new Font(family, px, style, GraphicsUnit.Pixel);
                    cache[key] = f;
                }
                return f;
            }
        }

        public static Font Font(float pixel, FontStyle style)
        {
            return GetCachedFont(FontCache, UiFamily, pixel, style);
        }

        public static Font Num(float pixel, FontStyle style)
        {
            return GetCachedFont(NumCache, NumFamily, pixel, style);
        }

        public static Font NumLight(float pixel, FontStyle style)
        {
            return GetCachedFont(LightNumCache, LightNumFamily, pixel, style);
        }

        public static Color ToneColor(UiTone tone)
        {
            if (tone == UiTone.Success) return Online;
            if (tone == UiTone.Warning) return Warning;
            if (tone == UiTone.Danger) return Danger;
            return Muted;
        }

        public static Icon LoadAppIcon()
        {
            try
            {
                string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", "purifier-control-open.ico");
                if (File.Exists(ico)) return new Icon(ico);
            }
            catch { }
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return null; }
        }
    }

    internal static class UiNative
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public static void DragWindow(IntPtr handle)
        {
            try { ReleaseCapture(); SendMessage(handle, 0xA1, new IntPtr(2), IntPtr.Zero); } catch { }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static bool EnableRoundedCorners(IntPtr handle)
        {
            try
            {
                int preference = 2; // DWMWCP_ROUND：由 DWM 进行抗锯齿圆角与系统阴影合成
                return DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int)) == 0;
            }
            catch { return false; }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

        public static void SetAppUserModelId(string appId)
        {
            try { SetCurrentProcessExplicitAppUserModelID(appId); } catch { }
        }

        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(uint eventId, uint flags, string item1, IntPtr item2);

        public static void RefreshShellIcons()
        {
            try { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); } catch { }
        }

        public static void RefreshShellItem(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                SHChangeNotify(0x00002000u, 0x0005u, path, IntPtr.Zero);
                SHChangeNotify(0x08000000u, 0u, path, IntPtr.Zero);
            }
            catch { }
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            void GetCount(out uint count);
            void GetAt(uint index, out PROPERTYKEY key);
            void GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
            void SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
            void Commit();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY { public Guid fmtid; public uint pid; }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        private struct PROPVARIANT
        {
            [FieldOffset(0)] public ushort vt;
            [FieldOffset(8)] public IntPtr ptr;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHGetPropertyStoreFromParsingName(
            string path, IntPtr bindContext, uint flags, ref Guid iid,
            [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT value);

        private static void SetStoreString(IPropertyStore store, uint pid, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            PROPERTYKEY key = new PROPERTYKEY { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = pid };
            PROPVARIANT pv = new PROPVARIANT();
            pv.vt = 31; // VT_LPWSTR
            pv.ptr = Marshal.StringToCoTaskMemUni(value);
            try { store.SetValue(ref key, ref pv); }
            finally { PropVariantClear(ref pv); }
        }

        public static bool SetShortcutIdentity(string shortcutPath, string appId, string iconSpec)
        {
            IPropertyStore store = null;
            try
            {
                Guid iid = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
                SHGetPropertyStoreFromParsingName(shortcutPath, IntPtr.Zero, 2u, ref iid, out store);
                SetStoreString(store, 5u, appId);
                SetStoreString(store, 3u, iconSpec);
                store.Commit();
                return true;
            }
            catch { return false; }
            finally { if (store != null) { try { Marshal.ReleaseComObject(store); } catch { } } }
        }
    }

    public static class UiDraw
    {
        public static void Configure(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return p;
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.1f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Color color, RectangleF r, float radius)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, p);
        }

        public static void FillRoundGradient(Graphics g, RectangleF r, float radius, Color from, Color to, float angle)
        {
            if (r.Width <= 0f || r.Height <= 0f) return;
            using (GraphicsPath p = RoundRect(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(r, from, to, angle)) g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, Color color, RectangleF r, float radius, float width)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (Pen pen = new Pen(color, width)) { pen.Alignment = PenAlignment.Inset; g.DrawPath(pen, p); }
        }

        public static void DrawBrandMark(Graphics g, RectangleF r)
        {
            FillRound(g, Color.White, r, r.Width * 0.3f);
            StrokeRound(g, UiTheme.Line, new RectangleF(r.X + 0.5f * r.Width / 36f, r.Y + 0.5f * r.Width / 36f, r.Width - r.Width / 36f, r.Height - r.Width / 36f), r.Width * 0.3f, Math.Max(1f, r.Width / 36f));
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float rr = r.Width * 0.3f;
            float wTrack = Math.Max(1f, r.Width * 0.042f);
            float wArc = Math.Max(1.3f, r.Width * 0.064f);
            using (Pen track = new Pen(UiTheme.Track, wTrack))
                g.DrawEllipse(track, cx - rr, cy - rr, rr * 2f, rr * 2f);
            using (Pen arc = new Pen(UiTheme.Primary, wArc))
            {
                arc.StartCap = LineCap.Round;
                arc.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++) g.DrawArc(arc, cx - rr, cy - rr, rr * 2f, rr * 2f, -90f + i * 120f, 84f);
            }
            using (SolidBrush dot = new SolidBrush(UiTheme.Primary))
            {
                float dr = r.Width * 0.056f;
                g.FillEllipse(dot, cx - dr, cy - dr, dr * 2f, dr * 2f);
            }
        }

        public static void Glyph(Graphics g, string kind, RectangleF r, Color color, float stroke)
        {
            if (string.IsNullOrEmpty(kind) || r.Width <= 0f || r.Height <= 0f) return;
            float w = Math.Max(1f, stroke);
            float x = r.X, y = r.Y, cw = r.Width, ch = r.Height;
            float cx = x + cw / 2f, cy = y + ch / 2f;
            using (Pen p = new Pen(color, w))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (kind)
                {
                    case "overview":
                        g.DrawEllipse(p, x + cw * 0.07f, y + ch * 0.07f, cw * 0.86f, ch * 0.86f);
                        g.DrawLines(p, new PointF[] {
                            new PointF(cx + cw * 0.17f, cy - ch * 0.17f),
                            new PointF(cx + cw * 0.04f, cy - ch * 0.04f),
                            new PointF(cx - cw * 0.17f, cy + ch * 0.17f),
                            new PointF(cx - cw * 0.04f, cy + ch * 0.04f) });
                        break;
                    case "run":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + cw * 0.04f, cy), new PointF(x + cw * 0.27f, cy),
                            new PointF(x + cw * 0.41f, y + ch * 0.2f), new PointF(x + cw * 0.58f, y + ch * 0.8f),
                            new PointF(x + cw * 0.73f, cy), new PointF(x + cw * 0.96f, cy) });
                        break;
                    case "device":
                        using (GraphicsPath gp = RoundRect(new RectangleF(x + cw * 0.22f, y + ch * 0.08f, cw * 0.56f, ch * 0.84f), cw * 0.14f))
                            g.DrawPath(p, gp);
                        g.DrawEllipse(p, cx - cw * 0.13f, cy - ch * 0.13f, cw * 0.26f, ch * 0.26f);
                        g.DrawLine(p, x + cw * 0.38f, y + ch * 0.76f, x + cw * 0.62f, y + ch * 0.76f);
                        break;
                    case "more":
                        using (SolidBrush b = new SolidBrush(color))
                        {
                            float d = Math.Max(1.7f, w * 1.8f);
                            g.FillEllipse(b, cx - cw * 0.27f - d / 2f, cy - d / 2f, d, d);
                            g.FillEllipse(b, cx - d / 2f, cy - d / 2f, d, d);
                            g.FillEllipse(b, cx + cw * 0.27f - d / 2f, cy - d / 2f, d, d);
                        }
                        break;
                    case "list":
                        for (int i = 0; i < 3; i++)
                        {
                            float ly = y + ch * (0.24f + 0.26f * i);
                            g.DrawLine(p, x + cw * 0.32f, ly, x + cw * 0.94f, ly);
                            g.DrawLine(p, x + cw * 0.1f, ly, x + cw * 0.12f, ly);
                        }
                        break;
                    case "min":
                        g.DrawLine(p, cx - cw * 0.3f, cy, cx + cw * 0.3f, cy);
                        break;
                    case "close":
                        g.DrawLine(p, cx - cw * 0.21f, cy - ch * 0.21f, cx + cw * 0.21f, cy + ch * 0.21f);
                        g.DrawLine(p, cx + cw * 0.21f, cy - ch * 0.21f, cx - cw * 0.21f, cy + ch * 0.21f);
                        break;
                    case "power":
                        g.DrawArc(p, x + cw * 0.14f, y + ch * 0.14f, cw * 0.72f, ch * 0.72f, -55f, 290f);
                        g.DrawLine(p, cx, y + ch * 0.08f, cx, y + ch * 0.5f);
                        break;
                    case "trash":
                        g.DrawLine(p, x + cw * 0.16f, y + ch * 0.28f, x + cw * 0.84f, y + ch * 0.28f);
                        g.DrawLine(p, cx - cw * 0.07f, y + ch * 0.14f, cx - cw * 0.13f, y + ch * 0.28f);
                        g.DrawLine(p, cx + cw * 0.07f, y + ch * 0.14f, cx + cw * 0.13f, y + ch * 0.28f);
                        g.DrawLine(p, cx - cw * 0.07f, y + ch * 0.14f, cx + cw * 0.07f, y + ch * 0.14f);
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + cw * 0.22f, y + ch * 0.34f), new PointF(x + cw * 0.29f, y + ch * 0.86f),
                            new PointF(x + cw * 0.71f, y + ch * 0.86f), new PointF(x + cw * 0.78f, y + ch * 0.34f) });
                        g.DrawLine(p, cx - cw * 0.06f, y + ch * 0.43f, cx - cw * 0.03f, y + ch * 0.76f);
                        g.DrawLine(p, cx + cw * 0.06f, y + ch * 0.43f, cx + cw * 0.03f, y + ch * 0.76f);
                        break;
                    case "search":
                        g.DrawEllipse(p, x + cw * 0.12f, y + ch * 0.12f, cw * 0.5f, ch * 0.5f);
                        g.DrawLine(p, x + cw * 0.57f, y + ch * 0.57f, x + cw * 0.86f, y + ch * 0.86f);
                        break;
                    case "clock":
                        g.DrawEllipse(p, x + cw * 0.08f, y + ch * 0.08f, cw * 0.84f, ch * 0.84f);
                        g.DrawLine(p, cx, cy, cx, y + ch * 0.3f);
                        g.DrawLine(p, cx, cy, cx + cw * 0.22f, cy + ch * 0.1f);
                        break;
                    case "plus":
                        g.DrawLine(p, cx - cw * 0.3f, cy, cx + cw * 0.3f, cy);
                        g.DrawLine(p, cx, cy - ch * 0.3f, cx, cy + ch * 0.3f);
                        break;
                    case "back":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + cw * 0.62f, y + ch * 0.18f), new PointF(x + cw * 0.32f, cy),
                            new PointF(x + cw * 0.62f, y + ch * 0.82f) });
                        g.DrawLine(p, x + cw * 0.34f, cy, x + cw * 0.86f, cy);
                        break;
                    case "refresh":
                        g.DrawArc(p, x + cw * 0.14f, y + ch * 0.14f, cw * 0.72f, ch * 0.72f, -55f, 285f);
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + cw * 0.66f, y + ch * 0.12f), new PointF(x + cw * 0.82f, y + ch * 0.24f),
                            new PointF(x + cw * 0.66f, y + ch * 0.36f) });
                        break;
                    case "check":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + cw * 0.16f, y + ch * 0.54f), new PointF(x + cw * 0.40f, y + ch * 0.78f),
                            new PointF(x + cw * 0.86f, y + ch * 0.24f) });
                        break;
                    case "info":
                        g.DrawEllipse(p, x + cw * 0.1f, y + ch * 0.1f, cw * 0.8f, ch * 0.8f);
                        g.DrawLine(p, cx, y + ch * 0.44f, cx, y + ch * 0.72f);
                        using (SolidBrush ib = new SolidBrush(color)) g.FillEllipse(ib, cx - w * 0.75f, y + ch * 0.27f - w * 0.75f, w * 1.5f, w * 1.5f);
                        break;
                    case "thermo":
                        using (GraphicsPath tube = RoundRect(new RectangleF(x + cw * 0.37f, y + ch * 0.08f, cw * 0.26f, ch * 0.64f), cw * 0.13f))
                            g.DrawPath(p, tube);
                        g.DrawEllipse(p, x + cw * 0.29f, y + ch * 0.55f, cw * 0.42f, ch * 0.40f);
                        g.DrawLine(p, cx, y + ch * 0.30f, cx, y + ch * 0.68f);
                        break;
                    case "drop":
                        using (GraphicsPath drop = new GraphicsPath())
                        {
                            drop.AddBezier(cx, y + ch * 0.08f, x + cw * 0.20f, y + ch * 0.40f, x + cw * 0.18f, y + ch * 0.84f, cx, y + ch * 0.90f);
                            drop.AddBezier(cx, y + ch * 0.90f, x + cw * 0.82f, y + ch * 0.84f, x + cw * 0.80f, y + ch * 0.40f, cx, y + ch * 0.08f);
                            g.DrawPath(p, drop);
                        }
                        break;
                    case "moon":
                        using (GraphicsPath moon = new GraphicsPath())
                        {
                            moon.AddBezier(x + cw * 0.58f, y + ch * 0.12f, x + cw * 0.18f, y + ch * 0.20f, x + cw * 0.12f, y + ch * 0.74f, x + cw * 0.58f, y + ch * 0.88f);
                            moon.AddBezier(x + cw * 0.58f, y + ch * 0.88f, x + cw * 0.38f, y + ch * 0.66f, x + cw * 0.40f, y + ch * 0.38f, x + cw * 0.72f, y + ch * 0.28f);
                            moon.AddBezier(x + cw * 0.72f, y + ch * 0.28f, x + cw * 0.66f, y + ch * 0.18f, x + cw * 0.62f, y + ch * 0.12f, x + cw * 0.58f, y + ch * 0.12f);
                            g.DrawPath(p, moon);
                        }
                        break;
                    case "heart":
                        using (GraphicsPath heart = new GraphicsPath())
                        {
                            heart.AddBezier(cx, y + ch * 0.86f, x + cw * 0.08f, y + ch * 0.50f, x + cw * 0.16f, y + ch * 0.16f, cx, y + ch * 0.32f);
                            heart.AddBezier(cx, y + ch * 0.32f, x + cw * 0.84f, y + ch * 0.16f, x + cw * 0.92f, y + ch * 0.50f, cx, y + ch * 0.86f);
                            g.DrawPath(p, heart);
                        }
                        break;
                    case "filter":
                        using (GraphicsPath fr = RoundRect(new RectangleF(x + cw * 0.20f, y + ch * 0.12f, cw * 0.60f, ch * 0.76f), cw * 0.14f))
                            g.DrawPath(p, fr);
                        g.DrawLine(p, x + cw * 0.24f, y + ch * 0.36f, x + cw * 0.76f, y + ch * 0.36f);
                        g.DrawLine(p, x + cw * 0.24f, y + ch * 0.54f, x + cw * 0.76f, y + ch * 0.54f);
                        g.DrawLine(p, x + cw * 0.24f, y + ch * 0.72f, x + cw * 0.76f, y + ch * 0.72f);
                        break;
                    case "wind":
                        for (int i = 0; i < 4; i++)
                        {
                            GraphicsState gs = g.Save();
                            g.TranslateTransform(cx, cy);
                            g.RotateTransform(i * 90f);
                            g.DrawEllipse(p, -cw * 0.12f, -ch * 0.44f, cw * 0.34f, ch * 0.40f);
                            g.Restore(gs);
                        }
                        g.DrawLine(p, cx - cw * 0.06f, cy, cx + cw * 0.06f, cy);
                        break;
                }
            }
        }

        public static void DrawChevron(Graphics g, PointF center, float size, Color color)
        {
            using (Pen p = new Pen(color, Math.Max(1f, size * 0.15f)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[] {
                    new PointF(center.X - size * 0.25f, center.Y - size * 0.42f),
                    new PointF(center.X + size * 0.22f, center.Y),
                    new PointF(center.X - size * 0.25f, center.Y + size * 0.42f)
                });
            }
        }
    }

    public abstract class UiSurfaceForm : Form
    {
        private readonly int _logicalRadius;
        private bool _nativeCorners;
        private bool _deactivateCloseQueued;
        private bool _closing;
        private bool _suppressAutoClose;
        protected UiSurfaceForm(int logicalRadius)
        {
            _logicalRadius = logicalRadius;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = UiTheme.Surface;
            ForeColor = UiTheme.Text;
            KeyPreview = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }

        protected float UiScale
        {
            get
            {
                try { return Math.Max(1f, DeviceDpi / 96f); }
                catch { return 1f; }
            }
        }

        protected int S(int value) { return (int)Math.Round(value * UiScale); }
        protected Rectangle S(int x, int y, int w, int h) { return new Rectangle(S(x), S(y), S(w), S(h)); }

        protected void SettleClientSize(int width, int height)
        {
            // 创建句柄后 WinForms 会再校正一次高度，先固定最终尺寸再计算弹窗坐标。
            ClientSize = new Size(S(width), S(height));
            ApplyRoundedRegion();
        }

        protected void SetAutoCloseSuspended(bool value) { _suppressAutoClose = value; }

        protected void QueueCloseAfterDeactivate()
        {
            if (_suppressAutoClose || _closing || IsDisposed || Disposing || !Visible || _deactivateCloseQueued) return;
            _deactivateCloseQueued = true;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    _deactivateCloseQueued = false;
                    if (_suppressAutoClose || _closing || IsDisposed || Disposing || !Visible) return;
                    if (Form.ActiveForm == this) return;
                    Close();
                }));
            }
            catch { _deactivateCloseQueued = false; }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_closing) { e.Cancel = true; return; }
            _closing = true;
            base.OnFormClosing(e);
            if (e.Cancel) _closing = false;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _nativeCorners = UiNative.EnableRoundedCorners(Handle);
            ApplyRoundedRegion();
        }

        protected void ApplyRoundedRegion()
        {
            try
            {
                if (_nativeCorners)
                {
                    Region oldNative = Region;
                    if (oldNative != null) { Region = null; oldNative.Dispose(); }
                    return;
                }
                using (GraphicsPath p = UiDraw.RoundRect(new RectangleF(0, 0, Width, Height), _logicalRadius * UiScale))
                {
                    Region old = Region;
                    Region = new Region(p);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }

        protected void DragWindow()
        {
            UiNative.DragWindow(Handle);
        }

        protected void CenterOnOwnerOrScreen(Form owner)
        {
            Form visibleOwner = owner != null && !owner.IsDisposed && owner.Visible ? owner : null;
            Screen screen = visibleOwner != null ? Screen.FromRectangle(visibleOwner.Bounds) : Screen.FromPoint(Cursor.Position);
            Rectangle target = visibleOwner != null ? visibleOwner.Bounds : screen.WorkingArea;
            Location = UiViewRules.CenterIn(target, Size, screen.WorkingArea);
        }

        protected void DrawSurfaceBorder(Graphics g)
        {
            float s = UiScale;
            RectangleF r = new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s);
            using (GraphicsPath path = UiDraw.RoundRect(r, (_nativeCorners ? 8f : _logicalRadius) * s))
            using (Pen p = new Pen(UiTheme.LineStrong, Math.Max(1f, s)))
                g.DrawPath(p, path);
        }
    }

    public class UiPillButton : Button
    {
        private bool _hover, _pressed, _selected;
        public UiButtonKind Kind { get; set; }
        public bool ShowChevron { get; set; }
        public string Glyph { get; set; }
        public float TextSize { get; set; }
        public bool Selected { get { return _selected; } set { if (_selected != value) { _selected = value; Invalidate(); } } }

        public UiPillButton()
        {
            Kind = UiButtonKind.Secondary;
            TextSize = 11.5f;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = UiTheme.Surface;
            ForeColor = UiTheme.Text;
            TabStop = true;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture) { _pressed = false; Invalidate(); } base.OnMouseCaptureChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            Form f = FindForm();
            if (e.KeyCode == Keys.Enter && (f == null || f.AcceptButton != this))
            {
                e.Handled = true; e.SuppressKeyPress = true; PerformClick(); return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Math.Max(1f, DeviceDpi / 96f);
            g.Clear(BackColor);
            UiDraw.Configure(g);
            RectangleF r = new RectangleF(0, 0, Width, Height);
            float radius = Height / 2f;
            Color fill, border, ink;
            FontStyle fontStyle = FontStyle.Regular;

            if (!Enabled)
            {
                fill = Color.FromArgb(0xE8, 0xF0, 0xF6); border = Color.FromArgb(0xDC, 0xE7, 0xF0); ink = UiTheme.DisabledText;
            }
            else if (Kind == UiButtonKind.Primary || (_selected && Kind == UiButtonKind.Secondary))
            {
                fill = _pressed ? UiTheme.PrimaryPressed : (_hover ? UiTheme.PrimaryHover : UiTheme.Primary);
                border = Color.FromArgb(0x1F, 0x5E, 0x8A); ink = Color.White; fontStyle = FontStyle.Bold;
            }
            else if (Kind == UiButtonKind.Danger)
            {
                fill = _pressed ? Color.FromArgb(0xF2, 0xD1, 0xD3) : (_hover ? Color.FromArgb(0xF7, 0xDF, 0xE0) : UiTheme.DangerSoft);
                border = Color.FromArgb(0xE7, 0xC2, 0xC4); ink = UiTheme.Danger; fontStyle = FontStyle.Bold;
            }
            else if (Kind == UiButtonKind.Ghost)
            {
                fill = _pressed ? UiTheme.Pressed : (_hover ? UiTheme.Hover : BackColor);
                border = Color.Empty; ink = _hover ? UiTheme.Text : UiTheme.Muted;
            }
            else
            {
                fill = _pressed ? Color.FromArgb(0xE1, 0xEF, 0xFA) : (_hover ? Color.White : Color.FromArgb(212, 255, 255, 255));
                border = _hover ? Color.FromArgb(0xB7, 0xD2, 0xE6) : Color.FromArgb(235, 203, 222, 237);
                ink = (_hover || _pressed) ? UiTheme.Text : UiTheme.Text2;
            }

            UiDraw.FillRound(g, fill, r, radius);
            if (!border.IsEmpty)
                UiDraw.StrokeRound(g, border, new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), radius, Math.Max(1f, s));

            Font font = UiTheme.Font(TextSize * s, fontStyle);
            string label = Text ?? "";
            Size ts = TextRenderer.MeasureText(g, label, font, Size.Empty, TextFormatFlags.NoPadding);
            float iconW = string.IsNullOrEmpty(Glyph) ? 0f : 14f * s;
            float gap = iconW > 0f ? 6f * s : 0f;
            float extra = ShowChevron ? 10f * s : 0f;
            float total = iconW + gap + ts.Width + extra;
            float startX = (Width - total) / 2f;
            if (iconW > 0f)
                UiDraw.Glyph(g, Glyph, new RectangleF(startX, (Height - iconW) / 2f, iconW, iconW), ink, Math.Max(1.4f, 1.6f * s));
            Rectangle tr = new Rectangle((int)Math.Round(startX + iconW + gap), 0, Math.Max(0, (int)Math.Round(ts.Width + 2f)), Height);
            TextRenderer.DrawText(g, label, font, tr, ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            if (ShowChevron) UiDraw.DrawChevron(g, new PointF(Width - 12f * s, Height / 2f), 6f * s, ink);
            if (Focused && ShowFocusCues)
                UiDraw.StrokeRound(g, UiTheme.Focus, new RectangleF(1.5f * s, 1.5f * s, Width - 3f * s, Height - 3f * s), Math.Max(0f, radius - s), 2f * s);
        }
    }
    public class UiWinButton : Button
    {
        private bool _hover, _pressed;
        public string IconKind { get; set; }
        public bool DangerOnHover { get; set; }

        public UiWinButton()
        {
            IconKind = "close";
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; UseVisualStyleBackColor = false;
            BackColor = UiTheme.Shell; ForeColor = UiTheme.Muted; TabStop = true; Cursor = Cursors.Hand; UseMnemonic = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture) { _pressed = false; Invalidate(); } base.OnMouseCaptureChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            Form f = FindForm();
            if (e.KeyCode == Keys.Enter && (f == null || f.AcceptButton != this)) { e.Handled = true; e.SuppressKeyPress = true; PerformClick(); return; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Math.Max(1f, DeviceDpi / 96f);
            g.Clear(BackColor);
            UiDraw.Configure(g);
            if (_hover || _pressed)
            {
                Color fill = DangerOnHover ? UiTheme.DangerSoft : UiTheme.SurfaceMuted;
                UiDraw.FillRound(g, fill, new RectangleF(0, 0, Width, Height), 8f * s);
            }
            Color ink = DangerOnHover && _hover ? UiTheme.Danger : UiTheme.Muted;
            float isz = 15f * s;
            UiDraw.Glyph(g, IconKind, new RectangleF((Width - isz) / 2f, (Height - isz) / 2f, isz, isz), ink, Math.Max(1.5f, 1.6f * s));
            if (Focused && ShowFocusCues)
                UiDraw.StrokeRound(g, UiTheme.Focus, new RectangleF(1.5f * s, 1.5f * s, Width - 3f * s, Height - 3f * s), 7f * s, 2f * s);
        }
    }

    public class UiDetailsDialog : UiSurfaceForm
    {
        private readonly UiMainView _view;
        private readonly UiWinButton _close = new UiWinButton();

        public UiDetailsDialog(UiMainView view) : base(22)
        {
            _view = view ?? new UiMainView();
            Text = "运行与设备详情";
            ShowInTaskbar = false;
            _close.IconKind = "close"; _close.DangerOnHover = true; _close.BackColor = UiTheme.Surface; _close.AccessibleName = "关闭";
            Controls.Add(_close);
            _close.Click += delegate { Close(); };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ClientSize = new Size(S(600), S(440));
            ApplyRoundedRegion();
            LayoutControls();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            ClientSize = new Size((int)Math.Round(600 * e.DeviceDpiNew / 96f), (int)Math.Round(440 * e.DeviceDpiNew / 96f));
            ApplyRoundedRegion();
            LayoutControls();
            Invalidate();
        }

        private void LayoutControls()
        {
            _close.Bounds = S(558, 14, 26, 26);
        }

        public void PrepareToShow(Form owner)
        {
            IntPtr h = Handle;
            SettleClientSize(600, 440);
            LayoutControls();
            CenterOnOwnerOrScreen(owner);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < S(58)) { DragWindow(); return; }
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { e.Handled = true; Close(); return; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale;
            g.Clear(UiTheme.Surface);
            UiDraw.Configure(g);
            TextRenderer.DrawText(g, "运行与设备详情", UiTheme.Font(18f * s, FontStyle.Bold),
                new Rectangle((int)Math.Round(22f * s), (int)Math.Round(15f * s), (int)Math.Round(520f * s), (int)Math.Round(30f * s)), UiTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "只读快照 · 不改变控制状态", UiTheme.Font(10.5f * s, FontStyle.Regular),
                new Rectangle((int)Math.Round(22f * s), (int)Math.Round(44f * s), (int)Math.Round(520f * s), (int)Math.Round(18f * s)), UiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            DrawCard(g, s, 20f, 76f, 272f, 344f, UiTheme.PanelLeft, "运行", _view.ControlDetailText);
            DrawCard(g, s, 308f, 76f, 272f, 344f, UiTheme.PanelRight, "设备", _view.Online ? "实时快照 · " + _view.SyncText : "设备离线");

            float ly = 128f;
            DrawRow(g, s, 36f, ly, 240f, "温控策略", _view.StrategyText); ly += 30f;
            DrawRow(g, s, 36f, ly, 240f, "游戏锁", _view.GameLockText); ly += 30f;
            DrawRow(g, s, 36f, ly, 240f, "风扇联动", _view.FanLinkText); ly += 30f;
            DrawRow(g, s, 36f, ly, 240f, "手动控制", _view.ManualOverride ? (_view.ManualPending ? "正在应用" : "手动") : "关闭"); ly += 30f;
            DrawRow(g, s, 36f, ly, 240f, "慢中值", _view.SlowValueText); ly += 30f;
            DrawRow(g, s, 36f, ly, 240f, "CPU 温度 / 负载", _view.CpuTempText + " · " + _view.CpuLoadText); ly += 30f;
            DrawRow(g, s, 36f, ly, 240f, "GPU 温度 / 负载", _view.GpuTempText + " · " + _view.GpuLoadText); ly += 30f;
            DrawRow(g, s, 36f, ly, 240f, "升 / 回落阈值", _view.HighThresholdText + " / " + _view.LowThresholdText);

            float ry = 128f;
            DrawRow(g, s, 324f, ry, 240f, "在线", _view.OnlineText); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "电源", !_view.PurifierPowerKnown ? "--" : (_view.PurifierPowerOn ? "开启" : "关闭")); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "设备模式", _view.DeviceModeText); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "当前档位", _view.GearText); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "转速", _view.RpmText); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "室温", _view.RoomTempText); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "湿度", _view.HumidityText); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "PM2.5", (_view.Pm25ValueText ?? "--") + (string.IsNullOrEmpty(_view.Pm25GradeText) ? "" : " · " + _view.Pm25GradeText)); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "滤芯", _view.FilterText); ry += 25f;
            DrawRow(g, s, 324f, ry, 240f, "滤芯预计", _view.FilterDaysText);

            DrawSurfaceBorder(g);
        }

        private static void DrawCard(Graphics g, float s, float x, float y, float w, float h, Color fill, string title, string detail)
        {
            RectangleF r = new RectangleF(x * s, y * s, w * s, h * s);
            UiDraw.FillRound(g, fill, r, 18f * s);
            UiDraw.StrokeRound(g, Color.FromArgb(235, 255, 255, 255), new RectangleF(r.X + 0.5f * s, r.Y + 0.5f * s, r.Width - s, r.Height - s), 18f * s, Math.Max(1f, s));
            TextRenderer.DrawText(g, title, UiTheme.Font(13f * s, FontStyle.Bold),
                new Rectangle((int)Math.Round((x + 16f) * s), (int)Math.Round((y + 12f) * s), (int)Math.Round(90f * s), (int)Math.Round(20f * s)), UiTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            if (!string.IsNullOrEmpty(detail))
                TextRenderer.DrawText(g, detail, UiTheme.Font(10.5f * s, FontStyle.Regular),
                    new Rectangle((int)Math.Round((x + 16f) * s), (int)Math.Round((y + 34f) * s), (int)Math.Round((w - 32f) * s), (int)Math.Round(16f * s)), UiTheme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private static void DrawRow(Graphics g, float s, float x, float y, float w, string key, string value)
        {
            TextRenderer.DrawText(g, key, UiTheme.Font(10.5f * s, FontStyle.Regular),
                new Rectangle((int)Math.Round(x * s), (int)Math.Round(y * s), (int)Math.Round(w * 0.42f * s), (int)Math.Round(24f * s)), UiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, string.IsNullOrEmpty(value) ? "--" : value, UiTheme.Font(11.2f * s, FontStyle.Bold),
                new Rectangle((int)Math.Round((x + w * 0.42f) * s), (int)Math.Round(y * s), (int)Math.Round(w * 0.58f * s), (int)Math.Round(24f * s)), UiTheme.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
    public class UiConfirmDialog : UiSurfaceForm
    {
        private readonly string _message;
        private readonly bool _informational;
        private readonly UiWinButton _close = new UiWinButton();
        private readonly UiPillButton _cancel = new UiPillButton();
        private readonly UiPillButton _ok = new UiPillButton();

        public UiConfirmDialog(string caption, string message, bool informationOnly, bool danger)
            : base(16)
        {
            _message = message ?? "";
            _informational = informationOnly;
            Text = caption ?? "净控开源版";
            ShowInTaskbar = false;
            _close.IconKind = "close"; _close.DangerOnHover = true; _close.BackColor = UiTheme.Surface; _close.AccessibleName = "关闭";
            _cancel.Kind = UiButtonKind.Secondary; _cancel.Text = "取消"; _cancel.TextSize = 11.5f;
            _ok.Kind = danger ? UiButtonKind.Danger : UiButtonKind.Primary;
            _ok.Text = informationOnly ? "知道了" : "确认"; _ok.TextSize = 11.5f;
            Controls.Add(_close); if (!informationOnly) Controls.Add(_cancel); Controls.Add(_ok);
            _close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            _cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            _ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            if (!informationOnly && danger) CancelButton = _cancel; else CancelButton = _ok;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ClientSize = new Size(S(400), S(200));
            ApplyRoundedRegion();
            LayoutControls();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            ClientSize = new Size((int)Math.Round(400 * e.DeviceDpiNew / 96f), (int)Math.Round(200 * e.DeviceDpiNew / 96f));
            ApplyRoundedRegion();
            LayoutControls();
            Invalidate();
        }

        private void LayoutControls()
        {
            _close.Bounds = S(360, 12, 28, 28);
            if (_informational)
            {
                _ok.Bounds = S(292, 150, 86, 32);
            }
            else
            {
                _cancel.Bounds = S(206, 150, 78, 32);
                _ok.Bounds = S(292, 150, 86, 32);
            }
        }

        public void PrepareToShow(Form owner)
        {
            IntPtr h = Handle;
            SettleClientSize(400, 200);
            LayoutControls();
            CenterOnOwnerOrScreen(owner);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SettleClientSize(400, 200);
            if (_informational) _ok.Focus(); else _cancel.Focus();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < S(44)) { DragWindow(); return; }
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { e.Handled = true; DialogResult = DialogResult.Cancel; Close(); return; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale;
            g.Clear(UiTheme.Surface);
            UiDraw.Configure(g);
            string title = Text ?? "净控开源版";
            TextRenderer.DrawText(g, title, UiTheme.Font(14f * s, FontStyle.Bold),
                new Rectangle((int)(22f * s), (int)(14f * s), (int)(320f * s), (int)(30f * s)), UiTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, _message, UiTheme.Font(10.5f * s, FontStyle.Regular),
                new Rectangle((int)(22f * s), (int)(50f * s), (int)(356f * s), (int)(92f * s)), UiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            DrawSurfaceBorder(g);
        }
    }

    public static class UiMessageBox
    {
        public static void Info(string text, string caption)
        {
            using (UiConfirmDialog dlg = new UiConfirmDialog(caption, text, true, false))
            {
                Form owner = Form.ActiveForm;
                dlg.PrepareToShow(owner);
                if (owner != null) dlg.ShowDialog(owner); else dlg.ShowDialog();
            }
        }

        public static bool Confirm(string text, string caption, bool defaultYes, bool danger)
        {
            using (UiConfirmDialog dlg = new UiConfirmDialog(caption, text, false, danger))
            {
                Form owner = Form.ActiveForm;
                dlg.PrepareToShow(owner);
                DialogResult r = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
                return r == DialogResult.OK;
            }
        }
    }
}
