using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MiPurifierNext.Ui
{
    public enum UiCompactView
    {
        Control = 0,
        GameList = 1,
        AddGame = 2,
        EditGame = 3,
        PickProcess = 4,
        Settings = 5
    }

    public sealed class UiCompactPalette
    {
        public bool IsLight { get; private set; }
        public Color Background { get; private set; }
        public Color BackgroundSub { get; private set; }
        public Color Card { get; private set; }
        public Color Text { get; private set; }
        public Color Muted { get; private set; }
        public Color Line { get; private set; }
        public Color LineStrong { get; private set; }
        public Color StatusDot { get; private set; }
        public Color Error { get; private set; }
        public Color ErrorSoft { get; private set; }
        public Color Accent { get; private set; }
        public Color AccentSoft { get; private set; }
        public Color AccentText { get; private set; }
        public Color AccentFill { get; private set; }
        public Color AccentFillHover { get; private set; }
        public Color AccentFillPressed { get; private set; }
        public Color OnAccent { get; private set; }
        public Color Track { get; private set; }
        public Color Warning { get; private set; }
        public Color WarningSoft { get; private set; }
        public Color GameLock { get; private set; }
        public Color GameLockSoft { get; private set; }
        public Color Closed { get; private set; }
        public Color ClosedSoft { get; private set; }
        public Color WarningAccent { get; private set; }
        public Color WarningFill { get; private set; }
        public Color GameLockAccent { get; private set; }
        public Color GameLockFill { get; private set; }
        public Color ClosedAccent { get; private set; }
        public Color ClosedFill { get; private set; }

        public static UiCompactPalette Light { get { return new UiCompactPalette(true); } }
        public static UiCompactPalette Dark { get { return new UiCompactPalette(false); } }

        private UiCompactPalette(bool light)
        {
            IsLight = light;
            if (light)
            {
                Background = Color.FromArgb(0xFB, 0xFD, 0xFF);
                BackgroundSub = Color.FromArgb(0xF2, 0xF6, 0xF8);
                Card = Color.FromArgb(0xFF, 0xFF, 0xFF);
                Text = Color.FromArgb(0x15, 0x22, 0x2B);
                Muted = Color.FromArgb(0x5C, 0x6F, 0x7A);
                Line = Color.FromArgb(0xE2, 0xE5, 0xE8);
                LineStrong = Color.FromArgb(0xCF, 0xD3, 0xD7);
                StatusDot = Color.FromArgb(0x0D, 0x94, 0x88);
                Error = Color.FromArgb(0xB8, 0x42, 0x3A);
                ErrorSoft = Color.FromArgb(0xF4, 0xE8, 0xE9);
                Accent = Color.FromArgb(0x0D, 0x94, 0x88);
                AccentSoft = Color.FromArgb(0xE1, 0xF1, 0xF2);
                AccentText = Color.FromArgb(0x0F, 0x76, 0x6E);
                AccentFill = Color.FromArgb(0x0F, 0x76, 0x6E);
                AccentFillHover = Color.FromArgb(0x0C, 0x66, 0x5F);
                AccentFillPressed = Color.FromArgb(0x0A, 0x57, 0x51);
                OnAccent = Color.FromArgb(0xFF, 0xFF, 0xFF);
                Track = Color.FromArgb(0xDF, 0xE9, 0xEC);
                Warning = Color.FromArgb(0xA8, 0x51, 0x07);
                WarningSoft = Color.FromArgb(0xFA, 0xF0, 0xDD);
                GameLock = Color.FromArgb(0x43, 0x3C, 0xC8);
                GameLockSoft = Color.FromArgb(0xE9, 0xEB, 0xFD);
                Closed = Color.FromArgb(0x55, 0x63, 0x76);
                ClosedSoft = Color.FromArgb(0xE9, 0xED, 0xF1);
                WarningAccent = Color.FromArgb(0xD9, 0x77, 0x06);
                WarningFill = Color.FromArgb(0xB4, 0x53, 0x09);
                GameLockAccent = Color.FromArgb(0x4F, 0x46, 0xE5);
                GameLockFill = Color.FromArgb(0x4F, 0x46, 0xE5);
                ClosedAccent = Color.FromArgb(0x64, 0x74, 0x8B);
                ClosedFill = Color.FromArgb(0x64, 0x74, 0x8B);
            }
            else
            {
                Background = Color.FromArgb(0x13, 0x19, 0x1F);
                BackgroundSub = Color.FromArgb(0x1A, 0x22, 0x2A);
                Card = Color.FromArgb(0x18, 0x20, 0x28);
                Text = Color.FromArgb(0xEA, 0xF2, 0xF5);
                Muted = Color.FromArgb(0x8F, 0xA3, 0xAE);
                Line = Color.FromArgb(0x2B, 0x30, 0x35);
                LineStrong = Color.FromArgb(0x42, 0x47, 0x4C);
                StatusDot = Color.FromArgb(0x2D, 0xD4, 0xBF);
                Error = Color.FromArgb(0xE5, 0x7A, 0x72);
                ErrorSoft = Color.FromArgb(0x35, 0x28, 0x2C);
                Accent = Color.FromArgb(0x2D, 0xD4, 0xBF);
                AccentSoft = Color.FromArgb(0x17, 0x35, 0x37);
                AccentText = Color.FromArgb(0x5E, 0xEA, 0xD4);
                AccentFill = Color.FromArgb(0x0F, 0x76, 0x6E);
                AccentFillHover = Color.FromArgb(0x0C, 0x66, 0x5F);
                AccentFillPressed = Color.FromArgb(0x0A, 0x57, 0x51);
                OnAccent = Color.FromArgb(0xFF, 0xFF, 0xFF);
                Track = Color.FromArgb(0x26, 0x35, 0x3D);
                Warning = Color.FromArgb(0xFB, 0xBF, 0x24);
                WarningSoft = Color.FromArgb(0x3A, 0x32, 0x24);
                GameLock = Color.FromArgb(0x81, 0x8C, 0xF8);
                GameLockSoft = Color.FromArgb(0x26, 0x2C, 0x4A);
                Closed = Color.FromArgb(0x94, 0xA3, 0xB8);
                ClosedSoft = Color.FromArgb(0x27, 0x30, 0x3A);
                WarningAccent = Color.FromArgb(0xFB, 0xBF, 0x24);
                WarningFill = Color.FromArgb(0xB4, 0x53, 0x09);
                GameLockAccent = Color.FromArgb(0x81, 0x8C, 0xF8);
                GameLockFill = Color.FromArgb(0x4F, 0x46, 0xE5);
                ClosedAccent = Color.FromArgb(0x94, 0xA3, 0xB8);
                ClosedFill = Color.FromArgb(0x64, 0x74, 0x8B);
            }
        }

        private static int _appsLightThemeCache = -1;

        public static void InvalidateThemeCache()
        {
            _appsLightThemeCache = -1;
            UiTrayIconRenderer.InvalidateThemeCache();
        }

        public static UiCompactPalette Current()
        {
            return ReadAppsLightTheme() ? Light : Dark;
        }

        public static bool ReadAppsLightTheme()
        {
            int cached = _appsLightThemeCache;
            if (cached >= 0) return cached == 1;
            bool light = ReadAppsLightThemeCore();
            _appsLightThemeCache = light ? 1 : 0;
            return light;
        }

        private static bool ReadAppsLightThemeCore()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("AppsUseLightTheme");
                        if (value != null) return Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0;
                    }
                }
            }
            catch { }
            try { return UiTrayIconRenderer.IsLightTaskbar(); }
            catch { return true; }
        }
    }

    public enum UiCompactTone { Accent = 0, Warning = 1, GameLock = 2, Error = 3, Closed = 4 }

    public sealed class UiCompactState
    {
        public bool Online;
        public bool PowerKnown;
        public bool PowerOn;
        public bool PowerEnabled;
        public bool ControlsEnabled;
        public bool Dimmed;
        public bool ManualOverride;
        public bool ManualPending;
        public bool ConnectionConfigured = true;
        public bool ReconnectClickable;
        public UiPurifierMode Mode = UiPurifierMode.Unknown;
        public int Level;
        public string TempValue = "--";
        public string TempLabel = "CPU 温度";
        public string TempHint = "";
        public string LevelText;
        public string LevelSummary = "不可调节";
        public double RingFraction = 0.32;
        public UiCompactTone Tone = UiCompactTone.Accent;
        public bool Paused;
        public bool Boosting;
        public bool GameLocked;
        public int RemainMinutes;
        public string Pm25Value = "--";
        public string RoomValue = "--";
        public string HumidityValue = "--";
        public string FilterValue = "--";
        public int FilterDays = -1;
        public string BottomLine = "PM2.5 -- · -- · -- · 滤芯 --";
        public string Pm25Text = "PM2.5 --";
        public string RoomText = "室温 --";
        public string HumidityText = "湿度 --";
        public string FilterText = "滤芯 --";
        public string StatusText = "离线";
        public string ControlText = "等待设备状态";
        public string ControlDetail = "连接设备后查看实时状态";
        public string PowerText = "电源";
        public string ManualText = "";

        public bool SameAs(UiCompactState o)
        {
            if (o == null) return false;
            return Online == o.Online && PowerKnown == o.PowerKnown && PowerOn == o.PowerOn &&
                   PowerEnabled == o.PowerEnabled && ControlsEnabled == o.ControlsEnabled && Dimmed == o.Dimmed &&
                   ManualOverride == o.ManualOverride && ManualPending == o.ManualPending &&
                   ConnectionConfigured == o.ConnectionConfigured && ReconnectClickable == o.ReconnectClickable &&
                   Mode == o.Mode && Level == o.Level &&
                   string.Equals(TempValue, o.TempValue, StringComparison.Ordinal) &&
                   string.Equals(TempLabel, o.TempLabel, StringComparison.Ordinal) &&
                   string.Equals(TempHint, o.TempHint, StringComparison.Ordinal) &&
                   string.Equals(LevelText, o.LevelText, StringComparison.Ordinal) &&
                   string.Equals(LevelSummary, o.LevelSummary, StringComparison.Ordinal) &&
                   RingFraction == o.RingFraction && Tone == o.Tone &&
                   Paused == o.Paused && Boosting == o.Boosting && GameLocked == o.GameLocked &&
                   RemainMinutes == o.RemainMinutes &&
                   string.Equals(Pm25Value, o.Pm25Value, StringComparison.Ordinal) &&
                   string.Equals(RoomValue, o.RoomValue, StringComparison.Ordinal) &&
                   string.Equals(HumidityValue, o.HumidityValue, StringComparison.Ordinal) &&
                   string.Equals(FilterValue, o.FilterValue, StringComparison.Ordinal) &&
                   FilterDays == o.FilterDays &&
                   string.Equals(BottomLine, o.BottomLine, StringComparison.Ordinal) &&
                   string.Equals(Pm25Text, o.Pm25Text, StringComparison.Ordinal) &&
                   string.Equals(RoomText, o.RoomText, StringComparison.Ordinal) &&
                   string.Equals(HumidityText, o.HumidityText, StringComparison.Ordinal) &&
                   string.Equals(FilterText, o.FilterText, StringComparison.Ordinal) &&
                   string.Equals(StatusText, o.StatusText, StringComparison.Ordinal) &&
                   string.Equals(ControlText, o.ControlText, StringComparison.Ordinal) &&
                   string.Equals(ControlDetail, o.ControlDetail, StringComparison.Ordinal) &&
                   string.Equals(PowerText, o.PowerText, StringComparison.Ordinal) &&
                   string.Equals(ManualText, o.ManualText, StringComparison.Ordinal);
        }

        public static UiCompactState Build(ControllerSnapshot s, DateTime now)
        {
            return Build(s, now, true);
        }

        public static UiCompactState Build(ControllerSnapshot s, DateTime now, bool connectionConfigured)
        {
            UiCompactState state = new UiCompactState();
            state.ConnectionConfigured = connectionConfigured;
            if (s == null)
            {
                if (!connectionConfigured) MarkUnconnected(state);
                return state;
            }
            UiMainView v = UiViewRules.Build(s, now, new UiDataInput(), true);
            bool fresh = s.Online && s.LastStatus != null && s.StatusAgeSeconds >= 0 &&
                         s.StatusAgeSeconds <= UiViewRules.StatusFreshSeconds;
            // 手动/自动下发后控制器会清掉状态年龄并保留上一份状态作占位：先照常显示，避免整屏变 "--"。
            bool placeholder = s.Online && s.LastStatus != null && s.StatusAgeSeconds < 0;
            bool dataValid = fresh || placeholder;
            bool dataUsable = dataValid && v.PurifierPowerKnown && v.PurifierPowerOn;
            state.Online = v.Online;
            state.PowerKnown = dataValid && v.PurifierPowerKnown;
            state.PowerOn = dataValid && v.PurifierPowerOn;
            state.PowerEnabled = dataValid && v.Online && v.PurifierPowerKnown;
            state.ControlsEnabled = dataUsable;
            state.Dimmed = !dataUsable;
            state.ManualOverride = v.ManualOverride;
            state.ManualPending = v.ManualPending;
            state.ReconnectClickable = !v.Online || !connectionConfigured;
            state.Mode = dataUsable ? v.PurifierMode : UiPurifierMode.Unknown;
            state.Level = dataUsable && v.PurifierMode == UiPurifierMode.Favorite && v.FavoriteLevel >= 0 ? v.FavoriteLevel : 0;
            state.LevelText = !dataUsable ? null :
                               (v.PurifierMode == UiPurifierMode.Sleep ? "静音" :
                               (v.PurifierMode == UiPurifierMode.Auto ? "自动" : null));
            state.PowerText = dataValid && v.PurifierPowerKnown ? (v.PurifierPowerOn ? "关电源" : "开电源") : "电源";
            state.LevelSummary = !dataUsable ? "不可调节" :
                                 (v.PurifierMode == UiPurifierMode.Sleep ? "静音" :
                                 (v.PurifierMode == UiPurifierMode.Auto ? "自动调节" : state.Level + " / 17 档"));
            state.RingFraction = dataUsable ? Math.Max(0.0, Math.Min(1.0, v.RingFraction)) : 0.0;
            state.StatusText = !v.Online ? (connectionConfigured ? "离线 · 重连" : "未连接") :
                               (dataValid && v.PurifierPowerKnown && !v.PurifierPowerOn ? "已关闭" : "在线");
            state.ControlText = string.IsNullOrEmpty(v.ControlText) ? "等待设备状态" : v.ControlText;
            state.ControlDetail = string.IsNullOrEmpty(v.ControlDetailText) ? "" : v.ControlDetailText;
            state.ManualText = v.ManualOverride ? (v.ManualPending ? "恢复中…" : "恢复自动") : "";
            if (connectionConfigured && s.IsPaused && !string.IsNullOrEmpty(state.ControlDetail)) state.ControlDetail = state.ControlDetail.Replace("剩余 ", "") + "后恢复";
            else if (connectionConfigured && s.IsBoosting && !string.IsNullOrEmpty(state.ControlDetail)) state.ControlDetail = state.ControlDetail.Replace("剩余 ", "") + "后结束";

            if (!connectionConfigured)
            {
                MarkUnconnected(state);
            }
            else if (!v.Online)
            {
                state.TempHint = "设备离线";
            }
            else if (dataValid && v.PurifierPowerKnown && !v.PurifierPowerOn)
            {
                state.ControlText = "设备已关闭";
                state.ControlDetail = "电源已关闭，自动控制暂停";
                state.TempHint = "电源已关闭";
            }
            else if (!dataValid && !s.IsPaused && !s.IsBoosting && !v.GameActive && !v.ManualOverride)
            {
                state.ControlText = "等待设备状态";
                state.ControlDetail = "正在获取最新读数";
                state.TempHint = "正在等待读数";
            }
            else if (state.TempValue == "--")
            {
                state.TempHint = "尚无温度读数";
            }

            if (dataUsable)
            {
                state.TempValue = FormatTemp(s.SlowTemp);
                state.TempHint = state.TempValue == "--" ? "尚无温度读数" : "";
                string pm25 = string.IsNullOrEmpty(v.Pm25ValueText) || v.Pm25ValueText == "--" ? "--" : v.Pm25ValueText;
                if (pm25 != "--" && !string.IsNullOrEmpty(v.Pm25GradeText)) pm25 = pm25 + " " + v.Pm25GradeText;
                string room = FormatRoomTemp(v.RoomTempText);
                string humidity = string.IsNullOrEmpty(v.HumidityText) ? "--" : v.HumidityText;
                string filter = string.IsNullOrEmpty(v.FilterText) ? "--" : v.FilterText;
                state.Pm25Value = pm25;
                state.RoomValue = room;
                state.HumidityValue = humidity;
                state.FilterValue = filter;
                state.FilterDays = v.FilterDays;
                if (v.FilterDays >= 0) filter = filter + "（" + v.FilterDays + "天）";
                state.BottomLine = "PM2.5 " + pm25 + " · " + room + " · " + humidity + " · 滤芯 " + filter;
                state.Pm25Text = "PM2.5 " + pm25;
                state.RoomText = "室温 " + room;
                state.HumidityText = "湿度 " + humidity;
                state.FilterText = "滤芯 " + filter;
            }
            state.Paused = v.PauseActive;
            state.Boosting = s.IsBoosting;
            state.GameLocked = v.GameActive;
            state.RemainMinutes = v.PauseActive ? v.PauseMinutes : (s.IsBoosting ? v.BoostMinutes : 0);
            if (!state.ConnectionConfigured) state.Tone = UiCompactTone.Closed;
            else if (!state.Online) state.Tone = UiCompactTone.Error;
            else if (state.PowerKnown && !state.PowerOn) state.Tone = UiCompactTone.Closed;
            else if (s.IsBoosting && !s.IsPaused) state.Tone = UiCompactTone.Warning;
            else if (v.GameActive && !s.IsPaused && !s.IsBoosting) state.Tone = UiCompactTone.GameLock;
            else state.Tone = UiCompactTone.Accent;
            return state;
        }

        private static void MarkUnconnected(UiCompactState state)
        {
            state.StatusText = "未连接";
            state.ControlText = "尚未连接设备";
            state.ControlDetail = "点击“连接与设置”开始";
            state.TempHint = "连接后显示温度";
        }
        private static string FormatTemp(double? slowTemp)
        {
            if (!slowTemp.HasValue || double.IsNaN(slowTemp.Value) || double.IsInfinity(slowTemp.Value)) return "--";
            return Math.Round(slowTemp.Value, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture) + "°";
        }

        private static string FormatRoomTemp(string text)
        {
            if (string.IsNullOrEmpty(text) || text == "--") return "--";
            if (text.EndsWith(".0°C", StringComparison.Ordinal))
                return text.Substring(0, text.Length - 4) + "°C";
            return text;
        }
    }
    public static class UiCompactPlacement
    {
        public static Point BottomRight(Rectangle workArea, Size windowSize, int margin)
        {
            int x = workArea.Right - windowSize.Width - margin;
            int y = workArea.Bottom - windowSize.Height - margin;
            if (x < workArea.Left) x = workArea.Left;
            if (y < workArea.Top) y = workArea.Top;
            if (x + windowSize.Width > workArea.Right) x = Math.Max(workArea.Left, workArea.Right - windowSize.Width);
            if (y + windowSize.Height > workArea.Bottom) y = Math.Max(workArea.Top, workArea.Bottom - windowSize.Height);
            return new Point(x, y);
        }
    }

    internal static class UiCompactDraw
    {
        internal static float ScaleOverride = 0f;

        internal static float ScaleFor(Control control)
        {
            if (ScaleOverride > 0f) return ScaleOverride;
            try { return Math.Max(1f, control.DeviceDpi / 96f); }
            catch { return 1f; }
        }
        public static Color Blend(Color foreground, Color background, int alpha)
        {
            int a = Math.Max(0, Math.Min(255, alpha));
            int r = (foreground.R * a + background.R * (255 - a)) / 255;
            int g = (foreground.G * a + background.G * (255 - a)) / 255;
            int b = (foreground.B * a + background.B * (255 - a)) / 255;
            return Color.FromArgb(255, r, g, b);
        }

        public static void DrawSwitch(Graphics g, RectangleF rect, bool on, Color active, Color faint, float s)
        {
            float radius = rect.Height / 2f;
            UiDraw.FillRound(g, on ? active : faint, rect, radius);
            float pad = Math.Max(1.6f * s, rect.Height * 0.14f);
            float d = rect.Height - pad * 2f;
            float x = on ? rect.Right - pad - d : rect.X + pad;
            using (SolidBrush knob = new SolidBrush(Color.White))
                g.FillEllipse(knob, x, rect.Y + pad, d, d);
        }
    }

    public delegate bool UiCompactGameSaveHandler(IList<GameRule> rules, bool noFocus, out string error);
    public class UiCompactLevelSlider : Control
    {
        public const int MinimumLevel = GameRuleCodec.MinLevel;
        public const int MaximumLevel = GameRuleCodec.MaxLevel;
        private int _value;
        private bool _dirty;
        private bool _dragging;
        private bool _hover;
        private UiCompactPalette _palette = UiCompactPalette.Light;

        public event EventHandler ValueCommitted;

        public UiCompactLevelSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Slider;
            AccessibleName = "风速档位";
            AccessibleDescription = "0 到 17 档。点击、左右拖动或按方向键调节，Home 到 0 档，End 到 17 档。";
            BackColor = _palette.Background;
            ValueVisible = true;
        }

        public int Value
        {
            get { return _value; }
            set { int next = Clamp(value); if (_value != next) { _value = next; Invalidate(); } }
        }

        public bool IsInteracting { get { return _dragging || (_dirty && Focused); } }

        public bool ValueVisible { get; set; }

        public bool Dimmed { get; set; }

        public string LevelText { get; set; }

        public Color AccentColor { get; set; }

        public void SetPalette(UiCompactPalette palette)
        {
            _palette = palette ?? UiCompactPalette.Light;
            BackColor = _palette.Background;
            Invalidate();
        }

        public static float LevelToFraction(int level)
        {
            return Clamp(level) / (float)MaximumLevel;
        }

        public static int FractionToLevel(float fraction)
        {
            if (fraction <= 0f) return MinimumLevel;
            if (fraction >= 1f) return MaximumLevel;
            return Clamp((int)Math.Round(fraction * MaximumLevel, MidpointRounding.AwayFromZero));
        }

        private static int Clamp(int value)
        {
            return GameRuleCodec.ClampLevel(value);
        }

        private float UiScale()
        {
            return UiCompactDraw.ScaleFor(this);
        }

        private RectangleF TrackRect(float s)
        {
            float pad = 6f * s;
            float left = pad;
            float right = Math.Max(left + 1f, Width - pad);
            float thickness = 4f * s;
            return new RectangleF(left, Height / 2f - thickness / 2f, right - left, thickness);
        }

        public void SetInitialValue(int value)
        {
            int next = Clamp(value);
            if (_value != next) { _value = next; Invalidate(); }
            _dirty = false;
        }

        public void Commit()
        {
            if (!_dirty) return;
            _dirty = false;
            EventHandler handler = ValueCommitted;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public void Nudge(int delta)
        {
            if (!Enabled || delta == 0) return;
            int next = Clamp(_value + delta);
            if (next == _value) return;
            _value = next;
            _dirty = true;
            Invalidate();
            Commit();
        }

        private void SetFromX(int x, bool markDirty)
        {
            float s = UiScale();
            RectangleF track = TrackRect(s);
            float fraction = (x - track.Left) / Math.Max(1f, track.Width);
            int next = FractionToLevel(fraction);
            if (_value == next) return;
            _value = next;
            if (markDirty) _dirty = true;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            float s = UiScale();
            RectangleF track = TrackRect(s);
            if (e.Y < track.Y - 12f * s || e.Y > track.Y + 12f * s) return;
            Focus();
            _dragging = true;
            Capture = true;
            SetFromX(e.X, true);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging && Enabled) SetFromX(e.X, true);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_dragging) return;
            _dragging = false;
            Capture = false;
            if (_dirty) Commit();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && _dragging)
            {
                _dragging = false;
                if (_dirty) Commit();
            }
        }


        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down ||
                key == Keys.PageUp || key == Keys.PageDown || key == Keys.Home || key == Keys.End) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!Enabled)
            {
                base.OnKeyDown(e);
                return;
            }
            int old = _value;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value = _value + 1;
            else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value = _value - 1;
            else if (e.KeyCode == Keys.PageUp) Value = _value + 4;
            else if (e.KeyCode == Keys.PageDown) Value = _value - 4;
            else if (e.KeyCode == Keys.Home) Value = MinimumLevel;
            else if (e.KeyCode == Keys.End) Value = MaximumLevel;
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                if (_dirty) Commit();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            if (_value != old)
            {
                _dirty = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                Invalidate();
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            Keys key = e.KeyCode;
            if (Enabled && (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down ||
                            key == Keys.PageUp || key == Keys.PageDown || key == Keys.Home || key == Keys.End) && _dirty)
            {
                e.Handled = true;
                Commit();
            }
            base.OnKeyUp(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale();
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            RectangleF track = TrackRect(s);
            float cy = track.Y + track.Height / 2f;
            float radius = track.Height / 2f;
            Color accent = AccentColor.IsEmpty ? _palette.Accent : AccentColor;
            Color trackColor = Enabled ? _palette.Track : UiCompactDraw.Blend(_palette.Track, _palette.Background, 120);
            UiDraw.FillRound(g, trackColor, track, radius);
            float fraction = LevelToFraction(_value);
            float thumbX = track.Left + track.Width * fraction;
            if (!Enabled)
            {
                Color off = UiCompactDraw.Blend(_palette.Error, _palette.Background, 130);
                float d = 7f * s;
                using (SolidBrush dot = new SolidBrush(off))
                    g.FillEllipse(dot, thumbX - d / 2f, cy - d / 2f, d, d);
                return;
            }
            Color fill = Dimmed ? UiCompactDraw.Blend(_palette.Muted, _palette.Background, 130) : accent;
            if (thumbX - track.Left > 0.5f)
                UiDraw.FillRound(g, fill, new RectangleF(track.Left, track.Y, thumbX - track.Left, track.Height), radius);
            float thumbR = (_hover || _dragging) ? 6.2f * s : 5.6f * s;
            float diameter = thumbR * 2f;
            using (SolidBrush thumbFill = new SolidBrush(_palette.Card))
                g.FillEllipse(thumbFill, thumbX - thumbR, cy - thumbR, diameter, diameter);
            using (Pen ring = new Pen(fill, Math.Max(1.6f, 2.2f * s)))
            {
                float inset = ring.Width / 2f;
                g.DrawEllipse(ring, thumbX - thumbR + inset, cy - thumbR + inset, diameter - ring.Width, diameter - ring.Width);
            }
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(accent, _palette.Background, 130);
                UiDraw.StrokeRound(g, focus, new RectangleF(track.Left - 4f * s, cy - 10f * s, track.Width + 8f * s, 20f * s), 10f * s, Math.Max(1f, s));
            }
        }
    }
    public sealed class CompactModeButton : Button
    {
        private bool _selected;
        private bool _hover;
        private bool _pressed;
        private bool _dimmed;
        private UiCompactPalette _palette = UiCompactPalette.Light;

        public UiPurifierMode Mode { get; private set; }
        public Color SelectedFillColor { get; set; }

        public bool Selected
        {
            get { return _selected; }
            set { if (_selected != value) { _selected = value; Invalidate(); } }
        }

        public bool Dimmed
        {
            get { return _dimmed; }
            set { if (_dimmed != value) { _dimmed = value; Invalidate(); } }
        }

        public CompactModeButton(UiPurifierMode mode)
        {
            Mode = mode;
            Text = mode == UiPurifierMode.Sleep ? "睡眠" : (mode == UiPurifierMode.Favorite ? "最爱" : "自动");
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            TabStop = true;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetPalette(UiCompactPalette palette)
        {
            _palette = palette ?? UiCompactPalette.Light;
            BackColor = _palette.Background;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale();
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            bool live = Enabled && !_dimmed;
            Color fill = SelectedFillColor.IsEmpty ? _palette.AccentFill : SelectedFillColor;
            RectangleF capsule = new RectangleF(12f * s - Left, 0f, 276f * s, Height);
            using (GraphicsPath clip = UiDraw.RoundRect(capsule, Height / 2f))
            {
                Region old = g.Clip;
                g.SetClip(clip, CombineMode.Intersect);
                using (SolidBrush track = new SolidBrush(_palette.BackgroundSub))
                    g.FillRectangle(track, capsule);
                if (Selected)
                {
                    Color pillColor = live ? fill : UiCompactDraw.Blend(fill, _palette.BackgroundSub, 80);
                    UiDraw.FillRound(g, pillColor, new RectangleF(2f * s, 2f * s, Width - 4f * s, Height - 4f * s), (Height - 4f * s) / 2f);
                }
                else if (live && (_hover || _pressed))
                {
                    using (SolidBrush b = new SolidBrush(UiCompactDraw.Blend(_palette.Text, _palette.BackgroundSub, _pressed ? 24 : 12)))
                        g.FillRectangle(b, 0f, 0f, Width, Height);
                }
                g.Clip = old;
            }
            Color ink = Selected
                ? (live ? _palette.OnAccent : UiCompactDraw.Blend(_palette.Muted, _palette.BackgroundSub, 150))
                : (live ? _palette.Muted : UiCompactDraw.Blend(_palette.Muted, _palette.BackgroundSub, 110));
            Font font = UiTheme.Font(11.0f * s, Selected ? FontStyle.Bold : FontStyle.Regular);
            TextRenderer.DrawText(g, Text ?? "", font, new Rectangle(0, 0, Width, Height), ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(ink, _palette.BackgroundSub, 130);
                UiDraw.StrokeRound(g, focus, new RectangleF(3f * s, 3f * s, Width - 6f * s, Height - 6f * s), (Height - 6f * s) / 2f, Math.Max(1f, s));
            }
        }
        private float UiScale()
        {
            return UiCompactDraw.ScaleFor(this);
        }
    }
    public sealed class CompactIconButton : Button
    {
        private bool _hover;
        private bool _pressed;
        private UiCompactPalette _palette = UiCompactPalette.Light;

        public string Kind { get; private set; }
        public bool LinkStyle { get; set; }

        public CompactIconButton(string kind)
        {
            Kind = kind ?? "";
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            TabStop = true;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetPalette(UiCompactPalette palette)
        {
            _palette = palette ?? UiCompactPalette.Light;
            BackColor = _palette.Background;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale();
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            bool textMode = !string.IsNullOrEmpty(Text);
            if (textMode)
            {
                if (LinkStyle)
                {
                    Color linkInk = !Enabled ? UiCompactDraw.Blend(_palette.Muted, _palette.Background, 110)
                        : ((_hover || _pressed) ? _palette.Text : _palette.Muted);
                    if (Enabled && (_hover || _pressed))
                    {
                        using (SolidBrush b = new SolidBrush(UiCompactDraw.Blend(_palette.Text, _palette.Background, _pressed ? 18 : 9)))
                            UiDraw.FillRound(g, b.Color, new RectangleF(1f * s, 2f * s, Width - 2f * s, Height - 4f * s), 5f * s);
                    }
                    Font linkFont = UiTheme.Font(9.8f * s, FontStyle.Regular);
                    TextRenderer.DrawText(g, Text ?? "", linkFont,
                        new Rectangle((int)Math.Round(8f * s), 0, Math.Max(1, Width - (int)Math.Round(8f * s)), Height), linkInk,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
                else
                {
                    RectangleF surface = new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s);
                    Color fill = _pressed ? UiCompactDraw.Blend(_palette.Text, _palette.Card, 20)
                        : (_hover ? UiCompactDraw.Blend(_palette.Text, _palette.Card, 8) : _palette.Card);
                    if (!Enabled) fill = _palette.Background;
                    UiDraw.FillRound(g, fill, surface, surface.Height / 2f);
                    UiDraw.StrokeRound(g, Enabled ? _palette.LineStrong : _palette.Line, surface, surface.Height / 2f, Math.Max(1f, s));
                    Color ink = Enabled ? _palette.Text : UiCompactDraw.Blend(_palette.Muted, _palette.Background, 110);
                    Font font = UiTheme.Font(9.4f * s, FontStyle.Bold);
                    TextRenderer.DrawText(g, Text ?? "", font, new Rectangle(0, 0, Width, Height), ink,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
                if (Focused && ShowFocusCues)
                {
                    Color focus = UiCompactDraw.Blend(_palette.Accent, _palette.Background, 150);
                    UiDraw.StrokeRound(g, focus, new RectangleF(2f * s, 2f * s, Width - 4f * s, Height - 4f * s),
                        LinkStyle ? 5f * s : (Height - 4f * s) / 2f, Math.Max(1f, s));
                }
                return;
            }
            Color iconInk = Enabled ? _palette.Text : UiCompactDraw.Blend(_palette.Text, _palette.Background, 95);
            if (Enabled && (_hover || _pressed))
            {
                using (SolidBrush hover = new SolidBrush(UiCompactDraw.Blend(iconInk, _palette.Background, _pressed ? 30 : 18)))
                    g.FillEllipse(hover, 1f * s, 1f * s, Width - 2f * s, Height - 2f * s);
            }
            float pad = 4f * s;
            float iconSize = Math.Min(Width, Height) - pad * 2f;
            RectangleF r = new RectangleF(pad, pad, iconSize, iconSize);
            float stroke = Math.Max(1.25f, 1.45f * s);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            float u = r.Width / 16f;
            if (Kind == "power")
            {
                using (Pen pen = new Pen(iconInk, stroke))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, cx - 5.4f * u, cy - 5.4f * u, 10.8f * u, 10.8f * u, -58f, 296f);
                    g.DrawLine(pen, cx, cy - 6.4f * u, cx, cy - 0.6f * u);
                }
            }
            else if (Kind == "back")
            {
                UiDraw.Glyph(g, "back", r, iconInk, stroke);
            }
            else
            {
                using (Pen pen = new Pen(iconInk, stroke))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    using (GraphicsPath body = UiDraw.RoundRect(new RectangleF(cx - 9f * u, cy - 5f * u, 18f * u, 10f * u), 5f * u))
                        g.DrawPath(pen, body);
                    g.DrawLine(pen, cx - 6.4f * u, cy, cx - 2.6f * u, cy);
                    g.DrawLine(pen, cx - 4.5f * u, cy - 1.9f * u, cx - 4.5f * u, cy + 1.9f * u);
                    using (SolidBrush dot = new SolidBrush(iconInk))
                    {
                        g.FillEllipse(dot, cx + 1.6f * u, cy - 2.1f * u, 2.2f * u, 2.2f * u);
                        g.FillEllipse(dot, cx + 4.4f * u, cy + 0.5f * u, 2.2f * u, 2.2f * u);
                    }
                }
            }
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(iconInk, _palette.Background, 120);
                using (Pen fp = new Pen(focus, Math.Max(1f, s)))
                    g.DrawEllipse(fp, 1f * s, 1f * s, Width - 2f * s, Height - 2f * s);
            }
        }
        private float UiScale()
        {
            return UiCompactDraw.ScaleFor(this);
        }
    }

    public sealed class CompactTextButton : Button
    {
        private bool _hover;
        private bool _pressed;
        private UiCompactPalette _palette = UiCompactPalette.Light;
        public bool ShowBackChevron { get; set; }
        public bool LinkStyle { get; set; }
        public bool AccentLink { get; set; }
        public bool Primary { get; set; }
        public bool Danger { get; set; }
        public bool PillStyle { get; set; }
        public bool OutlinePill { get; set; }
        public bool ShowDot { get; set; }
        public Color DotColor { get; set; }
        public Color PillFill { get; set; }
        public Color PillInk { get; set; }
        public string RightText { get; set; }
        public bool PlusIcon { get; set; }

        public CompactTextButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            TabStop = true;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            TextAlign = ContentAlignment.MiddleLeft;
            DotColor = Color.Empty;
            PillFill = Color.Empty;
            PillInk = Color.Empty;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetPalette(UiCompactPalette palette)
        {
            _palette = palette ?? UiCompactPalette.Light;
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale();
            Color bg = BackColor.IsEmpty ? _palette.Background : BackColor;
            g.Clear(bg);
            UiDraw.Configure(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            bool pill = PillStyle && !LinkStyle;
            bool primary = Primary && !LinkStyle;
            Color ink;
            if (primary) ink = _palette.OnAccent;
            else if (pill) ink = PillInk.IsEmpty ? _palette.AccentText : PillInk;
            else if (Danger) ink = _palette.Error;
            else if (LinkStyle && AccentLink) ink = _palette.AccentText;
            else if (!Enabled) ink = _palette.Muted;
            else ink = _palette.Text;

            if (primary)
            {
                Color fill = !Enabled ? UiCompactDraw.Blend(bg, _palette.OnAccent, 90)
                    : (_pressed ? _palette.AccentFillPressed : (_hover ? _palette.AccentFillHover : _palette.AccentFill));
                UiDraw.FillRound(g, fill, new RectangleF(0f, 0f, Width, Height), Height / 2f);
            }
            else if (pill)
            {
                bool hot = Enabled && (_hover || _pressed);
                Color fill = OutlinePill ? (hot ? _palette.AccentSoft : _palette.Card) : (PillFill.IsEmpty ? _palette.AccentSoft : PillFill);
                if (!Enabled) fill = UiCompactDraw.Blend(fill, bg, 120);
                UiDraw.FillRound(g, fill, new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), (Height - s) / 2f);
                if (OutlinePill) UiDraw.StrokeRound(g, hot ? _palette.Accent : _palette.LineStrong, new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), (Height - s) / 2f, Math.Max(1f, s));
            }
            else if (Enabled && (_hover || _pressed))
            {
                Color hover = Danger ? _palette.ErrorSoft : (_palette.AccentSoft);
                if (LinkStyle) hover = UiCompactDraw.Blend(ink, bg, 11);
                UiDraw.FillRound(g, _pressed ? UiCompactDraw.Blend(ink, bg, 24) : hover,
                    new RectangleF(1f * s, 1f * s, Width - 2f * s, Height - 2f * s), 5f * s);
            }
            float textLeft = pill ? 12f * s : 3f * s;
            if (pill && ShowDot)
            {
                Color dot = DotColor.IsEmpty ? _palette.StatusDot : DotColor;
                float dotSize = 6f * s;
                using (SolidBrush dotBrush = new SolidBrush(dot))
                    g.FillEllipse(dotBrush, 10f * s, (Height - dotSize) / 2f, dotSize, dotSize);
                textLeft = 21f * s;
            }
            if (ShowBackChevron)
            {
                float glyphSize = 14f * s;
                float gy = (Height - glyphSize) / 2f;
                UiDraw.Glyph(g, "back", new RectangleF(2f * s, gy, glyphSize, glyphSize), ink, Math.Max(1.1f, 1.25f * s));
                textLeft += glyphSize + 2f * s;
            }
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
            if (TextAlign == ContentAlignment.MiddleCenter || TextAlign == ContentAlignment.TopCenter || TextAlign == ContentAlignment.BottomCenter) flags |= TextFormatFlags.HorizontalCenter;
            else if (TextAlign == ContentAlignment.MiddleRight || TextAlign == ContentAlignment.TopRight || TextAlign == ContentAlignment.BottomRight) flags |= TextFormatFlags.Right;
            else flags |= TextFormatFlags.Left;
            Rectangle textRect = new Rectangle((int)Math.Round(textLeft), 0, Math.Max(1, Width - (int)Math.Round(textLeft) - (int)Math.Round(4f * s)), Height);
            if (!string.IsNullOrEmpty(RightText))
            {
                TextRenderer.DrawText(g, RightText, Font,
                    new Rectangle(0, 0, Math.Max(1, Width - (int)Math.Round(12f * s)), Height), _palette.AccentText,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
            if (PlusIcon)
            {
                float arm = Math.Min(Width, Height) * 0.18f;
                float cx = Width / 2f;
                float cy = Height / 2f;
                using (Pen plus = new Pen(ink, Math.Max(1.6f, 1.9f * s)))
                {
                    plus.StartCap = LineCap.Round;
                    plus.EndCap = LineCap.Round;
                    g.DrawLine(plus, cx - arm, cy, cx + arm, cy);
                    g.DrawLine(plus, cx, cy - arm, cx, cy + arm);
                }
            }
            else
            {
                TextRenderer.DrawText(g, Text ?? "", Font, textRect, ink, flags);
            }
            if (!PlusIcon && _hover && Enabled && LinkStyle)
            {
                Size textSize = TextRenderer.MeasureText(g, Text ?? "", Font, new Size(textRect.Width, textRect.Height), flags);
                int lineX = textRect.Left;
                if ((flags & TextFormatFlags.HorizontalCenter) != 0) lineX = textRect.Left + Math.Max(0, (textRect.Width - textSize.Width) / 2);
                else if ((flags & TextFormatFlags.Right) != 0) lineX = textRect.Right - textSize.Width;
                using (Pen underline = new Pen(UiCompactDraw.Blend(ink, bg, 110), Math.Max(1f, s)))
                    g.DrawLine(underline, lineX + 1f * s, Height / 2f + Font.Height / 2f + 1f * s, lineX + textSize.Width - 1f * s, Height / 2f + Font.Height / 2f + 1f * s);
            }
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(ink, bg, 130);
                float radius = (pill || primary) ? Height / 2f : 5f * s;
                UiDraw.StrokeRound(g, focus,
                    (pill || primary) ? new RectangleF(1.5f * s, 1.5f * s, Width - 3f * s, Height - 3f * s) : new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s),
                    radius, Math.Max(1f, s));
            }
        }
        private float UiScale()
        {
            return UiCompactDraw.ScaleFor(this);
        }
    }
    public sealed class CompactSwitch : Control
    {
        private bool _checked;
        private bool _pressed;
        private UiCompactPalette _palette = UiCompactPalette.Light;
        public event EventHandler CheckedChanged;

        public CompactSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.CheckButton;
            BackColor = _palette.Background;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        internal void SetCheckedSilently(bool value)
        {
            if (_checked == value) return;
            _checked = value;
            Invalidate();
        }

        public void SetPalette(UiCompactPalette palette)
        {
            _palette = palette ?? UiCompactPalette.Light;
            BackColor = _palette.Background;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            Focus();
            _pressed = true;
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _pressed && Enabled) Checked = !Checked;
            _pressed = false;
            Invalidate();
        }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                Checked = !Checked;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale();
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            Color active = Enabled ? _palette.Accent : UiCompactDraw.Blend(_palette.Accent, _palette.Background, 120);
            Color faint = Enabled ? _palette.Track : UiCompactDraw.Blend(_palette.Track, _palette.Background, 150);
            float pad = 2f * s;
            UiCompactDraw.DrawSwitch(g, new RectangleF(pad, pad, Width - pad * 2f, Height - pad * 2f), Checked, active, faint, s);
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(_palette.Accent, _palette.Background, 130);
                UiDraw.StrokeRound(g, focus, new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), Height / 2f, Math.Max(1f, s));
            }
        }

        private float UiScale()
        {
            return UiCompactDraw.ScaleFor(this);
        }
    }
    public sealed class UiCompactForm : Form
    {
        public const int LogicalWidth = 300;
        public const int LogicalHeight = 310;
        private const int GameListVisibleRows = 7;
        private const int ProcessListVisibleRows = 8;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private bool _dwmRounded;
        private const int WH_MOUSE_LL = 14;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }

        private UiCompactPalette _palette = UiCompactPalette.Light;
        private UiCompactState _state = new UiCompactState();
        private Color _toneInk = Color.Empty;
        private Color _toneFill = Color.Empty;
        private Color _toneSolid = Color.Empty;
        private Color _toneSoft = Color.Empty;
        private UiCompactView _view = UiCompactView.Control;
        private bool _showWithoutActivation;
        private bool _themeOverride;
        private bool _disposed;
        private LowLevelMouseProc _mouseHookProc;
        private IntPtr _mouseHook = IntPtr.Zero;
        private UserPreferenceChangedEventHandler _themeHandler;
        private SynchronizationContext _uiContext;
        private Form _settingsHost;
        private int _modalGuard;
        private readonly CompactIconButton _gamesButton;
        private readonly CompactIconButton _powerButton;
        private readonly CompactModeButton _sleepButton;
        private readonly CompactModeButton _favoriteButton;
        private readonly CompactModeButton _autoButton;
        private readonly UiCompactLevelSlider _levelSlider;
        private readonly CompactTextButton _statusButton;
        private readonly CompactTextButton _manualButton;
        private readonly CompactTextButton _backButton;
        private readonly CompactTextButton _addButton;
        private readonly CompactTextButton _saveButton;
        private readonly CompactTextButton _settingsButton;
        private readonly CompactTextButton _autostartButton;
        private readonly CompactSwitch _noFocusSwitch;
        private readonly TextBox _processBox;
        private readonly TextBox _displayBox;
        private readonly Label _processPlaceholder;
        private readonly Label _displayPlaceholder;
        private readonly UiCompactLevelSlider _editLevelSlider;
        private readonly CompactTextButton _pickProcessButton;
        private readonly CompactTextButton _manualInputButton;
        private readonly TextBox _processSearchBox;
        private readonly Label _processSearchPlaceholder;
        private readonly Label _filterHotspot;
        private readonly List<GameRule> _gameRules = new List<GameRule>();
        private readonly List<string> _runningGames = new List<string>();
        private UiCompactGameSaveHandler _saveHandler;
        private bool _noFocus = true;
        private bool _suppressNoFocusEvent;
        private bool _connectionConfigured = true;
        private string _gameListError = "";
        private string _formError = "";
        private int _editingIndex = -1;
        private int _removeConfirmIndex = -1;
        private int _hoverRow = -1;
        private int _selectedGameIndex = 0;
        private int _gameScroll = 0;
        private List<UiProcessEntry> _processEntries = new List<UiProcessEntry>();
        private List<UiProcessEntry> _processView = new List<UiProcessEntry>();
        private int _processScroll = 0;
        private int _processSelected = -1;
        private Func<List<UiProcessEntry>> _processSource;

        public event EventHandler HideRequested;
        public event EventHandler GamesClicked;
        public event EventHandler PowerClicked;
        public event Action<UiPurifierMode> ModeClicked;
        public event Action<int> LevelCommitted;
        public event EventHandler ResumeAutomaticClicked;
        public event EventHandler ReconnectClicked;
        public event EventHandler SettingsClicked;
        public event EventHandler AutostartClicked;

        public UiCompactView View { get { return _view; } }
        public bool IsGameListView { get { return _view == UiCompactView.GameList; } }
        public UiCompactLevelSlider LevelSlider { get { return _levelSlider; } }
        public CompactModeButton SleepButton { get { return _sleepButton; } }
        public CompactModeButton FavoriteButton { get { return _favoriteButton; } }
        public CompactModeButton AutoButton { get { return _autoButton; } }
        internal CompactTextButton SettingsButton { get { return _settingsButton; } }
        internal CompactTextButton AutostartButton { get { return _autostartButton; } }
        internal CompactTextButton StatusButton { get { return _statusButton; } }
        internal CompactIconButton PowerButton { get { return _powerButton; } }
        internal CompactIconButton GamesButton { get { return _gamesButton; } }
        internal CompactTextButton ManualButton { get { return _manualButton; } }
        internal TextBox ProcessBox { get { return _processBox; } }
        internal TextBox DisplayBox { get { return _displayBox; } }
        internal UiCompactLevelSlider EditLevelSlider { get { return _editLevelSlider; } }
        internal CompactSwitch NoFocusSwitch { get { return _noFocusSwitch; } }
        internal bool HasGameError { get { return _formError.Length > 0 || _gameListError.Length > 0; } }
        internal TextBox ProcessSearchBox { get { return _processSearchBox; } }
        internal IList<UiProcessEntry> ProcessView { get { return _processView; } }
        internal CompactTextButton PickProcessButton { get { return _pickProcessButton; } }
        internal CompactTextButton ManualInputButton { get { return _manualInputButton; } }

        public UiCompactForm()
        {
            _palette = UiCompactPalette.Current();
            Text = "净控";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            ClientSize = new Size(LogicalWidth, LogicalHeight);

            _gamesButton = new CompactIconButton("gamepad");
            _gamesButton.Text = "游戏规则";
            _gamesButton.AccessibleName = "游戏规则";
            _gamesButton.AccessibleDescription = "打开游戏规则列表";
            _gamesButton.LinkStyle = true;
            _powerButton = new CompactIconButton("power");
            _powerButton.AccessibleName = "净化器电源状态未知";
            _powerButton.AccessibleDescription = "切换净化器电源";
            _sleepButton = new CompactModeButton(UiPurifierMode.Sleep);
            _sleepButton.AccessibleName = "睡眠模式";
            _sleepButton.AccessibleDescription = "切换为睡眠模式";
            _favoriteButton = new CompactModeButton(UiPurifierMode.Favorite);
            _favoriteButton.AccessibleName = "最爱模式";
            _favoriteButton.AccessibleDescription = "切换为最爱模式";
            _autoButton = new CompactModeButton(UiPurifierMode.Auto);
            _autoButton.AccessibleName = "自动模式";
            _autoButton.AccessibleDescription = "切换为自动模式";
            _levelSlider = new UiCompactLevelSlider();
            _statusButton = new CompactTextButton();
            _statusButton.LinkStyle = false;
            _statusButton.PillStyle = true;
            _statusButton.ShowDot = true;
            _statusButton.TextAlign = ContentAlignment.MiddleLeft;
            _statusButton.Text = "离线";
            _statusButton.AccessibleName = "设备状态";
            _manualButton = new CompactTextButton();
            _manualButton.LinkStyle = false;
            _manualButton.PillStyle = true;
            _manualButton.TextAlign = ContentAlignment.MiddleCenter;
            _manualButton.Text = "恢复自动";
            _manualButton.AccessibleName = "恢复自动温控";
            _manualButton.AccessibleDescription = "结束手动控制并恢复自动温控";
            _manualButton.Visible = false;
            _backButton = new CompactTextButton();
            _backButton.ShowBackChevron = true;
            _backButton.Text = "游戏名单";
            _backButton.AccessibleName = "返回主控制";
            _backButton.Visible = false;
            _addButton = new CompactTextButton();
            _addButton.Text = "+";
            _addButton.AccessibleName = "添加游戏";
            _addButton.TextAlign = ContentAlignment.MiddleCenter;
            _addButton.PillStyle = true;
            _addButton.OutlinePill = true;
            _addButton.PlusIcon = true;
            _addButton.Visible = false;
            _saveButton = new CompactTextButton();
            _saveButton.Text = "保存";
            _saveButton.Primary = true;
            _saveButton.AccessibleName = "保存游戏";
            _saveButton.TextAlign = ContentAlignment.MiddleCenter;
            _saveButton.Visible = false;
            _settingsButton = new CompactTextButton();
            _settingsButton.Text = "连接与设置";
            _settingsButton.LinkStyle = true;
            _settingsButton.TextAlign = ContentAlignment.MiddleRight;
            _settingsButton.AccessibleName = "连接与设置";
            _settingsButton.AccessibleDescription = "打开连接和高级设置";
            _autostartButton = new CompactTextButton();
            _autostartButton.Text = "开机自启";
            _autostartButton.LinkStyle = true;
            _autostartButton.TextAlign = ContentAlignment.MiddleCenter;
            _autostartButton.AccessibleName = "开机自启";
            _autostartButton.AccessibleDescription = "开启或关闭随 Windows 启动";
            _noFocusSwitch = new CompactSwitch();
            _noFocusSwitch.AccessibleName = "游戏时小窗不切回桌面";
            _noFocusSwitch.Visible = false;
            _processBox = new TextBox();
            _processBox.BorderStyle = BorderStyle.None;
            _processBox.MaxLength = 0;
            _processBox.AccessibleName = "进程名";
            _processBox.Visible = false;
            _displayBox = new TextBox();
            _displayBox.BorderStyle = BorderStyle.None;
            _displayBox.MaxLength = 0;
            _displayBox.AccessibleName = "显示名称";
            _displayBox.Visible = false;
            _processPlaceholder = new Label();
            _processPlaceholder.AutoSize = false;
            _processPlaceholder.Text = "";
            _processPlaceholder.TextAlign = ContentAlignment.MiddleLeft;
            _processPlaceholder.Cursor = Cursors.IBeam;
            _processPlaceholder.UseMnemonic = false;
            _processPlaceholder.Visible = false;
            _displayPlaceholder = new Label();
            _displayPlaceholder.AutoSize = false;
            _displayPlaceholder.Text = "";
            _displayPlaceholder.TextAlign = ContentAlignment.MiddleLeft;
            _displayPlaceholder.Cursor = Cursors.IBeam;
            _displayPlaceholder.UseMnemonic = false;
            _displayPlaceholder.Visible = false;
            _editLevelSlider = new UiCompactLevelSlider();
            _editLevelSlider.AccessibleName = "联动档位";
            _editLevelSlider.Visible = false;
            _pickProcessButton = new CompactTextButton();
            _pickProcessButton.Text = "选择";
            _pickProcessButton.PillStyle = true;
            _pickProcessButton.OutlinePill = true;
            _pickProcessButton.AccessibleName = "选择进程";
            _pickProcessButton.TextAlign = ContentAlignment.MiddleCenter;
            _pickProcessButton.Visible = false;
            _manualInputButton = new CompactTextButton();
            _manualInputButton.Text = "手动输入";
            _manualInputButton.LinkStyle = true;
            _manualInputButton.AccentLink = true;
            _manualInputButton.AccessibleName = "手动输入进程名";
            _manualInputButton.TextAlign = ContentAlignment.MiddleRight;
            _manualInputButton.Visible = false;
            _processSearchBox = new TextBox();
            _processSearchBox.BorderStyle = BorderStyle.None;
            _processSearchBox.MaxLength = 0;
            _processSearchBox.AccessibleName = "搜索进程";
            _processSearchBox.Visible = false;
            _processSearchPlaceholder = new Label();
            _processSearchPlaceholder.AutoSize = false;
            _processSearchPlaceholder.Text = "搜索进程…";
            _processSearchPlaceholder.TextAlign = ContentAlignment.MiddleLeft;
            _processSearchPlaceholder.Cursor = Cursors.IBeam;
            _processSearchPlaceholder.UseMnemonic = false;
            _processSearchPlaceholder.Visible = false;
            _filterHotspot = new Label();
            _filterHotspot.AutoSize = false;
            _filterHotspot.Text = "";
            _filterHotspot.BackColor = _palette.BackgroundSub;
            _filterHotspot.UseMnemonic = false;
            _filterHotspot.Visible = false;
            _filterHotspot.TabStop = false;
            _filterHotspot.AccessibleName = "滤芯";
            Controls.Add(_filterHotspot);

            _statusButton.TabIndex = 0;
            _powerButton.TabIndex = 1;
            _manualButton.TabIndex = 2;
            _sleepButton.TabIndex = 3;
            _favoriteButton.TabIndex = 4;
            _autoButton.TabIndex = 5;
            _levelSlider.TabIndex = 6;
            _gamesButton.TabIndex = 7;
            _autostartButton.TabIndex = 8;
            _settingsButton.TabIndex = 9;
            _backButton.TabIndex = 0;
            _addButton.TabIndex = 1;
            _saveButton.TabIndex = 4;
            _noFocusSwitch.TabIndex = 2;
            _processBox.TabIndex = 1;
            _displayBox.TabIndex = 2;
            _editLevelSlider.TabIndex = 3;
            _pickProcessButton.TabIndex = 1;
            _manualInputButton.TabIndex = 4;
            _processSearchBox.TabIndex = 0;

            Controls.Add(_gamesButton);
            Controls.Add(_powerButton);
            Controls.Add(_levelSlider);
            Controls.Add(_sleepButton);
            Controls.Add(_favoriteButton);
            Controls.Add(_autoButton);
            Controls.Add(_statusButton);
            Controls.Add(_manualButton);
            Controls.Add(_settingsButton);
            Controls.Add(_autostartButton);
            Controls.Add(_backButton);
            Controls.Add(_addButton);
            Controls.Add(_saveButton);
            Controls.Add(_noFocusSwitch);
            Controls.Add(_processBox);
            Controls.Add(_displayBox);
            Controls.Add(_processPlaceholder);
            Controls.Add(_displayPlaceholder);
            Controls.Add(_editLevelSlider);
            Controls.Add(_pickProcessButton);
            Controls.Add(_manualInputButton);
            Controls.Add(_processSearchBox);
            Controls.Add(_processSearchPlaceholder);

            _gamesButton.Click += delegate
            {
                EventHandler handler = GamesClicked;
                if (handler != null) handler(this, EventArgs.Empty);
                ShowGameListView();
            };
            _powerButton.Click += delegate { EventHandler handler = PowerClicked; if (handler != null) handler(this, EventArgs.Empty); };
            _sleepButton.Click += delegate { Action<UiPurifierMode> handler = ModeClicked; if (handler != null) handler(UiPurifierMode.Sleep); };
            _favoriteButton.Click += delegate { Action<UiPurifierMode> handler = ModeClicked; if (handler != null) handler(UiPurifierMode.Favorite); };
            _autoButton.Click += delegate { Action<UiPurifierMode> handler = ModeClicked; if (handler != null) handler(UiPurifierMode.Auto); };
            _levelSlider.ValueCommitted += delegate { Action<int> handler = LevelCommitted; if (handler != null) handler(_levelSlider.Value); };
            _statusButton.Click += delegate
            {
                if (!_state.ConnectionConfigured) { EventHandler settings = SettingsClicked; if (settings != null) settings(this, EventArgs.Empty); }
                else if (_state.ReconnectClickable) { EventHandler handler = ReconnectClicked; if (handler != null) handler(this, EventArgs.Empty); }
            };
            _manualButton.Click += delegate { if (_state.ManualOverride) { EventHandler handler = ResumeAutomaticClicked; if (handler != null) handler(this, EventArgs.Empty); } };
            _settingsButton.Click += delegate { EventHandler handler = SettingsClicked; if (handler != null) handler(this, EventArgs.Empty); };
            _autostartButton.Click += delegate { EventHandler handler = AutostartClicked; if (handler != null) handler(this, EventArgs.Empty); };
            _backButton.Click += delegate { HandleBackClick(); };
            _addButton.Click += delegate { ShowAddGameView(); };
            _saveButton.Click += delegate { SaveGameForm(); };
            _noFocusSwitch.CheckedChanged += delegate { OnNoFocusSwitchChanged(); };
            _processBox.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; SaveGameForm(); } };
            _displayBox.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; SaveGameForm(); } };
            _processBox.TextChanged += delegate { ClearFormError(); UpdatePlaceholders(); };
            _displayBox.TextChanged += delegate { ClearFormError(); UpdatePlaceholders(); };
            _processBox.Enter += delegate { UpdatePlaceholders(); Invalidate(); };
            _processBox.Leave += delegate { UpdatePlaceholders(); Invalidate(); };
            _displayBox.Enter += delegate { UpdatePlaceholders(); Invalidate(); };
            _displayBox.Leave += delegate { UpdatePlaceholders(); Invalidate(); };
            _processPlaceholder.Click += delegate { try { _processBox.Focus(); } catch { } };
            _displayPlaceholder.Click += delegate { try { _displayBox.Focus(); } catch { } };
            _pickProcessButton.Click += delegate { ShowPickProcessView(); };
            _manualInputButton.Click += delegate { ReturnToAddGameFromPicker(true); };
            _processSearchBox.TextChanged += delegate { ApplyProcessFilter(); UpdateSearchPlaceholder(); };
            _processSearchBox.Enter += delegate { UpdateSearchPlaceholder(); };
            _processSearchBox.Leave += delegate { UpdateSearchPlaceholder(); };
            _processSearchPlaceholder.Click += delegate { try { _processSearchBox.Focus(); } catch { } };


            ApplyPalette();
            UpdateControlVisibility();
        }

        public void SetConnectionConfigured(bool configured)
        {
            _connectionConfigured = configured;
        }

        public void SetAutostart(bool installed)
        {
            string text = installed ? "开机自启 开" : "开机自启 关";
            if (_autostartButton.Text == text) return;
            _autostartButton.Text = text;
            _autostartButton.AccessibleName = installed ? "开机自启：已开启" : "开机自启：已关闭";
            _autostartButton.AccessibleDescription = installed ? "点击关闭开机自启" : "点击开启开机自启";
            _autostartButton.Invalidate();
        }

        public void UpdateState(ControllerSnapshot snapshot, DateTime now)
        {
            UiCompactState next = UiCompactState.Build(snapshot, now, _connectionConfigured);
            if (_state != null && _state.SameAs(next)) return;
            UpdateState(next);
        }

        public void UpdateState(UiCompactState state)
        {
            _state = state ?? new UiCompactState();
            _connectionConfigured = _state.ConnectionConfigured;
            UpdateTone();
            _sleepButton.Selected = _state.Mode == UiPurifierMode.Sleep;
            _favoriteButton.Selected = _state.Mode == UiPurifierMode.Favorite;
            _autoButton.Selected = _state.Mode == UiPurifierMode.Auto;
            _sleepButton.Dimmed = _favoriteButton.Dimmed = _autoButton.Dimmed = !_state.ManualOverride;
            _sleepButton.AccessibleDescription = "切换为睡眠模式" + (_sleepButton.Selected ? "，当前已选中" : "");
            _favoriteButton.AccessibleDescription = "切换为最爱模式" + (_favoriteButton.Selected ? "，当前已选中" : "");
            _autoButton.AccessibleDescription = "切换为自动模式" + (_autoButton.Selected ? "，当前已选中" : "");
            _sleepButton.Enabled = _state.ControlsEnabled;
            _favoriteButton.Enabled = _state.ControlsEnabled;
            _autoButton.Enabled = _state.ControlsEnabled;
            _levelSlider.Enabled = _state.ControlsEnabled;
            _levelSlider.ValueVisible = _state.ControlsEnabled;
            _levelSlider.AccessibleName = _state.ControlsEnabled
                ? "风速档位，当前 " + _state.Level.ToString(CultureInfo.InvariantCulture) + " 档"
                : "风速档位，当前不可调节";
            _levelSlider.Dimmed = !_state.ManualOverride;
            _levelSlider.LevelText = _state.LevelText;
            _levelSlider.AccentColor = _toneSolid;
            if (!_levelSlider.IsInteracting) _levelSlider.SetInitialValue(_state.Level);
            _powerButton.Enabled = _state.PowerEnabled;
            _powerButton.AccessibleName = !_state.PowerKnown ? "净化器电源状态未知" : (_state.PowerOn ? "关闭净化器电源" : "开启净化器电源");
            _statusButton.Text = CapsuleText();
            _statusButton.Enabled = _state.ReconnectClickable;
            _statusButton.PillFill = _toneSoft;
            _statusButton.PillInk = _toneInk;
            _statusButton.DotColor = _toneSolid;
            _statusButton.AccessibleName = _state.ConnectionConfigured ? "设备状态" : "未连接，打开连接与设置";
            _statusButton.AccessibleDescription = !_state.Online
                ? (_state.ConnectionConfigured ? "设备离线，点击重新连接" : "未连接，点击打开连接与设置")
                : "设备" + _state.StatusText;
            _manualButton.Text = string.IsNullOrEmpty(_state.ManualText) ? "恢复自动" : _state.ManualText;
            _manualButton.PillFill = _toneSoft;
            _manualButton.PillInk = _toneInk;
            _manualButton.Enabled = _state.ManualOverride;
            _sleepButton.SelectedFillColor = _toneFill;
            _favoriteButton.SelectedFillColor = _toneFill;
            _autoButton.SelectedFillColor = _toneFill;
            string filterValue = FilterDisplayValue();
            _filterHotspot.Text = filterValue;
            _filterHotspot.ForeColor = filterValue == "--" ? _palette.Muted : _palette.Text;
            string filterTip = "滤芯 " + FilterValueForTip();
            _filterHotspot.AccessibleName = filterTip;
            _filterHotspot.AccessibleDescription = filterTip;
            UpdateAccessibleSummary();
            UpdateControlVisibility();
            LayoutControls();
            Invalidate(true);
        }

        private void UpdateAccessibleSummary()
        {
            string temp = string.IsNullOrEmpty(_state.TempValue) ? "--" : _state.TempValue;
            string mode = _state.Mode == UiPurifierMode.Sleep ? "睡眠模式" :
                          (_state.Mode == UiPurifierMode.Favorite ? "最爱模式" :
                          (_state.Mode == UiPurifierMode.Auto ? "自动模式" : "模式未知"));
            string level = _state.ControlsEnabled ? _state.Level.ToString(CultureInfo.InvariantCulture) + " 档" : "当前不可调节";
            AccessibleDescription = "CPU 温度 " + temp + "，" + (_state.ControlText ?? "") +
                                    (string.IsNullOrEmpty(_state.ControlDetail) ? "" : "，" + _state.ControlDetail) +
                                    "，" + mode + "，" + level;
        }

        private void UpdateTone()
        {
            switch (_state.Tone)
            {
                case UiCompactTone.Closed:
                    _toneSoft = _palette.ClosedSoft; _toneInk = _palette.Closed; _toneFill = _palette.ClosedFill; _toneSolid = _palette.ClosedAccent;
                    break;
                case UiCompactTone.Error:
                    _toneSoft = _palette.ErrorSoft; _toneInk = _palette.Error; _toneFill = _palette.Error; _toneSolid = _palette.Error;
                    break;
                case UiCompactTone.Warning:
                    _toneSoft = _palette.WarningSoft; _toneInk = _palette.Warning; _toneFill = _palette.WarningFill; _toneSolid = _palette.WarningAccent;
                    break;
                case UiCompactTone.GameLock:
                    _toneSoft = _palette.GameLockSoft; _toneInk = _palette.GameLock; _toneFill = _palette.GameLockFill; _toneSolid = _palette.GameLockAccent;
                    break;
                default:
                    _toneSoft = _palette.AccentSoft; _toneInk = _palette.AccentText; _toneFill = _palette.AccentFill; _toneSolid = _palette.Accent;
                    break;
            }
        }

        private string CapsuleText()
        {
            string status = string.IsNullOrEmpty(_state.StatusText) ? "离线" : _state.StatusText;
            if (!_state.ConnectionConfigured || !_state.Online) return status;
            if (_state.PowerKnown && !_state.PowerOn) return status;
            if (_state.Boosting && _state.RemainMinutes > 0) return "强风 · " + _state.RemainMinutes + "分";
            if (_state.Paused && _state.RemainMinutes > 0) return "已暂停 · " + _state.RemainMinutes + "分";
            if (_state.GameLocked) return "游戏锁";
            return status;
        }

        private string FilterDisplayValue()
        {
            string value = string.IsNullOrEmpty(_state.FilterValue) ? "--" : _state.FilterValue.Trim();
            if (value.Length == 0) value = "--";
            if (value != "--" && _state.FilterDays >= 0) value = value + " " + _state.FilterDays + "天";
            return value;
        }

        private string FilterValueForTip()
        {
            string value = string.IsNullOrEmpty(_state.FilterValue) ? "--" : _state.FilterValue.Trim();
            if (_state.FilterDays >= 0) value = value + "（" + _state.FilterDays + "天）";
            return value;
        }

        public void SetGameRules(IList<GameRule> rules, IList<string> runningProcesses)
        {
            _gameRules.Clear();
            if (rules != null)
            {
                for (int i = 0; i < rules.Count; i++)
                    if (rules[i] != null) _gameRules.Add(rules[i].Clone());
            }
            UpdateRunningGames(runningProcesses);
            ClampListState();
            if (_view == UiCompactView.GameList) Invalidate();
        }

        public void UpdateRunningGames(IList<string> runningProcesses)
        {
            List<string> next = new List<string>();
            if (runningProcesses != null)
            {
                for (int i = 0; i < runningProcesses.Count; i++)
                    if (!string.IsNullOrEmpty(runningProcesses[i])) next.Add(runningProcesses[i]);
            }
            bool same = next.Count == _runningGames.Count;
            for (int i = 0; same && i < next.Count; i++)
                if (!string.Equals(next[i], _runningGames[i], StringComparison.OrdinalIgnoreCase)) same = false;
            if (same) return;
            _runningGames.Clear();
            _runningGames.AddRange(next);
            if (_view == UiCompactView.GameList) Invalidate();
        }

        public void SetGameSettings(bool noFocus, UiCompactGameSaveHandler saveHandler)
        {
            _noFocus = noFocus;
            _saveHandler = saveHandler;
            _suppressNoFocusEvent = true;
            try { _noFocusSwitch.SetCheckedSilently(noFocus); }
            finally { _suppressNoFocusEvent = false; }
            Invalidate();
        }

        public void ShowSettingsView(Form settings)
        {
            if (settings == null) return;
            HideSettingsHost();
            _formError = "";
            _gameListError = "";
            _removeConfirmIndex = -1;
            _hoverRow = -1;
            _view = UiCompactView.Settings;
            _settingsHost = settings;
            settings.TopLevel = false;
            settings.FormBorderStyle = FormBorderStyle.None;
            settings.ShowInTaskbar = false;
            settings.StartPosition = FormStartPosition.Manual;
            settings.Location = new Point(0, 0);
            Controls.Add(settings);
            settings.Show();
            UpdateControlVisibility();
            ApplyScaleAndLayout();
            settings.Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);
            settings.BringToFront();
            Invalidate(true);
        }

        private void HideSettingsHost()
        {
            Form host = _settingsHost;
            if (host == null) return;
            _settingsHost = null;
            try { Controls.Remove(host); } catch { }
            try
            {
                if (host.IsHandleCreated) host.BeginInvoke((Action)delegate { try { host.Dispose(); } catch { } });
                else host.Dispose();
            }
            catch { try { host.Dispose(); } catch { } }
            if (_modalGuard > 0) _modalGuard = 0;
        }

        internal void EnterModalState() { _modalGuard++; }
        internal void LeaveModalState() { if (_modalGuard > 0) _modalGuard--; }

        public void ShowControlView()
        {
            HideSettingsHost();
            _formError = "";
            _gameListError = "";
            _removeConfirmIndex = -1;
            _view = UiCompactView.Control;
            UpdateControlVisibility();
            ApplyScaleAndLayout();
            Invalidate();
        }

        public void ShowGameListView()
        {
            HideSettingsHost();
            _formError = "";
            _gameListError = "";
            _removeConfirmIndex = -1;
            _hoverRow = -1;
            _view = UiCompactView.GameList;
            _backButton.Text = "游戏名单";
            _backButton.AccessibleName = "返回主控制";
            ClampListState();
            UpdateControlVisibility();
            ApplyScaleAndLayout();
            Invalidate();
            if (Visible && ContainsFocus) { try { Focus(); } catch { } }
        }

        internal void ShowAddGameView()
        {
            _editingIndex = -1;
            _formError = "";
            _gameListError = "";
            _removeConfirmIndex = -1;
            _processBox.ReadOnly = false;
            _processBox.Text = "";
            _displayBox.Text = "";
            _displayBox.ReadOnly = false;
            _editLevelSlider.SetInitialValue(GameRuleCodec.DefaultLevel);
            _editLevelSlider.Enabled = true;
            _view = UiCompactView.AddGame;
            _backButton.Text = "添加游戏";
            _backButton.AccessibleName = "返回游戏名单";
            UpdateControlVisibility();
            ApplyScaleAndLayout();
            ApplyPlaceholders();
            Invalidate();
        }

        internal void ShowPickProcessView()
        {
            if (_view != UiCompactView.AddGame) return;
            _formError = "";
            _view = UiCompactView.PickProcess;
            _backButton.Text = "选择进程";
            _backButton.AccessibleName = "返回添加游戏";
            List<string> existing = new List<string>();
            for (int i = 0; i < _gameRules.Count; i++) existing.Add(_gameRules[i].ProcessName);
            List<UiProcessEntry> raw;
            try { raw = _processSource != null ? (_processSource() ?? new List<UiProcessEntry>()) : UiProcessPicker.Snapshot(); }
            catch { raw = new List<UiProcessEntry>(); }
            _processEntries = UiProcessPicker.Build(raw, existing);
            _processScroll = 0;
            _processSelected = -1;
            if (_processSearchBox.TextLength > 0) _processSearchBox.Text = "";
            ApplyProcessFilter();
            UpdateControlVisibility();
            ApplyScaleAndLayout();
            ApplyPlaceholders();
            Invalidate();
            if (Visible && ContainsFocus) { try { _processSearchBox.Focus(); } catch { } }
        }

        private void UpdateSearchPlaceholder()
        {
            bool show = _view == UiCompactView.PickProcess && _processSearchBox.TextLength == 0 && !_processSearchBox.Focused;
            _processSearchPlaceholder.Visible = show;
            if (show) _processSearchPlaceholder.BringToFront();
        }

        private void ApplyProcessFilter()
        {
            if (_view != UiCompactView.PickProcess) return;
            _processView = UiProcessPicker.Filter(_processEntries, _processSearchBox.Text);
            _processScroll = 0;
            _processSelected = _processView.Count > 0 ? 0 : -1;
            Invalidate();
        }

        internal void PickProcessAt(int index)
        {
            if (_view != UiCompactView.PickProcess) return;
            if (index < 0 || index >= _processView.Count) return;
            UiProcessEntry entry = _processView[index];
            _processBox.Text = entry.ExeName;
            if (string.IsNullOrEmpty((_displayBox.Text ?? "").Trim())) _displayBox.Text = entry.Name;
            ReturnToAddGameFromPicker(false);
            if (Visible && ContainsFocus)
            {
                try { _displayBox.Focus(); _displayBox.SelectAll(); } catch { }
            }
        }

        internal void ReturnToAddGameFromPicker(bool focusProcessBox)
        {
            if (_view != UiCompactView.PickProcess) return;
            _view = UiCompactView.AddGame;
            _backButton.Text = "添加游戏";
            _backButton.AccessibleName = "返回游戏名单";
            UpdateControlVisibility();
            ApplyScaleAndLayout();
            ApplyPlaceholders();
            Invalidate();
            if (Visible && ContainsFocus && focusProcessBox)
            {
                try { _processBox.Focus(); _processBox.SelectAll(); } catch { }
            }
        }

        internal void SetProcessSource(Func<List<UiProcessEntry>> source)
        {
            _processSource = source;
        }

        internal void ShowEditGameView(int index)
        {
            if (index < 0 || index >= _gameRules.Count)
            {
                ShowGameListView();
                return;
            }
            _editingIndex = index;
            _formError = "";
            _gameListError = "";
            _removeConfirmIndex = -1;
            GameRule rule = _gameRules[index];
            _processBox.ReadOnly = true;
            _processBox.Text = rule.ProcessName;
            _displayBox.ReadOnly = false;
            _displayBox.Text = rule.EffectiveDisplayName;
            _editLevelSlider.SetInitialValue(rule.Level);
            _editLevelSlider.Enabled = true;
            _view = UiCompactView.EditGame;
            _backButton.Text = "编辑游戏";
            _backButton.AccessibleName = "返回游戏名单";
            UpdateControlVisibility();
            ApplyScaleAndLayout();
            ApplyPlaceholders();
            Invalidate();
            if (Visible && ContainsFocus)
            {
                try { _displayBox.Focus(); _displayBox.SelectAll(); } catch { }
            }
        }

        internal void SaveGameForm()
        {
            if (_view != UiCompactView.AddGame && _view != UiCompactView.EditGame) return;
            string process = GameRuleCodec.NormalizeProcessName(_processBox.Text);
            string display = GameRuleCodec.NormalizeDisplayName(_displayBox.Text);
            string error = null;
            if (_view == UiCompactView.AddGame)
            {
                List<string> existing = new List<string>();
                for (int i = 0; i < _gameRules.Count; i++) existing.Add(_gameRules[i].ProcessName);
                error = GameRuleCodec.GetProcessValidationError(process, existing);
            }
            if (error == null) error = GameRuleCodec.GetDisplayNameValidationError(display);
            if (error != null)
            {
                _formError = error;
                Invalidate();
                if (Visible && ContainsFocus)
                {
                    try
                    {
                        if (_view == UiCompactView.AddGame && GameRuleCodec.GetProcessValidationError(process, null) != null) _processBox.Focus();
                        else _displayBox.Focus();
                    }
                    catch { }
                }
                return;
            }
            List<GameRule> next = CloneGameRules();
            if (_view == UiCompactView.AddGame)
                next.Add(GameRuleCodec.CreateRule(process, display, true, _editLevelSlider.Value));
            else
            {
                if (_editingIndex < 0 || _editingIndex >= _gameRules.Count)
                {
                    _formError = "游戏规则不存在";
                    Invalidate();
                    return;
                }
                GameRule old = _gameRules[_editingIndex];
                next[_editingIndex] = GameRuleCodec.CreateRule(old.ProcessName, display, old.Enabled, _editLevelSlider.Value);
            }
            string saveError;
            if (!SaveGameRules(next, _noFocus, out saveError))
            {
                _formError = "保存失败：" + (saveError ?? "未知错误");
                Invalidate();
                return;
            }
            ApplyGameRules(next);
            _formError = "";
            _gameListError = "";
            _editingIndex = -1;
            ShowGameListView();
        }

        internal void ToggleGameEnabled(int index)
        {
            if (index < 0 || index >= _gameRules.Count) return;
            List<GameRule> next = CloneGameRules();
            next[index].Enabled = !next[index].Enabled;
            string error;
            if (!SaveGameRules(next, _noFocus, out error))
            {
                _gameListError = "保存失败：" + (error ?? "未知错误");
                Invalidate();
                return;
            }
            ApplyGameRules(next);
            _gameListError = "";
            _removeConfirmIndex = -1;
            Invalidate();
        }

        internal void RequestRemoveGame(int index)
        {
            if (index < 0 || index >= _gameRules.Count) return;
            _removeConfirmIndex = index;
            _selectedGameIndex = index;
            _gameListError = "";
            Invalidate();
        }

        internal void CancelRemoveGame()
        {
            _removeConfirmIndex = -1;
            Invalidate();
        }

        internal void ConfirmRemoveGame()
        {
            int index = _removeConfirmIndex;
            if (index < 0 || index >= _gameRules.Count) return;
            List<GameRule> next = CloneGameRules();
            next.RemoveAt(index);
            string error;
            if (!SaveGameRules(next, _noFocus, out error))
            {
                _gameListError = "保存失败：" + (error ?? "未知错误");
                Invalidate();
                return;
            }
            ApplyGameRules(next);
            _removeConfirmIndex = -1;
            _gameListError = "";
            Invalidate();
        }

        internal void ToggleNoFocus()
        {
            bool next = !_noFocus;
            _suppressNoFocusEvent = true;
            try { _noFocusSwitch.SetCheckedSilently(next); }
            finally { _suppressNoFocusEvent = false; }
            CommitNoFocus(next);
        }

        private void OnNoFocusSwitchChanged()
        {
            if (_suppressNoFocusEvent) return;
            CommitNoFocus(_noFocusSwitch.Checked);
        }

        private void CommitNoFocus(bool next)
        {
            List<GameRule> current = CloneGameRules();
            string error;
            if (!SaveGameRules(current, next, out error))
            {
                _gameListError = "保存失败：" + (error ?? "未知错误");
                _suppressNoFocusEvent = true;
                try { _noFocusSwitch.SetCheckedSilently(_noFocus); }
                finally { _suppressNoFocusEvent = false; }
                Invalidate();
                return;
            }
            _noFocus = next;
            _gameListError = "";
            Invalidate();
        }

        private bool SaveGameRules(IList<GameRule> rules, bool noFocus, out string error)
        {
            UiCompactGameSaveHandler handler = _saveHandler;
            if (handler == null)
            {
                error = null;
                return true;
            }
            try { return handler(rules, noFocus, out error); }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private List<GameRule> CloneGameRules()
        {
            List<GameRule> copy = new List<GameRule>();
            for (int i = 0; i < _gameRules.Count; i++) copy.Add(_gameRules[i].Clone());
            return copy;
        }

        private void ApplyGameRules(IList<GameRule> rules)
        {
            _gameRules.Clear();
            if (rules != null)
            {
                for (int i = 0; i < rules.Count; i++)
                    if (rules[i] != null) _gameRules.Add(rules[i].Clone());
            }
            ClampListState();
            Invalidate();
        }

        private void ClampListState()
        {
            if (_gameRules.Count == 0)
            {
                _selectedGameIndex = -1;
                _gameScroll = 0;
                _removeConfirmIndex = -1;
                _hoverRow = -1;
                return;
            }
            if (_selectedGameIndex < 0 || _selectedGameIndex >= _gameRules.Count) _selectedGameIndex = 0;
            int maxScroll = Math.Max(0, _gameRules.Count - GameListVisibleRows);
            if (_gameScroll > maxScroll) _gameScroll = maxScroll;
            if (_gameScroll < 0) _gameScroll = 0;
            if (_removeConfirmIndex >= _gameRules.Count) _removeConfirmIndex = -1;
            if (_hoverRow >= _gameRules.Count) _hoverRow = -1;
        }

        private void ClearFormError()
        {
            if (_formError.Length == 0) return;
            _formError = "";
            Invalidate();
        }

        private void HandleBackClick()
        {
            if (_view == UiCompactView.PickProcess) { ReturnToAddGameFromPicker(false); return; }
            if (_view == UiCompactView.AddGame || _view == UiCompactView.EditGame) ShowGameListView();
            else ShowControlView();
        }

        public void ShowPopup(bool noActivate)
        {
            _showWithoutActivation = noActivate;
            ApplyScaleAndLayout();
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = UiCompactPlacement.BottomRight(work, Size, S(8));
            if (!Visible) Show();
            try { SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW); } catch { }
            if (noActivate) InstallMouseHook();
            else
            {
                UninstallMouseHook();
                try { Activate(); } catch { }
            }
        }

        public void Dismiss()
        {
            UninstallMouseHook();
            EventHandler handler = HideRequested;
            if (handler != null) handler(this, EventArgs.Empty);
            if (Visible) Hide();
        }

        internal void SetThemeOverride(bool light)
        {
            _themeOverride = true;
            _palette = light ? UiCompactPalette.Light : UiCompactPalette.Dark;
            ApplyPalette();
        }

        public void RefreshTheme()
        {
            if (_themeOverride || _disposed) return;
            UiCompactPalette next = UiCompactPalette.Current();
            if (next.IsLight == _palette.IsLight) return;
            _palette = next;
            ApplyPalette();
        }
        private void ApplyPalette()
        {
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            _gamesButton.SetPalette(_palette);
            _powerButton.SetPalette(_palette);
            _sleepButton.SetPalette(_palette);
            _favoriteButton.SetPalette(_palette);
            _autoButton.SetPalette(_palette);
            _levelSlider.SetPalette(_palette);
            _statusButton.SetPalette(_palette);
            _manualButton.SetPalette(_palette);
            _manualButton.BackColor = _palette.Background;
            _backButton.SetPalette(_palette);
            _addButton.SetPalette(_palette);
            _addButton.PillInk = _palette.Text;
            _saveButton.SetPalette(_palette);
            _settingsButton.SetPalette(_palette);
            _autostartButton.SetPalette(_palette);
            _noFocusSwitch.SetPalette(_palette);
            _editLevelSlider.SetPalette(_palette);
            _pickProcessButton.SetPalette(_palette);
            _manualInputButton.SetPalette(_palette);
            Color field = _palette.Card;
            _processSearchBox.BackColor = field;
            _processSearchBox.ForeColor = _palette.Text;
            _processSearchPlaceholder.BackColor = field;
            _processSearchPlaceholder.ForeColor = _palette.Muted;
            _processBox.BackColor = field;
            _processBox.ForeColor = _palette.Text;
            _displayBox.BackColor = field;
            _displayBox.ForeColor = _palette.Text;
            _processPlaceholder.BackColor = field;
            _processPlaceholder.ForeColor = _palette.Muted;
            _displayPlaceholder.BackColor = field;
            _displayPlaceholder.ForeColor = _palette.Muted;
            _filterHotspot.BackColor = _palette.BackgroundSub;
            UpdateTone();
            _sleepButton.SelectedFillColor = _toneFill;
            _favoriteButton.SelectedFillColor = _toneFill;
            _autoButton.SelectedFillColor = _toneFill;
            _levelSlider.AccentColor = _toneSolid;
            _statusButton.PillFill = _toneSoft;
            _statusButton.PillInk = _toneInk;
            _statusButton.DotColor = _toneSolid;
            _manualButton.PillFill = _toneSoft;
            _manualButton.PillInk = _toneInk;
            _filterHotspot.ForeColor = _filterHotspot.Text == "--" ? _palette.Muted : _palette.Text;
            Invalidate(true);
        }

        private void UpdateControlVisibility()
        {
            bool control = _view == UiCompactView.Control;
            bool gameList = _view == UiCompactView.GameList;
            bool addOrEdit = _view == UiCompactView.AddGame || _view == UiCompactView.EditGame;
            bool pickProcess = _view == UiCompactView.PickProcess;
            bool settings = _view == UiCompactView.Settings;
            if (_settingsHost != null) _settingsHost.Visible = settings;
            _gamesButton.Visible = control;
            _powerButton.Visible = control;
            _sleepButton.Visible = control;
            _favoriteButton.Visible = control;
            _autoButton.Visible = control;
            _levelSlider.Visible = control;
            _statusButton.Visible = control;
            _manualButton.Visible = control && _state.ManualOverride && _state.ConnectionConfigured;
            _settingsButton.Visible = control;
            _autostartButton.Visible = control;
            _backButton.Visible = gameList || addOrEdit || pickProcess;
            _addButton.Visible = gameList;
            _saveButton.Visible = addOrEdit;
            _noFocusSwitch.Visible = gameList;
            _processBox.Visible = addOrEdit;
            _displayBox.Visible = addOrEdit;
            _editLevelSlider.Visible = addOrEdit;
            _pickProcessButton.Visible = _view == UiCompactView.AddGame;
            _manualInputButton.Visible = pickProcess;
            _processSearchBox.Visible = pickProcess;
            _filterHotspot.Visible = control;
            UpdateSearchPlaceholder();
            if (!addOrEdit) { _processPlaceholder.Visible = false; _displayPlaceholder.Visible = false; }
            else UpdatePlaceholders();
            if (!control) _levelSlider.Enabled = false;
        }

        private void UpdatePlaceholders()
        {
            if (_view != UiCompactView.AddGame && _view != UiCompactView.EditGame) return;
            _processPlaceholder.Visible = false;
            _displayPlaceholder.Visible = false;
            if (_processPlaceholder.Visible) _processPlaceholder.BringToFront();
            if (_displayPlaceholder.Visible) _displayPlaceholder.BringToFront();
        }

        private void ApplyScaleAndLayout()
        {
            float s = UiScale();
            ClientSize = new Size((int)Math.Round(LogicalWidth * s), (int)Math.Round(LogicalHeight * s));
            ApplyRoundedRegion();
            LayoutControls();
        }

        internal void LayoutControls()
        {
            float s = UiScale();
            _gamesButton.Bounds = S(6, 285, 100, 20);
            _gamesButton.Font = UiTheme.Font(10.5f * s, FontStyle.Regular);
            _powerButton.Bounds = S(266, 10, 22, 22);
            Font statusFont = UiTheme.Font(9.5f * s, FontStyle.Regular);
            _statusButton.Font = statusFont;
            Size statusText = TextRenderer.MeasureText(_statusButton.Text ?? "", statusFont, new Size(400, 40), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int statusWidth = Math.Max(S(44), statusText.Width + S(29));
            _statusButton.Bounds = new Rectangle(S(72), S(10), statusWidth, S(22));
            _statusButton.TextAlign = ContentAlignment.MiddleLeft;
            _manualButton.Bounds = S(118, 125, 64, 18);
            _manualButton.Font = UiTheme.Font(9.0f * s, FontStyle.Bold);
            _manualButton.TextAlign = ContentAlignment.MiddleCenter;
            _sleepButton.Bounds = S(12, 165, 92, 30);
            _favoriteButton.Bounds = S(104, 165, 92, 30);
            _autoButton.Bounds = S(196, 165, 92, 30);
            _sleepButton.Font = UiTheme.Font(10.2f * s, FontStyle.Regular);
            _favoriteButton.Font = UiTheme.Font(10.2f * s, FontStyle.Regular);
            _autoButton.Font = UiTheme.Font(10.2f * s, FontStyle.Regular);
            _settingsButton.Bounds = S(194, 285, 100, 20);
            _settingsButton.Font = UiTheme.Font(10.5f * s, FontStyle.Regular);
            _settingsButton.TextAlign = ContentAlignment.MiddleRight;
            _autostartButton.Bounds = S(106, 285, 88, 20);
            _autostartButton.Font = UiTheme.Font(10.5f * s, FontStyle.Regular);
            _autostartButton.TextAlign = ContentAlignment.MiddleCenter;
            _levelSlider.Bounds = S(44, 199, 194, 26);
            _backButton.Bounds = S(8, 6, 120, 24);
            _backButton.Font = UiTheme.Font(11.0f * s, FontStyle.Bold);
            _backButton.TextAlign = ContentAlignment.MiddleLeft;
            _addButton.Bounds = S(258, 4, 28, 28);
            _addButton.Font = UiTheme.Font(15f * s, FontStyle.Regular);
            _addButton.TextAlign = ContentAlignment.MiddleCenter;
            _saveButton.Bounds = S(238, 6, 46, 22);
            _saveButton.Font = UiTheme.Font(9.8f * s, FontStyle.Bold);
            _saveButton.TextAlign = ContentAlignment.MiddleCenter;
            _noFocusSwitch.Bounds = S(250, 280, 30, 14);
            _processBox.Bounds = S(24, 100, 180, 18);
            _processBox.Font = UiTheme.Font(10.2f * s, FontStyle.Regular);
            _displayBox.Bounds = S(24, 150, 250, 18);
            _displayBox.Font = UiTheme.Font(10.2f * s, FontStyle.Regular);
            _processPlaceholder.Bounds = _processBox.Bounds;
            _processPlaceholder.Font = _processBox.Font;
            _displayPlaceholder.Bounds = _displayBox.Bounds;
            _displayPlaceholder.Font = _displayBox.Font;
            _editLevelSlider.Bounds = S(10, 198, 280, 24);
            _pickProcessButton.Bounds = S(222, 96, 62, 26);
            _pickProcessButton.Font = UiTheme.Font(10.0f * s, FontStyle.Regular);
            _manualInputButton.Bounds = S(198, 6, 90, 24);
            _manualInputButton.Font = UiTheme.Font(10.4f * s, FontStyle.Bold);
            _processSearchBox.Bounds = S(20, 38, 260, 18);
            _processSearchBox.Font = UiTheme.Font(10.2f * s, FontStyle.Regular);
            _processSearchPlaceholder.Bounds = _processSearchBox.Bounds;
            _processSearchPlaceholder.Font = _processSearchBox.Font;
            _filterHotspot.Bounds = S(219, 246, 69, 18);
            _filterHotspot.Font = UiTheme.Font(9.5f * s, FontStyle.Bold);
            _filterHotspot.TextAlign = ContentAlignment.MiddleCenter;
            _filterHotspot.ForeColor = _filterHotspot.Text == "--" ? _palette.Muted : _palette.Text;
        }

        protected override bool ShowWithoutActivation { get { return _showWithoutActivation; } }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new CompactFormAccessibleObject(this);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080;
                return cp;
            }
        }

        private void TryEnableDwmRounded()
        {
            try
            {
                int preference = 2; // DWMWCP_ROUND
                _dwmRounded = DwmSetWindowAttribute(Handle, 33, ref preference, 4) == 0;
            }
            catch { _dwmRounded = false; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            TryEnableDwmRounded();
            ApplyScaleAndLayout();
            ApplyPlaceholders();
            SubscribeThemeChanges();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyScaleAndLayout();
            ApplyPlaceholders();
        }

        private void ApplyPlaceholders()
        {
            if (!IsHandleCreated) return;
            try { if (!_processBox.IsHandleCreated) _processBox.CreateControl(); } catch { }
            try { if (!_displayBox.IsHandleCreated) _displayBox.CreateControl(); } catch { }
            try { if (!_processSearchBox.IsHandleCreated) _processSearchBox.CreateControl(); } catch { }
            if (_processBox.IsHandleCreated)
            {
                try { SendMessage(_processBox.Handle, 0x1501, IntPtr.Zero, ""); } catch { }
            }
            if (_displayBox.IsHandleCreated)
            {
                try { SendMessage(_displayBox.Handle, 0x1501, IntPtr.Zero, ""); } catch { }
            }
            if (_processSearchBox.IsHandleCreated)
            {
                try { SendMessage(_processSearchBox.Handle, 0x1501, IntPtr.Zero, "搜索进程…"); } catch { }
            }
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            ApplyScaleAndLayout();
            Invalidate(true);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyRoundedRegion();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(_palette.Background);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = UiScale();
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (_view == UiCompactView.Control) PaintControl(g, s);
            else if (_view == UiCompactView.GameList) PaintGameList(g, s);
            else if (_view == UiCompactView.PickProcess) PaintPickProcess(g, s);
            else if (_view != UiCompactView.Settings) PaintAddEditView(g, s);
            using (GraphicsPath border = UiDraw.RoundRect(new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), (_dwmRounded ? 8f : 12f) * s))
            using (Pen pen = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawPath(pen, border);
        }
        private static void DrawBrandRing(Graphics g, RectangleF r, Color color, float stroke)
        {
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            float rr = r.Width * 0.42f;
            using (Pen pen = new Pen(color, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++) g.DrawArc(pen, cx - rr, cy - rr, rr * 2f, rr * 2f, -90f + i * 120f, 84f);
            }
            using (SolidBrush brush = new SolidBrush(color))
            {
                float d = stroke * 1.6f;
                g.FillEllipse(brush, cx - d / 2f, cy - d / 2f, d, d);
            }
        }

        private void PaintControl(Graphics g, float s)
        {
            Color ink = _palette.Text;
            Color muted = _palette.Muted;

            DrawBrandRing(g, new RectangleF(14f * s, 13f * s, 15f * s, 15f * s), _palette.Accent, Math.Max(1.2f, 1.5f * s));
            DrawText(g, "净控", UiTheme.Font(10.5f * s, FontStyle.Bold), S(33, 9, 100, 23), ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            PaintRing(g, s);

            DrawText(g, "档位", UiTheme.Font(10.5f * s, FontStyle.Regular), S(14, 199, 30, 24), muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            string levelSummary = string.IsNullOrEmpty(_state.LevelSummary) ? "不可调节" : _state.LevelSummary;
            Color summaryColor = !_state.ControlsEnabled ? _palette.Error : (_state.ManualOverride ? _toneInk : _palette.Muted);
            DrawText(g, levelSummary, UiTheme.Font(10.5f * s, FontStyle.Bold), S(206, 199, 82, 24), summaryColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            RectangleF metrics = new RectangleF(12f * s, 229f * s, 276f * s, 44f * s);
            UiDraw.FillRound(g, _palette.BackgroundSub, metrics, 9f * s);
            PaintMetric(g, s, 0, "PM2.5", _state.Pm25Value);
            PaintMetric(g, s, 1, "室温", _state.RoomValue);
            PaintMetric(g, s, 2, "湿度", _state.HumidityValue);
            PaintMetric(g, s, 3, "滤芯", _state.FilterValue);

            using (Pen footer = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawLine(footer, 12f * s, 284f * s, 288f * s, 284f * s);
        }

        private void PaintMetric(Graphics g, float s, int column, string label, string value)
        {
            float cellW = 69f * s;
            int left = (int)Math.Round(12f * s + column * cellW);
            int width = (int)Math.Round(cellW);
            DrawText(g, label, UiTheme.Font(9.5f * s, FontStyle.Regular), new Rectangle(left, S(232), width, S(14)), _palette.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            bool placeholder = string.IsNullOrEmpty(value) || value == "--";
            DrawText(g, placeholder ? "--" : value, UiTheme.Font(10.5f * s, FontStyle.Bold),
                new Rectangle(left, S(246), width, S(18)), placeholder ? _palette.Muted : _palette.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        private void PaintRing(Graphics g, float s)
        {
            float cx = 150f * s;
            float cy = 100f * s;
            float radius = 51f * s;
            float stroke = 4.6f * s;
            RectangleF arcBox = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);
            using (Pen track = new Pen(_palette.Track, stroke))
            {
                track.StartCap = LineCap.Round;
                track.EndCap = LineCap.Round;
                g.DrawArc(track, arcBox, 135f, 270f);
            }
            double fraction = Math.Max(0.0, Math.Min(1.0, _state.RingFraction));
            if (fraction > 0.001)
            {
                using (Pen arc = new Pen(_toneSolid, stroke))
                {
                    arc.StartCap = LineCap.Round;
                    arc.EndCap = LineCap.Round;
                    g.DrawArc(arc, arcBox, 135f, (float)(270.0 * fraction));
                }
            }
            float guideR = 42f * s;
            using (Pen guide = new Pen(UiCompactDraw.Blend(_palette.LineStrong, _palette.Background, 165), Math.Max(1f, 1.05f * s)))
            {
                guide.DashStyle = DashStyle.Custom;
                guide.DashPattern = new float[] { 0.6f, 2.6f };
                guide.DashCap = DashCap.Round;
                guide.StartCap = LineCap.Round;
                guide.EndCap = LineCap.Round;
                g.DrawEllipse(guide, cx - guideR, cy - guideR, guideR * 2f, guideR * 2f);
            }

            bool hasButton = _manualButton.Visible;
            string temp = string.IsNullOrEmpty(_state.TempValue) ? "--" : _state.TempValue;
            string controlText = string.IsNullOrEmpty(_state.ControlText) ? "等待设备状态" : _state.ControlText;
            string detail = _state.ControlDetail ?? "";
            string hint = _state.TempHint ?? "";
            if (hint.Length > 0 && (hint == controlText || hint == detail || detail.IndexOf(hint, StringComparison.Ordinal) >= 0)) hint = "";

            float labelTop = 54f;
            DrawText(g, string.IsNullOrEmpty(_state.TempLabel) ? "CPU 温度" : _state.TempLabel,
                UiTheme.Font(9.5f * s, FontStyle.Regular),
                new Rectangle((int)(cx - 50f * s), (int)(labelTop * s), (int)(100f * s), (int)(14f * s)), _palette.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            Font big = temp == "--"
                ? UiTheme.NumLight((hasButton ? 24f : 26f) * s, FontStyle.Regular)
                : UiTheme.NumLight((hasButton ? 28f : 32f) * s, FontStyle.Regular);
            using (SolidBrush brush = new SolidBrush(_palette.Text))
            using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags |= StringFormatFlags.NoClip | StringFormatFlags.NoWrap;
                RectangleF tempRect = hasButton
                    ? new RectangleF(cx - 56f * s, 66f * s, 112f * s, 30f * s)
                    : new RectangleF(cx - 56f * s, 68f * s, 112f * s, 38f * s);
                g.DrawString(temp, big, brush, tempRect, format);
            }

            float controlTop = hasButton ? 97f : 106f;
            DrawText(g, controlText, UiTheme.Font(9.5f * s, FontStyle.Bold),
                new Rectangle((int)(cx - 52f * s), (int)(controlTop * s), (int)(104f * s), (int)(14f * s)), _toneInk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            float detailTop = hasButton ? 111f : 120f;
            string detailText = detail.Length > 0 ? detail : hint;
            if (detailText.Length > 0)
            {
                DrawText(g, detailText, UiTheme.Font(8.6f * s, FontStyle.Regular),
                    new Rectangle((int)(cx - 48f * s), (int)(detailTop * s), (int)(96f * s), (int)(13f * s)), _palette.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
            if (detail.Length > 0 && hint.Length > 0 && !hasButton)
            {
                DrawText(g, hint, UiTheme.Font(8.6f * s, FontStyle.Regular),
                    new Rectangle((int)(cx - 48f * s), (int)(133f * s), (int)(96f * s), (int)(13f * s)),
                    UiCompactDraw.Blend(_palette.Muted, _palette.Background, 190),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }

        private void PaintGameList(Graphics g, float s)
        {
            Color ink = _palette.Text;
            Color muted = _palette.Muted;

            if (_gameRules.Count == 0)
            {
                DrawText(g, "还没有游戏规则", UiTheme.Font(11.5f * s, FontStyle.Bold), S(14, 122, 272, 22), ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                DrawText(g, "点击右上角 + 添加", UiTheme.Font(9.6f * s, FontStyle.Regular), S(14, 148, 272, 18), muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                int visibleCount = Math.Min(GameListVisibleRows, Math.Max(0, _gameRules.Count - _gameScroll));
                Font nameFont = UiTheme.Font(10.4f * s, FontStyle.Bold);
                Font detailFont = UiTheme.Font(9.4f * s, FontStyle.Regular);
                Font statusFont = UiTheme.Font(8.4f * s, FontStyle.Regular);
                float rowHeight = 32f * s;
                for (int i = 0; i < visibleCount; i++)
                {
                    int index = _gameScroll + i;
                    GameRule rule = _gameRules[index];
                    float rowTop = RowTopForVisible(i, s);
                    bool running = rule.Enabled && IsRunning(rule.ProcessName);
                    bool enabled = rule.Enabled;
                    bool hovered = _hoverRow == index;
                    bool selected = index == _selectedGameIndex && ContainsFocus;
                    Color rowInk = enabled ? ink : UiCompactDraw.Blend(ink, _palette.Background, 110);
                    Color rowMuted = enabled ? muted : UiCompactDraw.Blend(muted, _palette.Background, 120);

                    RectangleF rowRect = new RectangleF(12f * s, rowTop + 1f * s, 276f * s, rowHeight - 2f * s);
                    Color rowFill = (hovered || selected) ? UiCompactDraw.Blend(_palette.Accent, _palette.BackgroundSub, 24) : _palette.BackgroundSub;
                    UiDraw.FillRound(g, rowFill, rowRect, 6f * s);

                    if (_removeConfirmIndex == index)
                    {
                        RectangleF confirm = ConfirmRectForRow(rowTop, s);
                        RectangleF cancel = CancelRectForRow(rowTop, s);
                        UiDraw.FillRound(g, _palette.ErrorSoft, confirm, 5f * s);
                        DrawText(g, "确认", statusFont, ToIntRect(confirm), _palette.Error,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                        DrawText(g, "取消", statusFont, ToIntRect(cancel), muted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    }
                    else
                    {
                        string right = enabled ? rule.Level.ToString(CultureInfo.InvariantCulture) + " 档" : "停用";
                        DrawText(g, right, detailFont, ToIntRect(LevelRectForRow(rowTop, s)), enabled ? ink : rowMuted,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                        UiCompactDraw.DrawSwitch(g, SwitchRectForRow(rowTop, s), enabled,
                            _palette.Accent, _palette.Track, s);
                        Color removeColor = hovered ? _palette.Error : UiCompactDraw.Blend(_palette.Muted, _palette.BackgroundSub, 150);
                        DrawRemoveGlyph(g, RemoveRectForRow(rowTop, s), removeColor, s);
                    }

                    float statusWidth = running ? 46f * s : 0f;
                    RectangleF nameRect = new RectangleF(22f * s, rowTop + 4f * s,
                        Math.Max(20f * s, 168f * s - statusWidth), 24f * s);
                    DrawText(g, rule.EffectiveDisplayName, nameFont, ToIntRect(nameRect), rowInk,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    if (running)
                    {
                        int measured = TextRenderer.MeasureText(g, rule.EffectiveDisplayName, nameFont,
                            new Size((int)Math.Round(nameRect.Width), (int)Math.Round(nameRect.Height)),
                            TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis).Width;
                        float sx = nameRect.Left + Math.Min(nameRect.Width, measured) + 5f * s;
                        using (SolidBrush dot = new SolidBrush(_palette.Accent))
                            g.FillEllipse(dot, sx, rowTop + 14f * s, 5f * s, 5f * s);
                        DrawText(g, "运行中", statusFont, new Rectangle((int)Math.Round(sx + 8f * s), (int)Math.Round(rowTop + 4f * s),
                            (int)Math.Round(40f * s), (int)Math.Round(23f * s)), _palette.AccentText,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    }
                }
            }

            using (Pen footer = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawLine(footer, 12f * s, 276f * s, 288f * s, 276f * s);

            string footerText = string.IsNullOrEmpty(_gameListError) ? "游戏时小窗不切回桌面" : _gameListError;
            DrawText(g, footerText, UiTheme.Font(9.6f * s, FontStyle.Regular), S(16, 279, 226, 18),
                string.IsNullOrEmpty(_gameListError) ? muted : _palette.Error,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void PaintPickProcess(Graphics g, float s)
        {
            RectangleF searchRect = new RectangleF(12f * s, 34f * s, 276f * s, 26f * s);
            UiDraw.FillRound(g, _palette.Card, searchRect, 7f * s);
            UiDraw.StrokeRound(g, _palette.LineStrong, searchRect, 7f * s, Math.Max(1f, s));

            if (_processView.Count == 0)
            {
                DrawText(g, "没有可选的进程", UiTheme.Font(11.0f * s, FontStyle.Bold), S(14, 140, 272, 22), _palette.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                DrawText(g, "可点右上角「手动输入」", UiTheme.Font(9.4f * s, FontStyle.Regular), S(14, 162, 272, 18), _palette.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                int visibleCount = Math.Min(ProcessListVisibleRows, Math.Max(0, _processView.Count - _processScroll));
                Font nameFont = UiTheme.Font(10.0f * s, FontStyle.Bold);
                Font memFont = UiTheme.Font(9.2f * s, FontStyle.Regular);
                float rowHeight = 23f * s;
                for (int i = 0; i < visibleCount; i++)
                {
                    int index = _processScroll + i;
                    UiProcessEntry entry = _processView[index];
                    float rowTop = 66f * s + i * rowHeight;
                    bool selected = index == _processSelected;
                    if (selected)
                    {
                        RectangleF rowRect = new RectangleF(12f * s, rowTop + 0.5f * s, 276f * s, rowHeight - 1f * s);
                        UiDraw.FillRound(g, _palette.AccentSoft, rowRect, 5f * s);
                        UiDraw.StrokeRound(g, _palette.Accent, rowRect, 5f * s, Math.Max(1f, s));
                    }
                    Rectangle nameRect = new Rectangle((int)Math.Round(20f * s), (int)Math.Round(rowTop),
                        (int)Math.Round(196f * s), (int)Math.Round(rowHeight));
                    DrawText(g, entry.ExeName, nameFont, nameRect, selected ? _palette.AccentText : _palette.Text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    Rectangle memRect = new Rectangle((int)Math.Round(Width - 20f * s - 90f * s), (int)Math.Round(rowTop),
                        (int)Math.Round(90f * s), (int)Math.Round(rowHeight));
                    DrawText(g, UiProcessPicker.FormatMemory(entry.WorkingSet64), memFont, memRect, _palette.Muted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
            }
            string footer = _processSearchBox.TextLength > 0
                ? "找到 " + _processView.Count + " / " + _processEntries.Count + " 个进程"
                : "共 " + _processEntries.Count + " 个进程";
            using (Pen footerLine = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawLine(footerLine, 12f * s, 262f * s, 288f * s, 262f * s);
            DrawText(g, footer, UiTheme.Font(9.4f * s, FontStyle.Regular), S(16, 266, 256, 20), _palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private int ProcessRowAt(Point point)
        {
            float s = UiScale();
            float top = 66f * s;
            if (point.Y < top) return -1;
            int visible = (int)((point.Y - top) / (23f * s));
            if (visible < 0 || visible >= ProcessListVisibleRows) return -1;
            int index = _processScroll + visible;
            if (index < 0 || index >= _processView.Count) return -1;
            return index;
        }

        private void EnsureProcessSelectedVisible()
        {
            if (_processSelected < 0) return;
            if (_processSelected < _processScroll) _processScroll = _processSelected;
            else if (_processSelected >= _processScroll + ProcessListVisibleRows) _processScroll = _processSelected - ProcessListVisibleRows + 1;
            int maxScroll = Math.Max(0, _processView.Count - ProcessListVisibleRows);
            if (_processScroll > maxScroll) _processScroll = maxScroll;
            if (_processScroll < 0) _processScroll = 0;
        }

        private void PaintAddEditView(Graphics g, float s)
        {
            Color muted = _palette.Muted;
            Font labelFont = UiTheme.Font(9.2f * s, FontStyle.Regular);

            DrawText(g, "进程名", labelFont, S(16, 80, 120, 14), muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            DrawFieldFrame(g, s, 16, 96, 198, 26, _processBox.Focused && !_processBox.ReadOnly, !_processBox.ReadOnly);
            DrawText(g, "显示名称", labelFont, S(16, 130, 120, 14), muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            DrawFieldFrame(g, s, 16, 146, 268, 26, _displayBox.Focused, true);

            DrawText(g, "联动档位", labelFont, S(16, 180, 80, 16), muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            string readout = _editLevelSlider.Value.ToString(CultureInfo.InvariantCulture) + " / 17 档";
            DrawText(g, readout, UiTheme.Font(9.2f * s, FontStyle.Bold), S(196, 180, 88, 16), _palette.AccentText,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (!string.IsNullOrEmpty(_formError))
                DrawText(g, _formError, UiTheme.Font(9.0f * s, FontStyle.Regular), S(16, 230, 268, 18), _palette.Error,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private void DrawFieldFrame(Graphics g, float s, float x, float y, float w, float h, bool focused, bool editable)
        {
            RectangleF r = new RectangleF(x * s, y * s, w * s, h * s);
            UiDraw.FillRound(g, editable ? _palette.Card : _palette.BackgroundSub, r, 6f * s);
            UiDraw.StrokeRound(g, focused ? _palette.Accent : _palette.LineStrong, r, 6f * s, Math.Max(1f, (focused ? 1.4f : 1f) * s));
        }

        private float RowTopForVisible(int visible, float s)
        {
            return 48f * s + visible * 32f * s;
        }

        private RectangleF SwitchRectForRow(float rowTop, float s)
        {
            return new RectangleF(236f * s, rowTop + 8.5f * s, 28f * s, 15f * s);
        }

        private RectangleF LevelRectForRow(float rowTop, float s)
        {
            return new RectangleF(186f * s, rowTop + 5f * s, 48f * s, 22f * s);
        }

        private RectangleF RemoveRectForRow(float rowTop, float s)
        {
            return new RectangleF(266f * s, rowTop + 6f * s, 20f * s, 20f * s);
        }

        private RectangleF ConfirmRectForRow(float rowTop, float s)
        {
            return new RectangleF(212f * s, rowTop + 7f * s, 36f * s, 18f * s);
        }

        private RectangleF CancelRectForRow(float rowTop, float s)
        {
            return new RectangleF(252f * s, rowTop + 7f * s, 36f * s, 18f * s);
        }

        private static Rectangle ToIntRect(RectangleF r)
        {
            return new Rectangle((int)Math.Round(r.X), (int)Math.Round(r.Y), (int)Math.Round(r.Width), (int)Math.Round(r.Height));
        }

        private static void DrawRemoveGlyph(Graphics g, RectangleF rect, Color color, float s)
        {
            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float arm = 4f * s;
            using (Pen pen = new Pen(UiCompactDraw.Blend(color, Color.Transparent, 255), Math.Max(1.1f, 1.25f * s)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - arm, cy - arm, cx + arm, cy + arm);
                g.DrawLine(pen, cx + arm, cy - arm, cx - arm, cy + arm);
            }
        }
        private bool IsRunning(string process)
        {
            for (int i = 0; i < _runningGames.Count; i++)
                if (string.Equals(_runningGames[i], process, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void DrawText(Graphics g, string text, Font font, Rectangle rect, Color color, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text ?? "", font, rect, color, flags | TextFormatFlags.NoPadding);
        }

        private int RowAt(Point point)
        {
            float s = UiScale();
            float top = 48f * s;
            if (point.Y < top) return -1;
            int visible = (int)((point.Y - top) / (32f * s));
            if (visible < 0 || visible >= GameListVisibleRows) return -1;
            int index = _gameScroll + visible;
            if (index < 0 || index >= _gameRules.Count) return -1;
            return index;
        }

        private void EnsureSelectedVisible()
        {
            if (_gameRules.Count == 0) return;
            if (_selectedGameIndex < 0) _selectedGameIndex = 0;
            if (_selectedGameIndex >= _gameRules.Count) _selectedGameIndex = _gameRules.Count - 1;
            if (_selectedGameIndex < _gameScroll) _gameScroll = _selectedGameIndex;
            else if (_selectedGameIndex >= _gameScroll + GameListVisibleRows) _gameScroll = _selectedGameIndex - GameListVisibleRows + 1;
            int maxScroll = Math.Max(0, _gameRules.Count - GameListVisibleRows);
            if (_gameScroll > maxScroll) _gameScroll = maxScroll;
            if (_gameScroll < 0) _gameScroll = 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_view == UiCompactView.PickProcess)
            {
                Cursor = ProcessRowAt(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
                return;
            }
            if (_view != UiCompactView.GameList)
            {
                if (_hoverRow != -1) { _hoverRow = -1; Invalidate(); }
                return;
            }
            int row = RowAt(e.Location);
            if (row != _hoverRow) { _hoverRow = row; Invalidate(); }
            Cursor = row >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverRow != -1) { _hoverRow = -1; Invalidate(); }
            if (_view == UiCompactView.GameList || _view == UiCompactView.PickProcess) Cursor = Cursors.Default;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && _view == UiCompactView.PickProcess)
            {
                int pickRow = ProcessRowAt(e.Location);
                if (pickRow >= 0) { _processSelected = pickRow; Invalidate(); PickProcessAt(pickRow); }
                return;
            }
            if (e.Button != MouseButtons.Left || _view != UiCompactView.GameList) return;
            float s = UiScale();
            PointF p = new PointF(e.X, e.Y);
            int row = RowAt(e.Location);
            if (_removeConfirmIndex >= 0)
            {
                int confirmIndex = _removeConfirmIndex;
                if (confirmIndex >= _gameScroll && confirmIndex < _gameScroll + GameListVisibleRows)
                {
                    float confirmRowTop = RowTopForVisible(confirmIndex - _gameScroll, s);
                    if (ConfirmRectForRow(confirmRowTop, s).Contains(p)) { ConfirmRemoveGame(); return; }
                    if (CancelRectForRow(confirmRowTop, s).Contains(p)) { CancelRemoveGame(); return; }
                }
                CancelRemoveGame();
                return;
            }
            if (row < 0) return;
            Focus();
            int visible = row - _gameScroll;
            float rowTop = RowTopForVisible(visible, s);
            _selectedGameIndex = row;
            if (SwitchRectForRow(rowTop, s).Contains(p)) { ToggleGameEnabled(row); return; }
            if (RemoveRectForRow(rowTop, s).Contains(p)) { RequestRemoveGame(row); return; }
            ShowEditGameView(row);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_view == UiCompactView.PickProcess)
            {
                if (_processView.Count > 0)
                {
                    int last = _processView.Count - 1;
                    if (keyData == Keys.Up || keyData == Keys.Down)
                    {
                        int step = keyData == Keys.Up ? -1 : 1;
                        _processSelected = Math.Max(0, Math.Min(last, (_processSelected < 0 ? 0 : _processSelected) + step));
                        EnsureProcessSelectedVisible();
                        Invalidate();
                        return true;
                    }
                    if (keyData == Keys.PageUp || keyData == Keys.PageDown)
                    {
                        int step = keyData == Keys.PageUp ? -ProcessListVisibleRows : ProcessListVisibleRows;
                        _processSelected = Math.Max(0, Math.Min(last, (_processSelected < 0 ? 0 : _processSelected) + step));
                        EnsureProcessSelectedVisible();
                        Invalidate();
                        return true;
                    }
                    if (keyData == Keys.Enter)
                    {
                        if (_processSelected >= 0 && _processSelected < _processView.Count) PickProcessAt(_processSelected);
                        return true;
                    }
                }
                return false;
            }
            if (_view == UiCompactView.GameList && ActiveControl == null)
            {
                if (keyData == Keys.Up || keyData == Keys.Down)
                {
                    if (_gameRules.Count > 0)
                    {
                        if (_selectedGameIndex < 0) _selectedGameIndex = 0;
                        else _selectedGameIndex = Math.Max(0, Math.Min(_gameRules.Count - 1, _selectedGameIndex + (keyData == Keys.Up ? -1 : 1)));
                        _removeConfirmIndex = -1;
                        EnsureSelectedVisible();
                        Invalidate();
                    }
                    return true;
                }
                if (keyData == Keys.Enter)
                {
                    if (_removeConfirmIndex >= 0) ConfirmRemoveGame();
                    else if (_selectedGameIndex >= 0 && _selectedGameIndex < _gameRules.Count) ShowEditGameView(_selectedGameIndex);
                    return true;
                }
                if (keyData == Keys.Delete)
                {
                    if (_removeConfirmIndex >= 0) ConfirmRemoveGame();
                    else if (_selectedGameIndex >= 0 && _selectedGameIndex < _gameRules.Count) RequestRemoveGame(_selectedGameIndex);
                    return true;
                }
                if (keyData == Keys.Space && _selectedGameIndex >= 0 && _selectedGameIndex < _gameRules.Count)
                {
                    ToggleGameEnabled(_selectedGameIndex);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_view == UiCompactView.PickProcess)
            {
                if (_processView.Count > ProcessListVisibleRows)
                {
                    int maxScroll = _processView.Count - ProcessListVisibleRows;
                    int next = _processScroll + (e.Delta > 0 ? -1 : 1);
                    if (next < 0) next = 0;
                    if (next > maxScroll) next = maxScroll;
                    if (next != _processScroll)
                    {
                        _processScroll = next;
                        if (_processSelected < _processScroll) _processSelected = _processScroll;
                        else if (_processSelected >= _processScroll + ProcessListVisibleRows) _processSelected = _processScroll + ProcessListVisibleRows - 1;
                        Invalidate();
                    }
                }
                return;
            }
            if (_view == UiCompactView.GameList)
            {
                if (_gameRules.Count > GameListVisibleRows)
                {
                    int maxScroll = Math.Max(0, _gameRules.Count - GameListVisibleRows);
                    int next = _gameScroll + (e.Delta > 0 ? -1 : 1);
                    if (next < 0) next = 0;
                    if (next > maxScroll) next = maxScroll;
                    if (next != _gameScroll)
                    {
                        _gameScroll = next;
                        _removeConfirmIndex = -1;
                        Invalidate();
                    }
                }
                return;
            }
            base.OnMouseWheel(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (_view != UiCompactView.Control) HandleBackClick();
                else Dismiss();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnActivated(EventArgs e)
        {
            UninstallMouseHook();
            base.OnActivated(e);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!_disposed && Visible && _modalGuard == 0) Dismiss();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            if (!Visible) UninstallMouseHook();
            base.OnVisibleChanged(e);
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
                        try { BeginInvoke(new Action(Dismiss)); } catch { }
                    }
                }
                catch { }
            }
            return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void SubscribeThemeChanges()
        {
            if (_themeHandler != null) return;
            try { _uiContext = SynchronizationContext.Current; } catch { _uiContext = null; }
            _themeHandler = delegate
            {
                if (_disposed) return;
                SynchronizationContext context = _uiContext;
                if (context == null) return;
                try
                {
                    context.Post(delegate { if (!_disposed) { try { UiCompactPalette.InvalidateThemeCache(); RefreshTheme(); } catch { } } }, null);
                }
                catch { }
            };
            try { SystemEvents.UserPreferenceChanged += _themeHandler; } catch { _themeHandler = null; }
        }

        private void ApplyRoundedRegion()
        {
            if (_dwmRounded)
            {
                // Win11 由 DWM 做抗锯齿圆角，保留 Region 反而会切出锯齿。
                if (Region != null) { Region old = Region; Region = null; old.Dispose(); }
                return;
            }
            try
            {
                using (GraphicsPath path = UiDraw.RoundRect(new RectangleF(0, 0, Width, Height), 12f * UiScale()))
                {
                    Region old = Region;
                    Region = new Region(path);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }

        private float UiScale()
        {
            return UiCompactDraw.ScaleFor(this);
        }

        private int S(int value)
        {
            return (int)Math.Round(value * UiScale());
        }

        private Rectangle S(int x, int y, int w, int h)
        {
            return new Rectangle(S(x), S(y), S(w), S(h));
        }

        private sealed class CompactFormAccessibleObject : Control.ControlAccessibleObject
        {
            private readonly UiCompactForm _owner;
            public CompactFormAccessibleObject(UiCompactForm owner) : base(owner) { _owner = owner; }

            public override int GetChildCount()
            {
                int count = base.GetChildCount();
                if (count < 0) count = 0;
                if (_owner._view == UiCompactView.GameList) count += _owner._gameRules.Count * 2;
                if (_owner._view == UiCompactView.PickProcess) count += _owner._processView.Count;
                return count;
            }

            public override AccessibleObject GetChild(int index)
            {
                int baseCount = base.GetChildCount();
                if (baseCount < 0) baseCount = 0;
                if (index < baseCount) return base.GetChild(index);
                if (_owner._view == UiCompactView.PickProcess)
                {
                    int pickIndex = index - baseCount;
                    if (pickIndex < 0 || pickIndex >= _owner._processView.Count) return null;
                    return new CompactProcessItemAccessibleObject(_owner, pickIndex, this);
                }
                if (_owner._view != UiCompactView.GameList) return null;
                int relative = index - baseCount;
                int row = relative / 2;
                bool switchPart = (relative % 2) != 0;
                if (row < 0 || row >= _owner._gameRules.Count) return null;
                return new CompactGameItemAccessibleObject(_owner, row, switchPart, this);
            }
        }

        private sealed class CompactGameItemAccessibleObject : AccessibleObject
        {
            private readonly UiCompactForm _owner;
            private readonly int _index;
            private readonly bool _switchPart;
            private readonly AccessibleObject _parent;

            public CompactGameItemAccessibleObject(UiCompactForm owner, int index, bool switchPart, AccessibleObject parent)
            {
                _owner = owner;
                _index = index;
                _switchPart = switchPart;
                _parent = parent;
            }

            public override AccessibleObject Parent { get { return _parent; } }

            public override string Name
            {
                get
                {
                    if (_index < 0 || _index >= _owner._gameRules.Count) return "";
                    GameRule rule = _owner._gameRules[_index];
                    return _switchPart ? rule.EffectiveDisplayName + " 启用开关" : rule.EffectiveDisplayName;
                }
            }

            public override AccessibleRole Role
            {
                get { return _switchPart ? AccessibleRole.CheckButton : AccessibleRole.ListItem; }
            }

            public override string Description
            {
                get
                {
                    if (_index < 0 || _index >= _owner._gameRules.Count) return "";
                    GameRule rule = _owner._gameRules[_index];
                    if (_switchPart) return rule.Enabled ? "已启用" : "已停用";
                    string state = rule.Enabled ? (OwnerIsRunning(rule) ? "运行中" : "已启用") : "已停用";
                    return rule.Level.ToString(CultureInfo.InvariantCulture) + " 档，" + state;
                }
            }

            public override AccessibleStates State
            {
                get
                {
                    if (_index < 0 || _index >= _owner._gameRules.Count) return AccessibleStates.Unavailable;
                    GameRule rule = _owner._gameRules[_index];
                    AccessibleStates state = AccessibleStates.Focusable | AccessibleStates.Selectable;
                    if (_switchPart && rule.Enabled) state |= AccessibleStates.Checked;
                    if (!_switchPart && _owner._selectedGameIndex == _index && _owner.ContainsFocus) state |= AccessibleStates.Selected;
                    return state;
                }
            }

            public override string DefaultAction { get { return _switchPart ? "切换启用状态" : "编辑"; } }

            public override void DoDefaultAction()
            {
                if (_index < 0 || _index >= _owner._gameRules.Count) return;
                if (_switchPart) _owner.ToggleGameEnabled(_index);
                else _owner.ShowEditGameView(_index);
            }

            public override Rectangle Bounds
            {
                get
                {
                    try
                    {
                        int visible = _index - _owner._gameScroll;
                        if (visible < 0 || visible >= GameListVisibleRows || !_owner.IsHandleCreated) return Rectangle.Empty;
                        float s = _owner.UiScale();
                        int top = (int)Math.Round(36f * s + visible * 32f * s);
                        int left = (int)Math.Round(10f * s);
                        int width = (int)Math.Round(_owner.Width - 20f * s);
                        int height = (int)Math.Round(32f * s);
                        return new Rectangle(_owner.PointToScreen(new Point(left, top)), new Size(width, height));
                    }
                    catch { return Rectangle.Empty; }
                }
            }

            private bool OwnerIsRunning(GameRule rule)
            {
                for (int i = 0; i < _owner._runningGames.Count; i++)
                    if (string.Equals(_owner._runningGames[i], rule.ProcessName, StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }
        private sealed class CompactProcessItemAccessibleObject : AccessibleObject
        {
            private readonly UiCompactForm _owner;
            private readonly int _index;
            private readonly AccessibleObject _parent;

            public CompactProcessItemAccessibleObject(UiCompactForm owner, int index, AccessibleObject parent)
            {
                _owner = owner;
                _index = index;
                _parent = parent;
            }

            public override AccessibleObject Parent { get { return _parent; } }

            public override string Name
            {
                get
                {
                    if (_index < 0 || _index >= _owner._processView.Count) return "";
                    return _owner._processView[_index].ExeName;
                }
            }

            public override AccessibleRole Role { get { return AccessibleRole.ListItem; } }

            public override string Description
            {
                get
                {
                    if (_index < 0 || _index >= _owner._processView.Count) return "";
                    return UiProcessPicker.FormatMemory(_owner._processView[_index].WorkingSet64);
                }
            }

            public override AccessibleStates State
            {
                get
                {
                    if (_index < 0 || _index >= _owner._processView.Count) return AccessibleStates.Unavailable;
                    AccessibleStates state = AccessibleStates.Focusable | AccessibleStates.Selectable;
                    if (_owner._processSelected == _index) state |= AccessibleStates.Selected;
                    return state;
                }
            }

            public override string DefaultAction { get { return "选择"; } }

            public override void DoDefaultAction()
            {
                if (_owner._view != UiCompactView.PickProcess) return;
                _owner.PickProcessAt(_index);
            }

            public override Rectangle Bounds
            {
                get
                {
                    try
                    {
                        int visible = _index - _owner._processScroll;
                        if (visible < 0 || visible >= ProcessListVisibleRows || !_owner.IsHandleCreated) return Rectangle.Empty;
                        float s = _owner.UiScale();
                        int top = (int)Math.Round(66f * s + visible * 23f * s);
                        int left = (int)Math.Round(10f * s);
                        int width = (int)Math.Round(_owner.Width - 20f * s);
                        int height = (int)Math.Round(23f * s);
                        return new Rectangle(_owner.PointToScreen(new Point(left, top)), new Size(width, height));
                    }
                    catch { return Rectangle.Empty; }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            _disposed = true;
            HideSettingsHost();
            UninstallMouseHook();
            if (disposing)
            {
                if (_themeHandler != null)
                {
                    try { SystemEvents.UserPreferenceChanged -= _themeHandler; } catch { }
                    _themeHandler = null;
                }
                try
                {
                    Region region = Region;
                    if (region != null) { Region = null; region.Dispose(); }
                }
                catch { }
            }
            base.Dispose(disposing);
        }
    }
    public sealed class UiCompactTrayMenuForm : Form
    {
        private readonly UiCompactPalette _palette;
        private readonly CompactTextButton _gamesButton;
        private readonly CompactTextButton _detailsButton;
        private readonly CompactTextButton _settingsButton;
        private readonly CompactTextButton _exitButton;
        private bool _showWithoutActivation;
        private IntPtr _mouseHook = IntPtr.Zero;
        private LowLevelMouseProc _mouseHookProc;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private bool _dwmRounded;
        private const int WH_MOUSE_LL = 14;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }

        public CompactTextButton GamesButton { get { return _gamesButton; } }
        public CompactTextButton DetailsButton { get { return _detailsButton; } }
        public CompactTextButton SettingsButton { get { return _settingsButton; } }
        public CompactTextButton ExitButton { get { return _exitButton; } }

        public UiCompactTrayMenuForm()
        {
            _palette = UiCompactPalette.Current();
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            ClientSize = new Size(176, 144);
            _gamesButton = CreateButton(UiViewRules.TrayMenuItems[0], 0);
            _detailsButton = CreateButton(UiViewRules.TrayMenuItems[1], 1);
            _settingsButton = CreateButton(UiViewRules.TrayMenuItems[2], 2);
            _exitButton = CreateButton(UiViewRules.TrayMenuItems[3], 3);
            _exitButton.Danger = true;
            Controls.Add(_gamesButton);
            Controls.Add(_detailsButton);
            Controls.Add(_settingsButton);
            Controls.Add(_exitButton);
        }

        private CompactTextButton CreateButton(string text, int tabIndex)
        {
            CompactTextButton button = new CompactTextButton();
            button.Text = text;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.LinkStyle = false;
            button.TabIndex = tabIndex;
            button.SetPalette(_palette);
            return button;
        }

        public void ShowNearCursor(bool noActivate)
        {
            _showWithoutActivation = noActivate;
            UiCompactPalette current = UiCompactPalette.Current();
            ApplyPalette(current);
            IntPtr handle = Handle;
            Size desired = new Size(S(176), S(144));
            ClientSize = desired;
            ApplyRoundedRegion();
            LayoutControls();
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = UiViewRules.TrayMenuBounds(Cursor.Position, Size, work, S(8)).Location;
            if (!Visible) Show();
            if (noActivate) InstallMouseHook();
            else
            {
                UninstallMouseHook();
                try { Activate(); } catch { }
            }
        }

        private void ApplyPalette(UiCompactPalette palette)
        {
            BackColor = palette.Background;
            ForeColor = palette.Text;
            _gamesButton.SetPalette(palette);
            _detailsButton.SetPalette(palette);
            _settingsButton.SetPalette(palette);
            _exitButton.SetPalette(palette);
        }

        internal void LayoutControls()
        {
            _gamesButton.Bounds = S(8, 5, 160, 32);
            _detailsButton.Bounds = S(8, 38, 160, 32);
            _settingsButton.Bounds = S(8, 71, 160, 32);
            _exitButton.Bounds = S(8, 104, 160, 32);
            Font font = UiTheme.Font(11.5f * UiScale(), FontStyle.Regular);
            _gamesButton.Font = font;
            _detailsButton.Font = font;
            _settingsButton.Font = font;
            _exitButton.Font = font;
        }

        protected override bool ShowWithoutActivation { get { return _showWithoutActivation; } }


        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            TryEnableDwmRounded();
            ApplyRoundedRegion();
            LayoutControls();
        }

        private void TryEnableDwmRounded()
        {
            try
            {
                int preference = 2; // DWMWCP_ROUND
                _dwmRounded = DwmSetWindowAttribute(Handle, 33, ref preference, 4) == 0;
            }
            catch { _dwmRounded = false; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyRoundedRegion();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(_palette.Background);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            float s = UiScale();
            using (GraphicsPath border = UiDraw.RoundRect(new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), (_dwmRounded ? 8f : 12f) * s))
            using (Pen pen = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawPath(pen, border);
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

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { e.Handled = true; Close(); return; }
            base.OnKeyDown(e);
        }

        private void ApplyRoundedRegion()
        {
            if (_dwmRounded)
            {
                // Win11 由 DWM 做抗锯齿圆角，保留 Region 反而会切出锯齿。
                if (Region != null) { Region old = Region; Region = null; old.Dispose(); }
                return;
            }
            try
            {
                using (GraphicsPath path = UiDraw.RoundRect(new RectangleF(0, 0, Width, Height), 12f * UiScale()))
                {
                    Region old = Region;
                    Region = new Region(path);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }

        private float UiScale()
        {
            return UiCompactDraw.ScaleFor(this);
        }

        private int S(int value) { return (int)Math.Round(value * UiScale()); }
        private Rectangle S(int x, int y, int w, int h) { return new Rectangle(S(x), S(y), S(w), S(h)); }

        protected override void Dispose(bool disposing)
        {
            UninstallMouseHook();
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
    }
}