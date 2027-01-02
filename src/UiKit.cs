using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MiPurifierNext.Ui
{
    public enum UiTone { Neutral = 0, Success = 1, Warning = 2, Danger = 3 }
    public enum UiButtonKind { Primary = 0, Secondary = 1, Ghost = 2, Danger = 3, DangerOutline = 4 }

    public enum UiPurifierMode { Unknown = 0, Auto = 1, Sleep = 2, Favorite = 3, Other = 4 }

    public sealed class UiDataInput
    {
        public string StrategyText = "两态温控";
        public string HighThresholdText = "68°C";
        public string LowThresholdText = "64°C";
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
        public int PauseMinutes;
        public int BoostMinutes;
        public double RingFraction = 0.32;

        public string ControlText = "正在连接";
        public string ControlDetailText = "";
        public string StrategyText = "--";
        public string GameLockText = "未触发";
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
        public static readonly string[] TrayMenuItems = new string[] { "游戏名单", "运行详情", "设置", "退出" };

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

        private static string SyncAgeText(double ageSeconds)
        {
            if (ageSeconds < 0) return "未同步";
            double sec = ageSeconds;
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
            v.SyncText = SyncAgeText(s.StatusAgeSeconds);
            v.ControlText = "自动温控中";
            v.ControlDetailText = s.DryRun ? "只读影子模式" : "正在自动调节";
            if (s.IsPaused)
            {
                int m = RemainMinutes(now, s.HoldUntil);
                v.PauseMinutes = m;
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
                v.BoostMinutes = m;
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
                int m = v.BoostMinutes > 0 ? v.BoostMinutes : RemainMinutes(now, s.BoostUntil);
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
            else if (s.LastStatus == null || s.StatusAgeSeconds < 0 ||
                s.StatusAgeSeconds > StatusFreshSeconds) { p.Tooltip = "等待状态"; degraded = true; }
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
        public static Color Shell = Color.FromArgb(0xFB, 0xFD, 0xFF);
        public static Color Canvas = Color.FromArgb(0xFB, 0xFD, 0xFF);
        public static Color Surface = Color.FromArgb(0xFB, 0xFD, 0xFF);
        public static Color SurfaceMuted = Color.FromArgb(0xF2, 0xF6, 0xF8);
        public static Color Rail = Color.FromArgb(0xF2, 0xF6, 0xF8);
        public static Color PanelLeft = Color.FromArgb(0xFB, 0xFD, 0xFF);
        public static Color PanelRight = Color.FromArgb(0xFB, 0xFD, 0xFF);
        public static Color PanelList = Color.FromArgb(0xFB, 0xFD, 0xFF);
        public static Color GlassButton = Color.FromArgb(0xFF, 0xFF, 0xFF);
        public static Color GlassActive = Color.FromArgb(0xE1, 0xF1, 0xF2);
        public static Color NavHover = Color.FromArgb(0xE1, 0xF1, 0xF2);
        public static Color Hover = Color.FromArgb(0xE1, 0xF1, 0xF2);
        public static Color Pressed = Color.FromArgb(0xE1, 0xF1, 0xF2);
        public static Color Text = Color.FromArgb(0x15, 0x22, 0x2B);
        public static Color Text2 = Color.FromArgb(0x15, 0x22, 0x2B);
        public static Color Muted = Color.FromArgb(0x5C, 0x6F, 0x7A);
        public static Color Subtle = Color.FromArgb(0x5C, 0x6F, 0x7A);
        public static Color DisabledText = Color.FromArgb(0x5C, 0x6F, 0x7A);
        public static Color Line = Color.FromArgb(0xE2, 0xE5, 0xE8);
        public static Color LineSoft = Color.FromArgb(0xE2, 0xE5, 0xE8);
        public static Color LineStrong = Color.FromArgb(0xCF, 0xD3, 0xD7);
        public static Color Primary = Color.FromArgb(0x0F, 0x76, 0x6E);
        public static Color PrimaryHover = Color.FromArgb(0x0C, 0x66, 0x5F);
        public static Color PrimaryPressed = Color.FromArgb(0x0A, 0x57, 0x51);
        public static Color Accent = Color.FromArgb(0x0D, 0x94, 0x88);
        public static Color AccentText = Color.FromArgb(0x0F, 0x76, 0x6E);
        public static Color AccentSoft = Color.FromArgb(0xE1, 0xF1, 0xF2);
        public static Color Sky = Color.FromArgb(0x0D, 0x94, 0x88);
        public static Color Mint = Color.FromArgb(0x0D, 0x94, 0x88);
        public static Color Online = Color.FromArgb(0x0F, 0x76, 0x6E);
        public static Color OnlineDot = Color.FromArgb(0x0D, 0x94, 0x88);
        public static Color Warning = Color.FromArgb(0xA8, 0x51, 0x07);
        public static Color WarningDot = Color.FromArgb(0xD9, 0x77, 0x06);
        public static Color WarningSoft = Color.FromArgb(0xFA, 0xF0, 0xDD);
        public static Color Danger = Color.FromArgb(0xB8, 0x42, 0x3A);
        public static Color DangerHover = Color.FromArgb(0x9E, 0x33, 0x2C);
        public static Color DangerSoft = Color.FromArgb(0xF4, 0xE8, 0xE9);
        public static Color Focus = Color.FromArgb(0x0D, 0x94, 0x88);
        public static Color Track = Color.FromArgb(0xDF, 0xE9, 0xEC);

        public static void ApplyCompactPalette(UiCompactPalette palette)
        {
            if (palette == null) return;
            Color bg = palette.Background;
            Color fg = palette.Text;
            Color muted = palette.Muted;
            Color line = palette.Line;
            Shell = bg; Canvas = bg; Surface = bg; SurfaceMuted = palette.BackgroundSub; Rail = palette.BackgroundSub;
            PanelLeft = bg; PanelRight = bg; PanelList = bg; GlassButton = palette.Card; GlassActive = palette.AccentSoft;
            NavHover = palette.AccentSoft; Hover = palette.AccentSoft; Pressed = palette.AccentSoft;
            Text = fg; Text2 = fg; Muted = muted; Subtle = muted; DisabledText = muted;
            Line = line; LineSoft = line; LineStrong = palette.LineStrong;
            Primary = palette.AccentFill; PrimaryHover = palette.AccentFillHover; PrimaryPressed = palette.AccentFillPressed;
            Accent = palette.Accent; AccentText = palette.AccentText; AccentSoft = palette.AccentSoft;
            Sky = palette.Accent; Mint = palette.Accent; Online = palette.AccentText; OnlineDot = palette.Accent;
            Warning = palette.Warning; WarningDot = palette.Warning; WarningSoft = palette.WarningSoft;
            Danger = palette.Error; DangerHover = palette.Error; DangerSoft = palette.ErrorSoft;
            Focus = palette.Accent; Track = palette.Track;
        }
        private static readonly Dictionary<int, Font> FontCache = new Dictionary<int, Font>();
        private static readonly Dictionary<int, Font> NumCache = new Dictionary<int, Font>();
        private static readonly Dictionary<int, Font> LightNumCache = new Dictionary<int, Font>();
        private static readonly object FontLock = new object();
        private static readonly HashSet<string> InstalledFamilies = LoadInstalledFamilies();
        private static readonly string UiFamily = PickFamily("Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "Arial");
        private static readonly string NumFamily = PickFamily("Bahnschrift", "Segoe UI Variable Display", "Segoe UI", "Arial");
        private static readonly string LightNumFamily = PickFamily("Bahnschrift Light", "Segoe UI Light", "Bahnschrift", "Segoe UI", "Arial");

        private static HashSet<string> LoadInstalledFamilies()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    for (int i = 0; i < fonts.Families.Length; i++) names.Add(fonts.Families[i].Name);
                }
            }
            catch { }
            return names;
        }

        private static string PickFamily(params string[] names)
        {
            for (int n = 0; n < names.Length; n++)
                if (InstalledFamilies.Contains(names[n])) return names[n];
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
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int index);

        public static void DragWindow(IntPtr handle)
        {
            try { ReleaseCapture(); SendMessage(handle, 0xA1, new IntPtr(2), IntPtr.Zero); } catch { }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        // 主窗口通过 SetWindowPos(HWND_TOPMOST) 置顶，托管 TopMost 属性仍是 false；对话框需同样置顶才能盖在它上面。
        public static bool IsWindowTopMost(IntPtr handle)
        {
            try { return (GetWindowLong(handle, -20) & 0x00000008) != 0; }
            catch { return false; }
        }

        public static DialogResult ShowDialog(Form dialog, Form owner)
        {
            if (dialog == null) throw new ArgumentNullException("dialog");
            if (owner != null && (owner.TopMost || IsWindowTopMost(owner.Handle))) dialog.TopMost = true;
            return owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        }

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

        public static void RefreshShellItem(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                SHChangeNotify(0x00002000u, 0x0005u, path, IntPtr.Zero);
                SHChangeNotify(0x08000000, 0u, IntPtr.Zero, IntPtr.Zero);
            }
            catch { }
        }

        public static bool OpenExternalUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                return true;
            }
            catch { return false; }
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport, Guid("0000010B-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPersistFile
        {
            void GetClassID(out Guid pClassID);
            [PreserveSig] int IsDirty();
            void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
            void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
            void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
            void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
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

        public static string ReadShortcutAppUserModelId(string shortcutPath)
        {
            IPropertyStore store = null;
            try
            {
                Guid iid = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
                SHGetPropertyStoreFromParsingName(shortcutPath, IntPtr.Zero, 2u, ref iid, out store);
                PROPERTYKEY key = new PROPERTYKEY { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5u };
                PROPVARIANT pv;
                store.GetValue(ref key, out pv);
                try
                {
                    if (pv.vt == 31 && pv.ptr != IntPtr.Zero) return Marshal.PtrToStringUni(pv.ptr) ?? "";
                    return "";
                }
                finally { PropVariantClear(ref pv); }
            }
            catch { return null; }
            finally { if (store != null) { try { Marshal.ReleaseComObject(store); } catch { } } }
        }

        public static void CreateShortcut(
            string shortcutPath,
            string targetPath,
            string arguments,
            string workingDirectory,
            string description,
            string iconPath,
            int iconIndex,
            string appId)
        {
            if (string.IsNullOrWhiteSpace(shortcutPath)) throw new ArgumentException("快捷方式路径不能为空。");
            if (string.IsNullOrWhiteSpace(targetPath)) throw new ArgumentException("快捷方式目标不能为空。");
            string fullShortcut = Path.GetFullPath(shortcutPath);
            string parent = Path.GetDirectoryName(fullShortcut);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            string tempPath = fullShortcut + "." + Guid.NewGuid().ToString("N") + ".tmp.lnk";
            string backupPath = fullShortcut + "." + Guid.NewGuid().ToString("N") + ".bak";
            bool hadOriginal = File.Exists(fullShortcut);
            bool installed = false;
            bool succeeded = false;
            IShellLinkW link = null;
            IPersistFile persist = null;
            try
            {
                try
                {
                    link = (IShellLinkW)new ShellLink();
                    persist = (IPersistFile)link;
                    link.SetPath(targetPath);
                    link.SetArguments(arguments ?? "");
                    link.SetWorkingDirectory(workingDirectory ?? "");
                    link.SetDescription(description ?? "");
                    if (!string.IsNullOrEmpty(iconPath)) link.SetIconLocation(iconPath, iconIndex);
                    persist.Save(tempPath, true);
                }
                finally
                {
                    if (persist != null) { try { Marshal.ReleaseComObject(persist); } catch { } }
                    if (link != null) { try { Marshal.ReleaseComObject(link); } catch { } }
                }
                if (hadOriginal) File.Replace(tempPath, fullShortcut, backupPath, true);
                else File.Move(tempPath, fullShortcut);
                installed = true;
                string iconSpec = string.IsNullOrEmpty(iconPath) ? "" : iconPath + "," + iconIndex;
                if (!SetShortcutIdentity(fullShortcut, appId, iconSpec))
                    throw new InvalidOperationException("无法写入快捷方式身份。");
                succeeded = true;
                RefreshShellItem(fullShortcut);
            }
            catch
            {
                if (installed)
                {
                    try { if (File.Exists(fullShortcut)) File.Delete(fullShortcut); } catch { }
                    if (hadOriginal && File.Exists(backupPath)) { try { File.Move(backupPath, fullShortcut); } catch { } }
                }
                throw;
            }
            finally
            {
                if (File.Exists(tempPath)) { try { File.Delete(tempPath); } catch { } }
                if (succeeded && File.Exists(backupPath)) { try { File.Delete(backupPath); } catch { } }
            }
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

        public static void StrokeRound(Graphics g, Color color, RectangleF r, float radius, float width)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (Pen pen = new Pen(color, width)) { pen.Alignment = PenAlignment.Inset; g.DrawPath(pen, p); }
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
        private bool _closing;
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    Region region = Region;
                    if (region != null) { Region = null; region.Dispose(); }
                }
                catch { }
            }
            base.Dispose(disposing);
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
                fill = UiTheme.SurfaceMuted; border = UiTheme.Line; ink = UiTheme.DisabledText;
            }
            else if (Kind == UiButtonKind.Primary || (_selected && Kind == UiButtonKind.Secondary))
            {
                fill = _pressed ? UiTheme.PrimaryPressed : (_hover ? UiTheme.PrimaryHover : UiTheme.Primary);
                border = fill; ink = Color.White; fontStyle = FontStyle.Bold;
            }
            else if (Kind == UiButtonKind.Danger)
            {
                fill = _pressed ? Color.FromArgb(0x8B, 0x2C, 0x26) : (_hover ? UiTheme.DangerHover : UiTheme.Danger);
                border = fill; ink = Color.White; fontStyle = FontStyle.Bold;
            }
            else if (Kind == UiButtonKind.DangerOutline)
            {
                fill = _pressed ? UiTheme.DangerSoft : (_hover ? UiTheme.DangerSoft : UiTheme.Surface);
                border = UiTheme.Danger; ink = UiTheme.Danger; fontStyle = FontStyle.Bold;
            }
            else if (Kind == UiButtonKind.Ghost)
            {
                fill = _pressed ? UiTheme.Pressed : (_hover ? UiTheme.Hover : BackColor);
                border = Color.Empty; ink = _hover ? UiTheme.Text : UiTheme.Muted;
            }
            else
            {
                fill = _pressed ? UiTheme.AccentSoft : (_hover ? UiTheme.AccentSoft : UiTheme.Surface);
                border = _hover || _pressed ? UiTheme.LineStrong : UiTheme.Line;
                ink = UiTheme.Text;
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
        private const int LogicalWidth = 300;
        private const int LogicalHeight = 300;
        private const int ContentLogicalHeight = 512;
        private const int WH_MOUSE_LL = 14;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private readonly UiMainView _view;
        private readonly UiWinButton _close = new UiWinButton();
        private int _scroll;
        private bool _showWithoutActivation;
        private IntPtr _mouseHook = IntPtr.Zero;
        private LowLevelMouseProc _mouseHookProc;

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        public UiDetailsDialog(UiMainView view) : base(22)
        {
            _view = view ?? new UiMainView();
            AccessibleRole = AccessibleRole.Dialog;
            AccessibleDescription = BuildAccessibleSummary(_view);
            Text = "运行与设备详情";
            ShowInTaskbar = false;
            TopMost = true;
            _close.IconKind = "close"; _close.DangerOnHover = true; _close.BackColor = UiTheme.Surface; _close.AccessibleName = "关闭";
            Controls.Add(_close);
            _close.Click += delegate { Close(); };
        }

        protected override bool ShowWithoutActivation { get { return _showWithoutActivation; } }

        public void ShowPopup(bool noActivate)
        {
            _showWithoutActivation = noActivate;
            IntPtr handle = Handle;
            SettleClientSize(LogicalWidth, LogicalHeight);
            LayoutControls();
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = UiCompactPlacement.BottomRight(work, Size, S(8));
            if (!Visible) Show();
            if (noActivate) InstallMouseHook();
            else
            {
                UninstallMouseHook();
                try { Activate(); } catch { }
            }
        }

        protected override void OnActivated(EventArgs e)
        {
            UninstallMouseHook();
            base.OnActivated(e);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible) Close();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            if (!Visible) UninstallMouseHook();
            base.OnVisibleChanged(e);
        }

        protected override void Dispose(bool disposing)
        {
            UninstallMouseHook();
            base.Dispose(disposing);
        }

        private void InstallMouseHook()
        {
            if (_mouseHook != IntPtr.Zero) return;
            try
            {
                _mouseHookProc = MouseHookProc;
                _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseHookProc, GetModuleHandle(null), 0);
            }
            catch
            {
                _mouseHook = IntPtr.Zero;
                _mouseHookProc = null;
            }
        }

        private void UninstallMouseHook()
        {
            if (_mouseHook != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_mouseHook); } catch { }
                _mouseHook = IntPtr.Zero;
            }
            _mouseHookProc = null;
        }

        private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Visible && (wParam == new IntPtr(WM_LBUTTONDOWN) || wParam == new IntPtr(WM_RBUTTONDOWN)))
            {
                try
                {
                    MSLLHOOKSTRUCT data = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    if (data.pt.X < Left || data.pt.X >= Right || data.pt.Y < Top || data.pt.Y >= Bottom)
                    {
                        try { BeginInvoke(new Action(Close)); } catch { }
                    }
                }
                catch { }
            }
            return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ClientSize = new Size(S(LogicalWidth), S(LogicalHeight));
            ApplyRoundedRegion();
            LayoutControls();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            ClientSize = new Size((int)Math.Round(LogicalWidth * e.DeviceDpiNew / 96f), (int)Math.Round(LogicalHeight * e.DeviceDpiNew / 96f));
            ApplyRoundedRegion();
            LayoutControls();
            Invalidate();
        }

        private void LayoutControls()
        {
            _close.Bounds = S(256, 12, 28, 28);
        }

        public void PrepareToShow(Form owner)
        {
            IntPtr h = Handle;
            SettleClientSize(LogicalWidth, LogicalHeight);
            LayoutControls();
            CenterOnOwnerOrScreen(owner);
        }

        private int MaxScrollPixels()
        {
            int viewH = Math.Max(1, Height - S(8) - S(60));
            return Math.Max(0, S(ContentLogicalHeight) - viewH);
        }

        private void ScrollBy(int delta)
        {
            int max = MaxScrollPixels();
            int next = Math.Max(0, Math.Min(max, _scroll + delta));
            if (next == _scroll) return;
            _scroll = next;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ScrollBy(e.Delta > 0 ? -S(40) : S(40));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < S(56)) { DragWindow(); return; }
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { e.Handled = true; Close(); return; }
            if (e.KeyCode == Keys.Down) { ScrollBy(S(26)); e.Handled = true; return; }
            if (e.KeyCode == Keys.Up) { ScrollBy(-S(26)); e.Handled = true; return; }
            if (e.KeyCode == Keys.PageDown) { ScrollBy(S(180)); e.Handled = true; return; }
            if (e.KeyCode == Keys.PageUp) { ScrollBy(-S(180)); e.Handled = true; return; }
            if (e.KeyCode == Keys.Home) { _scroll = 0; Invalidate(); e.Handled = true; return; }
            if (e.KeyCode == Keys.End) { _scroll = MaxScrollPixels(); Invalidate(); e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        private static string BuildAccessibleSummary(UiMainView v)
        {
            if (v == null) return "";
            StringBuilder sb = new StringBuilder();
            sb.Append("运行与设备详情。");
            sb.Append("温控策略 ").Append(v.StrategyText).Append("；");
            sb.Append("游戏锁 ").Append(v.GameLockText).Append("；");
            sb.Append("CPU 温度 ").Append(v.CpuTempText).Append("，负载 ").Append(v.CpuLoadText).Append("；");
            sb.Append("GPU 温度 ").Append(v.GpuTempText).Append("，负载 ").Append(v.GpuLoadText).Append("；");
            sb.Append("在线 ").Append(v.OnlineText).Append("；");
            sb.Append("设备模式 ").Append(v.DeviceModeText).Append("；");
            sb.Append("当前档位 ").Append(v.GearText).Append("；");
            sb.Append("室温 ").Append(v.RoomTempText).Append("，湿度 ").Append(v.HumidityText).Append("；");
            sb.Append("PM2.5 ").Append(v.Pm25ValueText).Append("；");
            sb.Append("滤芯 ").Append(v.FilterText).Append("。");
            return sb.ToString();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale;
            g.Clear(UiTheme.Surface);
            UiDraw.Configure(g);

            int top = S(60);
            int viewH = Math.Max(1, Height - S(8) - top);
            int contentPx = S(ContentLogicalHeight);
            int maxScroll = Math.Max(0, contentPx - viewH);
            if (_scroll > maxScroll) _scroll = maxScroll;
            if (_scroll < 0) _scroll = 0;

            int y = top - _scroll;
            DrawSectionHeader(g, s, ref y, "运行");
            DrawRow(g, s, ref y, "温控策略", _view.StrategyText);
            DrawRow(g, s, ref y, "游戏锁", _view.GameLockText);
            DrawRow(g, s, ref y, "手动控制", _view.ManualOverride ? (_view.ManualPending ? "正在应用" : "手动") : "关闭");
            DrawRow(g, s, ref y, "慢中值", _view.SlowValueText);
            DrawRow(g, s, ref y, "CPU 温度 / 负载", _view.CpuTempText + " · " + _view.CpuLoadText);
            DrawRow(g, s, ref y, "GPU 温度 / 负载", _view.GpuTempText + " · " + _view.GpuLoadText);
            DrawRow(g, s, ref y, "升 / 回落阈值", _view.HighThresholdText + " / " + _view.LowThresholdText);
            y += S(10);
            DrawSectionHeader(g, s, ref y, "设备");
            DrawRow(g, s, ref y, "在线", _view.OnlineText);
            DrawRow(g, s, ref y, "电源", !_view.PurifierPowerKnown ? "--" : (_view.PurifierPowerOn ? "开启" : "关闭"));
            DrawRow(g, s, ref y, "设备模式", _view.DeviceModeText);
            DrawRow(g, s, ref y, "当前档位", _view.GearText);
            DrawRow(g, s, ref y, "转速", _view.RpmText);
            DrawRow(g, s, ref y, "室温", _view.RoomTempText);
            DrawRow(g, s, ref y, "湿度", _view.HumidityText);
            DrawRow(g, s, ref y, "PM2.5", (_view.Pm25ValueText ?? "--") + (string.IsNullOrEmpty(_view.Pm25GradeText) ? "" : " · " + _view.Pm25GradeText));
            DrawRow(g, s, ref y, "滤芯", _view.FilterText);
            DrawRow(g, s, ref y, "滤芯预计", _view.FilterDaysText);
            // TextRenderer 走 GDI，不受 Graphics.Clip 约束：内容画完后用底色盖回标题区与底部留白。
            using (SolidBrush cover = new SolidBrush(UiTheme.Surface))
            {
                g.FillRectangle(cover, 0, 0, Width, top);
                int bottom = top + viewH;
                if (bottom < Height) g.FillRectangle(cover, 0, bottom, Width, Height - bottom);
            }
            TextRenderer.DrawText(g, "运行与设备详情", UiTheme.Font(14f * s, FontStyle.Bold),
                new Rectangle(S(20), S(12), S(218), S(26)), UiTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "只读快照 · 不改变控制状态", UiTheme.Font(9.5f * s, FontStyle.Regular),
                new Rectangle(S(20), S(36), S(218), S(16)), UiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (maxScroll > 0) DrawScrollBar(g, s, top, viewH, contentPx, maxScroll);
            DrawSurfaceBorder(g);
        }

        private const int DetailRowHeight = 26;

        private void DrawSectionHeader(Graphics g, float s, ref int y, string title)
        {
            TextRenderer.DrawText(g, title, UiTheme.Font(10.5f * s, FontStyle.Bold),
                new Rectangle(S(20), y + S(2), S(256), S(20)), UiTheme.AccentText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            y += S(30);
        }

        private void DrawRow(Graphics g, float s, ref int y, string key, string value)
        {
            int rowH = S(DetailRowHeight);
            TextRenderer.DrawText(g, key, UiTheme.Font(9.8f * s, FontStyle.Regular),
                new Rectangle(S(20), y, S(104), rowH), UiTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, string.IsNullOrEmpty(value) ? "--" : value, UiTheme.Font(10f * s, FontStyle.Bold),
                new Rectangle(S(124), y, S(150), rowH), UiTheme.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            using (Pen pen = new Pen(UiTheme.Line, Math.Max(1f, s * 0.9f)))
            {
                pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dot;
                g.DrawLine(pen, S(20), y + rowH, Width - S(20), y + rowH);
            }
            y += rowH;
        }

        private void DrawScrollBar(Graphics g, float s, int top, int viewH, int contentPx, int maxScroll)
        {
            int width = Math.Max(2, S(4));
            int x = Width - S(12) - width;
            using (SolidBrush track = new SolidBrush(UiTheme.PanelLeft)) g.FillRectangle(track, x, top, width, viewH);
            int thumbH = Math.Max(S(24), (int)(viewH * (viewH / (double)contentPx)));
            if (thumbH > viewH) thumbH = viewH;
            int thumbY = top + (int)((viewH - thumbH) * (_scroll / (double)maxScroll));
            using (SolidBrush thumb = new SolidBrush(UiTheme.Muted)) g.FillRectangle(thumb, x, thumbY, width, thumbH);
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
            AccessibleRole = AccessibleRole.Dialog;
            AccessibleDescription = _message;
            Text = caption ?? "净控";
            ShowInTaskbar = false;
            _close.IconKind = "close"; _close.DangerOnHover = true; _close.BackColor = UiTheme.Surface; _close.AccessibleName = "关闭";
            _cancel.Kind = UiButtonKind.Secondary; _cancel.Text = "取消"; _cancel.TextSize = 11.5f;
            _ok.Kind = danger ? UiButtonKind.Danger : UiButtonKind.Primary;
            _ok.Text = informationOnly ? "知道了" : "确认"; _ok.TextSize = 11.5f;
            Controls.Add(_close); if (!informationOnly) Controls.Add(_cancel); Controls.Add(_ok);
            _close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            _cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            _ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            CancelButton = informationOnly ? _ok : _cancel;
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
            string title = Text ?? "净控";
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
        // 异步回调里 Form.ActiveForm 可能为 null；回退到最近显示的顶层窗口，避免对话框被置顶的主窗口遮住。
        private static Form ResolveOwner()
        {
            Form owner = TopLevelOf(Form.ActiveForm);
            if (owner != null && owner.Visible) return owner;
            for (int i = Application.OpenForms.Count - 1; i >= 0; i--)
            {
                Form form = Application.OpenForms[i];
                if (form == null || !form.Visible) continue;
                Form top = TopLevelOf(form);
                if (top != null && top.Visible) return top;
            }
            return owner;
        }

        private static Form TopLevelOf(Form form)
        {
            if (form == null) return null;
            if (form.TopLevel) return form;
            Control parent = form.Parent;
            while (parent != null)
            {
                Form parentForm = parent as Form;
                if (parentForm != null && parentForm.TopLevel) return parentForm;
                parent = parent.Parent;
            }
            return null;
        }

        public static void Info(string text, string caption)
        {
            using (UiConfirmDialog dlg = new UiConfirmDialog(caption, text, true, false))
            {
                Form owner = ResolveOwner();
                dlg.PrepareToShow(owner);
                UiNative.ShowDialog(dlg, owner);
            }
        }

        public static bool Confirm(string text, string caption, bool defaultYes, bool danger)
        {
            using (UiConfirmDialog dlg = new UiConfirmDialog(caption, text, false, danger))
            {
                Form owner = ResolveOwner();
                dlg.PrepareToShow(owner);
                return UiNative.ShowDialog(dlg, owner) == DialogResult.OK;
            }
        }
    }
}
