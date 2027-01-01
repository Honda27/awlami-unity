// PATH: Assets/_Project/Scripts/Loot/ItemCatalog.cs
// بيتحقق منه: ١٩ عنصر (٣ علاج · درع · خوذة · شنطة · سكوب · ١٢ ذخيرة) بأرقام جودت ورقم السطر.
using System;

/// <summary>
/// كتالوج العناصر — كل رقم من awlami-zone-src/scripts/character.gd وmain.gd مع سطره.
/// </summary>
public static class ItemCatalog
{
    public enum Kind { Heal = 0, Armor = 1, Helmet = 2, Bag = 3, Scope = 4, Ammo = 5 }

    public sealed class Spec
    {
        public string Id;
        public string Title;
        public string Source;
        public Kind Kind;

        // علاج
        public float HealAmount;
        public float CastSeconds;
        public float HealCap;

        // ذخيرة
        public int StackSize;

        // سعة/تكبير — قيم من المصدر
        public int[] Levels;
    }

    /// <summary>character.gd:73 — معامل تقليل الضرر لكل مستوى درع</summary>
    public static readonly float[] ArmorReduce = { 0.0f, 0.30f, 0.40f, 0.55f };

    /// <summary>character.gd:105 — سعات الشنطة (رصاصة = 1 · علاج = 20)</summary>
    public static readonly int[] BagCapacity = { 60, 60, 120, 200 };

    /// <summary>character.gd:104 — مضاعف التكبير لكل مستوى سكوب</summary>
    public static readonly float[] ScopeZoom = { 1.0f, 1.15f, 1.8f, 3.2f };

    /// <summary>character.gd:106 — تكلفة العلاج الواحد في سعة الشنطة</summary>
    public const int HealCostUnits = 20;

    public static readonly Spec[] All =
    {
        new Spec { Id="bandage",   Title="ضمادة",        Source="character.gd:93", Kind=Kind.Heal, HealAmount=15f,  CastSeconds=2f, HealCap=75f },
        new Spec { Id="firstaid",  Title="إسعاف",        Source="character.gd:94", Kind=Kind.Heal, HealAmount=40f,  CastSeconds=4f, HealCap=100f },
        new Spec { Id="medkit",    Title="عدة طبية",     Source="character.gd:95", Kind=Kind.Heal, HealAmount=100f, CastSeconds=6f, HealCap=100f },
        new Spec { Id="armor",     Title="درع",          Source="character.gd:73", Kind=Kind.Armor },
        new Spec { Id="helmet",    Title="خوذة",         Source="main.gd:2321-2323", Kind=Kind.Helmet },
        new Spec { Id="bag",       Title="شنطة",         Source="character.gd:105", Kind=Kind.Bag, Levels=BagCapacity },
        new Spec { Id="scope",     Title="سكوب",         Source="character.gd:104", Kind=Kind.Scope, Levels=new[]{1,2,3} },
        new Spec { Id="ammo_556",  Title="ذخيرة 5.56",   Source="character.gd:23", Kind=Kind.Ammo, StackSize=30 },
        new Spec { Id="ammo_762",  Title="ذخيرة 7.62",   Source="character.gd:24", Kind=Kind.Ammo, StackSize=30 },
        new Spec { Id="ammo_9mm",  Title="ذخيرة 9mm",    Source="character.gd:25", Kind=Kind.Ammo, StackSize=30 },
        new Spec { Id="ammo_45",   Title="ذخيرة .45",    Source="character.gd:26", Kind=Kind.Ammo, StackSize=30 },
        new Spec { Id="ammo_12g",  Title="ذخيرة شوزن",   Source="character.gd:27", Kind=Kind.Ammo, StackSize=12 },
        new Spec { Id="ammo_300",  Title="ذخيرة .300",   Source="character.gd:28", Kind=Kind.Ammo, StackSize=10 },
        new Spec { Id="ammo_50",   Title="ذخيرة .50",    Source="character.gd:29", Kind=Kind.Ammo, StackSize=10 },
        new Spec { Id="ammo_40mm", Title="قنبلة 40مم",   Source="character.gd:30", Kind=Kind.Ammo, StackSize=6 },
        new Spec { Id="ammo_60mm", Title="قذيفة هاون",   Source="character.gd:31", Kind=Kind.Ammo, StackSize=4 },
        new Spec { Id="ammo_arrow",Title="سهم",          Source="character.gd:32", Kind=Kind.Ammo, StackSize=12 },
        new Spec { Id="ammo_flare",Title="صاروخ إشارة",  Source="character.gd:33", Kind=Kind.Ammo, StackSize=3 },
        new Spec { Id="ammo_4570", Title="ذخيرة .45-70", Source="character.gd:34", Kind=Kind.Ammo, StackSize=10 },
    };

    public static Spec Get(string id)
    {
        for (int i = 0; i < All.Length; i++)
            if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase)) return All[i];
        return null;
    }

    /// <summary>الضرر بعد تقليل الدرع — المستوى ١..٣ (0 = بدون درع).</summary>
    public static float ApplyArmor(float damage, int armorLevel)
    {
        int lvl = armorLevel < 0 ? 0 : (armorLevel > 3 ? 3 : armorLevel);
        return damage * (1f - ArmorReduce[lvl]);
    }

    /// <summary>سعة الشنطة لمستوى معين.</summary>
    public static int CapacityFor(int bagLevel)
    {
        int lvl = bagLevel < 0 ? 0 : (bagLevel > 3 ? 3 : bagLevel);
        return BagCapacity[lvl];
    }
}
