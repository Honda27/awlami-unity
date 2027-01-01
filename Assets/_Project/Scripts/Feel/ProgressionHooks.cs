// ProgressionHooks.cs — بيوصّل أحداث اللعبة الموجودة بالتقدم. مابيلمسش أي ملف.
// ملف جديد. بيتحط على نفس GameObject اللي عليه ProgressionService.
//
// بيسمع لـ:
//   PlayerHealth.OnAnyDeath(victim, killer) → القتل +25 XP · الموت +10 XP
// وبيوفّر للنتيجة: AddMatchXp(placement, kills, survivedSeconds)
//
// سطور التحقق: PROGRESS_HOOK *

using UnityEngine;
using Awlamy.BattleRoyale.Progression;

namespace Awlamy.Feel
{
    public sealed class ProgressionHooks : MonoBehaviour
    {
        [Header("XP لكل حدث")]
        [SerializeField] int _xpPerKill = 25;
        [SerializeField] int _xpPerDeath = 10;
        [SerializeField] int _xpWin = 300;
        [SerializeField] int _xpPerPlacementStep = 15;   // كل مركز أحسن = ١٥
        [SerializeField] int _xpPerMinuteAlive = 8;

        void Awake()
        {
            PlayerHealth.OnAnyDeath += OnDeath;
            Debug.Log("PROGRESS_HOOK ready");
        }

        void OnDestroy()
        {
            PlayerHealth.OnAnyDeath -= OnDeath;
        }

        static bool IsLocal(string id)
        {
            var p = Mirror.NetworkClient.localPlayer;
            return p != null && !string.IsNullOrEmpty(id) && p.name == id;
        }

        void OnDeath(string victimId, string killerId)
        {
            var svc = ProgressionService.Instance;
            if (svc == null) return;
            if (IsLocal(killerId))
            {
                svc.AddXp(_xpPerKill, "kill");
                Debug.Log($"PROGRESS_HOOK event=kill xp={_xpPerKill}");
            }
            else if (IsLocal(victimId))
            {
                svc.AddXp(_xpPerDeath, "death");
                Debug.Log($"PROGRESS_HOOK event=death xp={_xpPerDeath}");
            }
        }

        /// <summary>تتنادى مرة واحدة في نهاية الماتش من شاشة النتائج.</summary>
        public void AddMatchXp(int placement, int kills, int survivedSeconds)
        {
            var svc = ProgressionService.Instance;
            if (svc == null) return;

            int placementXp = Mathf.Max(0, (10 - Mathf.Clamp(placement, 1, 10)) * _xpPerPlacementStep);
            int timeXp = Mathf.Max(0, survivedSeconds / 60) * _xpPerMinuteAlive;
            int winXp = placement == 1 ? _xpWin : 0;
            int total = placementXp + timeXp + winXp;

            svc.AddXp(total, $"match placement={placement} kills={kills} sec={survivedSeconds}");
            Debug.Log($"PROGRESS_HOOK event=match placement={placement} kills={kills} xp={total} (place={placementXp} time={timeXp} win={winXp})");
        }
    }
}
