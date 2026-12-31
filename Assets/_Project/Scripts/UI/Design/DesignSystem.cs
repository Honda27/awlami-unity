// DesignSystem.cs — كل قرار بصري في اللعبة في مكان واحد. مفيش شاشة بشكلها لوحدها.
// الاستخدام: Color c = DS.Color.Primary;  float p = DS.Space.MD;  DS.Type.H1
// المقاسات كلها مبنية على ٣٩٠ عرض (موبايل) وبتتوسّع لـ١٢٠٠ (تابلت/ديسكتوب).
using UnityEngine;

namespace Awlamy.UI
{
    public static class DS
    {
        // ── الألوان ───────────────────────────────────────────────────
        public static class Color
        {
            public static readonly UnityEngine.Color Bg        = Hex("0E1116");
            public static readonly UnityEngine.Color Surface   = Hex("161B22");
            public static readonly UnityEngine.Color SurfaceAlt= Hex("1F2630");
            public static readonly UnityEngine.Color Primary   = Hex("FF6B2C"); // برتقالي اللافا
            public static readonly UnityEngine.Color PrimaryDim= Hex("B84A1B");
            public static readonly UnityEngine.Color Accent    = Hex("FFC53D");
            public static readonly UnityEngine.Color Danger    = Hex("E5484D");
            public static readonly UnityEngine.Color Success   = Hex("30A46C");
            public static readonly UnityEngine.Color Text      = Hex("F2F5F8");
            public static readonly UnityEngine.Color TextDim   = Hex("9BA7B4");
            public static readonly UnityEngine.Color Outline   = Hex("2B3440");

            private static UnityEngine.Color Hex(string h)
            {
                UnityEngine.ColorUtility.TryParseHtmlString("#" + h, out var c);
                return c;
            }
        }

        // ── المسافات (مضاعفات ٤) ─────────────────────────────────────
        public static class Space
        {
            public const float XS = 4f;
            public const float SM = 8f;
            public const float MD = 12f;
            public const float LG = 16f;
            public const float XL = 24f;
            public const float XXL = 32f;
            public const float HUGE = 48f;
        }

        // ── الخطوط ────────────────────────────────────────────────────
        public static class Type
        {
            public const int Caption = 11;
            public const int Small   = 12;
            public const int Body    = 14;
            public const int BodyLg  = 16;
            public const int H3      = 20;
            public const int H2      = 28;
            public const int H1      = 40;
        }

        // ── الحواف والحركة ───────────────────────────────────────────
        public static class Radius
        {
            public const float SM = 8f;
            public const float MD = 12f;
            public const float LG = 16f;
            public const float Pill = 999f;
        }

        public static class Motion
        {
            public const float Fast = 0.12f;
            public const float Normal = 0.2f;
            public const float Slow = 0.35f;
        }

        // ── نقاط القياس ──────────────────────────────────────────────
        public const int WidthCompact  = 390;   // موبايل
        public const int WidthMedium   = 768;   // تابلت
        public const int WidthExpanded = 1200;  // ديسكتوب

        public enum Size { Compact, Medium, Expanded }

        public static Size SizeFor(float width) =>
            width >= WidthExpanded ? Size.Expanded :
            width >= WidthMedium   ? Size.Medium : Size.Compact;

        // مسافة الصفحة الجانبية: ١٦ على الموبايل · ٢٤ تابلت · ٤٨ ديسكتوب
        public static float Gutter(Size s) =>
            s == Size.Expanded ? Space.HUGE : s == Size.Medium ? Space.XL : Space.LG;

        // ── الإضاءة: نهار وليل ───────────────────────────────────────
        [System.Serializable]
        public struct LightPreset
        {
            public string name;
            public UnityEngine.Color sunColor;
            public float sunIntensity;
            public UnityEngine.Color ambient;
            public float fogDensity;
        }

        public static readonly LightPreset Day = new LightPreset
        {
            name = "day",
            sunColor = new UnityEngine.Color(1f, 0.96f, 0.88f),   // ٥٥٠٠ كلفن
            sunIntensity = 1.25f,
            ambient = new UnityEngine.Color(0.45f, 0.50f, 0.58f),
            fogDensity = 0.008f
        };

        public static readonly LightPreset Dusk = new LightPreset
        {
            name = "dusk",
            sunColor = new UnityEngine.Color(1f, 0.55f, 0.28f),
            sunIntensity = 0.55f,
            ambient = new UnityEngine.Color(0.30f, 0.24f, 0.26f),
            fogDensity = 0.016f
        };

        public static readonly LightPreset Night = new LightPreset
        {
            name = "night",
            sunColor = new UnityEngine.Color(0.42f, 0.52f, 0.80f), // قمر
            sunIntensity = 0.18f,
            ambient = new UnityEngine.Color(0.08f, 0.10f, 0.16f),
            fogDensity = 0.024f
        };

        // الساعة ٠-٢٤ → إعداد الإضاءة (مع انتقال ناعم بين الفترات)
        public static LightPreset PresetForHour(float hour)
        {
            if (hour >= 6f && hour < 17f) return Day;
            if (hour >= 17f && hour < 20f) return Dusk;
            if (hour >= 20f || hour < 5f) return Night;
            return Dusk;
        }

        public static LightPreset Lerp(LightPreset a, LightPreset b, float t)
        {
            t = Mathf.Clamp01(t);
            return new LightPreset
            {
                name = t < 0.5f ? a.name : b.name,
                sunColor = UnityEngine.Color.Lerp(a.sunColor, b.sunColor, t),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
                ambient = UnityEngine.Color.Lerp(a.ambient, b.ambient, t),
                fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t)
            };
        }
    }
}
