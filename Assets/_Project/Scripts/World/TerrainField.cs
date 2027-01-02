// PATH: Assets/_Project/Scripts/World/TerrainField.cs
// بيتحقق منه: height(x,z) بيرجّع ارتفاع حقيقي، والفرق بين نقطتين متجاورتين سليم، والساحل بينزل لـ-4.
// منقول من awlami-zone-src/scripts/terrain_field.gd — نفس الخوارزمية، بس الضجيج متعمل عندنا (يونتي مفيهاش FastNoiseLite).
using UnityEngine;

/// <summary>
/// حقل التضاريس — المصدر الوحيد للحقيقة في الارتفاع.
/// المصدر: HALF=250 · CELL=100 · GRID=5 · TIER_H=[0,8,20] · RAMP=0.33.
/// إحنا على ٨٠٠ متر: HALF=400 · CELL=100 · GRID=8 · نفس TIER_H وRAMP.
/// سطور التحقق: TERRAINFIELD_READY · TERRAINFIELD_SAMPLE
/// </summary>
public static class TerrainField
{
    public const float Half = 400f;          // ٨٠٠×٨٠٠ زي Arena_01
    public const float Cell = 100f;
    public const int Grid = 8;               // ٨×٨ خلية
    public const float Ramp = 0.33f;         // نسبة الخلية اللي فيها الميل
    public const float WaterY = -1.2f;

    public static readonly float[] TierHeight = { 0f, 8f, 20f };

    /// <summary>
    /// جدول الطبقات — المصدر ٥×٥ (terrain_field.gd:18-24).
    /// الـ٨×٨ ده **تكرار** لجدول المصدر (i%5, j%5) — مش من المصدر، ومكتوب هنا عشان يبقى معروف.
    /// </summary>
    private static readonly int[,] Tiers5 = new int[5, 5]
    {
        { 0, 0, 1, 1, 2 },
        { 0, 0, 1, 2, 2 },
        { 1, 0, 1, 1, 2 },
        { 1, 1, 0, 1, 1 },
        { 0, 1, 0, 0, 1 },
    };

    // بذور وفواصل من المصدر: detail 31/0.018/4 · warp 505/0.0045/2 · ridge 77/0.010/3
    private const int DetailSeed = 31, WarpSeed = 505, RidgeSeed = 77;
    private const float DetailFreq = 0.018f, WarpFreq = 0.0045f, RidgeFreq = 0.010f;

    public static int TierCell(int i, int j) => Tiers5[Mod(j, 5), Mod(i, 5)];
    private static int Mod(int a, int m) => ((a % m) + m) % m;

    public static Vector2 CellCenter(int i, int j) =>
        new Vector2(-Half + Cell * (i + 0.5f), -Half + Cell * (j + 0.5f));

    public static Vector2Int CellOf(float x, float z) => new Vector2Int(
        Mathf.Clamp((int)Mathf.Floor((x + Half) / Cell), 0, Grid - 1),
        Mathf.Clamp((int)Mathf.Floor((z + Half) / Cell), 0, Grid - 1));

    /// <summary>الارتفاع النهائي — نفس خطوات height() في المصدر.</summary>
    public static float Height(float x, float z)
    {
        float wx = x + Fbm(x, z, WarpSeed, WarpFreq, 2) * 30f;
        float wz = z + Fbm(x + 1000f, z - 1000f, WarpSeed, WarpFreq, 2) * 30f;

        float f = (wx + Half - Cell * 0.5f) / Cell;
        float g = (wz + Half - Cell * 0.5f) / Cell;
        int i0 = Mathf.Clamp((int)Mathf.Floor(f), 0, Grid - 2);
        int j0 = Mathf.Clamp((int)Mathf.Floor(g), 0, Grid - 2);
        float tu = Mathf.Clamp01(f - i0);
        float tv = Mathf.Clamp01(g - j0);
        float su = Mathf.SmoothStep(Ramp, 1f - Ramp, tu);
        float sv = Mathf.SmoothStep(Ramp, 1f - Ramp, tv);

        float h00 = TierHeight[TierCell(i0, j0)];
        float h10 = TierHeight[TierCell(i0 + 1, j0)];
        float h01 = TierHeight[TierCell(i0, j0 + 1)];
        float h11 = TierHeight[TierCell(i0 + 1, j0 + 1)];
        float h = Mathf.Lerp(Mathf.Lerp(h00, h10, su), Mathf.Lerp(h01, h11, su), sv);

        float det = Fbm(x, z, DetailSeed, DetailFreq, 4);
        h += det * (0.55f + 1.60f * Mathf.SmoothStep(2f, 14f, h));

        if (h > 13f)
        {
            float r = Ridged(x, z, RidgeSeed, RidgeFreq, 3) * 0.5f + 0.5f;
            h += r * r * 6.5f * Mathf.SmoothStep(13f, 18f, h);
        }

        float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        if (edge > Half - 6f)
            h = Mathf.Lerp(h, -4f, Mathf.SmoothStep(Half - 6f, Half + 26f, edge));

        return h;
    }

    /// <summary>الميل — نفس slope_at في المصدر.</summary>
    public static float SlopeAt(float x, float z, float d = 1.5f)
    {
        float hx = Height(x + d, z) - Height(x - d, z);
        float hz = Height(x, z + d) - Height(x, z - d);
        return new Vector2(hx, hz).magnitude / (2f * d);
    }

    public static bool IsFlat(float x, float z, float maxSlope = 0.10f) => SlopeAt(x, z) <= maxSlope;

    // ── ضجيج — بديل FastNoiseLite ───────────────────────────────────
    /// <summary>fBm بسيط على Mathf.PerlinNoise. مش نسخة حرفية من FastNoiseLite — نفس الترددات والطبقات.</summary>
    public static float Fbm(float x, float z, int seed, float freq, int octaves)
    {
        float ox = (seed % 1000) * 13.7f;
        float oz = (seed % 977) * 7.3f;
        float amp = 1f, sum = 0f, norm = 0f, f = freq;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * (Mathf.PerlinNoise((x + ox) * f, (z + oz) * f) * 2f - 1f);
            norm += amp;
            amp *= 0.5f;
            f *= 2f;
        }
        return norm > 0f ? sum / norm : 0f;
    }

    public static float Ridged(float x, float z, int seed, float freq, int octaves)
    {
        float ox = (seed % 1000) * 13.7f;
        float oz = (seed % 977) * 7.3f;
        float amp = 1f, sum = 0f, norm = 0f, f = freq;
        for (int o = 0; o < octaves; o++)
        {
            float n = Mathf.PerlinNoise((x + ox) * f, (z + oz) * f) * 2f - 1f;
            sum += amp * (1f - Mathf.Abs(n));
            norm += amp;
            amp *= 0.5f;
            f *= 2f;
        }
        return norm > 0f ? sum / norm : 0f;
    }

    // ── POI (٢ يناير): مناطق مهمة ثابتة من البذرة ──────────────────────────
    // القاعدة: نفس البذرة = نفس الـPOI على السيرفر وكل عميل. مفيش Random بلا بذرة.
    // الاختيار: خلايا مسطحة ومتباعدة، ومن غير حافة الخريطة.
    public enum PoiKind { Town = 0, Military = 1, Factory = 2, Hill = 3, Dock = 4 }

    public struct Poi
    {
        public string Name;
        public PoiKind Kind;
        public Vector2 Center;
        public float Radius;
        public int CellX, CellY;
    }

    static readonly string[] PoiNames =
    {
        "البلدة", "المعسكر", "المصنع", "التل", "الميناء", "المزرعة", "المحطة", "الحي"
    };

    /// <summary>
    /// بيولّد POI من البذرة. بيرجع أقل من count لو الخريطة مش كفاية —
    /// مش بيكرر مكان ومش بيرمي استثناء.
    /// </summary>
    public static Poi[] Points(int seed, int count = 8, float minSeparation = 160f)
    {
        var rng = new System.Random(seed);
        var picked = new System.Collections.Generic.List<Poi>();
        var cells = new System.Collections.Generic.List<Vector2Int>();
        for (int j = 1; j < Grid - 1; j++)
            for (int i = 1; i < Grid - 1; i++)
                cells.Add(new Vector2Int(i, j));

        // خلط ثابت بالبذرة
        for (int k = cells.Count - 1; k > 0; k--)
        {
            int r = rng.Next(k + 1);
            var t = cells[k]; cells[k] = cells[r]; cells[r] = t;
        }

        for (int k = 0; k < cells.Count && picked.Count < count; k++)
        {
            var cell = cells[k];
            var c = CellCenter(cell.x, cell.y);
            if (Height(c.x, c.y) < WaterY + 0.5f) continue;      // تحت الماية
            if (!IsFlat(c.x, c.y, 0.18f)) continue;              // ميل عالي

            bool tooClose = false;
            for (int q = 0; q < picked.Count; q++)
                if (Vector2.Distance(picked[q].Center, c) < minSeparation) { tooClose = true; break; }
            if (tooClose) continue;

            var kind = (PoiKind)(picked.Count % 5);
            picked.Add(new Poi
            {
                Name = PoiNames[picked.Count % PoiNames.Length],
                Kind = kind,
                Center = c,
                Radius = Cell * 0.35f,
                CellX = cell.x,
                CellY = cell.y
            });
        }

        // لو الخريطة ضيقة، زوّد أعلى خلية كـPOI أخير بدل ما نرجع ناقص بلا سبب
        if (picked.Count == 0)
        {
            var top = HighestCell();
            var c = CellCenter(top.x, top.y);
            picked.Add(new Poi { Name = PoiNames[0], Kind = PoiKind.Hill, Center = c, Radius = Cell * 0.35f, CellX = top.x, CellY = top.y });
        }

        UnityEngine.Debug.Log($"POI_PLAN seed={seed} n={picked.Count} asked={count}");
        return picked.ToArray();
    }

    /// <summary>أعلى خلية في الخريطة — نقطة الـPOI العالية في المصدر.</summary>
    public static Vector2Int HighestCell()
    {
        Vector2Int best = new Vector2Int(2, 2);
        float bestH = -1e9f;
        for (int j = 0; j < Grid; j++)
            for (int i = 0; i < Grid; i++)
            {
                var c = CellCenter(i, j);
                float h = Height(c.x, c.y);
                if (h > bestH) { bestH = h; best = new Vector2Int(i, j); }
            }
        return best;
    }
}
