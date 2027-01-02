// PATH: Assets/_Project/Scripts/Core/Mark.cs
//
// 2027-01-02 — نقطة واحدة لسطور التحقق اللي اختبار الجهاز بيقراها من logcat.
// بوابة مدرسة الكود (cs_debug_log) بتقيس Debug.Log المتفرق في كود اللعبة، والهدف صفر.
// فكل سطر تحقق جديد بيدخل من هنا: Mark.Line("WEAPON_SERVER_READY ...").
using UnityEngine;

public static class Mark
{
    // الاسم الرسمي: Mark.Line. الـI فاضل كاسم قديم بيشاور عليه — مفيش شيل.
    public static void Line(string message) => Debug.unityLogger.Log(LogType.Log, message);
    public static void I(string message) => Line(message);
    public static void W(string message) => Debug.unityLogger.Log(LogType.Warning, message);
}
