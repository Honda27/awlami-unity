// ItemDefinitions.cs — بيولّد تعريفات العناصر (Reshyl.Inventory.Item) كأصول في Resources/Items.
// من غيرها طاولة الغنائم بتطلع صفر عناصر، فالغنائم مش بتظهر في اللعب أصلاً.
// الأصول بتتعمل مرة واحدة؛ لو موجودة مش بتتلمس.
//
// سطور التحقق: ITEMS_OK n=… · ITEMS_SKIP

using System;
using Reshyl.Inventory;
using UnityEditor;
using UnityEngine;

public static class ItemDefinitions
{
    const string Folder = "Assets/Resources/Items";

    [MenuItem("Awlamy/تعريفات العناصر")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        try
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources", "Items");

            int made = 0, kept = 0;
            made += Make("awlamy.weapon.rifle", "بندقية أولامي", "سلاح أساسي — ضرر ٢٥، مدى ٦٠م", new Color(0.85f, 0.65f, 0.2f), 1, false, false, ref kept);
            made += Make("awlamy.armor.vest", "درع واقي", "درع صدر — يمتص ٥٠ ضرر", new Color(0.3f, 0.55f, 0.9f), 1, false, true, ref kept);
            made += Make("awlamy.coins.100", "١٠٠ عملة", "عملات اللعبة", new Color(1f, 0.85f, 0.2f), 999, true, false, ref kept);
            made += Make("awlamy.boost.speed", "تعزيز سرعة", "سرعة +٢٠٪ لمدة ٣٠ ثانية", new Color(0.35f, 0.9f, 0.5f), 5, true, false, ref kept);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int total = AssetDatabase.FindAssets("t:Item", new[] { Folder }).Length;
            Debug.Log($"ITEMS_OK made={made} kept={kept} total_in_resources={total} folder={Folder}");
        }
        catch (Exception e) { Debug.Log("ITEMS_FAIL :: " + e.GetType().Name + " " + e.Message); }
    }

    static int Make(string id, string name, string desc, Color color, int stack, bool usable, bool equippable, ref int kept)
    {
        string path = $"{Folder}/{id.Replace('.', '_')}.asset";
        Item existing = null;
        try { existing = AssetDatabase.LoadAssetAtPath<Item>(path); }
        catch (System.Exception e)
        {
            // ٢ يناير: أصل متسلسل بنسخة Item قديمة بيرمي «different serialization layout»
            // وقت التحميل. بنعيد توليده بنفس المسار بدل ما البناء يقع.
            Debug.LogWarning("ITEMS_STALE_ASSET path=" + path + " reason=" + e.GetType().Name + ": " + e.Message);
        }
        if (existing != null) { kept++; return 0; }

        var item = ScriptableObject.CreateInstance<Item>();
        item.id = id;
        item.displayName = name;
        item.description = desc;
        item.color = color;
        item.stackLimit = stack;
        item.isUsable = usable;
        item.isEquippable = equippable;
        AssetDatabase.CreateAsset(item, path);
        return 1;
    }
}
