using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MiPurifierNext
{
    public sealed class TempCurvePoint
    {
        public double TempC;
        public int Level;

        public TempCurvePoint() { }
        public TempCurvePoint(double tempC, int level) { TempC = tempC; Level = level; }
        public TempCurvePoint Clone() { return new TempCurvePoint(TempC, Level); }
    }

    /// <summary>自定义温控曲线：按 CPU 温度（慢中值）选择 0–17 档。</summary>
    public static class TempCurve
    {
        public const int PointCount = 4;
        public const double MinTempC = 20;
        public const double MaxTempC = 100;
        public const int MinLevel = 0;
        public const int MaxLevel = 17;
        private static readonly double[] DefaultTemps = { 50, 60, 70, 80 };
        private static readonly int[] DefaultLevels = { 1, 2, 4, 8 };

        public static TempCurvePoint[] CreateDefaults()
        {
            TempCurvePoint[] points = new TempCurvePoint[PointCount];
            for (int i = 0; i < PointCount; i++) points[i] = new TempCurvePoint(DefaultTemps[i], DefaultLevels[i]);
            return points;
        }

        public static TempCurvePoint[] Load(AppConfig cfg)
        {
            TempCurvePoint[] fallback = CreateDefaults();
            if (cfg == null) return fallback;
            object raw = cfg.Get("control.customCurve", null);
            object[] array = raw as object[];
            if (array == null || array.Length == 0) return fallback;
            List<TempCurvePoint> list = new List<TempCurvePoint>();
            for (int i = 0; i < array.Length; i++)
            {
                Dictionary<string, object> item = array[i] as Dictionary<string, object>;
                if (item == null) continue;
                object v; double temp; int level;
                if (!item.TryGetValue("temp", out v) || v == null) continue;
                if (!double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out temp)) continue;
                if (double.IsNaN(temp) || double.IsInfinity(temp)) continue;
                if (!item.TryGetValue("level", out v) || v == null) continue;
                double rawLevel;
                if (!double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out rawLevel)) continue;
                if (double.IsNaN(rawLevel) || double.IsInfinity(rawLevel)) continue;
                level = (int)Math.Round(rawLevel);
                if (temp < MinTempC || temp > MaxTempC) continue;
                list.Add(new TempCurvePoint(temp, ClampLevel(level)));
            }
            if (list.Count == 0) return fallback;
            list.Sort(delegate(TempCurvePoint a, TempCurvePoint b) { return a.TempC.CompareTo(b.TempC); });
            return list.ToArray();
        }

        public static void Write(AppConfig cfg, IList<TempCurvePoint> points)
        {
            if (cfg == null) return;
            List<TempCurvePoint> sorted = new List<TempCurvePoint>();
            if (points != null)
            {
                for (int i = 0; i < points.Count; i++)
                    if (points[i] != null) sorted.Add(points[i].Clone());
            }
            sorted.Sort(delegate(TempCurvePoint a, TempCurvePoint b) { return a.TempC.CompareTo(b.TempC); });
            List<object> serialized = new List<object>();
            for (int i = 0; i < sorted.Count; i++)
            {
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["temp"] = sorted[i].TempC;
                item["level"] = ClampLevel(sorted[i].Level);
                serialized.Add(item);
            }
            cfg.Set("control.customCurve", serialized.ToArray());
        }

        public static int Evaluate(IList<TempCurvePoint> points, double tempC)
        {
            if (points == null || points.Count == 0) return 0;
            int level = -1;
            double best = double.NegativeInfinity;
            double lowestTemp = double.PositiveInfinity;
            int lowestLevel = 0;
            for (int i = 0; i < points.Count; i++)
            {
                TempCurvePoint p = points[i];
                if (p == null) continue;
                if (p.TempC < lowestTemp) { lowestTemp = p.TempC; lowestLevel = p.Level; }
                if (tempC + 1e-9 >= p.TempC && p.TempC >= best) { best = p.TempC; level = p.Level; }
            }
            if (level < 0) level = lowestLevel;
            return ClampLevel(level);
        }

        public static int ClampLevel(int level)
        {
            if (level < MinLevel) return MinLevel;
            if (level > MaxLevel) return MaxLevel;
            return level;
        }

        public static TempCurvePoint[] PadToPoints(IList<TempCurvePoint> points)
        {
            TempCurvePoint[] defaults = CreateDefaults();
            TempCurvePoint[] result = new TempCurvePoint[PointCount];
            for (int i = 0; i < PointCount; i++)
            {
                if (points != null && i < points.Count && points[i] != null) result[i] = points[i].Clone();
                else result[i] = defaults[i].Clone();
            }
            return result;
        }

        public static bool Validate(IList<TempCurvePoint> points, out string error)
        {
            if (points == null || points.Count == 0) { error = "至少需要一个温度点。"; return false; }
            double last = double.NegativeInfinity;
            int lastLevel = int.MinValue;
            for (int i = 0; i < points.Count; i++)
            {
                TempCurvePoint p = points[i];
                if (p == null) { error = "温度点无效。"; return false; }
                if (double.IsNaN(p.TempC) || double.IsInfinity(p.TempC)) { error = "温度点无效。"; return false; }
                if (p.TempC < MinTempC || p.TempC > MaxTempC)
                {
                    error = "温度点必须在 20–100°C 之间。";
                    return false;
                }
                if (i > 0 && p.TempC <= last)
                {
                    error = "温度点必须从低到高排列，不能重复。";
                    return false;
                }
                if (p.Level < MinLevel || p.Level > MaxLevel)
                {
                    error = "档位必须在 0–17 之间。";
                    return false;
                }
                if (i > 0 && p.Level <= lastLevel)
                {
                    error = "档位必须从低到高排列，不能重复。";
                    return false;
                }
                last = p.TempC;
                lastLevel = p.Level;
            }
            error = null;
            return true;
        }

        public static string Describe(IList<TempCurvePoint> points)
        {
            if (points == null || points.Count == 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < points.Count; i++)
            {
                TempCurvePoint p = points[i];
                if (p == null) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(p.TempC.ToString("0.#", CultureInfo.InvariantCulture));
                sb.Append("°C→");
                sb.Append(ClampLevel(p.Level).ToString(CultureInfo.InvariantCulture));
                sb.Append("档");
            }
            return sb.ToString();
        }
    }
}