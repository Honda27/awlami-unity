// PATH: Assets/_Project/Scripts/World/SurfaceField.cs
//
// سطح الأرض: رمال · طرق وعرة · خشونة.
// **جديد** — المشروع مكانش فيه ولا كلمة sand ولا road في الـWorld (فحص ٢ يناير).
//
// التصميم: دالة حتمية زي TerrainField بالظبط — نفس (x,z) بتدي نفس النتيجة على كل جهاز،
// فمفيش أي بيانات بتتبعت على الشبكة. الرمل والطريق بيتحسبوا من الإحداثيات.
//
// اللي بيطلعه:
//   SandWeight(x,z)  0..1  — قد إيه المكان رمل
//   RoadWeight(x,z)  0..1  — قد إيه المكان طريق
//   Roughness(x,z)         — خشونة بالمتر (تتنطح على الارتفاع)
//
// سطور التحقق: SURFACE_READY · SURFACE_PROBE

using UnityEngine;

public static class SurfaceField
{
    // ── الرمل ────────────────────────────────────────────────────
    /// <summary>حد الرمل: تحت الرقم ده مفيش رمل خالص.</summary>
    public const float SandThreshold = 0.58f;

    /// <summary>أعلى خشونة في قلب الرمل — متر.</summary>
    public const float SandRoughness = 0.55f;

    /// <summary>أعرض نطاق انتقال بين الرمل والعشب — متر.</summary>
    public const float SandBlend = 24f;

    // ── الطرق ────────────────────────────────────────────────────
    /// <summary>عرض الطريق — متر.</summary>
    public const float RoadWidth = 7f;

    /// <summary>حضيض الطريق — متر تحت الأرض الطبيعية.</summary>
    public const float RoadDrop = 0.35f;

    /// <summary>خشونة الطريق الوعر — متر.</summary>
    public const float RoadRoughness = 0.22f;

    // ── البذور (ثابتة — من غيّرها يغيّر الخريطة) ─────────────────
    const int SandSeed = 911;
    const int SandSeed2 = 4242;
    const int RoadSeed = 137;
    const float SandFreq = 0.0032f;
    const float SandFreq2 = 0.0071f;
    const float RoadFreq = 0.0026f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Ready()
    {
        Awlamy.Core.Mark.Line($"SURFACE_READY sand_threshold={SandThreshold} sand_roughness={SandRoughness} road_width={RoadWidth} road_roughness={RoadRoughness}");
    }

    // ── الرمل ────────────────────────────────────────────────────
    /// <summary>وزن الرمل ٠..١ — ناعم عشان اللون يتدرّج مش يتقطع.</summary>
    public static float SandWeight(float x, float z)
    {
        // تمويج كبير + تفاصيل صغيرة — الرمل بيبقى مساحات مش خطوط
        float big = Mathf.PerlinNoise(x * SandFreq + SandSeed, z * SandFreq + SandSeed);
        float small = Mathf.PerlinNoise(x * SandFreq2 + SandSeed2, z * SandFreq2 + SandSeed2);

        float v = big * 0.75f + small * 0.25f;
        return Mathf.Clamp01(Mathf.InverseLerp(SandThreshold, SandThreshold + 0.08f, v));
    }

    public static bool IsSand(float x, float z) => SandWeight(x, z) >= 0.5f;

    // ── الطرق ────────────────────────────────────────────────────
    /// <summary>
    /// الطرق بتجري على شبكة TerrainField: كل خلية ١٠٠ متر، والطريق في نصها.
    /// ده بيخلي الطريق يوصّل بين المناطق فعلاً، مش خطوط عشوائية.
    /// </summary>
    public static float RoadWeight(float x, float z)
    {
        float cell = TerrainField.Cell;
        float half = TerrainField.Half;

        // المسافة لأقرب خط شبكة (أفقي ورأسي)
        float fx = Mathf.Repeat(x + half, cell);
        float fz = Mathf.Repeat(z + half, cell);

        float dx = Mathf.Min(fx, cell - fx);
        float dz = Mathf.Min(fz, cell - fz);

        float w = Mathf.Max(
            Mathf.InverseLerp(RoadWidth * 0.5f, 0f, dx),
            Mathf.InverseLerp(RoadWidth * 0.5f, 0f, dz));

        // مش كل خط طريق — التمويج بيسيب بعض الخطوط تراب
        float gate = Mathf.PerlinNoise(x * RoadFreq + RoadSeed, z * RoadFreq + RoadSeed);
        if (gate < 0.42f) return 0f;

        return Mathf.Clamp01(w);
    }

    public static bool IsRoad(float x, float z) => RoadWeight(x, z) >= 0.5f;

    // ── الخشونة ──────────────────────────────────────────────────
    /// <summary>
    /// خشونة بالمتر — بتتضاف على الارتفاع. الرمل بينطح، والطريق الوعر بينطح أقل.
    /// **صفر** على العشب العادي عشان البناء يفضل مستوي.
    /// </summary>
    public static float Roughness(float x, float z)
    {
        float sand = SandWeight(x, z);
        float road = RoadWeight(x, z);

        float n = Mathf.PerlinNoise(x * 0.09f + 77f, z * 0.09f + 77f) - 0.5f;   // -0.5..0.5
        float fine = Mathf.PerlinNoise(x * 0.31f + 13f, z * 0.31f + 13f) - 0.5f;

        float h = 0f;
        h += sand * (n * 2f * SandRoughness + fine * 0.6f * SandRoughness);
        h += road * (n * 2f * RoadRoughness);

        return h;
    }

    /// <summary>ارتفاع السطح النهائي = الأرض + الخشونة − حضيض الطريق.</summary>
    public static float HeightAt(float x, float z, float groundHeight)
    {
        return groundHeight + Roughness(x, z) - RoadWeight(x, z) * RoadDrop;
    }

    // ── اللون ────────────────────────────────────────────────────
    public static readonly Color Grass = new Color(0.42f, 0.46f, 0.32f);
    public static readonly Color Sand = new Color(0.82f, 0.72f, 0.48f);
    public static readonly Color Road = new Color(0.35f, 0.30f, 0.24f);

    /// <summary>لون الرأس — بيتحسب مرة عند بناء الشانك.</summary>
    public static Color VertexColor(float x, float z)
    {
        float sand = SandWeight(x, z);
        float road = RoadWeight(x, z);

        var c = Color.Lerp(Grass, Sand, sand);
        c = Color.Lerp(c, Road, road * 0.85f);
        return c;
    }

    /// <summary>فحص سريع من اللوج — بيتنادى مرة عند البناء.</summary>
    public static void Probe()
    {
        float half = TerrainField.Half;
        int sandCells = 0, roadCells = 0, total = 0;
        for (float x = -half; x <= half; x += 20f)
            for (float z = -half; z <= half; z += 20f)
            {
                total++;
                if (IsSand(x, z)) sandCells++;
                if (IsRoad(x, z)) roadCells++;
            }

        float pctSand = 100f * sandCells / Mathf.Max(1, total);
        float pctRoad = 100f * roadCells / Mathf.Max(1, total);
        Awlamy.Core.Mark.Line($"SURFACE_PROBE samples={total} sand={pctSand:F1}% road={pctRoad:F1}%");
    }
}
