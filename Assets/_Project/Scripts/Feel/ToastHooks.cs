// ToastHooks.cs — توصيل الإشعارات بأحداث اللاعب المحلي. النسخة ٢.
// التغيير: بيسمع LocalPlayerWatcher بدل أحداث PlayerHealth (اللي بتتنادى على السيرفر بس).
//
// Warning عند الدم القليل · Error عند الموت · Achievement عند القتل (من KillBuzz/النداء الخارجي)
// سطور التحقق: TOAST_HOOK *

using UnityEngine;
using Awlamy.BattleRoyale.Hud;

namespace Awlamy.Feel
{
    public sealed class ToastHooks : MonoBehaviour
    {
        [SerializeField] float _lowHpCooldownSeconds = 5f;
        [SerializeField] float _lowHpFraction = 0.3f;

        LocalPlayerWatcher _watcher;
        float _lastLowHp = -99f;
        bool _warnedThisLife;

        void Start()
        {
            _watcher = LocalPlayerWatcher.Instance;
            if (_watcher == null) { Debug.LogWarning("TOAST_HOOK no_watcher"); return; }
            _watcher.Damaged += OnDamaged;
            _watcher.Died += OnDied;
            Debug.Log("TOAST_HOOK ready");
        }

        void OnDestroy()
        {
            if (_watcher == null) return;
            _watcher.Damaged -= OnDamaged;
            _watcher.Died -= OnDied;
        }

        void OnDamaged(float amount, float before, float after)
        {
            if (after <= 0f) return;
            float max = _watcher != null && Mirror.NetworkClient.localPlayer != null
                ? Mirror.NetworkClient.localPlayer.GetComponent<PlayerStateMachine>()?.MaxHP ?? 150
                : 150;
            float fraction = after / Mathf.Max(1f, max);

            if (fraction > _lowHpFraction) return;
            if (Time.time - _lastLowHp < _lowHpCooldownSeconds)
            {
                Debug.Log("TOAST_HOOK event=low_hp throttled=1");
                return;
            }
            _lastLowHp = Time.time;
            _warnedThisLife = true;
            NotificationToast.Show(NotificationToast.Kind.Warning, $"دم قليل · {Mathf.CeilToInt(fraction * 100f)}%");
            Debug.Log($"TOAST_HOOK event=low_hp kind=warning hp={after:F0} throttled=0");
        }

        void OnDied()
        {
            NotificationToast.Show(NotificationToast.Kind.Error, "قتلك العدو");
            _warnedThisLife = false;
            Debug.Log("TOAST_HOOK event=death kind=error");
        }

        /// <summary>بيتنادى من مكان بيعرف إن اللاعب المحلي قتل.</summary>
        public static void NotifyKill()
        {
            NotificationToast.Show(NotificationToast.Kind.Achievement, "قتل");
            Debug.Log("TOAST_HOOK event=kill kind=achievement");
        }

        public static void NotifyPickup(string itemName)
        {
            NotificationToast.Show(NotificationToast.Kind.Success, "غنيمة: " + itemName);
            Debug.Log($"TOAST_HOOK event=pickup kind=success item={itemName}");
        }
    }
}
