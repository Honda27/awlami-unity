// PATH: Assets/_Project/Scripts/Weapons/WeaponCatalog.cs  (v2 — ٢٩ سلاح · ٧ فئات)
//
// المصدر: WEAPONS-BY-CLASS-01 (٢٩/٢٩ سلاح · ٧/٧ فئة · ١٣ عمود لكل سلاح).
// القديم كان ١٢ سلاح من مصدر Godot. ده كتالوج Apex كامل.
//
// تلات تحويلات لازمة، وكلها مكتوبة هنا مش في المستند:
//   ١. RPM → SecondsPerShot = 60 / RPM   (محركنا بياخد الفاصل، مش المعدل)
//   ٢. سرعة الطلقة → BulletSpeedMps = Units × 0.0254
//   ٣. المخزن والريلود → ٥ مستويات لكل سلاح، والقيمة الأساسية = المستوى ١
//
// سطور التحقق: WCAT_READY · WCAT_GET · WCAT_TTK · WCAT_SPEED

using System;
using System.Collections.Generic;
using UnityEngine;

public enum WeaponClass { AR = 0, SMG = 1, LMG = 2, Marksman = 3, Sniper = 4, Shotgun = 5, Pistol = 6 }

public static class WeaponCatalog
{
    /// <summary>وحدة سرعة الطلقة في المصدر = بوصة. ١ بوصة = ٠٫٠٢٥٤ متر.</summary>
    public const float UnitsToMeters = 0.0254f;

    public sealed class Spec
    {
        public string Id;
        public string Title;
        public string Source;
        public WeaponClass Class;
        public string Mode;              // الوضع زي ما هو مكتوب في المصدر

        // ── الضرر ────────────────────────────────────────────────
        public float Damage;             // الجسم
        public float HeadshotDamage;     // الرأس
        public float HeadshotDamageAlt;  // الرأس بالهيلمت (0 = مفيش فرق)
        public float LegDamage;          // الرجل
        public int ProjectilesPerShot = 1;   // ٨ للشوزن

        // ── المعدل ───────────────────────────────────────────────
        public float SourceRpm;          // RPM من المصدر
        public float SecondsPerShot;     // 60 / RPM
        public bool Automatic;
        public float FireRatePerSecond => SecondsPerShot <= 0f ? 1f : 1f / SecondsPerShot;

        // ── المخزن والريلود (٥ مستويات) ───────────────────────────
        public int Mag;
        public int[] MagByLevel = new int[5];
        public float ReloadSeconds;      // تكتيكي — المستوى ١
        public float FullReloadSeconds;  // كامل — المستوى ١
        public float[] ReloadTacticalByLevel = new float[5];
        public float[] ReloadFullByLevel = new float[5];

        // ── الطلقة ───────────────────────────────────────────────
        public float BulletSpeedUnits;   // من المصدر
        public float BulletSpeedMps => BulletSpeedUnits * UnitsToMeters;

        // ── السلوك (بتاعنا — مش من المرجع) ───────────────────────
        public float Spread;
        public float AimFov;
        public float Kick;
        public float BarrelLength;
        public float PrimeMeters;
        public float EndMeters;

        // ── من المرجع — للتحقق ───────────────────────────────────
        public float SourceTtkBody;
        public float SourceTtkHead;

        public float Range => EndMeters > 0f ? EndMeters : PrimeMeters * 4f;

        public int MagAt(int level) => MagByLevel[Math.Max(0, Math.Min(4, level - 1))];
        public float ReloadAt(int level) => ReloadTacticalByLevel[Math.Max(0, Math.Min(4, level - 1))];
        public float FullReloadAt(int level) => ReloadFullByLevel[Math.Max(0, Math.Min(4, level - 1))];
    }

    public const float FalloffFloor = 0.5f;

    public static readonly Spec[] All =
    {
        new Spec {
            Id="havoc", Title="HAVOC Rifle", Class=WeaponClass.AR, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=672f,
            Mag=18, MagByLevel=new[]{18, 21, 25, 29, 35},
            ReloadSeconds=3.2f, FullReloadSeconds=3.2f,
            ReloadTacticalByLevel=new[]{3.2f, 3.09f, 2.99f, 2.88f, 4.32f}, ReloadFullByLevel=new[]{3.2f, 3.09f, 2.99f, 2.88f, 4.32f},
            Damage=20f, HeadshotDamage=26f, HeadshotDamageAlt=0f, LegDamage=15f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=30500f,
            SecondsPerShot=0.0893f,
            Spread=1.5f, AimFov=48f, Kick=0.012f, BarrelLength=1f,
            PrimeMeters=60f, EndMeters=445f, Automatic=true,
            SourceTtkBody=0.36f, SourceTtkHead=0.27f,
        },
        new Spec {
            Id="flatline", Title="VK-47 Flatline", Class=WeaponClass.AR, Mode="Auto Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=600f,
            Mag=19, MagByLevel=new[]{19, 23, 27, 29, 35},
            ReloadSeconds=2.4f, FullReloadSeconds=3.1f,
            ReloadTacticalByLevel=new[]{2.4f, 2.32f, 2.24f, 2.16f, 3.24f}, ReloadFullByLevel=new[]{3.1f, 3f, 2.89f, 2.79f, 4.19f},
            Damage=20f, HeadshotDamage=26f, HeadshotDamageAlt=0f, LegDamage=15f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=24000f,
            SecondsPerShot=0.1000f,
            Spread=1.5f, AimFov=48f, Kick=0.012f, BarrelLength=1f,
            PrimeMeters=60f, EndMeters=445f, Automatic=false,
            SourceTtkBody=0.4f, SourceTtkHead=0.3f,
        },
        new Spec {
            Id="hemlok", Title="Hemlok Burst AR", Class=WeaponClass.AR, Mode="Burst (3) Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=406f,
            Mag=21, MagByLevel=new[]{21, 24, 27, 30, 36},
            ReloadSeconds=2.4f, FullReloadSeconds=2.85f,
            ReloadTacticalByLevel=new[]{2.4f, 2.32f, 2.24f, 2.16f, 3.24f}, ReloadFullByLevel=new[]{2.85f, 2.76f, 2.66f, 2.57f, 3.85f},
            Damage=21f, HeadshotDamage=29f, HeadshotDamageAlt=35f, LegDamage=16f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=27500f,
            SecondsPerShot=0.1478f,
            Spread=1.5f, AimFov=48f, Kick=0.012f, BarrelLength=1f,
            PrimeMeters=60f, EndMeters=445f, Automatic=false,
            SourceTtkBody=0.44f, SourceTtkHead=0.38f,
        },
        new Spec {
            Id="r301", Title="R-301 Carbine", Class=WeaponClass.AR, Mode="Auto Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=810f,
            Mag=21, MagByLevel=new[]{21, 23, 28, 31, 37},
            ReloadSeconds=2.4f, FullReloadSeconds=3.2f,
            ReloadTacticalByLevel=new[]{2.4f, 2.32f, 2.24f, 2.16f, 3.24f}, ReloadFullByLevel=new[]{3.2f, 3.09f, 2.99f, 2.88f, 4.32f},
            Damage=15f, HeadshotDamage=20f, HeadshotDamageAlt=23f, LegDamage=11f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=29000f,
            SecondsPerShot=0.0741f,
            Spread=1.5f, AimFov=48f, Kick=0.012f, BarrelLength=1f,
            PrimeMeters=60f, EndMeters=445f, Automatic=false,
            SourceTtkBody=0.44f, SourceTtkHead=0.3f,
        },
        new Spec {
            Id="nemesis", Title="Nemesis Burst AR", Class=WeaponClass.AR, Mode="Automatic Burst (4)",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=451f,
            Mag=16, MagByLevel=new[]{16, 20, 24, 28, 32},
            ReloadSeconds=2.7f, FullReloadSeconds=3f,
            ReloadTacticalByLevel=new[]{2.7f, 2.61f, 2.52f, 2.43f, 3.65f}, ReloadFullByLevel=new[]{3f, 2.9f, 2.8f, 2.7f, 4.05f},
            Damage=17f, HeadshotDamage=22f, HeadshotDamageAlt=27f, LegDamage=13f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=31000f,
            SecondsPerShot=0.1330f,
            Spread=1.5f, AimFov=48f, Kick=0.012f, BarrelLength=1f,
            PrimeMeters=60f, EndMeters=445f, Automatic=true,
            SourceTtkBody=0.4f, SourceTtkHead=0.35f,
        },
        new Spec {
            Id="alternator", Title="Alternator SMG", Class=WeaponClass.SMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=600f,
            Mag=18, MagByLevel=new[]{18, 20, 22, 26, 32},
            ReloadSeconds=1.9f, FullReloadSeconds=2.23f,
            ReloadTacticalByLevel=new[]{1.9f, 1.84f, 1.77f, 1.71f, 2.75f}, ReloadFullByLevel=new[]{2.23f, 2.16f, 2.08f, 2.01f, 3.23f},
            Damage=18f, HeadshotDamage=23f, HeadshotDamageAlt=18f, LegDamage=14f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=19000f,
            SecondsPerShot=0.1000f,
            Spread=2.4f, AimFov=55f, Kick=0.008f, BarrelLength=0.7f,
            PrimeMeters=25f, EndMeters=0f, Automatic=true,
            SourceTtkBody=0.5f, SourceTtkHead=0.4f,
        },
        new Spec {
            Id="prowler", Title="Prowler Burst PDW", Class=WeaponClass.SMG, Mode="Burst (5)",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=641f,
            Mag=20, MagByLevel=new[]{20, 25, 30, 35, 40},
            ReloadSeconds=2f, FullReloadSeconds=2.6f,
            ReloadTacticalByLevel=new[]{2f, 1.93f, 1.87f, 1.8f, 2.9f}, ReloadFullByLevel=new[]{2.6f, 2.51f, 2.43f, 2.34f, 3.77f},
            Damage=16f, HeadshotDamage=20f, HeadshotDamageAlt=0f, LegDamage=13f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=18000f,
            SecondsPerShot=0.0936f,
            Spread=2.4f, AimFov=55f, Kick=0.008f, BarrelLength=0.7f,
            PrimeMeters=25f, EndMeters=0f, Automatic=false,
            SourceTtkBody=0.47f, SourceTtkHead=0.19f,
        },
        new Spec {
            Id="r99", Title="R-99 SMG", Class=WeaponClass.SMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=1080f,
            Mag=18, MagByLevel=new[]{18, 21, 24, 27, 33},
            ReloadSeconds=1.8f, FullReloadSeconds=2.45f,
            ReloadTacticalByLevel=new[]{1.8f, 1.74f, 1.68f, 1.62f, 2.61f}, ReloadFullByLevel=new[]{2.45f, 2.37f, 2.29f, 2.21f, 3.55f},
            Damage=12f, HeadshotDamage=15f, HeadshotDamageAlt=0f, LegDamage=10f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=19000f,
            SecondsPerShot=0.0556f,
            Spread=2.4f, AimFov=55f, Kick=0.008f, BarrelLength=0.7f,
            PrimeMeters=25f, EndMeters=0f, Automatic=true,
            SourceTtkBody=0.44f, SourceTtkHead=0.33f,
        },
        new Spec {
            Id="volt", Title="Volt SMG", Class=WeaponClass.SMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=720f,
            Mag=20, MagByLevel=new[]{20, 22, 24, 27, 32},
            ReloadSeconds=2f, FullReloadSeconds=2.5f,
            ReloadTacticalByLevel=new[]{2f, 1.93f, 1.87f, 1.8f, 2.9f}, ReloadFullByLevel=new[]{2.5f, 2.42f, 2.33f, 2.25f, 3.62f},
            Damage=16f, HeadshotDamage=20f, HeadshotDamageAlt=0f, LegDamage=13f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=20000f,
            SecondsPerShot=0.0833f,
            Spread=2.4f, AimFov=55f, Kick=0.008f, BarrelLength=0.7f,
            PrimeMeters=25f, EndMeters=0f, Automatic=true,
            SourceTtkBody=0.5f, SourceTtkHead=0.33f,
        },
        new Spec {
            Id="car", Title="C.A.R. SMG", Class=WeaponClass.SMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=930f,
            Mag=20, MagByLevel=new[]{20, 23, 26, 30, 36},
            ReloadSeconds=1.83f, FullReloadSeconds=2.53f,
            ReloadTacticalByLevel=new[]{1.83f, 1.77f, 1.71f, 1.65f, 2f}, ReloadFullByLevel=new[]{2.53f, 2.45f, 2.36f, 2.28f, 2f},
            Damage=13f, HeadshotDamage=16f, HeadshotDamageAlt=0f, LegDamage=10f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=18000f,
            SecondsPerShot=0.0645f,
            Spread=2.4f, AimFov=55f, Kick=0.008f, BarrelLength=0.7f,
            PrimeMeters=25f, EndMeters=0f, Automatic=true,
            SourceTtkBody=0.45f, SourceTtkHead=0.39f,
        },
        new Spec {
            Id="devotion", Title="Devotion LMG", Class=WeaponClass.LMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=300f,
            Mag=36, MagByLevel=new[]{36, 40, 44, 48, 58},
            ReloadSeconds=3.2f, FullReloadSeconds=4.1f,
            ReloadTacticalByLevel=new[]{3.2f, 3.09f, 2.99f, 2.88f, 4.16f}, ReloadFullByLevel=new[]{4.1f, 3.96f, 3.83f, 3.69f, 5.33f},
            Damage=16f, HeadshotDamage=20f, HeadshotDamageAlt=24f, LegDamage=14f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=33500f,
            SecondsPerShot=0.2000f,
            Spread=1.8f, AimFov=48f, Kick=0.018f, BarrelLength=1.2f,
            PrimeMeters=70f, EndMeters=500f, Automatic=true,
            SourceTtkBody=0.4f, SourceTtkHead=0.27f,
        },
        new Spec {
            Id="lstar", Title="L-STAR EMG", Class=WeaponClass.LMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=600f,
            Mag=24, MagByLevel=new[]{24, 26, 28, 30, 34},
            ReloadSeconds=3.26f, FullReloadSeconds=3.26f,
            ReloadTacticalByLevel=new[]{3.26f, 3.15f, 3.04f, 2.93f, 4.24f}, ReloadFullByLevel=new[]{3.26f, 3.15f, 3.04f, 2.93f, 4.24f},
            Damage=19f, HeadshotDamage=24f, HeadshotDamageAlt=0f, LegDamage=16f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=24000f,
            SecondsPerShot=0.1000f,
            Spread=1.8f, AimFov=48f, Kick=0.018f, BarrelLength=1.2f,
            PrimeMeters=70f, EndMeters=500f, Automatic=true,
            SourceTtkBody=0.5f, SourceTtkHead=0.4f,
        },
        new Spec {
            Id="spitfire", Title="M600 Spitfire", Class=WeaponClass.LMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=540f,
            Mag=35, MagByLevel=new[]{35, 40, 45, 50, 60},
            ReloadSeconds=3.4f, FullReloadSeconds=4.2f,
            ReloadTacticalByLevel=new[]{3.4f, 3.29f, 3.17f, 3.06f, 4.42f}, ReloadFullByLevel=new[]{4.2f, 4.06f, 3.92f, 3.78f, 5.46f},
            Damage=21f, HeadshotDamage=26f, HeadshotDamageAlt=32f, LegDamage=18f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=27500f,
            SecondsPerShot=0.1111f,
            Spread=1.8f, AimFov=48f, Kick=0.018f, BarrelLength=1.2f,
            PrimeMeters=70f, EndMeters=500f, Automatic=true,
            SourceTtkBody=0.44f, SourceTtkHead=0.33f,
        },
        new Spec {
            Id="rampage", Title="Rampage LMG", Class=WeaponClass.LMG, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=300f,
            Mag=28, MagByLevel=new[]{28, 32, 34, 40, 48},
            ReloadSeconds=3.1f, FullReloadSeconds=4f,
            ReloadTacticalByLevel=new[]{3.1f, 3f, 2.89f, 2.79f, 4.03f}, ReloadFullByLevel=new[]{4f, 3.87f, 3.73f, 3.6f, 5.2f},
            Damage=29f, HeadshotDamage=36f, HeadshotDamageAlt=44f, LegDamage=25f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=26500f,
            SecondsPerShot=0.2000f,
            Spread=1.8f, AimFov=48f, Kick=0.018f, BarrelLength=1.2f,
            PrimeMeters=70f, EndMeters=500f, Automatic=true,
            SourceTtkBody=0.6f, SourceTtkHead=0.4f,
        },
        new Spec {
            Id="g7", Title="G7 Scout", Class=WeaponClass.Marksman, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=246f,
            Mag=10, MagByLevel=new[]{10, 12, 14, 16, 20},
            ReloadSeconds=2.4f, FullReloadSeconds=3f,
            ReloadTacticalByLevel=new[]{2.4f, 2.32f, 2.24f, 2.16f, 3.24f}, ReloadFullByLevel=new[]{3f, 2.9f, 2.8f, 2.7f, 4.05f},
            Damage=33f, HeadshotDamage=48f, HeadshotDamageAlt=57f, LegDamage=25f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=29000f,
            SecondsPerShot=0.2439f,
            Spread=0.8f, AimFov=32f, Kick=0.03f, BarrelLength=1.2f,
            PrimeMeters=120f, EndMeters=0f, Automatic=false,
            SourceTtkBody=0.73f, SourceTtkHead=0.49f,
        },
        new Spec {
            Id="tripletake", Title="Triple Take", Class=WeaponClass.Marksman, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=108f,
            Mag=6, MagByLevel=new[]{6, 7, 9, 10, 12},
            ReloadSeconds=2.6f, FullReloadSeconds=3.4f,
            ReloadTacticalByLevel=new[]{2.6f, 2.51f, 2.43f, 2.34f, 3.51f}, ReloadFullByLevel=new[]{3.4f, 3.29f, 3.17f, 3.06f, 4.59f},
            Damage=22f, HeadshotDamage=33f, HeadshotDamageAlt=3f, LegDamage=20f,
            ProjectilesPerShot=3,
            BulletSpeedUnits=31000f,
            SecondsPerShot=0.5556f,
            Spread=0.8f, AimFov=32f, Kick=0.03f, BarrelLength=1.2f,
            PrimeMeters=120f, EndMeters=0f, Automatic=false,
            SourceTtkBody=0.56f, SourceTtkHead=0.56f,
        },
        new Spec {
            Id="repeater3030", Title="30-30 Repeater", Class=WeaponClass.Marksman, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=139f,
            Mag=10, MagByLevel=new[]{10, 10, 10, 10, 10},
            ReloadSeconds=3f, FullReloadSeconds=3f,
            ReloadTacticalByLevel=new[]{3f, 3f, 3f, 3f, 3f}, ReloadFullByLevel=new[]{3f, 3f, 3f, 3f, 3f},
            Damage=51f, HeadshotDamage=71f, HeadshotDamageAlt=100f, LegDamage=43f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=28000f,
            SecondsPerShot=0.4317f,
            Spread=0.8f, AimFov=32f, Kick=0.03f, BarrelLength=1.2f,
            PrimeMeters=120f, EndMeters=0f, Automatic=false,
            SourceTtkBody=0.43f, SourceTtkHead=0.43f,
        },
        new Spec {
            Id="bocek", Title="Bocek Compound Bow", Class=WeaponClass.Marksman, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=150f,
            Mag=40, MagByLevel=new[]{40, 40, 40, 40, 40},
            ReloadSeconds=0f, FullReloadSeconds=0f,
            ReloadTacticalByLevel=new[]{0f, 0f, 0f, 0f, 0f}, ReloadFullByLevel=new[]{0f, 0f, 0f, 0f, 0f},
            Damage=35f, HeadshotDamage=53f, HeadshotDamageAlt=90f, LegDamage=28f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=10000f,
            SecondsPerShot=0.4000f,
            Spread=0.8f, AimFov=32f, Kick=0.03f, BarrelLength=1.2f,
            PrimeMeters=120f, EndMeters=0f, Automatic=false,
            SourceTtkBody=0.8f, SourceTtkHead=0.4f,
        },
        new Spec {
            Id="charge", Title="Charge Rifle", Class=WeaponClass.Sniper, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=37f,
            Mag=6, MagByLevel=new[]{6, 7, 8, 9, 11},
            ReloadSeconds=3.5f, FullReloadSeconds=4.6f,
            ReloadTacticalByLevel=new[]{3.5f, 3.38f, 3.27f, 3.15f, 4.55f}, ReloadFullByLevel=new[]{4.6f, 4.45f, 4.29f, 4.14f, 5.98f},
            Damage=75f, HeadshotDamage=135f, HeadshotDamageAlt=198f, LegDamage=68f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=33999f,
            SecondsPerShot=1.6216f,
            Spread=0.2f, AimFov=18f, Kick=0.07f, BarrelLength=1.45f,
            PrimeMeters=150f, EndMeters=0f, Automatic=false,
            SourceTtkBody=1.62f, SourceTtkHead=0f,
        },
        new Spec {
            Id="longbow", Title="Longbow DMR", Class=WeaponClass.Sniper, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=78f,
            Mag=6, MagByLevel=new[]{6, 8, 10, 12, 14},
            ReloadSeconds=2.66f, FullReloadSeconds=3.66f,
            ReloadTacticalByLevel=new[]{2.66f, 2.57f, 2.48f, 2.39f, 3.46f}, ReloadFullByLevel=new[]{3.66f, 3.54f, 3.41f, 3.29f, 4.76f},
            Damage=60f, HeadshotDamage=108f, HeadshotDamageAlt=0f, LegDamage=48f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=31000f,
            SecondsPerShot=0.7692f,
            Spread=0.2f, AimFov=18f, Kick=0.07f, BarrelLength=1.45f,
            PrimeMeters=150f, EndMeters=0f, Automatic=false,
            SourceTtkBody=0.77f, SourceTtkHead=0f,
        },
        new Spec {
            Id="kraber", Title="Kraber .50-Cal Sniper", Class=WeaponClass.Sniper, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=25f,
            Mag=4, MagByLevel=new[]{4, 4, 4, 4, 4},
            ReloadSeconds=3.2f, FullReloadSeconds=4.3f,
            ReloadTacticalByLevel=new[]{3.2f, 3.2f, 3.2f, 3.2f, 3.2f}, ReloadFullByLevel=new[]{4.3f, 4.3f, 4.3f, 4.3f, 4.3f},
            Damage=150f, HeadshotDamage=210f, HeadshotDamageAlt=0f, LegDamage=120f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=29500f,
            SecondsPerShot=2.4000f,
            Spread=0.2f, AimFov=18f, Kick=0.07f, BarrelLength=1.45f,
            PrimeMeters=150f, EndMeters=0f, Automatic=false,
            SourceTtkBody=0f, SourceTtkHead=0f,
        },
        new Spec {
            Id="sentinel", Title="Sentinel", Class=WeaponClass.Sniper, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=37f,
            Mag=4, MagByLevel=new[]{4, 5, 6, 7, 9},
            ReloadSeconds=3f, FullReloadSeconds=4f,
            ReloadTacticalByLevel=new[]{3f, 2.9f, 2.8f, 2.7f, 3.9f}, ReloadFullByLevel=new[]{4f, 3.87f, 3.73f, 3.6f, 5.2f},
            Damage=70f, HeadshotDamage=126f, HeadshotDamageAlt=158f, LegDamage=63f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=31000f,
            SecondsPerShot=1.6216f,
            Spread=0.2f, AimFov=18f, Kick=0.07f, BarrelLength=1.45f,
            PrimeMeters=150f, EndMeters=0f, Automatic=false,
            SourceTtkBody=1.6f, SourceTtkHead=0f,
        },
        new Spec {
            Id="eva8", Title="EVA-8 Auto", Class=WeaponClass.Shotgun, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=168f,
            Mag=8, MagByLevel=new[]{8, 8, 8, 8, 8},
            ReloadSeconds=2.3f, FullReloadSeconds=2.5f,
            ReloadTacticalByLevel=new[]{2.3f, 2.22f, 2.15f, 2.07f, 2.07f}, ReloadFullByLevel=new[]{2.5f, 2.42f, 2.33f, 2.25f, 2.25f},
            Damage=7f, HeadshotDamage=7f, HeadshotDamageAlt=8f, LegDamage=7f,
            ProjectilesPerShot=8,
            BulletSpeedUnits=16000f,
            SecondsPerShot=0.3571f,
            Spread=5f, AimFov=55f, Kick=0.05f, BarrelLength=0.6f,
            PrimeMeters=12f, EndMeters=40f, Automatic=true,
            SourceTtkBody=0.36f, SourceTtkHead=0.36f,
        },
        new Spec {
            Id="mastiff", Title="Mastiff Shotgun", Class=WeaponClass.Shotgun, Mode="Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=66f,
            Mag=5, MagByLevel=new[]{5, 5, 5, 5, 5},
            ReloadSeconds=4f, FullReloadSeconds=4f,
            ReloadTacticalByLevel=new[]{4f, 4f, 4f, 4f, 4f}, ReloadFullByLevel=new[]{4f, 4f, 4f, 4f, 4f},
            Damage=19f, HeadshotDamage=19f, HeadshotDamageAlt=5f, LegDamage=19f,
            ProjectilesPerShot=5,
            BulletSpeedUnits=16000f,
            SecondsPerShot=0.9091f,
            Spread=5f, AimFov=55f, Kick=0.05f, BarrelLength=0.6f,
            PrimeMeters=12f, EndMeters=40f, Automatic=false,
            SourceTtkBody=0.91f, SourceTtkHead=0.91f,
        },
        new Spec {
            Id="mozambique", Title="Mozambique Shotgun", Class=WeaponClass.Shotgun, Mode="Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=168f,
            Mag=5, MagByLevel=new[]{5, 10, 10, 10, 10},
            ReloadSeconds=1.52f, FullReloadSeconds=1.84f,
            ReloadTacticalByLevel=new[]{1.52f, 1.84f, 1.84f, 1.84f, 1.84f}, ReloadFullByLevel=new[]{1.84f, 2.16f, 2.16f, 2.16f, 2.16f},
            Damage=18f, HeadshotDamage=23f, HeadshotDamageAlt=3f, LegDamage=18f,
            ProjectilesPerShot=3,
            BulletSpeedUnits=10000f,
            SecondsPerShot=0.3571f,
            Spread=5f, AimFov=55f, Kick=0.05f, BarrelLength=0.6f,
            PrimeMeters=12f, EndMeters=40f, Automatic=true,
            SourceTtkBody=0.36f, SourceTtkHead=0.36f,
        },
        new Spec {
            Id="peacekeeper", Title="Peacekeeper", Class=WeaponClass.Shotgun, Mode="Single Single",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=46f,
            Mag=5, MagByLevel=new[]{5, 5, 5, 5, 5},
            ReloadSeconds=2.5f, FullReloadSeconds=3.5f,
            ReloadTacticalByLevel=new[]{2.5f, 2.42f, 2.33f, 2.25f, 2.25f}, ReloadFullByLevel=new[]{3.5f, 3.38f, 3.27f, 3.15f, 3.15f},
            Damage=11f, HeadshotDamage=11f, HeadshotDamageAlt=9f, LegDamage=11f,
            ProjectilesPerShot=9,
            BulletSpeedUnits=20000f,
            SecondsPerShot=1.3043f,
            Spread=5f, AimFov=55f, Kick=0.05f, BarrelLength=0.6f,
            PrimeMeters=12f, EndMeters=40f, Automatic=false,
            SourceTtkBody=1.3f, SourceTtkHead=1.3f,
        },
        new Spec {
            Id="re45", Title="RE-45 Burst", Class=WeaponClass.Pistol, Mode="Burst (3)",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=643f,
            Mag=15, MagByLevel=new[]{15, 18, 21, 24, 30},
            ReloadSeconds=1.9f, FullReloadSeconds=2.3f,
            ReloadTacticalByLevel=new[]{1.9f, 2.66f, 2.66f, 2.66f, 2.66f}, ReloadFullByLevel=new[]{2.3f, 3.22f, 3.22f, 3.22f, 3.22f},
            Damage=16f, HeadshotDamage=20f, HeadshotDamageAlt=0f, LegDamage=14f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=22000f,
            SecondsPerShot=0.0933f,
            Spread=2f, AimFov=55f, Kick=0.02f, BarrelLength=0.5f,
            PrimeMeters=20f, EndMeters=80f, Automatic=false,
            SourceTtkBody=0.48f, SourceTtkHead=0.28f,
        },
        new Spec {
            Id="p2020", Title="P2020", Class=WeaponClass.Pistol, Mode="Single Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=420f,
            Mag=9, MagByLevel=new[]{9, 10, 11, 12, 15},
            ReloadSeconds=1.25f, FullReloadSeconds=1.25f,
            ReloadTacticalByLevel=new[]{1.25f, 1.75f, 2.1f, 2.94f, 2.94f}, ReloadFullByLevel=new[]{1.25f, 1.75f, 2.6f, 3.64f, 3.64f},
            Damage=24f, HeadshotDamage=30f, HeadshotDamageAlt=33f, LegDamage=22f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=18500f,
            SecondsPerShot=0.1429f,
            Spread=2f, AimFov=55f, Kick=0.02f, BarrelLength=0.5f,
            PrimeMeters=20f, EndMeters=80f, Automatic=false,
            SourceTtkBody=0.57f, SourceTtkHead=0.43f,
        },
        new Spec {
            Id="wingman", Title="Wingman", Class=WeaponClass.Pistol, Mode="Single Auto",
            Source="WEAPONS-BY-CLASS-01", SourceRpm=168f,
            Mag=5, MagByLevel=new[]{5, 6, 7, 8, 10},
            ReloadSeconds=2.1f, FullReloadSeconds=2.1f,
            ReloadTacticalByLevel=new[]{2.1f, 2.94f, 2.6f, 3.64f, 3.64f}, ReloadFullByLevel=new[]{2.1f, 2.94f, 2.6f, 3.64f, 3.64f},
            Damage=45f, HeadshotDamage=68f, HeadshotDamageAlt=56f, LegDamage=41f,
            ProjectilesPerShot=1,
            BulletSpeedUnits=18000f,
            SecondsPerShot=0.3571f,
            Spread=2f, AimFov=55f, Kick=0.02f, BarrelLength=0.5f,
            PrimeMeters=20f, EndMeters=80f, Automatic=false,
            SourceTtkBody=0.71f, SourceTtkHead=0.36f,
        },    };

    // ── الحسابات ─────────────────────────────────────────────────

    /// <summary>
    /// TTK على ١٠٠ صحة. المعادلة:
    ///   طلقات = ceil(100 / ضرر الطلقة)
    ///   TTK = (طلقات - ١) × 60 / RPM
    /// عدد الطلقات ناقص واحد لأن أول طلقة بتضرب في اللحظة صفر.
    /// </summary>
    public static float Ttk(float damagePerShot, float rpm, float hp = 100f)
    {
        if (damagePerShot <= 0f || rpm <= 0f) return 0f;
        int shots = (int)Math.Ceiling(hp / damagePerShot);
        return (shots - 1) * 60f / rpm;
    }

    /// <summary>TTK مع الدرع — نفس المعادلة بس الضرر الواصل بيقل بنسبة الامتصاص.</summary>
    public static float TtkArmored(float damagePerShot, float rpm, float absorb01, float hp = 100f)
        => Ttk(damagePerShot * (1f - absorb01), rpm, hp);

    public static float TtkBody(Spec s) => Ttk(s.Damage * s.ProjectilesPerShot, s.SourceRpm);
    public static float TtkHead(Spec s) => Ttk(s.HeadshotDamage * s.ProjectilesPerShot, s.SourceRpm);

    /// <summary>DPS = ضرر الطلقة × الطلقات في الثانية.</summary>
    public static float Dps(Spec s) => s.Damage * s.ProjectilesPerShot * s.FireRatePerSecond;

    /// <summary>زمن وصول الطلقة على مسافة — بيبقى صفر في محركنا لأن السلاح hitscan.</summary>
    public static float TravelSeconds(Spec s, float meters)
        => s.BulletSpeedMps <= 0f ? 0f : meters / s.BulletSpeedMps;

    /// <summary>TTK الحقيقي = وقت الطلقات + زمن وصول الطلقة.</summary>
    public static float TtkWithTravel(Spec s, float meters)
        => TtkBody(s) + TravelSeconds(s, meters);

    // ── الوصول ───────────────────────────────────────────────────
    // ── الأسماء البديلة ───────────────────────────────────────────
    // بريفابس السلاح في Assets/_Project/Prefabs/Weapons/ معرّفاتها بأسماء موديلات
    // (ar · akm · m416 · scarl · g36c · qbz95 · ace32 · beryl · mutant · smg · pistol · sniper)،
    // والكتالوج معرّفاته من المستند (havoc · flatline · r301 …). من غير الجدول ده
    // WeaponFromCatalog بيطبع WEAPON_CATALOG_MISS على كل بريفاب.
    //
    // المطابقة على الفئة والقرينة الواقعية، مش على الشكل.
    // سطر التحقق: WCAT_ALIAS
    static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "ar",     "r301"     },
        { "m416",   "r301"     },
        { "akm",    "flatline" },
        { "beryl",  "flatline" },
        { "scarl",  "havoc"    },
        { "ace32",  "havoc"    },
        { "mutant", "havoc"    },
        { "g36c",   "hemlok"   },
        { "qbz95",  "nemesis"  },
        { "smg",    "r99"      },
        { "pistol", "p2020"    },
        { "sniper", "longbow"  },
    };


    // ٢ يناير — الانتشار لكل فئة سلاح، مش رقم واحد لكل الأسلحة
    static WeaponCatalog()
    {
        for (int i = 0; i < All.Length; i++)
            All[i].Spread = SpreadForClass(All[i].Class);
    }

    public static float SpreadForClass(WeaponClass c)
    {
        switch (c)
        {
            case WeaponClass.SMG: return 2.5f;
            case WeaponClass.LMG: return 2.0f;
            case WeaponClass.Marksman: return 0.5f;
            case WeaponClass.Sniper: return 0.1f;
            case WeaponClass.Shotgun: return 3.5f;
            case WeaponClass.Pistol: return 1.2f;
            default: return 1.5f;   // AR
        }
    }

    public static Spec Get(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        string canonical;
        if (Aliases.TryGetValue(id, out canonical))
        {
            Debug.Log("WCAT_ALIAS from=" + id + " canon=" + canonical);
            id = canonical;
        }

        for (int i = 0; i < All.Length; i++)
            if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase)) return All[i];
        return null;
    }

    public static int CountOf(WeaponClass c)
    {
        int n = 0;
        for (int i = 0; i < All.Length; i++) if (All[i].Class == c) n++;
        return n;
    }

    /// <summary>منحنى الضرر — كامل لحد prime، بعدها نزول خطي لأرضية 0.5.</summary>
    public static float DamageAt(Spec spec, float meters)
    {
        if (spec == null) return 0f;
        float prime = Math.Max(1f, spec.PrimeMeters);
        if (meters <= prime) return spec.Damage;

        float end = spec.EndMeters > 0f ? spec.EndMeters : prime * 4f;
        if (end <= prime) end = prime * 4f;

        float t = Math.Min(1f, (meters - prime) / (end - prime));
        return spec.Damage * Mathf.Lerp(1f, FalloffFloor, t);
    }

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
