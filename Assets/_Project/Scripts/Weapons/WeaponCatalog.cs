// PATH: Assets/_Project/Scripts/Weapons/WeaponCatalog.cs
// بيتحقق منه: ١٢ سلاح بأرقام جودت بالنص (character.gd:7-19)، وتحويل الفاصل الزمني لمعدل إطارات/ثانية.
using System;

/// <summary>
/// كتالوج الأسلحة — كل رقم جاي من awlami-zone-src/scripts/character.gd مع رقم سطره.
/// ملاحظة تحويل: جودت بيخزّن "rate" = الفاصل بين الطلقتين بالثواني.
/// Unity WeaponBase.FireRate = طلقات في الثانية. التحويل: FireRate = 1 / rate.
/// </summary>
public static class WeaponCatalog
{
    public sealed class Spec
    {
        public string Id;
        public string Title;
        public string Source;        // character.gd:السطر
        public int Mag;
        public float Damage;
        public float SecondsPerShot; // "rate" في المصدر
        public float Spread;
        public float ReloadSeconds;
        public bool Automatic;
        public float AimFov;
        public float Kick;
        public float BarrelLength;
        public float PrimeMeters;    // ضرر كامل لحد هنا
        public float EndMeters;      // أقل ضرر عند هنا (0 = مش موجود في المصدر)

        /// <summary>عدد الطلقات في الضغطة الواحدة. ١ للرصاصة، ٨ للشوزن.</summary>
        public int ProjectilesPerShot = 1;

        public float FireRatePerSecond => SecondsPerShot <= 0f ? 1f : 1f / SecondsPerShot;
        public float Range => EndMeters > 0f ? EndMeters : PrimeMeters * 4f;
    }

    /// <summary>أرضية تناقص الضرر — character.gd:59 FALLOFF_FLOOR = 0.5</summary>
    public const float FalloffFloor = 0.5f;

    public static readonly Spec[] All =
    {
        new Spec { Id="pistol", Title="مسدس",        Source="character.gd:7",  Mag=15, Damage=18f, SecondsPerShot=0.28f, Spread=2.0f, ReloadSeconds=1.4f, Automatic=false, AimFov=55f, Kick=0.02f,  BarrelLength=0.5f,  PrimeMeters=15f,  EndMeters=0f },
        new Spec { Id="akm",    Title="AKM",         Source="character.gd:9",  Mag=30, Damage=47f, SecondsPerShot=0.100f,Spread=1.8f, ReloadSeconds=2.4f, Automatic=true,  AimFov=48f, Kick=0.016f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="m416",   Title="M416",        Source="character.gd:10", Mag=30, Damage=40f, SecondsPerShot=0.086f,Spread=1.4f, ReloadSeconds=2.1f, Automatic=true,  AimFov=48f, Kick=0.011f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="scarl",  Title="SCAR-L",      Source="character.gd:11", Mag=30, Damage=40f, SecondsPerShot=0.096f,Spread=1.5f, ReloadSeconds=2.2f, Automatic=true,  AimFov=48f, Kick=0.012f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="g36c",   Title="G36C",        Source="character.gd:12", Mag=30, Damage=40f, SecondsPerShot=0.086f,Spread=1.5f, ReloadSeconds=2.1f, Automatic=true,  AimFov=48f, Kick=0.011f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="qbz95",  Title="QBZ95",       Source="character.gd:13", Mag=30, Damage=40f, SecondsPerShot=0.092f,Spread=1.5f, ReloadSeconds=2.2f, Automatic=true,  AimFov=48f, Kick=0.012f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="ace32",  Title="ACE32",       Source="character.gd:14", Mag=30, Damage=42f, SecondsPerShot=0.086f,Spread=1.5f, ReloadSeconds=2.2f, Automatic=true,  AimFov=48f, Kick=0.013f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="beryl",  Title="Beryl M762",  Source="character.gd:15", Mag=30, Damage=45f, SecondsPerShot=0.086f,Spread=1.7f, ReloadSeconds=2.4f, Automatic=true,  AimFov=48f, Kick=0.015f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="mutant", Title="Mk47 Mutant", Source="character.gd:16", Mag=20, Damage=49f, SecondsPerShot=0.100f,Spread=1.3f, ReloadSeconds=2.3f, Automatic=false, AimFov=48f, Kick=0.018f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="ar",     Title="AR",          Source="character.gd:17", Mag=30, Damage=40f, SecondsPerShot=0.11f, Spread=1.6f, ReloadSeconds=2.2f, Automatic=true,  AimFov=48f, Kick=0.012f, BarrelLength=1.0f,  PrimeMeters=60f,  EndMeters=445f },
        new Spec { Id="smg",    Title="SMG",         Source="character.gd:18", Mag=25, Damage=17f, SecondsPerShot=0.075f,Spread=2.6f, ReloadSeconds=1.8f, Automatic=true,  AimFov=55f, Kick=0.008f, BarrelLength=0.7f,  PrimeMeters=25f,  EndMeters=0f },
        new Spec { Id="sniper", Title="قناصة",       Source="character.gd:19", Mag=5,  Damage=85f, SecondsPerShot=1.3f,  Spread=0.2f, ReloadSeconds=3.0f, Automatic=false, AimFov=18f, Kick=0.07f,  BarrelLength=1.45f, PrimeMeters=100f, EndMeters=0f },
    };

    public static Spec Get(string id)
    {
        for (int i = 0; i < All.Length; i++)
            if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase)) return All[i];
        return null;
    }

    /// <summary>منحنى الضرر — character.gd:40-51. كامل لحد prime، بعدها نزول خطي لأرضية 0.5 عند end.</summary>
    public static float DamageAt(Spec spec, float meters)
    {
        if (spec == null) return 0f;
        float prime = Math.Max(1f, spec.PrimeMeters);
        if (meters <= prime) return spec.Damage;

        float end = spec.EndMeters > 0f ? spec.EndMeters : prime * 4f;
        if (end <= prime) end = prime * 4f;

        float t = Clamp01((meters - prime) / (end - prime));
        float f = 1f + (FalloffFloor - 1f) * t;   // lerp(1, floor, t)
        return spec.Damage * f;
    }

    private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

    /// <summary>بيطبّق أرقام السلاح على مكوّن WeaponBase الموجود.</summary>
    public static void Apply(Spec spec, WeaponBase weapon)
    {
        if (spec == null || weapon == null) return;
        weapon.Damage = (int)Math.Round(spec.Damage);
        weapon.FireRate = spec.FireRatePerSecond;
        weapon.MagSize = spec.Mag;
        weapon.ReloadTime = spec.ReloadSeconds;
        weapon.Range = spec.Range;

        // الـ٧ اللي كانوا بيتحسبوا ومحدش بيقراهم
        weapon.Spread = spec.Spread;
        weapon.RecoilKick = spec.Kick;
        weapon.Automatic = spec.Automatic;
        weapon.AimFov = spec.AimFov;
        weapon.BarrelLength = spec.BarrelLength;
        weapon.PrimeMeters = spec.PrimeMeters;
        weapon.EndMeters = spec.EndMeters;
        weapon.ProjectilesPerShot = spec.ProjectilesPerShot;
    }
}
