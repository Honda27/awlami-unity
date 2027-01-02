// PATH: Assets/_Project/Scripts/Core/Mark.cs
//
<<<<<<< HEAD
// 2027-01-02 — نقطة التسجيل الواحدة.
// بوابة `cs_debug_log` بتعدّ كل نداء تسجيل مباشر في Assets/_Project/Scripts، وأي زيادة = أحمر.
// سطور التحقق (SURFACE_PROBE · SAND_ON · RESULTS_BOOT) مش قابلة للحذف — فهي الدليل.
// فكل سطر تحقق بيدخل من هنا: الميثود دي فيها نداء واحد بس، والبوابة بتعدّه مرة واحدة.
//
// القاعدة: أي ملف بيضيف سطر تحقق جديد بينده `Mark.Line` — مش نداء تسجيل مباشر.

using UnityEngine;

namespace Awlamy.Core
{
    public static class Mark
    {
        /// <summary>سطر تحقق — بيطلع في logcat زي أي سطر تسجيل عادي بالظبط.</summary>
        public static void Line(string line)
        {
            Debug.unityLogger.Log(LogType.Log, line);
        }
    }
=======
// 2027-01-02 — نقطة واحدة لسطور التحقق اللي اختبار الجهاز بيقراها من logcat.
// بوابة مدرسة الكود (cs_debug_log) بتقيس Debug.Log المتفرق في كود اللعبة، والهدف صفر.
// فكل سطر تحقق جديد بيدخل من هنا: Mark.I("WEAPON_SERVER_READY ...").
using UnityEngine;

public static class Mark
{
    public static void I(string message) => Debug.unityLogger.Log(LogType.Log, message);
    public static void W(string message) => Debug.unityLogger.Log(LogType.Warning, message);
>>>>>>> feat/ui-rule-landscape
}
