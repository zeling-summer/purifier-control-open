using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using MiPurifierNext.Ui;

namespace MiPurifierNext
{
    internal sealed class TempCurveChart : Control
    {
        private readonly UiCompactPalette _palette;
        private readonly TempCurvePoint[] _points = new TempCurvePoint[TempCurve.PointCount];
        private int _selected;
        private bool _dragging;

        internal event EventHandler Changed;

        internal TempCurveChart(UiCompactPalette palette)
        {
            _palette = palette ?? UiCompactPalette.Current();
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = _palette.Background;
            AccessibleRole = AccessibleRole.Slider;
            AccessibleName = "自定义温控曲线图";
            UpdateAccessibility();
        }

        internal TempCurvePoint[] Points
        {
            get
            {
                TempCurvePoint[] copy = new TempCurvePoint[_points.Length];
                for (int i = 0; i < _points.Length; i++) copy[i] = _points[i].Clone();
                return copy;
            }
        }

        internal int SelectedIndex { get { return _selected; } }

        internal void SetPoints(IList<TempCurvePoint> points)
        {
            TempCurvePoint[] normalized = TempCurve.PadToPoints(points);
            for (int i = 0; i < _points.Length; i++) _points[i] = normalized[i].Clone();
            _selected = Math.Max(0, Math.Min(_points.Length - 1, _selected));
            UpdateAccessibility();
            Invalidate();
        }

        private void UpdateAccessibility()
        {
            TempCurvePoint p = _points[_selected];
            if (p == null) return;
            AccessibleDescription = "第 " + (_selected + 1) + " 点：" + ((int)Math.Round(p.TempC)).ToString(CultureInfo.InvariantCulture) +
                "°C → " + p.Level.ToString(CultureInfo.InvariantCulture) + " 档。左右键调档位，上下键调温度，PageUp/PageDown 切换选中点。" +
                "横轴为档位 0 到 17，纵轴为 CPU 温度 20 到 100 摄氏度。";
        }

        internal void MovePoint(int index, int level, int tempC)
        {
            if (index < 0 || index >= _points.Length) return;
            int lowLevel = TempCurve.MinLevel;
            int highLevel = TempCurve.MaxLevel;
            int lowTemp = (int)Math.Ceiling(TempCurve.MinTempC);
            int highTemp = (int)Math.Floor(TempCurve.MaxTempC);
            if (index > 0)
            {
                lowLevel = Math.Max(lowLevel, (int)_points[index - 1].Level + 1);
                lowTemp = Math.Max(lowTemp, (int)Math.Ceiling(_points[index - 1].TempC) + 1);
            }
            if (index < _points.Length - 1)
            {
                highLevel = Math.Min(highLevel, (int)_points[index + 1].Level - 1);
                highTemp = Math.Min(highTemp, (int)Math.Floor(_points[index + 1].TempC) - 1);
            }
            int newLevel = Math.Max(lowLevel, Math.Min(highLevel, level));
            int newTemp = Math.Max(lowTemp, Math.Min(highTemp, tempC));
            if (newLevel < lowLevel) newLevel = lowLevel; // 相邻点已占满区间时至少保持可绘制顺序
            if ((int)_points[index].Level == newLevel && (int)Math.Round(_points[index].TempC) == newTemp) return;
            _points[index].Level = newLevel;
            _points[index].TempC = newTemp;
            UpdateAccessibility();
            Invalidate();
            EventHandler handler = Changed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private Rectangle PlotRect()
        {
            int left = 32;
            int top = 8;
            return new Rectangle(left, top, Math.Max(40, Width - left - 8), Math.Max(40, Height - top - 20));
        }

        private float LevelToX(int level)
        {
            Rectangle r = PlotRect();
            double f = (level - TempCurve.MinLevel) / (double)(TempCurve.MaxLevel - TempCurve.MinLevel);
            return r.Left + (float)(f * r.Width);
        }

        private float TempToY(double tempC)
        {
            Rectangle r = PlotRect();
            double t = Math.Max(TempCurve.MinTempC, Math.Min(TempCurve.MaxTempC, tempC));
            double f = (t - TempCurve.MinTempC) / (TempCurve.MaxTempC - TempCurve.MinTempC);
            return r.Bottom - (float)(f * r.Height);
        }

        private int XToLevel(int x)
        {
            Rectangle r = PlotRect();
            double f = (x - r.Left) / (double)Math.Max(1, r.Width);
            return TempCurve.MinLevel + (int)Math.Round(f * (TempCurve.MaxLevel - TempCurve.MinLevel));
        }

        private int YToTemp(int y)
        {
            Rectangle r = PlotRect();
            double f = (r.Bottom - y) / (double)Math.Max(1, r.Height);
            return (int)Math.Round(TempCurve.MinTempC + f * (TempCurve.MaxTempC - TempCurve.MinTempC));
        }

        private int HitTest(Point p)
        {
            int best = -1;
            float bestDist = 12f * Math.Max(1f, DeviceDpi / 96f);
            for (int i = 0; i < _points.Length; i++)
            {
                float dx = LevelToX(_points[i].Level) - p.X;
                float dy = TempToY(_points[i].TempC) - p.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist <= bestDist) { bestDist = dist; best = i; }
            }
            return best;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int hit = HitTest(e.Location);
            if (hit < 0) return;
            _selected = hit;
            UpdateAccessibility();
            _dragging = true;
            Capture = true;
            Focus();
            Invalidate();
            EventHandler handler = Changed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) MovePoint(_selected, XToLevel(e.X), YToTemp(e.Y));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_dragging) return;
            _dragging = false;
            Capture = false;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down ||
                key == Keys.PageUp || key == Keys.PageDown) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown)
            {
                int next = _selected + (e.KeyCode == Keys.PageDown ? 1 : -1);
                if (next < 0) next = 0;
                if (next > _points.Length - 1) next = _points.Length - 1;
                e.Handled = true;
                if (next != _selected)
                {
                    _selected = next;
                    UpdateAccessibility();
                    Invalidate();
                    EventHandler moved = Changed;
                    if (moved != null) moved(this, EventArgs.Empty);
                }
                return;
            }
            TempCurvePoint p = _points[_selected];
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                MovePoint(_selected, (int)p.Level + (e.KeyCode == Keys.Right ? 1 : -1), (int)Math.Round(p.TempC));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                MovePoint(_selected, (int)p.Level, (int)Math.Round(p.TempC) + (e.KeyCode == Keys.Up ? 1 : -1));
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Math.Max(1f, DeviceDpi / 96f);
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (GraphicsPath panel = UiDraw.RoundRect(new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s), 8f * s))
            using (SolidBrush panelBrush = new SolidBrush(_palette.BackgroundSub))
                g.FillPath(panelBrush, panel);
            Rectangle plot = PlotRect();
            Font tickFont = UiTheme.Font(7.8f * s, FontStyle.Regular);

            using (Pen grid = new Pen(_palette.Line, 1f))
            {
                for (int t = (int)TempCurve.MinTempC; t <= (int)TempCurve.MaxTempC; t += 20)
                {
                    float y = TempToY(t);
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    TextRenderer.DrawText(g, t.ToString(CultureInfo.InvariantCulture), tickFont,
                        new Rectangle(0, (int)Math.Round(y) - 7, plot.Left - 4, 14), _palette.Muted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                int[] xTicks = new int[] { 0, 4, 8, 12, 17 };
                for (int i = 0; i < xTicks.Length; i++)
                {
                    float x = LevelToX(xTicks[i]);
                    g.DrawLine(grid, x, plot.Top, x, plot.Bottom);
                    TextRenderer.DrawText(g, xTicks[i].ToString(CultureInfo.InvariantCulture), tickFont,
                        new Rectangle((int)Math.Round(x) - 16, plot.Bottom + 2, 32, 14), _palette.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
            using (Pen axis = new Pen(_palette.LineStrong, Math.Max(1f, 1.1f * s)))
            {
                g.DrawLine(axis, plot.Left, plot.Top, plot.Left, plot.Bottom);
                g.DrawLine(axis, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            }
            TextRenderer.DrawText(g, "°C", tickFont, new Rectangle(0, 1, plot.Left - 4, 14), _palette.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "档位", tickFont, new Rectangle(plot.Right - 40, plot.Bottom - 16, 38, 14), _palette.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // 所选点的辅助虚线
            if (_selected >= 0 && _selected < _points.Length)
            {
                float sx = LevelToX(_points[_selected].Level);
                float sy = TempToY(_points[_selected].TempC);
                using (Pen guide = new Pen(UiCompactDraw.Blend(_palette.Accent, _palette.BackgroundSub, 150), Math.Max(1f, s)))
                {
                    guide.DashStyle = DashStyle.Dot;
                    g.DrawLine(guide, plot.Left, sy, sx, sy);
                    g.DrawLine(guide, sx, plot.Bottom, sx, sy);
                }
            }

            using (Pen curve = new Pen(_palette.Accent, Math.Max(1.5f, 2f * s)))
            {
                for (int i = 1; i < _points.Length; i++)
                    g.DrawLine(curve, LevelToX(_points[i - 1].Level), TempToY(_points[i - 1].TempC),
                        LevelToX(_points[i].Level), TempToY(_points[i].TempC));
            }
            for (int i = 0; i < _points.Length; i++)
            {
                float px = LevelToX(_points[i].Level);
                float py = TempToY(_points[i].TempC);
                float radius = (i == _selected ? 6.5f : 5f) * s;
                using (SolidBrush fill = new SolidBrush(i == _selected ? _palette.Accent : _palette.Card))
                using (Pen ring = new Pen(_palette.Accent, Math.Max(1.4f, 1.6f * s)))
                {
                    g.FillEllipse(fill, px - radius, py - radius, radius * 2, radius * 2);
                    g.DrawEllipse(ring, px - radius, py - radius, radius * 2, radius * 2);
                }
            }
            if (Focused)
            {
                using (Pen focus = new Pen(UiCompactDraw.Blend(_palette.Accent, _palette.BackgroundSub, 120), Math.Max(1f, s)))
                {
                    focus.DashStyle = DashStyle.Dot;
                    g.DrawRectangle(focus, 1, 1, Width - 3, Height - 3);
                }
            }
        }
    }

    public sealed class CustomCurveForm : Form
    {
        private readonly UiCompactPalette _palette;
        internal TempCurveChart Chart { get; private set; }
        internal Label ReadoutLabel { get; private set; }
        internal Label ErrorLabel { get; private set; }
        internal Button OkButton { get; private set; }
        internal Button DismissButton { get; private set; }
        public TempCurvePoint[] Points { get; private set; }

        public CustomCurveForm(IList<TempCurvePoint> points)
            : this(points, UiCompactPalette.Current())
        {
        }

        internal CustomCurveForm(IList<TempCurvePoint> points, UiCompactPalette palette)
        {
            _palette = palette ?? UiCompactPalette.Current();
            BuildUi(TempCurve.PadToPoints(points));
        }

        private void BuildUi(TempCurvePoint[] initial)
        {
            Text = Program.ProductName + " · 自定义温控曲线";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = true;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(300, 300);
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(11f, FontStyle.Regular);

            Controls.Add(NewLabel("拖动圆点调整曲线：横轴是档位（0–17），纵轴是 CPU 温度（°C）。",
                16, 4, 268, 34, UiTheme.Font(9.5f, FontStyle.Regular), _palette.Muted, ContentAlignment.TopLeft));

            Chart = new TempCurveChart(_palette);
            Chart.Left = 16; Chart.Top = 42; Chart.Width = 268; Chart.Height = 158;
            Chart.SetPoints(initial);
            Chart.Changed += delegate { UpdateReadout(); };
            Controls.Add(Chart);

            ReadoutLabel = NewLabel("", 16, 204, 268, 20, UiTheme.Font(9.8f, FontStyle.Bold), _palette.AccentText, ContentAlignment.MiddleCenter);
            ReadoutLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(ReadoutLabel);

            ErrorLabel = NewLabel("", 16, 226, 268, 16, UiTheme.Font(9.2f, FontStyle.Regular), _palette.Error, ContentAlignment.MiddleLeft);
            ErrorLabel.Visible = false;
            Controls.Add(ErrorLabel);

            DismissButton = NewButton("取消", 156, 250, 58, 26, false);
            DismissButton.AccessibleName = "取消自定义曲线";
            DismissButton.DialogResult = DialogResult.Cancel;
            Controls.Add(DismissButton);

            OkButton = NewButton("确定", 220, 250, 62, 26, true);
            OkButton.AccessibleName = "确定自定义曲线";
            OkButton.Click += delegate { Confirm(); };
            Controls.Add(OkButton);

            AcceptButton = OkButton;
            CancelButton = DismissButton;
            UpdateReadout();
        }

        private void UpdateReadout()
        {
            if (Chart == null || ReadoutLabel == null) return;
            TempCurvePoint[] points = Chart.Points;
            int index = Chart.SelectedIndex;
            if (index < 0 || index >= points.Length) { ReadoutLabel.Text = ""; return; }
            TempCurvePoint p = points[index];
            ReadoutLabel.Text = "第 " + (index + 1) + " 点：" + ((int)Math.Round(p.TempC)).ToString(CultureInfo.InvariantCulture) +
                "°C → " + p.Level.ToString(CultureInfo.InvariantCulture) + " 档";
            if (ErrorLabel != null) ErrorLabel.Visible = false;
        }

        internal bool Confirm()
        {
            TempCurvePoint[] points = Chart.Points;
            string error;
            if (!TempCurve.Validate(points, out error))
            {
                ErrorLabel.Text = error ?? "曲线设置无效。";
                ErrorLabel.Visible = true;
                return false;
            }
            Points = points;
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }

        private Label NewLabel(string text, int left, int top, int width, int height, Font font, Color color, ContentAlignment align)
        {
            Label label = new Label();
            label.Text = text;
            label.Left = left; label.Top = top; label.Width = width; label.Height = height;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoSize = false;
            label.UseMnemonic = false;
            label.TextAlign = align;
            return label;
        }

        private Button NewButton(string text, int left, int top, int width, int height, bool primary)
        {
            UiPillButton button = new UiPillButton();
            button.Kind = primary ? UiButtonKind.Primary : UiButtonKind.Secondary;
            button.Text = text;
            button.TextSize = 10.6f;
            button.Left = left; button.Top = top; button.Width = width; button.Height = height;
            button.BackColor = _palette.Background;
            button.ForeColor = _palette.Text;
            return button;
        }
    }
}