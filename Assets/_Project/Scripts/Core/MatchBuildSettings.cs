// MatchBuildSettings.cs — إعدادات الماتش اللي بتتغير من غير لمس الكود.
// الأصل عايش في Resources/MatchBuildSettings.asset؛ لو مش موجود، الافتراضي
// هو الوضع الآمن: مفيش هوست تلقائي، وبذرة عشوائية كل ماتش.
//
// سطر التحقق: GATE_MATCH settings=asset|default autoHost=… seed=… random=…

using UnityEngine;

namespace Awlamy.Core
{
    [CreateAssetMenu(fileName = "MatchBuildSettings", menuName = "Awlamy/Match Build Settings")]
    public class MatchBuildSettings : ScriptableObject
    {
        [Tooltip("يشغّل هوست تلقائي أول ما المشهد يقوم — مقفول في البناء")]
        public bool autoHost = false;

        [Tooltip("بذرة ثابتة للقياس. 0 = بذرة عشوائية كل ماتش")]
        public int seed = 0;

        [Tooltip("عدد الخانات في الماتش")]
        public int totalSlots = 100;

        const string Path = "MatchBuildSettings";

        static MatchBuildSettings _cached;

        public static MatchBuildSettings Load()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<MatchBuildSettings>(Path);
            return _cached;
        }
    }
}
