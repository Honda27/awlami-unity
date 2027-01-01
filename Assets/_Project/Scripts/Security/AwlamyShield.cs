// متوقف — محتاج DevsDaddy.Shared، مش في الريبو ومش هنجيبه مدفوع
#if AWLAMI_GAMESHIELD_PRESENT
// AwlamyShield.cs — بينصّب عامل GameShield لوحده بعد تحميل أول مشهد.
// من غير الجسر ده مفيش GameShield في المشهد، فالحماية مش شغالة أصلاً.
//
// سطور التحقق: SHIELD_OK modules=n · SHIELD_FAIL :: …

using DevsDaddy.GameShield.Core;
using UnityEngine;

namespace Awlamy.Security
{
    public static class AwlamyShield
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (GameShield.Main != null) return;

            // الإعدادات بتتقرأ من الأصل اللي في Resources — مش بتتبني من الصفر
            var cfg = Resources.Load<GameShieldConfig>("Config/GameShieldConfig");
            if (cfg == null) Debug.Log("SHIELD_WARN config=missing — الحماية هتشتغل بلا وحدات");

            var go = new GameObject("AwlamyGameShield");
            var shield = go.AddComponent<GameShield>();
            if (shield == null) { Debug.Log("SHIELD_FAIL :: AddComponent رجع null"); return; }

            DontDestroyOnLoad(go);
            Debug.Log("SHIELD_OK modules=" + (cfg != null ? cfg.AvailableModules.Count : 0)
                      + " config=" + (cfg != null) + " worker=" + go.name);
        }
    }
}
#endif // AWLAMI_GAMESHIELD_PRESENT
