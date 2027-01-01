using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MiPurifierNext.Ui
{
    public static class UiTrayIconRenderer
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        private static readonly Color LightForeground = Color.FromArgb(0xFF, 0x1A, 0x1A, 0x1A);
        private static readonly Color DarkForeground = Color.FromArgb(0xFF, 0xF5, 0xF5, 0xF5);

        private static int _lightTaskbarCache = -1;

        public static void InvalidateThemeCache()
        {
            _lightTaskbarCache = -1;
        }

        public static bool IsLightTaskbar()
        {
            int cached = _lightTaskbarCache;
            if (cached >= 0) return cached == 1;
            bool light = IsLightTaskbarCore();
            _lightTaskbarCache = light ? 1 : 0;
            return light;
        }

        private static bool IsLightTaskbarCore()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key == null) return true;
                    object value = key.GetValue("SystemUsesLightTheme");
                    if (value == null) return true;
                    return Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0;
                }
            }
            catch { return true; }
        }

        public static Color Foreground(bool lightTaskbar)
        {
            return lightTaskbar ? LightForeground : DarkForeground;
        }

        // 掉线/切换中/等待时温度图标用的灰色前景。
        public static Color DimForeground(bool lightTaskbar)
        {
            return lightTaskbar ? Color.FromArgb(0xFF, 0xA0, 0xA0, 0xA0) : Color.FromArgb(0xFF, 0x6E, 0x6E, 0x6E);
        }

        public static int RecommendedSize()
        {
            try
            {
                int size = SystemInformation.SmallIconSize.Width;
                if (size < 16) return 16;
                if (size > 32) return 32;
                return size;
            }
            catch { return 16; }
        }

        public static string CacheKey(int temperature, UiPurifierMode mode, bool lightTaskbar, int size)
        {
            return temperature.ToString(CultureInfo.InvariantCulture) + "|" +
                   ((int)mode).ToString(CultureInfo.InvariantCulture) + "|" +
                   (lightTaskbar ? "light" : "dark") + "|" +
                   size.ToString(CultureInfo.InvariantCulture);
        }

        public static Icon Create(int temperature, UiPurifierMode mode, bool lightTaskbar, int size, bool dimmed = false)
        {
            Bitmap bmp = RenderDisplayBitmap(temperature, mode, lightTaskbar, size, dimmed);
            try
            {
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temporary = Icon.FromHandle(hIcon))
                        return (Icon)temporary.Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
            finally
            {
                bmp.Dispose();
            }
        }

        public static Bitmap RenderDisplayBitmap(int temperature, UiPurifierMode mode, bool lightTaskbar, int size, bool dimmed = false)
        {
            if (size < 16) size = 16;
            const int Oversample = 4;
            using (Bitmap design = RenderBitmap(temperature, mode, lightTaskbar, size * Oversample, dimmed))
            {
                Bitmap scaled = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                try
                {
                    using (Graphics g = Graphics.FromImage(scaled))
                    using (ImageAttributes attributes = new ImageAttributes())
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        attributes.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(design, new Rectangle(0, 0, size, size), 0, 0, design.Width, design.Height, GraphicsUnit.Pixel, attributes);
                    }
                    return scaled;
                }
                catch
                {
                    scaled.Dispose();
                    throw;
                }
            }
        }

        // 设计稿以 16 为单位坐标，按 size/16 缩放：数字留出右侧空间，三态角标右对齐。
        public static Bitmap RenderBitmap(int temperature, UiPurifierMode mode, bool lightTaskbar, int size, bool dimmed = false)
        {
            if (size < 16) size = 16;
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            try
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                    Color foreground = dimmed ? DimForeground(lightTaskbar) : Foreground(lightTaskbar);
                    float k = size / 16f;
                    string text = temperature.ToString(CultureInfo.InvariantCulture);
                    DrawTemperature(g, text, foreground, k);
                    DrawModeBadge(g, mode, foreground, size);
                }
                return bmp;
            }
            catch
            {
                bmp.Dispose();
                throw;
            }
        }

        private static void DrawTemperature(Graphics g, string text, Color color, float k)
        {
            RectangleF box;
            if (text.Length <= 1) box = new RectangleF(0f, 3.7f * k, 6.2f * k, 8.4f * k);
            else if (text.Length == 2) box = new RectangleF(0f, 3.7f * k, 9.2f * k, 8.4f * k);
            else if (text.Length == 3) box = new RectangleF(0f, 4.4f * k, 9.2f * k, 7.6f * k);
            else box = new RectangleF(0f, 5.0f * k, 9.2f * k, 6.8f * k);

            using (GraphicsPath path = CreateTextPath(text))
            {
                if (path == null) return;
                RectangleF bounds = path.GetBounds();
                if (bounds.Width <= 0f || bounds.Height <= 0f) return;
                using (Matrix matrix = new Matrix())
                {
                    matrix.Translate(-bounds.X, -bounds.Y, MatrixOrder.Append);
                    matrix.Scale(box.Width / bounds.Width, box.Height / bounds.Height, MatrixOrder.Append);
                    matrix.Translate(box.X, box.Y, MatrixOrder.Append);
                    path.Transform(matrix);
                }
                using (SolidBrush brush = new SolidBrush(color))
                    g.FillPath(brush, path);
            }
        }

        private static GraphicsPath CreateTextPath(string text)
        {
            GraphicsPath path = new GraphicsPath();
            FontFamily family = null;
            bool disposeFamily = false;
            try
            {
                try { family = new FontFamily("Segoe UI"); disposeFamily = true; }
                catch { family = FontFamily.GenericSansSerif; }
                using (StringFormat format = new StringFormat(StringFormat.GenericTypographic))
                {
                    format.FormatFlags |= StringFormatFlags.NoWrap;
                    path.AddString(text, family, (int)FontStyle.Regular, 100f, new PointF(0f, 0f), format);
                }
                return path;
            }
            catch
            {
                path.Dispose();
                return null;
            }
            finally
            {
                if (disposeFamily && family != null) family.Dispose();
            }
        }

        private static void DrawModeBadge(Graphics g, UiPurifierMode mode, Color color, float h)
        {
            float cx = mode == UiPurifierMode.Sleep ? 0.80f * h : mode == UiPurifierMode.Favorite ? 0.80f * h : mode == UiPurifierMode.Auto ? 0.83f * h : 0.80f * h;
            if (mode == UiPurifierMode.Sleep)
            {
                using (SolidBrush brush = new SolidBrush(color))
                using (GraphicsPath path = CreateBadgeCrescentPath(cx, 0.30f * h, h))
                    g.FillPath(brush, path);
            }
            else if (mode == UiPurifierMode.Favorite)
            {
                PointF[] points = CreateBadgeHeartPoints(cx, 0.30f * h, h);
                using (SolidBrush brush = new SolidBrush(color))
                    g.FillPolygon(brush, points);
            }
            else if (mode == UiPurifierMode.Auto)
            {
                float radius = 0.135f * h;
                float cy = 0.28f * h;
                using (Pen pen = new Pen(color, 0.055f * h))
                {
                    ConfigureRoundPen(pen);
                    g.DrawEllipse(pen, cx - radius, cy - radius, radius * 2f, radius * 2f);
                }
            }
        }

        private static void ConfigureRoundPen(Pen pen)
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
        }

        private static GraphicsPath CreateBadgeCrescentPath(float cx, float cy, float h)
        {
            double radius = 0.18 * h;
            double innerRadius = 0.80 * radius;
            double offset = 0.45 * radius;
            double a = (offset * offset + radius * radius - innerRadius * innerRadius) / (2.0 * offset);
            double halfChord = Math.Sqrt(Math.Max(0.0, radius * radius - a * a));
            double outerAngle = Math.Atan2(halfChord, a) * 180.0 / Math.PI;
            double innerTopAngle = Math.Atan2(-halfChord, a - offset) * 180.0 / Math.PI;
            if (innerTopAngle < 0.0) innerTopAngle += 360.0;
            double innerBottomAngle = Math.Atan2(halfChord, a - offset) * 180.0 / Math.PI;
            double innerSweep = innerBottomAngle - innerTopAngle;
            GraphicsPath path = new GraphicsPath();
            try
            {
                RectangleF outer = new RectangleF((float)(cx - radius), (float)(cy - radius), (float)(radius * 2.0), (float)(radius * 2.0));
                RectangleF inner = new RectangleF((float)(cx + offset - innerRadius), (float)(cy - innerRadius), (float)(innerRadius * 2.0), (float)(innerRadius * 2.0));
                path.AddArc(outer, (float)outerAngle, (float)(360.0 - outerAngle * 2.0));
                path.AddArc(inner, (float)innerTopAngle, (float)innerSweep);
                path.CloseFigure();
                using (Matrix matrix = new Matrix())
                {
                    matrix.RotateAt(-38f, new PointF(cx, cy));
                    path.Transform(matrix);
                }
                return path;
            }
            catch
            {
                path.Dispose();
                throw;
            }
        }

        private static PointF[] CreateBadgeHeartPoints(float cx, float cy, float h)
        {
            const int SampleCount = 96;
            PointF[] raw = new PointF[SampleCount];
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < SampleCount; i++)
            {
                double t = Math.PI * 2.0 * i / SampleCount;
                double sin = Math.Sin(t);
                double x = 16.0 * sin * sin * sin;
                double y = -(13.0 * Math.Cos(t) - 5.0 * Math.Cos(2.0 * t) - 2.0 * Math.Cos(3.0 * t) - Math.Cos(4.0 * t));
                raw[i] = new PointF((float)x, (float)y);
                if (raw[i].X < minX) minX = raw[i].X;
                if (raw[i].X > maxX) maxX = raw[i].X;
                if (raw[i].Y < minY) minY = raw[i].Y;
                if (raw[i].Y > maxY) maxY = raw[i].Y;
            }
            float rawCenterX = (minX + maxX) * 0.5f;
            float rawCenterY = (minY + maxY) * 0.5f;
            float rawSize = Math.Max(maxX - minX, maxY - minY);
            float scale = 0.36f * h / rawSize;
            PointF[] points = new PointF[SampleCount];
            for (int i = 0; i < SampleCount; i++)
                points[i] = new PointF(cx + (raw[i].X - rawCenterX) * scale, cy + (raw[i].Y - rawCenterY) * scale);
            return points;
        }

        private static double NormDeg(double deg)
        {
            deg %= 360.0;
            if (deg < 0) deg += 360.0;
            return deg;
        }

        // 窗口模式按钮用的「胖月牙」：以 17.68 见方为基准（外圆 r=6.6，圆心向右上偏移 (2.8,-2.2)，咬圆 r=5.7），
        // 用外弧 + 内弧围成闭合轮廓 —— 实心填充、空心描边都用这一条路径。
        internal static GraphicsPath CreateCrescentPath(RectangleF r)
        {
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            double k = r.Width / 17.68;
            double r1 = 6.6 * k, ox = 2.8 * k, oy = -2.2 * k, r2 = 5.7 * k;
            double d = Math.Sqrt(ox * ox + oy * oy);
            double a = (d * d + r1 * r1 - r2 * r2) / (2 * d);
            double hh = Math.Sqrt(Math.Max(0.0001, r1 * r1 - a * a));
            double px = ox * a / d, py = oy * a / d;
            double ux = -oy / d, uy = ox / d;
            double i1x = px + hh * ux, i1y = py + hh * uy;
            double i2x = px - hh * ux, i2y = py - hh * uy;
            double a1 = Math.Atan2(i1y, i1x) * 180.0 / Math.PI;
            double a2 = Math.Atan2(i2y, i2x) * 180.0 / Math.PI;

            double sw = NormDeg(a2 - a1);
            double midDeg = a1 + sw / 2.0;
            double mx = r1 * Math.Cos(midDeg * Math.PI / 180.0), my = r1 * Math.Sin(midDeg * Math.PI / 180.0);
            if ((mx - ox) * (mx - ox) + (my - oy) * (my - oy) < r2 * r2)
            {
                double tmp = a1; a1 = a2; a2 = tmp; sw = NormDeg(a2 - a1);
            }
            double endDeg = a1 + sw;
            double sx = r1 * Math.Cos(a1 * Math.PI / 180.0), sy = r1 * Math.Sin(a1 * Math.PI / 180.0);
            double ex = r1 * Math.Cos(endDeg * Math.PI / 180.0), ey = r1 * Math.Sin(endDeg * Math.PI / 180.0);
            double bEndDeg = Math.Atan2(ey - oy, ex - ox) * 180.0 / Math.PI;
            double bStartDeg = Math.Atan2(sy - oy, sx - ox) * 180.0 / Math.PI;
            double swB = NormDeg(bStartDeg - bEndDeg);
            double midB = bEndDeg + swB / 2.0;
            double bmx = ox + r2 * Math.Cos(midB * Math.PI / 180.0), bmy = oy + r2 * Math.Sin(midB * Math.PI / 180.0);
            if (bmx * bmx + bmy * bmy > r1 * r1) swB -= 360.0;

            GraphicsPath path = new GraphicsPath();
            path.AddArc((float)(cx - r1), (float)(cy - r1), (float)(2 * r1), (float)(2 * r1), (float)a1, (float)sw);
            path.AddArc((float)(cx + ox - r2), (float)(cy + oy - r2), (float)(2 * r2), (float)(2 * r2), (float)bEndDeg, (float)swB);
            path.CloseFigure();
            return path;
        }

        internal static GraphicsPath CreateHeartPath(RectangleF r)
        {
            GraphicsPath path = new GraphicsPath();
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            float cx = x + w * 0.5f;
            path.AddBezier(cx, y + h * 0.92f, x + w * 0.05f, y + h * 0.62f, x + w * 0.03f, y + h * 0.22f, x + w * 0.28f, y + h * 0.16f);
            path.AddBezier(x + w * 0.28f, y + h * 0.16f, x + w * 0.43f, y + h * 0.12f, x + w * 0.50f, y + h * 0.27f, cx, y + h * 0.38f);
            path.AddBezier(cx, y + h * 0.38f, x + w * 0.50f, y + h * 0.27f, x + w * 0.57f, y + h * 0.12f, x + w * 0.72f, y + h * 0.16f);
            path.AddBezier(x + w * 0.72f, y + h * 0.16f, x + w * 0.97f, y + h * 0.22f, x + w * 0.95f, y + h * 0.62f, cx, y + h * 0.92f);
            path.CloseFigure();
            return path;
        }
    }
}