// PATH: Assets/_Project/Scripts/Loot/LootSelfTest.cs
// اختبار التوزيع: بيسحب ١٠٠٬٠٠٠ مرة لكل فئة ويقارن المقيس بالمطلوب.
//
// الأمر واحد: **Awlamy ▸ Loot Self-Test** في شريط القوائم (ملف الـEditor جنبه).
// أو من الكود: LootSelfTest.Run(100000);

using System;
using System.Text;
using UnityEngine;

public static class LootSelfTest
{
    public static void Run(int samplesPerTier = 100000)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"LOOTTEST_START samples_per_tier={samplesPerTier} tiers=4");

        bool allOk = true;

        for (int t = 0; t < 4; t++)
        {
            var tier = (LootTier)t;
            var counts = new int[13];
            var rng = new System.Random(1000 + t);

            for (int i = 0; i < samplesPerTier; i++)
            {
                var d = LootTable.Roll(tier, rng);
                counts[(int)d.Category]++;
            }

            float sum = LootTable.SumOf(tier);
            sb.AppendLine($"LOOTTEST_TIER {tier} sum={sum:F2}");

            for (int c = 0; c < 13; c++)
            {
                var cat = (LootCategory)c;
                float expected = 0f;
                for (int i = 0; i < LootTable.Top.Length; i++)
                    if (LootTable.Top[i].Category == cat) { expected = LootTable.Top[i].For(tier); break; }

                // النسبة المتوقعة بعد التطبيع على مجموع الفئة
                float normalized = sum > 0f ? expected * 100f / sum : 0f;
                float measured = counts[c] * 100f / samplesPerTier;
                float delta = measured - normalized;

                // سماحية ٠٫٥ نقطة مئوية على ١٠٠ ألف سحب
                bool ok = Mathf.Abs(delta) <= 0.5f || (normalized == 0f && measured == 0f);
                if (!ok) allOk = false;

                if (expected > 0f || measured > 0f)
                    sb.AppendLine($"  {cat,-16} expected={normalized,6:F2}% measured={measured,6:F2}% delta={delta,+6:F2} {(ok ? "OK" : "FAIL")}");
            }
        }

        // الفحوصات اللي المهند طلبها بالاسم
        sb.AppendLine(Check(LootTier.Basic, LootCategory.Weapon, 21.35f, "سلاح Basic ٢١٫٣٥٪"));
        sb.AppendLine(Check(LootTier.HotZone, LootCategory.Weapon, 28.00f, "سلاح Hot Zone ٢٨٪"));
        sb.AppendLine(Check(LootTier.Basic, LootCategory.Nothing, 14.58f, "فاضي Basic ١٤٫٥٨٪ — **موجود مش متصلح**"));
        sb.AppendLine(Check(LootTier.Basic, LootCategory.Helmet, 0.52f, "هيلمت Basic ٠٫٥٢٪"));
        sb.AppendLine(Check(LootTier.HotZone, LootCategory.Helmet, 3.00f, "هيلمت Hot Zone ٣٪"));

        sb.AppendLine($"LOOTTEST_END result={(allOk ? "PASS" : "FAIL")}");
        Debug.Log(sb.ToString());
    }

    static string Check(LootTier tier, LootCategory cat, float expected, string label)
    {
        float sum = LootTable.SumOf(tier);
        float normalized = sum > 0f ? expected * 100f / sum : 0f;

        var rng = new System.Random(777);
        int hit = 0, n = 200000;
        for (int i = 0; i < n; i++)
            if (LootTable.Roll(tier, rng).Category == cat) hit++;

        float measured = hit * 100f / n;
        bool ok = Mathf.Abs(measured - normalized) <= 0.4f;

        return $"LOOTTEST_CHECK {label} expected={normalized:F2}% measured={measured:F2}% {(ok ? "OK" : "FAIL")}";
    }
}
