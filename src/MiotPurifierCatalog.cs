using System;
using System.Collections.Generic;
using System.Globalization;

namespace MiPurifierNext
{
    public sealed class MiotProperty
    {
        public int Siid { get; private set; }
        public int Piid { get; private set; }

        public MiotProperty(int siid, int piid)
        {
            Siid = siid;
            Piid = piid;
        }
    }

    public sealed class MiotPurifierProfile
    {
        private readonly Dictionary<string, MiotProperty> _properties;

        public string Family { get; private set; }
        public bool Supported { get; private set; }
        public int MaxFavoriteLevel { get; private set; }

        internal MiotPurifierProfile(string family, bool supported, int maxFavoriteLevel, Dictionary<string, MiotProperty> properties)
        {
            Family = family;
            Supported = supported;
            MaxFavoriteLevel = maxFavoriteLevel;
            _properties = properties ?? new Dictionary<string, MiotProperty>(StringComparer.Ordinal);
        }

        public MiotProperty GetProperty(string name)
        {
            MiotProperty property;
            return name != null && _properties.TryGetValue(name, out property) ? property : null;
        }
    }

    // 本地 MIoT-spec 净化器型号目录：映射数值来自 python-miio 的公开型号表（未实机验证）。
    public static class MiotPurifierCatalog
    {
        public const int LegacyMaxFavoriteLevel = 17;
        public const int MiotMaxFavoriteLevel = 14;

        private static readonly Dictionary<string, MiotPurifierProfile> Models = BuildModels();

        public static MiotPurifierProfile Resolve(string model)
        {
            if (string.IsNullOrWhiteSpace(model)) return null;
            MiotPurifierProfile profile;
            return Models.TryGetValue(model.Trim().ToLowerInvariant(), out profile) ? profile : null;
        }

        public static int MaxFavoriteLevelForModel(string model)
        {
            MiotPurifierProfile profile = Resolve(model);
            return profile != null && profile.Supported ? profile.MaxFavoriteLevel : LegacyMaxFavoriteLevel;
        }

        public static string ToLegacyPower(object value)
        {
            if (value is bool) return (bool)value ? "on" : "off";
            string text = value as string;
            if (text != null)
            {
                string lower = text.Trim().ToLowerInvariant();
                if (lower == "on" || lower == "true" || lower == "1") return "on";
                if (lower == "off" || lower == "false" || lower == "0") return "off";
                return null;
            }
            double number;
            if (TryToDouble(value, out number))
            {
                if (number == 1) return "on";
                if (number == 0) return "off";
            }
            return null;
        }

        // MIoT mode 枚举：0 自动 / 1 睡眠 / 2 最爱；3 为设备原始“强劲”档，只读展示，不是可设置的第四种模式。
        public static string ToLegacyMode(object value)
        {
            int code;
            if (!TryToExactInt(value, out code)) return null;
            switch (code)
            {
                case 0: return "auto";
                case 1: return "silent";
                case 2: return "favorite";
                case 3: return "fan";
                default: return null;
            }
        }

        public static int ToModeCode(string mode)
        {
            string text = (mode ?? "").Trim().ToLowerInvariant();
            switch (text)
            {
                case "auto": return 0;
                case "silent": return 1;
                case "favorite": return 2;
                default: throw new ArgumentException("未知的净化器模式：" + mode, "mode");
            }
        }

        public static object ToLegacyInt(object value)
        {
            double number;
            if (!TryToDouble(value, out number)) return null;
            if (double.IsNaN(number) || double.IsInfinity(number)) return null;
            double rounded = Math.Round(number, MidpointRounding.AwayFromZero);
            if (rounded < int.MinValue || rounded > int.MaxValue) return null;
            return (int)rounded;
        }

        public static object ToLegacyTempDec(object value)
        {
            double number;
            if (!TryToDouble(value, out number)) return null;
            if (double.IsNaN(number) || double.IsInfinity(number)) return null;
            double scaled = Math.Round(number * 10.0);
            if (scaled < int.MinValue || scaled > int.MaxValue) return null;
            return (int)scaled;
        }

        // 老协议 f1_hour 是滤芯总寿命小时；MIoT 没有该字段，用剩余天数或已用小时换算给 UI 的 FilterDays 公式。
        public static object ToLegacyFilterHours(object remainingPercent, object hoursUsed, object leftTimeDays)
        {
            double percent;
            if (!TryToDouble(remainingPercent, out percent)) return null;
            double leftDays;
            if (percent > 0 && TryToDouble(leftTimeDays, out leftDays) && leftDays >= 0)
            {
                double total = Math.Round(leftDays * 2400.0 / percent, MidpointRounding.AwayFromZero);
                if (total >= 0 && total <= int.MaxValue) return (int)total;
            }
            double usedHours;
            if (percent > 0 && percent < 100 && TryToDouble(hoursUsed, out usedHours) && usedHours > 0)
            {
                double total = Math.Round(usedHours * 100.0 / (100.0 - percent), MidpointRounding.AwayFromZero);
                if (total >= 0 && total <= int.MaxValue) return (int)total;
            }
            return null;
        }

        private static bool TryToExactInt(object value, out int code)
        {
            code = 0;
            double number;
            if (!TryToDouble(value, out number)) return false;
            if (double.IsNaN(number) || double.IsInfinity(number)) return false;
            if (Math.Truncate(number) != number) return false;
            if (number < int.MinValue || number > int.MaxValue) return false;
            code = (int)number;
            return true;
        }

        private static bool TryToDouble(object value, out double number)
        {
            number = 0;
            if (value == null) return false;
            if (value is int) { number = (int)value; return true; }
            if (value is long) { number = (long)value; return true; }
            if (value is decimal) { number = (double)(decimal)value; return true; }
            if (value is double)
            {
                double d = (double)value;
                if (double.IsNaN(d) || double.IsInfinity(d)) return false;
                number = d;
                return true;
            }
            if (value is float)
            {
                float f = (float)value;
                if (float.IsNaN(f) || float.IsInfinity(f)) return false;
                number = f;
                return true;
            }
            string text = value as string;
            return text != null && double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        private static Dictionary<string, MiotProperty> NewPropertyMap()
        {
            return new Dictionary<string, MiotProperty>(StringComparer.Ordinal);
        }

        private static Dictionary<string, MiotProperty> ClonePropertyMap(Dictionary<string, MiotProperty> source)
        {
            return new Dictionary<string, MiotProperty>(source, StringComparer.Ordinal);
        }

        private static Dictionary<string, MiotPurifierProfile> BuildModels()
        {
            Dictionary<string, MiotPurifierProfile> models = new Dictionary<string, MiotPurifierProfile>(StringComparer.Ordinal);

            Dictionary<string, MiotProperty> a = NewPropertyMap();
            a["power"] = new MiotProperty(2, 2);
            a["mode"] = new MiotProperty(2, 5);
            a["favorite_level"] = new MiotProperty(10, 10);
            a["temperature"] = new MiotProperty(3, 8);
            a["humidity"] = new MiotProperty(3, 7);
            a["aqi"] = new MiotProperty(3, 6);
            a["motor_speed"] = new MiotProperty(10, 8);
            a["filter_life_remaining"] = new MiotProperty(4, 3);
            a["filter_hours_used"] = new MiotProperty(4, 5);
            Register(models, new MiotPurifierProfile("A", true, MiotMaxFavoriteLevel, a),
                "zhimi.airpurifier.ma4", "zhimi.airpurifier.mb3", "zhimi.airpurifier.mb3a",
                "zhimi.airp.mb3a", "zhimi.airpurifier.va1", "zhimi.airpurifier.vb2");

            Register(models, new MiotPurifierProfile("MB4", false, 0, null),
                "zhimi.airpurifier.mb4", "zhimi.airp.mb4a");

            Dictionary<string, MiotProperty> va2 = NewPropertyMap();
            va2["power"] = new MiotProperty(2, 1);
            va2["mode"] = new MiotProperty(2, 4);
            va2["favorite_level"] = new MiotProperty(9, 5);
            va2["temperature"] = new MiotProperty(3, 7);
            va2["humidity"] = new MiotProperty(3, 1);
            va2["aqi"] = new MiotProperty(3, 4);
            va2["motor_speed"] = new MiotProperty(9, 1);
            va2["filter_life_remaining"] = new MiotProperty(4, 1);
            va2["filter_hours_used"] = new MiotProperty(4, 3);
            va2["filter_left_time"] = new MiotProperty(4, 4);
            Register(models, new MiotPurifierProfile("VA2", true, MiotMaxFavoriteLevel, va2),
                "zhimi.airp.mb5", "zhimi.airp.mb5a", "zhimi.airp.va2");
            Register(models, new MiotPurifierProfile("VB4", true, MiotMaxFavoriteLevel, ClonePropertyMap(va2)),
                "zhimi.airp.vb4");

            Dictionary<string, MiotProperty> rma1 = ClonePropertyMap(va2);
            rma1["favorite_level"] = new MiotProperty(9, 2);
            Register(models, new MiotPurifierProfile("RMA1", true, MiotMaxFavoriteLevel, rma1),
                "zhimi.airpurifier.rma1");

            Dictionary<string, MiotProperty> rmb1 = ClonePropertyMap(va2);
            rmb1["favorite_level"] = new MiotProperty(9, 11);
            Register(models, new MiotPurifierProfile("RMB1", true, MiotMaxFavoriteLevel, rmb1),
                "zhimi.airp.rmb1");

            Dictionary<string, MiotProperty> za1 = ClonePropertyMap(a);
            za1["power"] = new MiotProperty(2, 1);
            za1["motor_speed"] = new MiotProperty(10, 11);
            Register(models, new MiotPurifierProfile("ZA1", true, MiotMaxFavoriteLevel, za1),
                "zhimi.airpurifier.za1");

            return models;
        }

        private static void Register(Dictionary<string, MiotPurifierProfile> models, MiotPurifierProfile profile, params string[] modelNames)
        {
            for (int i = 0; i < modelNames.Length; i++) models[modelNames[i]] = profile;
        }
    }
}