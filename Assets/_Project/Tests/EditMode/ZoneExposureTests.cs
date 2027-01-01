// PATH: Assets/_Project/Tests/EditMode/ZoneExposureTests.cs
// بيتحقق منه: الشرطين اللي اتطلبوا حرفيًا —
// (١) الرقم الأساسي 1+2×مرحلة ما اتغيّرش في أي مرحلة وعند صفر تعرض.
// (٢) التعرض بيتصفّر لحظة الخروج/الدخول، ومش بينقل لسِتّة تانية.
// التست بينادي على نفس الدالة اللي ZoneController بينادي عليها (ZoneDamageMath.Advance)،
// فمش بيعيد كتابة القاعدة — بيثبتها.
// تركيب: لازم Assembly Definition للاختبارات (Tests/EditMode) في المشروع، أو يتحوّل لـPlayMode.
using NUnit.Framework;

public class ZoneExposureTests
{
    // ── الشرط الأول: الأساس زي ما هو ────────────────────────────────
    [Test]
    public void BaseDamage_IsStillOnePlusTwoStage()
    {
        int[] expected = { 1, 3, 5, 7, 9, 11 };
        for (int stage = 0; stage < expected.Length; stage++)
            Assert.AreEqual(expected[stage], ZoneDamageMath.BaseDamage(stage, true),
                $"المرحلة {stage}: الرقم الأساسي لازم يفضل 1+2×المرحلة");
    }

    [Test]
    public void Damage_AtZeroExposure_EqualsTheBaseNumber()
    {
        // أول لحظة دخول: صفر تعرض ⇒ الضرر هو نفس الرقم القديم بالحرف، في كل مرحلة
        for (int stage = 0; stage <= 5; stage++)
            Assert.AreEqual(ZoneDamageMath.BaseDamage(stage, true), ZoneDamageMath.Damage(stage, 0f, true),
                $"المرحلة {stage}: عند صفر تعرض مفيش أي فرق عن الرقم القديم");
    }

    [Test]
    public void Escalation_Off_StillGivesOne()
    {
        Assert.AreEqual(1, ZoneDamageMath.BaseDamage(5, false));
        Assert.AreEqual(1, ZoneDamageMath.Damage(5, 0f, false));
    }

    // ── المعامل نفسه ───────────────────────────────────────────────
    [Test]
    public void Multiplier_StepsEveryFiveSeconds()
    {
        Assert.AreEqual(1.00f, ZoneDamageMath.ExposureMultiplier(0f), 0.0001f);
        Assert.AreEqual(1.00f, ZoneDamageMath.ExposureMultiplier(4.99f), 0.0001f);
        Assert.AreEqual(1.50f, ZoneDamageMath.ExposureMultiplier(5f), 0.0001f);
        Assert.AreEqual(2.00f, ZoneDamageMath.ExposureMultiplier(10f), 0.0001f);
        Assert.AreEqual(2.50f, ZoneDamageMath.ExposureMultiplier(15f), 0.0001f);
        Assert.AreEqual(3.00f, ZoneDamageMath.ExposureMultiplier(20f), 0.0001f);
        Assert.AreEqual(3.50f, ZoneDamageMath.ExposureMultiplier(25f), 0.0001f);
        Assert.AreEqual(4.00f, ZoneDamageMath.ExposureMultiplier(30f), 0.0001f);
    }

    [Test]
    public void Multiplier_NeverPassesTheCap()
    {
        Assert.AreEqual(ZoneDamageMath.ExposureCap, ZoneDamageMath.ExposureMultiplier(60f), 0.0001f);
        Assert.AreEqual(ZoneDamageMath.ExposureCap, ZoneDamageMath.ExposureMultiplier(600f), 0.0001f);
    }

    // ── الشرط التاني: التصفير ───────────────────────────────────────
    [Test]
    public void Leaving_ResetsToZeroImmediately_NotGradually()
    {
        float exposure = 12.4f;                                   // ١٢٫٤ ثانية بره
        float after = ZoneDamageMath.Advance(exposure, 0.016f, false);  // أول فريم جوه
        Assert.AreEqual(0f, after, 0.0001f, "الدخول جوه الدايرة لازم يصفّر في نفس الفريم، مش ينقّص تدريجي");
    }

    [Test]
    public void SecondStint_StartsFromZero_NoCarryOver()
    {
        float e = 0f;
        for (int i = 0; i < 780; i++) e = ZoneDamageMath.Advance(e, 0.016f, true);   // ~١٢٫٥ث بره
        Assert.Greater(e, 12f);

        e = ZoneDamageMath.Advance(e, 0.016f, false);              // ثانية واحدة جوه
        Assert.AreEqual(0f, e, 0.0001f);

        for (int i = 0; i < 63; i++) e = ZoneDamageMath.Advance(e, 0.016f, true);    // ~١ث بره تاني
        Assert.AreEqual(1f, e, 0.05f, "السِتّة التانية بتبدأ من صفر، مش من ١٢");
        Assert.AreEqual(1f, ZoneDamageMath.ExposureMultiplier(e), 0.0001f,
            "بعد ثانية واحدة المعامل لازم يكون ١٫٠ — يعني الضرر رجع للرقم الأساسي");
    }

    [Test]
    public void StayingInside_NeverAccumulates()
    {
        float e = 0f;
        for (int i = 0; i < 6000; i++) e = ZoneDamageMath.Advance(e, 0.016f, false);
        Assert.AreEqual(0f, e, 0.0001f);
    }

    // ── الجدول اللي في الدوك — نفس الأرقام ─────────────────────────
    [Test]
    public void DamageTable_MatchesThePublishedNumbers()
    {
        // (مرحلة, ثواني جوه) ⇒ ضرر/ثانية
        Assert.AreEqual(1,  ZoneDamageMath.Damage(0, 0f,  true));
        Assert.AreEqual(2,  ZoneDamageMath.Damage(0, 5f,  true));
        Assert.AreEqual(3,  ZoneDamageMath.Damage(0, 15f, true));
        Assert.AreEqual(4,  ZoneDamageMath.Damage(0, 30f, true));

        Assert.AreEqual(5,  ZoneDamageMath.Damage(2, 0f,  true));
        Assert.AreEqual(10, ZoneDamageMath.Damage(2, 10f, true));

        Assert.AreEqual(11, ZoneDamageMath.Damage(5, 0f,  true));
        Assert.AreEqual(22, ZoneDamageMath.Damage(5, 10f, true));
        Assert.AreEqual(44, ZoneDamageMath.Damage(5, 30f, true));
    }

    // ── السقف بيغلب العلاج — السبب اللي اتحدد عشانه ─────────────────
    [Test]
    public void AtTheCap_HealingCannotOutpaceTheZone()
    {
        const float medkitCast = 6f;                    // character.gd:95
        float damageDuringMedkit = ZoneDamageMath.Damage(5, 30f, true) * medkitCast;
        Assert.Greater(damageDuringMedkit, 100f,
            "في آخر مرحلة، الـ٦ ثواني بتوع العدة الطبية لازم ياخدوا أكتر من ١٠٠ صحة — يعني مفيش علاج بيغلب الزون");
    }
}
