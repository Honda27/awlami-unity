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

            var go = new GameObject("AwlamyGameShield");
            var shield = go.AddComponent<GameShield>();
            if (shield == null) { Debug.Log("SHIELD_FAIL :: AddComponent رجع null"); return; }

            DontDestroyOnLoad(go);
            Debug.Log("SHIELD_OK worker=" + go.name);
        }
    }
}
