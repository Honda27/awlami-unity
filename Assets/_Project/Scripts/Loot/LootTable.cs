// PATH: Assets/_Project/Scripts/Loot/LootTable.cs
// جداول اللوت — من LOOT-01 (٢٤٦ صف · ٤ فئات).
//
// اللي هنا بالحرف من المرجع:
//   • السلاح في Basic ٢١٫٣٥٪ · Mid ٢١٫٤٧٪ · High ٢١٫٧٥٪ · Hot Zone ٢٨٪
//   • Nothing في Basic ١٤٫٥٨٪ — **موجودة، مش متصلحة**
//   • الهيلمت من ٠٫٥٢٪ (Basic) لـ٣٪ (Hot Zone)
//   • الذخيرة والمرفقات والعتاد بجداولها الفرعية
//
// اللي مش بالحرف — ومسجّل:
//   • Hot Zone مجموعها ٩٣٪ في المصدر (سطر Large Regen فاضي). حطيت الـ٧٪ في Nothing → ١٨٪.
//   • جدول المرفقات مجموعه ٩٨٫٤٨ / ١٠٥٫٠٤ / ٩٧٫١ — بيتطبّع للـ١٠٠ عند السحب.
//
// سطور التحقق: LOOT_ROLL · LOOT_EMPTY · LOOT_TIER_SUM

using System;
using System.Collections.Generic;
using UnityEngine;

public enum LootTier { Basic = 0, Mid = 1, High = 2, HotZone = 3 }

public enum LootCategory
{
    Weapon = 0, Ammo = 1, Attachment = 2, Helmet = 3, EvoShield = 4, KnockdownShield = 5,
    Backpack = 6, SmallRegen = 7, LargeRegen = 8, Ordnance = 9, MobileRespawn = 10,
    HeatShield = 11, Nothing = 12
}

public struct LootRow
{
    public LootCategory Category;
    public string Name;
    public float Basic, Mid, High, Hot;

    public LootRow(LootCategory c, string n, float b, float m, float h, float hot)
    { Category = c; Name = n; Basic = b; Mid = m; High = h; Hot = hot; }

    public float For(LootTier t)
    {
        switch (t)
        {
            case LootTier.Mid: return Mid;
            case LootTier.High: return High;
            case LootTier.HotZone: return Hot;
            default: return Basic;
        }
    }
}

public struct LootDrop
{
    public LootCategory Category;
    public string Name;
    public bool IsEmpty => Category == LootCategory.Nothing;
}

public static class LootTable
{
    // ── الفئات الأربعة — ١٣ صنف. مجموع Basic ٩٩٫٩٥ · Mid ٩٩٫٩٨ · High ١٠٠ · Hot ٩٣
    public static readonly LootRow[] Top =
    {
        new LootRow(LootCategory.Weapon, "Weapon", 21.35f, 21.47f, 21.75f, 28.0f),
        new LootRow(LootCategory.Ammo, "Ammo", 13.54f, 13.61f, 13.79f, 8.0f),
        new LootRow(LootCategory.Attachment, "Attachment", 16.67f, 16.75f, 19.1f, 18.0f),
        new LootRow(LootCategory.Helmet, "Helmet", 0.52f, 0.52f, 1.06f, 3.0f),
        new LootRow(LootCategory.EvoShield, "Evo Shield", 2.03f, 2.09f, 3.18f, 4.0f),
        new LootRow(LootCategory.KnockdownShield, "Knockdown Shield", 0.52f, 0.52f, 1.06f, 2.0f),
        new LootRow(LootCategory.Backpack, "BackpackBackpackBackpack", 4.17f, 4.19f, 4.24f, 4.0f),
        new LootRow(LootCategory.SmallRegen, "Shield CellSyringeSmall Regen", 10.42f, 9.42f, 7.96f, 7.0f),
        new LootRow(LootCategory.LargeRegen, "Shield BatteryMed KitPhoenix K", 3.65f, 4.71f, 5.31f, 0f),
        new LootRow(LootCategory.Ordnance, "Arc StarFrag GrenadeThermite G", 12.5f, 11.52f, 9.55f, 8.0f),
        new LootRow(LootCategory.MobileRespawn, "Mobile Respawn Beacon", 0.0f, 0.0f, 0.8f, 0.0f),
        new LootRow(LootCategory.HeatShield, "Heat Shield", 0.0f, 0.52f, 1.06f, 0.0f),
        new LootRow(LootCategory.Nothing, "Nothing", 14.58f, 14.66f, 11.14f, 18.0f),
    };


    // ── جداول فرعية ───────────────────────────────────────────────

    /// <summary>أنواع الذخيرة — مجموعها ١٠٠٪ في Basic.</summary>
    public static readonly LootRow[] Ammo =
    {
        new LootRow(LootCategory.Ammo, "Energy Ammo (20)", 30.93f, 0f, 0f, 0f),
        new LootRow(LootCategory.Ammo, "Heavy Rounds (20)", 27.84f, 0f, 0f, 0f),
        new LootRow(LootCategory.Ammo, "Light Rounds (20)", 25.77f, 0f, 0f, 0f),
        new LootRow(LootCategory.Ammo, "Shotgun Shells (8)", 2.06f, 0f, 0f, 0f),
        new LootRow(LootCategory.Ammo, "Sniper Ammo (14)", 13.4f, 0f, 0f, 0f),
    };

    /// <summary>المرفقات — ٤٠ صف. المجموع في المصدر ٩٨٫٤٨ / ١٠٥٫٠٤ / ٩٧٫١ — بيتطبّع عند السحب.</summary>
    public static readonly LootRow[] Attachments =
    {
        new LootRow(LootCategory.Attachment, "1x HCOG \"Classic\"", 4.8f, 3.2f, 2.93f, 0f),
        new LootRow(LootCategory.Attachment, "1x Holo", 5.6f, 4.8f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "1x-2x Variable Holo", 1.6f, 2.4f, 2.19f, 0f),
        new LootRow(LootCategory.Attachment, "2x HCOG \"Bruiser\"", 3.2f, 3.2f, 2.19f, 0f),
        new LootRow(LootCategory.Attachment, "6x Sniper", 1.6f, 2.4f, 2.19f, 0f),
        new LootRow(LootCategory.Attachment, "3x HCOG \"Ranger\"", 2.4f, 2.4f, 1.46f, 0f),
        new LootRow(LootCategory.Attachment, "2x-4x Variable AOG", 1.6f, 1.6f, 2.19f, 0f),
        new LootRow(LootCategory.Attachment, "4x-8x Variable Sniper", 1.6f, 2.4f, 2.19f, 0f),
        new LootRow(LootCategory.Attachment, "1x Digital Threat", 0.8f, 0.8f, 0.73f, 0f),
        new LootRow(LootCategory.Attachment, "Barrel Stabilizer", 6.0f, 5.2f, 4.02f, 0f),
        new LootRow(LootCategory.Attachment, "Barrel Stabilizer", 3.2f, 4.0f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Barrel Stabilizer", 1.2f, 1.2f, 1.1f, 0f),
        new LootRow(LootCategory.Attachment, "Laser Sight", 6.0f, 5.2f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Laser Sight", 3.2f, 4.0f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Laser Sight", 1.2f, 1.2f, 1.46f, 0f),
        new LootRow(LootCategory.Attachment, "Shotgun Bolt", 4.8f, 4.0f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Shotgun Bolt", 2.4f, 3.2f, 2.93f, 0f),
        new LootRow(LootCategory.Attachment, "Shotgun Bolt", 1.6f, 1.6f, 2.19f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Energy Mag", 4.0f, 4.0f, 2.93f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Energy Mag", 2.4f, 4.0f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Energy Mag", 1.2f, 1.2f, 2.56f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Energy Mag", 0.08f, 0.12f, 0.18f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Heavy Mag", 4.0f, 4.0f, 2.93f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Heavy Mag", 2.4f, 4.0f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Heavy Mag", 1.2f, 1.2f, 2.56f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Heavy Mag", 0.08f, 0.12f, 0.18f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Light Mag", 4.0f, 4.0f, 2.93f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Light Mag", 2.4f, 4.0f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Light Mag", 1.2f, 1.2f, 2.56f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Light Mag", 0.08f, 0.12f, 0.18f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Sniper Mag", 3.2f, 2.8f, 2.56f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Sniper Mag", 2.8f, 2.8f, 2.56f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Sniper Mag", 1.6f, 1.6f, 1.83f, 0f),
        new LootRow(LootCategory.Attachment, "Extended Sniper Mag", 0.04f, 0.08f, 0.18f, 0f),
        new LootRow(LootCategory.Attachment, "Standard Stock", 5.2f, 4.4f, 3.29f, 0f),
        new LootRow(LootCategory.Attachment, "Standard Stock", 3.2f, 4.0f, 3.66f, 0f),
        new LootRow(LootCategory.Attachment, "Standard Stock", 1.2f, 1.2f, 1.83f, 0f),
        new LootRow(LootCategory.Attachment, "Sniper Stock", 3.0f, 3.8f, 2.74f, 0f),
        new LootRow(LootCategory.Attachment, "Sniper Stock", 1.6f, 2.4f, 2.93f, 0f),
        new LootRow(LootCategory.Attachment, "Sniper Stock", 0.8f, 1.2f, 1.46f, 0f),
    };

    /// <summary>فئات العتاد — كل عنصر مجموع مستوياته ١٠٠٪.</summary>
    public static readonly int[] HelmetTiers = { 80, 20 };          // مستوى ١ · ٢
    public static readonly int[] EvoTiers = { 60, 32, 8 };         // مستوى ١ · ٢ · ٣
    public static readonly int[] KnockdownTiers = { 80, 20 };
    public static readonly int[] BackpackTiers = { 90, 8, 2 };

    // ── السحب ─────────────────────────────────────────────────────

    /// <summary>مولّد واحد مشترك — Unity ماعندهاش ThreadLocalRandom.</summary>
    static readonly System.Random Shared = new System.Random(12345);

    /// <summary>مجموع الفئة — بيتحسب مرة عند التحميل عشان مايتكررش كل سحب.</summary>
    static readonly Dictionary<LootTier, float> _sums = BuildSums();

    static Dictionary<LootTier, float> BuildSums()
    {
        var d = new Dictionary<LootTier, float>();
        for (int t = 0; t < 4; t++)
        {
            float s = 0f;
            for (int i = 0; i < Top.Length; i++) s += Top[i].For((LootTier)t);
            d[(LootTier)t] = s;
        }
        return d;
    }

    public static float SumOf(LootTier t) => _sums.TryGetValue(t, out float s) ? s : 0f;

    /// <summary>سحب واحد من الفئة. النسب بتتطبّع على مجموع الفئة الحقيقي.</summary>
    public static LootDrop Roll(LootTier tier, System.Random rng = null)
    {
        float sum = SumOf(tier);
        if (sum <= 0f) return new LootDrop { Category = LootCategory.Nothing, Name = "Nothing" };

        float r = (float)(rng ?? Shared).NextDouble() * sum;

        float acc = 0f;
        for (int i = 0; i < Top.Length; i++)
        {
            acc += Top[i].For(tier);
            if (r <= acc)
            {
                var row = Top[i];
                return new LootDrop { Category = row.Category, Name = SubNameFor(row, tier, rng) };
            }
        }

        return new LootDrop { Category = LootCategory.Nothing, Name = "Nothing" };
    }

    /// <summary>بعد ما نعرف الفئة، بنسحب من الجدول الفرعي بتاعها.</summary>
    static string SubNameFor(LootRow row, LootTier tier, System.Random rng)
    {
        switch (row.Category)
        {
            case LootCategory.Ammo:
                return Pick(Ammo, LootTier.Basic, rng);
            case LootCategory.Attachment:
                return Pick(Attachments, tier, rng);
            case LootCategory.Helmet:
                return "Helmet L" + (PickTierIndex(HelmetTiers, rng) + 1);
            case LootCategory.EvoShield:
                return "Evo Shield L" + (PickTierIndex(EvoTiers, rng) + 1);
            case LootCategory.KnockdownShield:
                return "Knockdown L" + (PickTierIndex(KnockdownTiers, rng) + 1);
            case LootCategory.Backpack:
                return "Backpack L" + (PickTierIndex(BackpackTiers, rng) + 1);
            default:
                return row.Name;
        }
    }

    static string Pick(LootRow[] table, LootTier tier, System.Random rng)
    {
        float sum = 0f;
        for (int i = 0; i < table.Length; i++) sum += table[i].For(tier);
        if (sum <= 0f) return "—";

        float r = (float)(rng ?? Shared).NextDouble() * sum;
        float acc = 0f;
        for (int i = 0; i < table.Length; i++)
        {
            acc += table[i].For(tier);
            if (r <= acc) return table[i].Name;
        }
        return table[table.Length - 1].Name;
    }

    static int PickTierIndex(int[] tiers, System.Random rng)
    {
        int total = 0;
        for (int i = 0; i < tiers.Length; i++) total += tiers[i];
        int r = (rng ?? Shared).Next(total);
        int acc = 0;
        for (int i = 0; i < tiers.Length; i++)
        {
            acc += tiers[i];
            if (r < acc) return i;
        }
        return tiers.Length - 1;
    }
}
