// ProgressionHooks.cs — توصيل التقدم بأحداث اللاعب المحلي. النسخة ٢.
// التغيير: بيسمع LocalPlayerWatcher بدل أحداث PlayerHealth (سيرفر بس).
//
// موت +10 XP · قتل +25 XP (من KillXp) · نهاية الماتش AddMatchXp
// سطور التحقق: PROGRESS_HOOK *

using UnityEngine;
using Awlamy.BattleRoyale.Progression;

namespace Awlamy.Feel
{
    public sealed class ProgressionHooks : MonoBehaviour
    {
        [SerializeField] int _xpPerKill = 25;
        [SerializeField] int _xpPerDeath = 10;
        [SerializeField] int _xpWin = 300;
        [SerializeField] int _xpPerPlacementStep = 15;
        [SerializeField] int _xpPerMinuteAlive = 8;

        LocalPlayerWatcher _watcher;

        void Start()
        {
            _watcher = LocalPlayerWatcher.Instance;
            if (_watcher == null) { Debug.LogWarning("PROGRESS_HOOK no_watcher"); return; }
            _watcher.Died += OnDied;
            Debug.Log("PROGRESS_HOOK ready");
        }

        void OnDestroy()
        {
            if (_watcher != null) _watcher.Died -= OnDied;
        }

        void OnDied()
        {
            ProgressionService.Instance?.AddXp(_xpPerDeath, "death");
            Debug.Log($"PROGRESS_HOOK event=death xp={_xpPerDeath}");
        }

        /// <summary>بيتنادى من مكان بيعرف إن اللاعب المحلي قتل.</summary>
        public static void KillXp()
        {
            var svc = ProgressionService.Instance;
            if (svc == null) return;
            svc.AddXp(25, "kill");
            Debug.Log("PROGRESS_HOOK event=kill xp=25");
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
