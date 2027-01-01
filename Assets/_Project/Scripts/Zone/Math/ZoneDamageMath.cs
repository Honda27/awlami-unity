// PATH: Assets/_Project/Scripts/Zone/Math/ZoneDamageMath.cs
// بيتحقق منه: الرقم الأساسي لسه 1+2×مرحلة بالحرف — معامل الوقت بيضرب فيه ومش بيلمسه.
// الوقت بيتصفّر لحظة الدخول جوه الدايرة. دالة واحدة بيستعملها الكود والتست، فالتست بيثبت السلوك مش بيعيد كتابته.
using UnityEngine;

/// <summary>
/// حساب ضرر المنطقة — رياضة صافية بدون حالة، عشان تتختبر.
///
/// الأساس من المصدر main.gd:2438: 1 + 2×المرحلة. **متغيّرش.**
/// اللي اتضاف فوقه: معامل وقت جوه الزون، من ديف ليتر PUBG الرسمي (pubg.com/en/news/10280، ٢٠٢٦):
/// «الضرر بقى بيكبر بحسب الوقت اللي قعدته جوه الزون».
///
/// معامل الوقت = 1 + 0.5 × عدد الخمس ثواني الكاملة · بسقف ×4.
/// عند صفر ثانية = 1.0 بالظبط، فالرقم اللي كان بيحصل عليه اللاعب أول لحظة دخول هو نفسه، مفيش تغيير في التوازن.
/// السقف ×4 متحسوب على أساس إنه لازم يغلب العلاج: أطول كاست عندنا ٦ ثواني (عدة طبية)
/// وفي آخر مرحلة الأساس ١١ × ٤ = ٤٤/ثانية = ٢٦٤ ضرر في الـ٦ ثواني — أكتر من أي علاج عندنا بمرتين ونص.
/// </summary>
public static class ZoneDamageMath
{
    /// <summary>كل كام ثانية جوه الزون المعامل بيزيد خطوة.</summary>
    public const float ExposureStepSeconds = 5f;

    /// <summary>قيمة الخطوة الواحدة — +٥٠٪ من الرقم الأساسي.</summary>
    public const float ExposureStepAmount = 0.5f;

    /// <summary>أقصى معامل — ×٤.</summary>
    public const float ExposureCap = 4f;

    /// <summary>الرقم الأساسي للمرحلة — من المصدر، مش من عندنا.</summary>
    public static int BaseDamage(int stage, bool escalates = true)
    {
        if (stage < 0) stage = 0;
        return escalates ? 1 + 2 * stage : 1;
    }

    /// <summary>معامل الوقت. عند صفر = 1.0 بالظبط.</summary>
    public static float ExposureMultiplier(float secondsInside)
    {
        if (secondsInside <= 0f) return 1f;
        float steps = Mathf.Floor(secondsInside / ExposureStepSeconds);
        float m = 1f + ExposureStepAmount * steps;
        return m > ExposureCap ? ExposureCap : m;
    }

    /// <summary>الضرر النهائي في الثانية — الأساس × المعامل، مقرّب لأقرب صحيح.</summary>
    public static int Damage(int stage, float secondsInside, bool escalates = true)
    {
        float raw = BaseDamage(stage, escalates) * ExposureMultiplier(secondsInside);
        int v = Mathf.FloorToInt(raw + 0.5f);   // تقريب نص لتحت، مش تقريب البنك بتاع Mathf.RoundToInt
        return v < 1 ? 1 : v;
    }

    /// <summary>
    /// عدّاد التعرض — القاعدة الوحيدة: بيزيد وهو بره، وبيتصفّر لحظة ما يدخل.
    /// الدالة دي هي اللي الكود بينادي عليها كل فريم، فالتست بيختبر نفس السطر اللي بيشتغل.
    /// </summary>
    public static float Advance(float secondsInside, float deltaSeconds, bool outside)
    {
        if (!outside) return 0f;                       // دخل الدايرة ⇒ صفر فورًا، مش بينقص تدريجي
        if (deltaSeconds <= 0f) return secondsInside;
        float next = secondsInside + deltaSeconds;
        return next > ExposureCap * ExposureStepSeconds ? ExposureCap * ExposureStepSeconds : next;
    }
}
