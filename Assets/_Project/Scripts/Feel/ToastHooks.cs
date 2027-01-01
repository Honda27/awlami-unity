// ToastHooks.cs — بيوصّل أحداث اللعبة الموجودة بالإشعارات. مابيلمسش أي ملف.
// ملف جديد. بيتحط على نفس GameObject اللي عليه NotificationToast (أو أي GameObject في المشهد).
//
// بيسمع لـ:
//   PlayerHealth.OnAnyDeath(victimId, killerId)      → قتل = Achievement · موتك = Error
//   PlayerHealth.OnAnyDamage(victim, attacker, amount, isZone) → دم قليل = Warning
//
// Success (غنيمة) مالوش حدث في الريبو — مفيش حدث «اتاخد حاجة».
//   بيتنادى من برّه: ToastHooks.NotifyPickup("بندقية") لما الحدث يتبني.
//
// سطور التحقق: TOAST_HOOK event=… kind=… throttled=0/1

using UnityEngine;
using Awlamy.BattleRoyale.Hud;

namespace Awlamy.Feel
{
    public sealed class ToastHooks : MonoBehaviour
    {
        [Header("حماية من التكرار")]
        [SerializeField] float _lowHpCooldownSeconds = 5f;
        [SerializeField] float _lowHpFraction = 0.3f;

        static ToastHooks _instance;
        float _lastLowHp = -99f;
        PlayerHealth _local;

        void Awake()
        {
            _instance = this;
            PlayerHealth.OnAnyDeath += OnDeath;
            PlayerHealth.OnAnyDamage += OnDamage;
            Debug.Log("TOAST_HOOK ready");
        }

        void OnDestroy()
        {
            PlayerHealth.OnAnyDeath -= OnDeath;
            PlayerHealth.OnAnyDamage -= OnDamage;
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            // اللاعب المحلي بيتغير مع كل ماتش — بنمسكه هنا مش في Awake.
            var p = Mirror.NetworkClient.localPlayer;
            if (p != null && (_local == null || _local.gameObject != p.gameObject))
            {
                _local = p.GetComponent<PlayerHealth>();
                if (_local != null) Debug.Log($"TOAST_HOOK local_player id={p.name} hp={_local.Health}/{_local.MaxHealth}");
            }
        }

        static bool IsLocal(string id)
        {
            var p = Mirror.NetworkClient.localPlayer;
            return p != null && !string.IsNullOrEmpty(id) && p.name == id;
        }

        void OnDeath(string victimId, string killerId)
        {
            if (IsLocal(killerId))
            {
                NotificationToast.Show(NotificationToast.Kind.Achievement, "قتل");
                Debug.Log("TOAST_HOOK event=death kind=achievement role=killer throttled=0");
            }
            else if (IsLocal(victimId))
            {
                NotificationToast.Show(NotificationToast.Kind.Error, "قتلك العدو");
                Debug.Log("TOAST_HOOK event=death kind=error role=victim throttled=0");
            }
        }

        void OnDamage(string victimId, string attackerId, float amount, bool isZone)
        {
            if (!IsLocal(victimId) || _local == null) return;
            if (_local.Normalized > _lowHpFraction) return;

            if (Time.time - _lastLowHp < _lowHpCooldownSeconds)
            {
                Debug.Log("TOAST_HOOK event=damage kind=warning throttled=1");
                return;
            }
            _lastLowHp = Time.time;
            NotificationToast.Show(NotificationToast.Kind.Warning, $"دم قليل · {Mathf.CeilToInt(_local.Normalized * 100f)}%");
            Debug.Log($"TOAST_HOOK event=damage kind=warning throttled=0 hp={_local.Health}/{_local.MaxHealth}");
        }

        /// <summary>يتبعت من مكان الالتقاط لما حدث الغنيمة يتبني.</summary>
        public static void NotifyPickup(string itemName)
        {
            NotificationToast.Show(NotificationToast.Kind.Success, "غنيمة: " + itemName);
            Debug.Log($"TOAST_HOOK event=pickup kind=success item={itemName} throttled=0");
        }
    }
}
