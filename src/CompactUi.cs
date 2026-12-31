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
        PickProcess = 4
    }

    public sealed class UiCompactPalette
    {
        public bool IsLight { get; private set; }
        public Color Background { get; private set; }
        public Color Text { get; private set; }
        public Color Muted { get; private set; }
        public Color Line { get; private set; }
        public Color StatusDot { get; private set; }
        public Color Error { get; private set; }

        public static UiCompactPalette Light { get { return new UiCompactPalette(true); } }
        public static UiCompactPalette Dark { get { return new UiCompactPalette(false); } }

        private UiCompactPalette(bool light)
        {
            IsLight = light;
            if (light)
            {
                Background = Color.FromArgb(0xF7, 0xF6, 0xF2);
                Text = Color.FromArgb(0x22, 0x23, 0x24);
                Muted = Color.FromArgb(0x5F, 0x61, 0x65);
                Line = Color.FromArgb(0xE2, 0xE0, 0xDA);
                StatusDot = Color.FromArgb(0x3E, 0x8F, 0x6D);
                Error = Color.FromArgb(0xA6, 0x40, 0x3A);
            }
            else
            {
                Background = Color.FromArgb(0x18, 0x18, 0x17);
                Text = Color.FromArgb(0xEA, 0xE8, 0xE2);
                Muted = Color.FromArgb(0xA8, 0xA6, 0x9F);
                Line = Color.FromArgb(0x2D, 0x2D, 0x2B);
                StatusDot = Color.FromArgb(0x78, 0xB6, 0x95);
                Error = Color.FromArgb(0xD2, 0x7A, 0x72);
            }
        }

        public static UiCompactPalette Current()
        {
            return ReadAppsLightTheme() ? Light : Dark;
        }

        public static bool ReadAppsLightTheme()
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
        public string LevelText;
        public string BottomLine = "PM2.5 -- · -- · -- · 滤芯 --";
        public string StatusText = "离线";
        public string ManualText = "";

        public static UiCompactState Build(ControllerSnapshot s, DateTime now)
        {
            return Build(s, now, true);
        }

        public static UiCompactState Build(ControllerSnapshot s, DateTime now, bool connectionConfigured)
        {
            UiCompactState state = new UiCompactState();
            state.ConnectionConfigured = connectionConfigured;
            if (s == null) return state;
            UiMainView v = UiViewRules.Build(s, now, new UiDataInput(), true);
            bool fresh = s.Online && s.LastStatus != null && s.LastStatusTime != DateTime.MinValue &&
                         (now - s.LastStatusTime).TotalSeconds <= UiViewRules.StatusFreshSeconds;
            // 手动/自动下发后控制器会把 LastStatusTime 置为 MinValue 并保留上一份状态作占位：先照常显示，避免整屏变 "--"。
            bool placeholder = s.Online && s.LastStatus != null && s.LastStatusTime == DateTime.MinValue;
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
            state.ReconnectClickable = !v.Online;
            state.Mode = dataUsable ? v.PurifierMode : UiPurifierMode.Unknown;
            state.Level = dataUsable && v.FavoriteLevel >= 0 ? v.FavoriteLevel : 0;
            state.LevelText = !dataUsable ? null :
                               (v.PurifierMode == UiPurifierMode.Sleep ? "静音" :
                               (v.PurifierMode == UiPurifierMode.Auto ? "自动" : null));
            state.StatusText = !v.Online ? (connectionConfigured ? "离线 · 重连" : "未连接 · 设置") :
                               (dataValid && v.PurifierPowerKnown && !v.PurifierPowerOn ? "已关闭" : "在线");
            state.ManualText = v.ManualOverride
                ? (v.ManualPending ? "应用中 · 恢复" : "手动 · 恢复")
                : "";
            if (dataUsable)
            {
                state.TempValue = FormatTemp(s.SlowTemp);
                string pm25 = string.IsNullOrEmpty(v.Pm25ValueText) || v.Pm25ValueText == "--" ? "--" : v.Pm25ValueText;
                if (pm25 != "--" && !string.IsNullOrEmpty(v.Pm25GradeText)) pm25 = pm25 + " " + v.Pm25GradeText;
                string room = FormatRoomTemp(v.RoomTempText);
                string humidity = string.IsNullOrEmpty(v.HumidityText) ? "--" : v.HumidityText;
                string filter = string.IsNullOrEmpty(v.FilterText) ? "--" : v.FilterText;
                if (v.FilterDays >= 0) filter = filter + "（" + v.FilterDays + "天）";
                state.BottomLine = "PM2.5 " + pm25 + " · " + room + " · " + humidity + " · 滤芯 " + filter;
            }
            return state;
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
            float d = Math.Min(7f * s, Math.Max(4f * s, rect.Height * 0.46f));
            float cy = rect.Y + rect.Height / 2f;
            float left = rect.X + 1f * s;
            float right = rect.Right - 1f * s;
            float dotCenter = on ? right - d / 2f : left + d / 2f;
            using (Pen pen = new Pen(on ? active : faint, Math.Max(1.2f, 1.4f * s)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (on) g.DrawLine(pen, left, cy, dotCenter, cy);
                else g.DrawLine(pen, dotCenter, cy, right, cy);
            }
            using (SolidBrush brush = new SolidBrush(on ? active : faint))
                g.FillEllipse(brush, dotCenter - d / 2f, cy - d / 2f, d, d);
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
            try { return Math.Max(1f, DeviceDpi / 96f); }
            catch { return 1f; }
        }

        private RectangleF TrackRect(float s)
        {
            float left = 14f * s;
            float right = Math.Max(left + 1f, Width - 14f * s);
            return new RectangleF(left, 16f * s, right - left, 1f);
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
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            bool lit = Enabled && !Dimmed;
            Color ink = lit ? _palette.Text : UiCompactDraw.Blend(_palette.Text, _palette.Background, 105);
            Color line = (_hover && lit) ? UiCompactDraw.Blend(_palette.Line, _palette.Text, 35) : _palette.Line;
            Color disabledLine = UiCompactDraw.Blend(_palette.Muted, _palette.Background, 95);
            Color activeLineColor = lit ? ink : disabledLine;
            Color faintLineColor = lit ? line : disabledLine;
            Color muted = lit ? _palette.Muted : UiCompactDraw.Blend(_palette.Muted, _palette.Background, 130);
            RectangleF track = TrackRect(s);
            float cy = track.Y + 0.5f * s;
            bool showValue = Enabled || ValueVisible;
            bool useLabel = showValue && !_dragging && !string.IsNullOrEmpty(LevelText);
            string current = !showValue ? "--" : (useLabel ? LevelText : _value.ToString(CultureInfo.InvariantCulture));
            Font digitFont = UiTheme.Num(13f * s, FontStyle.Regular);
            Font labelFont = UiTheme.Font(9.5f * s, FontStyle.Regular);
            Font valueFont = useLabel ? UiTheme.Font(11.5f * s, FontStyle.Regular) : digitFont;
            float maxDigitWidth = Math.Max(Measure(g, "17", digitFont), Measure(g, current, valueFont));
            float gapHalf = maxDigitWidth / 2f + 3.5f * s;
            float center = showValue ? track.Left + track.Width * LevelToFraction(useLabel ? 0 : _value) : track.Left + track.Width * 0.5f;
            if (center - gapHalf < track.Left) center = track.Left + gapHalf;
            if (center + gapHalf > track.Right) center = track.Right - gapHalf;
            float gapLeft = center - gapHalf;
            float gapRight = center + gapHalf;

            using (Pen activePen = new Pen(activeLineColor, Math.Max(1f, 1.15f * s)))
            using (Pen faintPen = new Pen(faintLineColor, Math.Max(1f, 1.15f * s)))
            {
                activePen.StartCap = LineCap.Round; activePen.EndCap = LineCap.Round;
                faintPen.StartCap = LineCap.Round; faintPen.EndCap = LineCap.Round;
                if (gapLeft > track.Left) g.DrawLine(activePen, track.Left, cy, gapLeft, cy);
                if (gapRight < track.Right) g.DrawLine(faintPen, gapRight, cy, track.Right, cy);
            }

            using (SolidBrush numberBrush = new SolidBrush(ink))
            using (StringFormat numberFormat = new StringFormat(StringFormat.GenericTypographic))
            {
                numberFormat.Alignment = StringAlignment.Center;
                numberFormat.LineAlignment = StringAlignment.Center;
                numberFormat.FormatFlags |= StringFormatFlags.NoClip | StringFormatFlags.NoWrap;
                g.DrawString(current, valueFont, numberBrush, new RectangleF(center - gapHalf, cy - 8f * s, gapHalf * 2f, 16f * s), numberFormat);
            }

            using (SolidBrush labelBrush = new SolidBrush(muted))
            using (StringFormat labelFormat = new StringFormat(StringFormat.GenericTypographic))
            {
                labelFormat.Alignment = StringAlignment.Near;
                labelFormat.LineAlignment = StringAlignment.Center;
                labelFormat.FormatFlags |= StringFormatFlags.NoClip | StringFormatFlags.NoWrap;
                g.DrawString("0", labelFont, labelBrush, new RectangleF(track.Left, cy + 6f * s, 18f * s, 13f * s), labelFormat);
                labelFormat.Alignment = StringAlignment.Far;
                g.DrawString("17", labelFont, labelBrush, new RectangleF(track.Right - 18f * s, cy + 6f * s, 18f * s, 13f * s), labelFormat);
            }

            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(ink, _palette.Background, 90);
                UiDraw.StrokeRound(g, focus, new RectangleF(track.Left - 4f * s, cy - 9f * s, track.Width + 8f * s, 18f * s), 9f * s, Math.Max(1f, s));
            }
        }

        private static float Measure(Graphics g, string text, Font font)
        {
            using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
                return g.MeasureString(text, font, 1000, format).Width;
        }
    }
    public sealed class CompactModeButton : Button
    {
        private bool _selected;
        private bool _hover;
        private bool _pressed;
        private UiCompactPalette _palette = UiCompactPalette.Light;

        public UiPurifierMode Mode { get; private set; }
        public bool Selected
        {
            get { return _selected; }
            set { if (_selected != value) { _selected = value; Invalidate(); } }
        }

        public CompactModeButton(UiPurifierMode mode)
        {
            Mode = mode;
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
            Color ink = Enabled ? _palette.Text : UiCompactDraw.Blend(_palette.Text, _palette.Background, 90);
            if (Enabled && (_hover || _pressed))
            {
                int alpha = _pressed ? 32 : 18;
                using (SolidBrush hover = new SolidBrush(UiCompactDraw.Blend(ink, _palette.Background, alpha)))
                    g.FillEllipse(hover, 1f * s, 1f * s, Width - 2f * s, Height - 2f * s);
            }
            float pad = Math.Min(Width, Height) * 0.16f;
            RectangleF r = new RectangleF(pad, pad, Width - pad * 2f, Height - pad * 2f);
            float stroke = Math.Max(1.2f, 1.45f * s);
            using (Pen pen = new Pen(ink, stroke))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                if (Mode == UiPurifierMode.Sleep)
                {
                    using (GraphicsPath path = UiTrayIconRenderer.CreateCrescentPath(r))
                    {
                        if (Selected) using (SolidBrush brush = new SolidBrush(ink)) g.FillPath(brush, path);
                        else using (Pen thin = new Pen(ink, Math.Max(1f, 1.05f * s)))
                        {
                            thin.StartCap = LineCap.Round; thin.EndCap = LineCap.Round; thin.LineJoin = LineJoin.Round;
                            g.DrawPath(thin, path);
                        }
                    }
                }
                else if (Mode == UiPurifierMode.Favorite)
                {
                    using (GraphicsPath path = UiTrayIconRenderer.CreateHeartPath(r))
                    {
                        if (Selected) using (SolidBrush brush = new SolidBrush(ink)) g.FillPath(brush, path);
                        else g.DrawPath(pen, path);
                    }
                }
                else
                {
                    float inset = r.Width * 0.10f;
                    RectangleF circle = new RectangleF(r.X + inset, r.Y + inset, r.Width - inset * 2f, r.Height - inset * 2f);
                    if (Selected) using (SolidBrush brush = new SolidBrush(ink)) g.FillEllipse(brush, circle);
                    else g.DrawEllipse(pen, circle);
                }
            }
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(ink, _palette.Background, 85);
                using (Pen fp = new Pen(focus, Math.Max(1f, s)))
                    g.DrawEllipse(fp, 1f * s, 1f * s, Width - 2f * s, Height - 2f * s);
            }
        }

        private float UiScale()
        {
            try { return Math.Max(1f, DeviceDpi / 96f); }
            catch { return 1f; }
        }
    }
    public sealed class CompactIconButton : Button
    {
        private bool _hover;
        private bool _pressed;
        private UiCompactPalette _palette = UiCompactPalette.Light;

        public string Kind { get; private set; }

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
            Color ink = Enabled ? _palette.Text : UiCompactDraw.Blend(_palette.Text, _palette.Background, 90);
            if (Enabled && (_hover || _pressed))
            {
                using (SolidBrush hover = new SolidBrush(UiCompactDraw.Blend(ink, _palette.Background, _pressed ? 30 : 18)))
                    g.FillEllipse(hover, 1f * s, 1f * s, Width - 2f * s, Height - 2f * s);
            }
            float pad = 4f * s;
            RectangleF r = new RectangleF(pad, pad, Width - pad * 2f, Height - pad * 2f);
            float stroke = Math.Max(1.25f, 1.45f * s);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            float u = r.Width / 16f;
            if (Kind == "power")
            {
                using (Pen pen = new Pen(ink, stroke))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, cx - 5.4f * u, cy - 5.4f * u, 10.8f * u, 10.8f * u, -58f, 296f);
                    g.DrawLine(pen, cx, cy - 6.4f * u, cx, cy - 0.6f * u);
                }
            }
            else if (Kind == "back")
            {
                UiDraw.Glyph(g, "back", r, ink, stroke);
            }
            else
            {
                // 新版手柄：圆角机身 + 十字键 + 两个按键点
                using (Pen pen = new Pen(ink, stroke))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    using (GraphicsPath body = UiDraw.RoundRect(new RectangleF(cx - 9f * u, cy - 5f * u, 18f * u, 10f * u), 5f * u))
                        g.DrawPath(pen, body);
                    g.DrawLine(pen, cx - 6.4f * u, cy, cx - 2.6f * u, cy);
                    g.DrawLine(pen, cx - 4.5f * u, cy - 1.9f * u, cx - 4.5f * u, cy + 1.9f * u);
                    using (SolidBrush dot = new SolidBrush(ink))
                    {
                        g.FillEllipse(dot, cx + 1.6f * u, cy - 2.1f * u, 2.2f * u, 2.2f * u);
                        g.FillEllipse(dot, cx + 4.4f * u, cy + 0.5f * u, 2.2f * u, 2.2f * u);
                    }
                }
            }
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(ink, _palette.Background, 85);
                using (Pen fp = new Pen(focus, Math.Max(1f, s)))
                    g.DrawEllipse(fp, 1f * s, 1f * s, Width - 2f * s, Height - 2f * s);
            }
        }

        private float UiScale()
        {
            try { return Math.Max(1f, DeviceDpi / 96f); }
            catch { return 1f; }
        }
    }

    public sealed class CompactTextButton : Button
    {
        private bool _hover;
        private bool _pressed;
        private UiCompactPalette _palette = UiCompactPalette.Light;
        public bool ShowBackChevron { get; set; }
        public bool LinkStyle { get; set; }
        public bool Primary { get; set; }
        public bool Danger { get; set; }

        public CompactTextButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            TabStop = true;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            TextAlign = ContentAlignment.MiddleLeft;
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
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color ink = Enabled ? (Danger ? _palette.Error : _palette.Text) : _palette.Muted;
            if (_hover && Enabled && !LinkStyle)
            {
                using (SolidBrush hover = new SolidBrush(UiCompactDraw.Blend(ink, _palette.Background, _pressed ? 28 : 16)))
                    UiDraw.FillRound(g, hover.Color, new RectangleF(1f * s, 1f * s, Width - 2f * s, Height - 2f * s), 6f * s);
            }
            float textLeft = 2f * s;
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
            Rectangle textRect = new Rectangle((int)Math.Round(textLeft), 0, Math.Max(1, Width - (int)Math.Round(textLeft) - (int)Math.Round(2f * s)), Height);
            TextRenderer.DrawText(g, Text ?? "", Font, textRect, ink, flags);
            if (_hover && Enabled && LinkStyle)
            {
                Size textSize = TextRenderer.MeasureText(g, Text ?? "", Font, new Size(textRect.Width, textRect.Height), flags);
                int lineX = textRect.Left;
                if ((flags & TextFormatFlags.HorizontalCenter) != 0) lineX = textRect.Left + Math.Max(0, (textRect.Width - textSize.Width) / 2);
                else if ((flags & TextFormatFlags.Right) != 0) lineX = textRect.Right - textSize.Width;
                using (Pen underline = new Pen(UiCompactDraw.Blend(ink, _palette.Background, 105), Math.Max(1f, s)))
                    g.DrawLine(underline, lineX + 1f * s, Height / 2f + Font.Height / 2f + 1f * s, lineX + textSize.Width - 1f * s, Height / 2f + Font.Height / 2f + 1f * s);
            }
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(ink, _palette.Background, 85);
                UiDraw.StrokeRound(g, focus, new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), 4f * s, Math.Max(1f, s));
            }
        }

        private float UiScale()
        {
            try { return Math.Max(1f, DeviceDpi / 96f); }
            catch { return 1f; }
        }
    }
    public sealed class CompactSwitch : Control
    {
        private bool _checked;
        private bool _hover;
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

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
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
            Color active = Enabled ? _palette.Text : UiCompactDraw.Blend(_palette.Text, _palette.Background, 100);
            Color faint = Enabled ? _palette.Muted : UiCompactDraw.Blend(_palette.Muted, _palette.Background, 120);
            if (Enabled && (_hover || _pressed))
            {
                using (SolidBrush hover = new SolidBrush(UiCompactDraw.Blend(active, _palette.Background, _pressed ? 26 : 14)))
                using (GraphicsPath path = UiDraw.RoundRect(new RectangleF(0, 0, Width, Height), Height / 2f))
                    g.FillPath(hover, path);
            }
            float pad = 2f * s;
            UiCompactDraw.DrawSwitch(g, new RectangleF(pad, pad, Width - pad * 2f, Height - pad * 2f), Checked, active, faint, s);
            if (Focused && ShowFocusCues)
            {
                Color focus = UiCompactDraw.Blend(active, _palette.Background, 90);
                UiDraw.StrokeRound(g, focus, new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), Height / 2f, Math.Max(1f, s));
            }
        }

        private float UiScale()
        {
            try { return Math.Max(1f, DeviceDpi / 96f); }
            catch { return 1f; }
        }
    }
    public sealed class UiCompactForm : Form
    {
        public const int LogicalWidth = 300;
        public const int LogicalHeight = 168;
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
        private UiCompactView _view = UiCompactView.Control;
        private bool _showWithoutActivation;
        private bool _themeOverride;
        private bool _disposed;
        private LowLevelMouseProc _mouseHookProc;
        private IntPtr _mouseHook = IntPtr.Zero;
        private UserPreferenceChangedEventHandler _themeHandler;
        private SynchronizationContext _uiContext;
        private readonly ToolTip _tips;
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

        public UiCompactView View { get { return _view; } }
        public bool IsGameListView { get { return _view == UiCompactView.GameList; } }
        public UiCompactLevelSlider LevelSlider { get { return _levelSlider; } }
        public CompactModeButton SleepButton { get { return _sleepButton; } }
        public CompactModeButton FavoriteButton { get { return _favoriteButton; } }
        public CompactModeButton AutoButton { get { return _autoButton; } }
        internal CompactTextButton SettingsButton { get { return _settingsButton; } }
        internal CompactTextButton StatusButton { get { return _statusButton; } }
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
            Text = "净控开源版";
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
            _gamesButton.AccessibleName = "游戏名单";
            _powerButton = new CompactIconButton("power");
            _powerButton.AccessibleName = "净化器电源";
            _sleepButton = new CompactModeButton(UiPurifierMode.Sleep);
            _sleepButton.AccessibleName = "睡眠模式";
            _favoriteButton = new CompactModeButton(UiPurifierMode.Favorite);
            _favoriteButton.AccessibleName = "最爱模式";
            _autoButton = new CompactModeButton(UiPurifierMode.Auto);
            _autoButton.AccessibleName = "自动模式";
            _levelSlider = new UiCompactLevelSlider();
            _statusButton = new CompactTextButton();
            _statusButton.LinkStyle = true;
            _statusButton.Text = "在线";
            _statusButton.AccessibleName = "设备状态";
            _manualButton = new CompactTextButton();
            _manualButton.LinkStyle = true;
            _manualButton.Text = "手动 · 恢复";
            _manualButton.AccessibleName = "恢复自动温控";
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
            _addButton.Visible = false;
            _saveButton = new CompactTextButton();
            _saveButton.Text = "保存";
            _saveButton.Primary = true;
            _saveButton.AccessibleName = "保存游戏";
            _saveButton.TextAlign = ContentAlignment.MiddleRight;
            _saveButton.Visible = false;
            _settingsButton = new CompactTextButton();
            _settingsButton.Text = "设置";
            _settingsButton.LinkStyle = true;
            _settingsButton.TextAlign = ContentAlignment.MiddleRight;
            _settingsButton.AccessibleName = "连接与设置";
            _noFocusSwitch = new CompactSwitch();
            _noFocusSwitch.AccessibleName = "运行时不抢焦点";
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
            _pickProcessButton.LinkStyle = true;
            _pickProcessButton.AccessibleName = "选择进程";
            _pickProcessButton.TextAlign = ContentAlignment.MiddleRight;
            _pickProcessButton.Visible = false;
            _manualInputButton = new CompactTextButton();
            _manualInputButton.Text = "手动输入";
            _manualInputButton.Primary = true;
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

            _gamesButton.TabIndex = 0;
            _powerButton.TabIndex = 1;
            _sleepButton.TabIndex = 2;
            _favoriteButton.TabIndex = 3;
            _autoButton.TabIndex = 4;
            _levelSlider.TabIndex = 5;
            _statusButton.TabIndex = 6;
            _manualButton.TabIndex = 7;
            _settingsButton.TabIndex = 8;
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

            _tips = new ToolTip();
            _tips.SetToolTip(_gamesButton, "游戏名单");
            _tips.SetToolTip(_powerButton, "净化器电源");
            _tips.SetToolTip(_sleepButton, "睡眠");
            _tips.SetToolTip(_favoriteButton, "最爱");
            _tips.SetToolTip(_autoButton, "自动");
            _tips.SetToolTip(_levelSlider, "拖动调节 0–17 档");
            _tips.SetToolTip(_statusButton, "连接状态与设备设置");
            _tips.SetToolTip(_settingsButton, "连接与高级设置");
            _tips.SetToolTip(_addButton, "添加游戏");
            _tips.SetToolTip(_noFocusSwitch, "运行时不抢焦点");
            _tips.SetToolTip(_pickProcessButton, "从运行中的进程选择");

            ApplyPalette();
            UpdateControlVisibility();
        }

        public void SetConnectionConfigured(bool configured)
        {
            _connectionConfigured = configured;
        }

        public void UpdateState(ControllerSnapshot snapshot, DateTime now)
        {
            UpdateState(UiCompactState.Build(snapshot, now, _connectionConfigured));
        }

        public void UpdateState(UiCompactState state)
        {
            _state = state ?? new UiCompactState();
            _connectionConfigured = _state.ConnectionConfigured;
            _sleepButton.Selected = _state.Mode == UiPurifierMode.Sleep;
            _favoriteButton.Selected = _state.Mode == UiPurifierMode.Favorite;
            _autoButton.Selected = _state.Mode == UiPurifierMode.Auto;
            _sleepButton.Enabled = _state.ControlsEnabled;
            _favoriteButton.Enabled = _state.ControlsEnabled;
            _autoButton.Enabled = _state.ControlsEnabled;
            _levelSlider.Enabled = _state.ControlsEnabled;
            _levelSlider.ValueVisible = _state.ControlsEnabled;
            _levelSlider.Dimmed = !_state.ManualOverride;
            _levelSlider.LevelText = _state.LevelText;
            if (!_levelSlider.IsInteracting) _levelSlider.SetInitialValue(_state.Level);
            _powerButton.Enabled = _state.PowerEnabled;
            _powerButton.AccessibleName = !_state.PowerKnown ? "净化器电源状态未知" : (_state.PowerOn ? "关闭净化器电源" : "开启净化器电源");
            _statusButton.Text = string.IsNullOrEmpty(_state.StatusText) ? "离线" : _state.StatusText;
            _statusButton.Enabled = _state.ReconnectClickable;
            _manualButton.Text = string.IsNullOrEmpty(_state.ManualText) ? "手动 · 恢复" : _state.ManualText;
            _manualButton.Enabled = _state.ManualOverride;
            UpdateControlVisibility();
            Invalidate(true);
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
            _runningGames.Clear();
            if (runningProcesses != null)
            {
                for (int i = 0; i < runningProcesses.Count; i++)
                    if (!string.IsNullOrEmpty(runningProcesses[i])) _runningGames.Add(runningProcesses[i]);
            }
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

        public void ShowControlView()
        {
            _formError = "";
            _gameListError = "";
            _removeConfirmIndex = -1;
            _view = UiCompactView.Control;
            UpdateControlVisibility();
            Invalidate();
        }

        public void ShowGameListView()
        {
            _formError = "";
            _gameListError = "";
            _removeConfirmIndex = -1;
            _hoverRow = -1;
            _view = UiCompactView.GameList;
            _backButton.Text = "游戏名单";
            _backButton.AccessibleName = "返回主控制";
            ClampListState();
            UpdateControlVisibility();
            LayoutControls();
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
            LayoutControls();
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
            LayoutControls();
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
            LayoutControls();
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
            LayoutControls();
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
            int maxScroll = Math.Max(0, _gameRules.Count - 3);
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
            if (_view != UiCompactView.Control)
            {
                _view = UiCompactView.Control;
                UpdateControlVisibility();
                Invalidate();
            }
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
            _backButton.SetPalette(_palette);
            _addButton.SetPalette(_palette);
            _saveButton.SetPalette(_palette);
            _settingsButton.SetPalette(_palette);
            _noFocusSwitch.SetPalette(_palette);
            _editLevelSlider.SetPalette(_palette);
            _pickProcessButton.SetPalette(_palette);
            _manualInputButton.SetPalette(_palette);
            _processSearchBox.BackColor = _palette.Background;
            _processSearchBox.ForeColor = _palette.Text;
            _processSearchPlaceholder.BackColor = _palette.Background;
            _processSearchPlaceholder.ForeColor = _palette.Muted;
            _processBox.BackColor = _palette.Background;
            _processBox.ForeColor = _palette.Text;
            _displayBox.BackColor = _palette.Background;
            _displayBox.ForeColor = _palette.Text;
            _processPlaceholder.BackColor = _palette.Background;
            _processPlaceholder.ForeColor = _palette.Muted;
            _displayPlaceholder.BackColor = _palette.Background;
            _displayPlaceholder.ForeColor = _palette.Muted;
            Invalidate(true);
        }

        private void UpdateControlVisibility()
        {
            bool control = _view == UiCompactView.Control;
            bool gameList = _view == UiCompactView.GameList;
            bool addOrEdit = _view == UiCompactView.AddGame || _view == UiCompactView.EditGame;
            bool pickProcess = _view == UiCompactView.PickProcess;
            _gamesButton.Visible = control;
            _powerButton.Visible = control;
            _sleepButton.Visible = control;
            _favoriteButton.Visible = control;
            _autoButton.Visible = control;
            _levelSlider.Visible = control;
            _statusButton.Visible = control;
            _manualButton.Visible = control && _state.ManualOverride && _state.ConnectionConfigured;
            _settingsButton.Visible = control;
            _statusButton.Width = S(_state.ConnectionConfigured ? 64 : 112);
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
            _gamesButton.Bounds = S(232, 8, 24, 24);
            _powerButton.Bounds = S(262, 8, 24, 24);
            _statusButton.Bounds = S(106, 8, _state.ConnectionConfigured ? 64 : 112, 24);
            _statusButton.Font = UiTheme.Font(11.5f * s, FontStyle.Regular);
            _statusButton.TextAlign = ContentAlignment.MiddleLeft;
            _manualButton.Bounds = S(172, 8, 58, 24);
            _manualButton.Font = UiTheme.Font(9.4f * s, FontStyle.Regular);
            _manualButton.TextAlign = ContentAlignment.MiddleCenter;
            _sleepButton.Bounds = S(103, 84, 26, 26);
            _favoriteButton.Bounds = S(137, 84, 26, 26);
            _autoButton.Bounds = S(171, 84, 26, 26);
            _settingsButton.Bounds = S(214, 84, 72, 26);
            _settingsButton.Font = UiTheme.Font(10.8f * s, FontStyle.Regular);
            _settingsButton.TextAlign = ContentAlignment.MiddleRight;
            _levelSlider.Bounds = S(0, 110, 300, 36);
            _backButton.Bounds = S(8, 4, 118, 26);
            _backButton.Font = UiTheme.Font(11.5f * s, FontStyle.Bold);
            _backButton.TextAlign = ContentAlignment.MiddleLeft;
            _addButton.Bounds = S(260, 4, 28, 26);
            _addButton.Font = UiTheme.Font(17f * s, FontStyle.Regular);
            _addButton.TextAlign = ContentAlignment.MiddleCenter;
            _saveButton.Bounds = S(238, 4, 50, 26);
            _saveButton.Font = UiTheme.Font(11.2f * s, FontStyle.Bold);
            _saveButton.TextAlign = ContentAlignment.MiddleRight;
            _noFocusSwitch.Bounds = S(252, 143, 32, 18);
            _processBox.Bounds = S(70, 35, 166, 23);
            _processBox.Font = UiTheme.Font(11.2f * s, FontStyle.Regular);
            _displayBox.Bounds = S(70, 63, 214, 23);
            _displayBox.Font = UiTheme.Font(11.2f * s, FontStyle.Regular);
            _processPlaceholder.Bounds = _processBox.Bounds;
            _processPlaceholder.Font = _processBox.Font;
            _displayPlaceholder.Bounds = _displayBox.Bounds;
            _displayPlaceholder.Font = _displayBox.Font;
            _editLevelSlider.Bounds = S(64, 91, 220, 48);
            _pickProcessButton.Bounds = S(240, 34, 44, 24);
            _pickProcessButton.Font = UiTheme.Font(10.2f * s, FontStyle.Regular);
            _manualInputButton.Bounds = S(206, 4, 82, 26);
            _manualInputButton.Font = UiTheme.Font(11.2f * s, FontStyle.Bold);
            _processSearchBox.Bounds = S(14, 37, 272, 22);
            _processSearchBox.Font = UiTheme.Font(11.2f * s, FontStyle.Regular);
            _processSearchPlaceholder.Bounds = _processSearchBox.Bounds;
            _processSearchPlaceholder.Font = _processSearchBox.Font;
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
            else PaintAddEditView(g, s);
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

        private static int[] MeasureBottomParts(string[] parts, Font font, int height)
        {
            int[] w = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                w[i] = TextRenderer.MeasureText(parts[i], font, new Size(4000, height), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            return w;
        }

        private static int SumInts(int[] values)
        {
            int sum = 0;
            for (int i = 0; i < values.Length; i++) sum += values[i];
            return sum;
        }

        private void PaintControl(Graphics g, float s)
        {
            Color ink = _state.Dimmed ? UiCompactDraw.Blend(_palette.Text, _palette.Background, 120) : _palette.Text;
            Color muted = _state.Dimmed ? UiCompactDraw.Blend(_palette.Muted, _palette.Background, 135) : _palette.Muted;
            DrawBrandRing(g, new RectangleF(14f * s, 12f * s, 16f * s, 16f * s), ink, Math.Max(1.2f, 1.6f * s));
            DrawText(g, "净控开源版", UiTheme.Font(11f * s, FontStyle.Bold), S(34, 8, 82, 24), ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            Color dot = _state.Online ? _palette.StatusDot : muted;
            if (_state.Dimmed && _state.Online) dot = UiCompactDraw.Blend(dot, _palette.Background, 135);
            using (SolidBrush dotBrush = new SolidBrush(dot))
                g.FillEllipse(dotBrush, 98.5f * s, 16f * s, 6f * s, 6f * s);

            string temp = string.IsNullOrEmpty(_state.TempValue) ? "--" : _state.TempValue;
            Font big = temp == "--" ? UiTheme.NumLight(30f * s, FontStyle.Regular) : UiTheme.NumLight(42f * s, FontStyle.Regular);
            using (SolidBrush brush = new SolidBrush(ink))
            using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags |= StringFormatFlags.NoClip | StringFormatFlags.NoWrap;
                g.DrawString(temp, big, brush, new RectangleF(0f, 26f * s, 300f * s, 50f * s), format);
            }
            DrawText(g, string.IsNullOrEmpty(_state.TempLabel) ? "CPU 温度" : _state.TempLabel,
                UiTheme.Font(11.5f * s, FontStyle.Regular), S(0, 68, 300, 16), muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            string bottomText = string.IsNullOrEmpty(_state.BottomLine) ? "PM2.5 -- · -- · -- · 滤芯 --" : _state.BottomLine;
            Rectangle bottomRect = S(14, 146, 272, 18);
            const TextFormatFlags bottomFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            Font bottomFont = UiTheme.Font(11.5f * s, FontStyle.Regular);
            string[] bottomParts = bottomText.Split(new string[] { " · " }, StringSplitOptions.None);
            int[] partWidths = bottomParts.Length == 4 ? MeasureBottomParts(bottomParts, bottomFont, bottomRect.Height) : null;
            bool spread = partWidths != null && SumInts(partWidths) + 3 * 4 <= bottomRect.Width;
            if (bottomParts.Length == 4 && !spread)
            {
                // 放不下（超长数值）时降一档字号再试
                bottomFont = UiTheme.Font(10.4f * s, FontStyle.Regular);
                partWidths = MeasureBottomParts(bottomParts, bottomFont, bottomRect.Height);
                spread = SumInts(partWidths) + 3 * 4 <= bottomRect.Width;
            }
            if (spread)
            {
                float gap = (bottomRect.Width - SumInts(partWidths)) / 3f;
                float x = bottomRect.Left;
                for (int i = 0; i < bottomParts.Length; i++)
                {
                    DrawText(g, bottomParts[i], bottomFont, new Rectangle((int)Math.Round(x), bottomRect.Top, partWidths[i] + 2, bottomRect.Height), muted, bottomFlags);
                    x += partWidths[i] + gap;
                }
            }
            else
            {
                if (TextRenderer.MeasureText(bottomText, bottomFont, new Size(4000, bottomRect.Height), bottomFlags | TextFormatFlags.NoPadding).Width > bottomRect.Width)
                    bottomFont = UiTheme.Font(10.4f * s, FontStyle.Regular);
                DrawText(g, bottomText, bottomFont, bottomRect, muted, bottomFlags | TextFormatFlags.EndEllipsis);
            }
        }

        private void PaintGameList(Graphics g, float s)
        {
            Color ink = _palette.Text;
            Color muted = _palette.Muted;
            using (Pen divider = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawLine(divider, 14f * s, 34f * s, Width - 14f * s, 34f * s);
            using (Pen footer = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawLine(footer, 14f * s, 134f * s, Width - 14f * s, 134f * s);

            if (_gameRules.Count == 0)
            {
                DrawText(g, "还没有游戏规则", UiTheme.Font(12.5f * s, FontStyle.Bold), S(14, 62, 272, 22), muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                DrawText(g, "点击右上角 + 添加", UiTheme.Font(10.2f * s, FontStyle.Regular), S(14, 86, 272, 18), muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                int visibleCount = Math.Min(3, Math.Max(0, _gameRules.Count - _gameScroll));
                Font nameFont = UiTheme.Font(11.5f * s, FontStyle.Bold);
                Font detailFont = UiTheme.Font(10.5f * s, FontStyle.Regular);
                Font statusFont = UiTheme.Font(9.5f * s, FontStyle.Regular);
                float rowHeight = 32f * s;
                for (int i = 0; i < visibleCount; i++)
                {
                    int index = _gameScroll + i;
                    GameRule rule = _gameRules[index];
                    float rowTop = RowTopForVisible(i, s);
                    bool running = rule.Enabled && IsRunning(rule.ProcessName);
                    bool enabled = rule.Enabled;
                    bool hovered = _hoverRow == index;
                    Color rowInk = enabled ? ink : UiCompactDraw.Blend(ink, _palette.Background, 105);
                    Color rowMuted = enabled ? muted : UiCompactDraw.Blend(muted, _palette.Background, 115);
                    if (hovered || (index == _selectedGameIndex && ContainsFocus))
                    {
                        using (SolidBrush highlight = new SolidBrush(UiCompactDraw.Blend(ink, _palette.Background, hovered ? 10 : 6)))
                            g.FillRectangle(highlight, 10f * s, rowTop + 1f * s, Width - 20f * s, rowHeight - 2f * s);
                    }

                    if (_removeConfirmIndex == index)
                    {
                        RectangleF confirm = ConfirmRectForRow(rowTop, s);
                        RectangleF cancel = CancelRectForRow(rowTop, s);
                        DrawText(g, "确认", statusFont, ToIntRect(confirm), ink,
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
                            enabled ? ink : rowMuted,
                            enabled ? muted : UiCompactDraw.Blend(muted, _palette.Background, 120), s);
                        if (hovered) DrawRemoveGlyph(g, RemoveRectForRow(rowTop, s), ink, s);
                    }

                    float statusWidth = running ? 50f * s : 0f;
                    RectangleF nameRect = new RectangleF(16f * s, rowTop + 4f * s,
                        Math.Max(20f * s, 170f * s - statusWidth), 24f * s);
                    DrawText(g, rule.EffectiveDisplayName, nameFont, ToIntRect(nameRect), rowInk,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    if (running)
                    {
                        int measured = TextRenderer.MeasureText(g, rule.EffectiveDisplayName, nameFont,
                            new Size((int)Math.Round(nameRect.Width), (int)Math.Round(nameRect.Height)),
                            TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis).Width;
                        float sx = nameRect.Left + Math.Min(nameRect.Width, measured) + 5f * s;
                        using (SolidBrush dot = new SolidBrush(_palette.StatusDot))
                            g.FillEllipse(dot, sx, rowTop + 14f * s, 5f * s, 5f * s);
                        DrawText(g, "运行中", statusFont, new Rectangle((int)Math.Round(sx + 8f * s), (int)Math.Round(rowTop + 4f * s),
                            (int)Math.Round(42f * s), (int)Math.Round(23f * s)), muted,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    }

                    using (Pen divider = new Pen(_palette.Line, Math.Max(1f, s)))
                        g.DrawLine(divider, 16f * s, rowTop + rowHeight, Width - 16f * s, rowTop + rowHeight);
                }
            }

            string footerText = string.IsNullOrEmpty(_gameListError) ? "运行时不抢焦点" : _gameListError;
            DrawText(g, footerText, UiTheme.Font(10.5f * s, FontStyle.Regular), S(16, 139, 226, 21),
                string.IsNullOrEmpty(_gameListError) ? muted : _palette.Error,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void PaintPickProcess(Graphics g, float s)
        {
            using (Pen divider = new Pen(_palette.Line, Math.Max(1f, s)))
            {
                g.DrawLine(divider, 14f * s, 62f * s, Width - 14f * s, 62f * s);
                g.DrawLine(divider, 14f * s, 136f * s, Width - 14f * s, 136f * s);
            }
            if (_processView.Count == 0)
            {
                DrawText(g, "没有可选的进程", UiTheme.Font(12.5f * s, FontStyle.Bold), S(14, 74, 272, 22), _palette.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                DrawText(g, "可点右上角「手动输入」", UiTheme.Font(10.2f * s, FontStyle.Regular), S(14, 96, 272, 18), _palette.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                int visibleCount = Math.Min(3, Math.Max(0, _processView.Count - _processScroll));
                Font nameFont = UiTheme.Font(11.5f * s, FontStyle.Bold);
                Font memFont = UiTheme.Font(10.2f * s, FontStyle.Regular);
                float rowHeight = 23f * s;
                for (int i = 0; i < visibleCount; i++)
                {
                    int index = _processScroll + i;
                    UiProcessEntry entry = _processView[index];
                    float rowTop = 66f * s + i * rowHeight;
                    bool selected = index == _processSelected;
                    if (selected)
                    {
                        using (SolidBrush highlight = new SolidBrush(UiCompactDraw.Blend(_palette.Text, _palette.Background, 14)))
                            g.FillRectangle(highlight, 10f * s, rowTop + 1f * s, Width - 20f * s, rowHeight - 2f * s);
                    }
                    Rectangle nameRect = new Rectangle((int)Math.Round(16f * s), (int)Math.Round(rowTop),
                        (int)Math.Round(200f * s), (int)Math.Round(rowHeight));
                    DrawText(g, entry.ExeName, nameFont, nameRect, selected ? _palette.Text : UiCompactDraw.Blend(_palette.Text, _palette.Background, 225),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    Rectangle memRect = new Rectangle((int)Math.Round(Width - 14f * s - 90f * s), (int)Math.Round(rowTop),
                        (int)Math.Round(90f * s), (int)Math.Round(rowHeight));
                    DrawText(g, UiProcessPicker.FormatMemory(entry.WorkingSet64), memFont, memRect, _palette.Muted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
            }
            string footer = _processSearchBox.TextLength > 0
                ? "找到 " + _processView.Count + " / " + _processEntries.Count + " 个进程"
                : "共 " + _processEntries.Count + " 个进程";
            DrawText(g, footer, UiTheme.Font(10.5f * s, FontStyle.Regular), S(16, 139, 256, 21), _palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private int ProcessRowAt(Point point)
        {
            float s = UiScale();
            float top = 66f * s;
            if (point.Y < top) return -1;
            int visible = (int)((point.Y - top) / (23f * s));
            if (visible < 0 || visible >= 3) return -1;
            int index = _processScroll + visible;
            if (index < 0 || index >= _processView.Count) return -1;
            return index;
        }

        private void EnsureProcessSelectedVisible()
        {
            if (_processSelected < 0) return;
            if (_processSelected < _processScroll) _processScroll = _processSelected;
            else if (_processSelected >= _processScroll + 3) _processScroll = _processSelected - 2;
            int maxScroll = Math.Max(0, _processView.Count - 3);
            if (_processScroll > maxScroll) _processScroll = maxScroll;
            if (_processScroll < 0) _processScroll = 0;
        }

        private void PaintAddEditView(Graphics g, float s)
        {
            Color muted = _palette.Muted;
            using (Pen divider = new Pen(_palette.Line, Math.Max(1f, s)))
                g.DrawLine(divider, 14f * s, 34f * s, Width - 14f * s, 34f * s);
            Font labelFont = UiTheme.Font(11.5f * s, FontStyle.Regular);
            DrawText(g, "进程名", labelFont, S(16, 37, 50, 20), muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            DrawText(g, "显示名称", labelFont, S(16, 65, 50, 20), muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            DrawText(g, "联动档位", labelFont, S(16, 99, 50, 20), muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            Color processLine = _processBox.ReadOnly ? _palette.Line : (_processBox.Focused ? _palette.Text : _palette.Line);
            Color displayLine = _displayBox.Focused ? _palette.Text : _palette.Line;
            using (Pen p1 = new Pen(processLine, Math.Max(1f, (_processBox.Focused && !_processBox.ReadOnly ? 1.5f : 1f) * s)))
                g.DrawLine(p1, 70f * s, 59f * s, Width - 16f * s, 59f * s);
            using (Pen p2 = new Pen(displayLine, Math.Max(1f, (_displayBox.Focused ? 1.5f : 1f) * s)))
                g.DrawLine(p2, 70f * s, 87f * s, Width - 16f * s, 87f * s);

            if (!string.IsNullOrEmpty(_formError))
                DrawText(g, _formError, UiTheme.Font(9.5f * s, FontStyle.Regular), S(70, 141, 214, 16), _palette.Error,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private float RowTopForVisible(int visible, float s)
        {
            return 36f * s + visible * 32f * s;
        }

        private RectangleF SwitchRectForRow(float rowTop, float s)
        {
            return new RectangleF(258f * s, rowTop + 7f * s, 28f * s, 18f * s);
        }

        private RectangleF LevelRectForRow(float rowTop, float s)
        {
            return new RectangleF(212f * s, rowTop + 4f * s, 42f * s, 24f * s);
        }

        private RectangleF RemoveRectForRow(float rowTop, float s)
        {
            return new RectangleF(188f * s, rowTop + 4f * s, 24f * s, 24f * s);
        }

        private RectangleF ConfirmRectForRow(float rowTop, float s)
        {
            return new RectangleF(210f * s, rowTop + 4f * s, 40f * s, 24f * s);
        }

        private RectangleF CancelRectForRow(float rowTop, float s)
        {
            return new RectangleF(252f * s, rowTop + 4f * s, 34f * s, 24f * s);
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
            float top = 36f * s;
            if (point.Y < top) return -1;
            int visible = (int)((point.Y - top) / (32f * s));
            if (visible < 0 || visible >= 3) return -1;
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
            else if (_selectedGameIndex >= _gameScroll + 3) _gameScroll = _selectedGameIndex - 2;
            int maxScroll = Math.Max(0, _gameRules.Count - 3);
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
                if (confirmIndex >= _gameScroll && confirmIndex < _gameScroll + 3)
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
                        int step = keyData == Keys.PageUp ? -3 : 3;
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
                if (_processView.Count > 3)
                {
                    int maxScroll = _processView.Count - 3;
                    int next = _processScroll + (e.Delta > 0 ? -1 : 1);
                    if (next < 0) next = 0;
                    if (next > maxScroll) next = maxScroll;
                    if (next != _processScroll)
                    {
                        _processScroll = next;
                        if (_processSelected < _processScroll) _processSelected = _processScroll;
                        else if (_processSelected >= _processScroll + 3) _processSelected = _processScroll + 2;
                        Invalidate();
                    }
                }
                return;
            }
            if (_view == UiCompactView.GameList)
            {
                if (_gameRules.Count > 3)
                {
                    int maxScroll = Math.Max(0, _gameRules.Count - 3);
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
                Dismiss();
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
            if (!_disposed && Visible) Dismiss();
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
                    context.Post(delegate { if (!_disposed) { try { RefreshTheme(); } catch { } } }, null);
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
            try { return Math.Max(1f, DeviceDpi / 96f); }
            catch { return 1f; }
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
                        if (visible < 0 || visible >= 3 || !_owner.IsHandleCreated) return Rectangle.Empty;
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
                        if (visible < 0 || visible >= 3 || !_owner.IsHandleCreated) return Rectangle.Empty;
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
            UninstallMouseHook();
            if (disposing)
            {
                if (_themeHandler != null)
                {
                    try { SystemEvents.UserPreferenceChanged -= _themeHandler; } catch { }
                    _themeHandler = null;
                }
                if (_tips != null) { try { _tips.Dispose(); } catch { } }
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
        private readonly CompactTextButton _autostartButton;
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
        public CompactTextButton AutostartButton { get { return _autostartButton; } }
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
            ClientSize = new Size(176, 177);
            _gamesButton = CreateButton(UiViewRules.TrayMenuItems[0], 0);
            _detailsButton = CreateButton(UiViewRules.TrayMenuItems[1], 1);
            _settingsButton = CreateButton(UiViewRules.TrayMenuItems[2], 2);
            _autostartButton = CreateButton(UiViewRules.TrayMenuItems[3], 3);
            _exitButton = CreateButton(UiViewRules.TrayMenuItems[4], 4);
            _exitButton.Danger = true;
            Controls.Add(_gamesButton);
            Controls.Add(_detailsButton);
            Controls.Add(_settingsButton);
            Controls.Add(_autostartButton);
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

        public void SetAutostart(bool installed)
        {
            _autostartButton.Text = installed ? "开机自启 · 开" : "开机自启 · 关";
        }

        public void ShowNearCursor(bool noActivate)
        {
            _showWithoutActivation = noActivate;
            UiCompactPalette current = UiCompactPalette.Current();
            ApplyPalette(current);
            IntPtr handle = Handle;
            Size desired = new Size(S(176), S(177));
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
            _autostartButton.SetPalette(palette);
            _exitButton.SetPalette(palette);
        }

        internal void LayoutControls()
        {
            _gamesButton.Bounds = S(4, 5, 168, 32);
            _detailsButton.Bounds = S(4, 38, 168, 32);
            _settingsButton.Bounds = S(4, 71, 168, 32);
            _autostartButton.Bounds = S(4, 104, 168, 32);
            _exitButton.Bounds = S(4, 137, 168, 32);
            Font font = UiTheme.Font(11.5f * UiScale(), FontStyle.Regular);
            _gamesButton.Font = font;
            _detailsButton.Font = font;
            _settingsButton.Font = font;
            _autostartButton.Font = font;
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
            try { return Math.Max(1f, DeviceDpi / 96f); }
            catch { return 1f; }
        }

        private int S(int value) { return (int)Math.Round(value * UiScale()); }
        private Rectangle S(int x, int y, int w, int h) { return new Rectangle(S(x), S(y), S(w), S(h)); }

        protected override void Dispose(bool disposing)
        {
            UninstallMouseHook();
            base.Dispose(disposing);
        }
    }
}