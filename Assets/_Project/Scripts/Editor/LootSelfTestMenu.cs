// PATH: Assets/_Project/Scripts/Editor/LootSelfTestMenu.cs
// الأمر الواحد: **Awlamy ▸ Loot Self-Test**
// بيسحب ١٠٠٬٠٠٠ مرة لكل فئة ويطبع المقيس مقابل المطلوب في الكونسول.

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class LootSelfTestMenu
{
    [MenuItem("Awlamy/Loot Self-Test")]
    public static void Run()
    {
        LootSelfTest.Run(100000);
    }

    [MenuItem("Awlamy/Loot — اطبع مجموع كل فئة")]
    public static void PrintSums()
    {
        for (int t = 0; t < 4; t++)
        {
            var tier = (LootTier)t;
            Debug.Log($"LOOT_SUM {tier} = {LootTable.SumOf(tier):F2}%  rows={LootTable.Top.Length}");
        }
    }
}
#endif
