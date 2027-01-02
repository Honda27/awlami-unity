// PATH: Assets/_Project/Scripts/Player/HealingController.cs
// بيحقق: «حالة بتتعالج» — البند اللي مكانش موجود خالص في اللعبة.
// الشفاء في المرجع: بيمنع الحركة وأي فعل تاني، وينفع يتلغي.
//
// التصميم:
//   • الحالة على السيرفر ([Command] يبدأ، السيرفر بيعدّ الوقت، السيرفر بيطبّق).
//   • بتتلغي فورًا لو: اللاعب اتحرك · اللاعب خد ضرر · اللاعب ضرب · اللاعب مات.
//   • العميل بيشوف التقدم من [SyncVar] عشان الشريط يتعرض.
//
// سطور التحقق: HEAL_START · HEAL_CANCEL · HEAL_DONE · HEAL_REJECT · HEAL_TICK

using Mirror;
using UnityEngine;

namespace Awlamy.Player
{
    /// <summary>حالة الشفاء. السيرفر بيعدّ، والعميل بيرسم.</summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class HealingController : NetworkBehaviour
    {
        [Header("المراجع")]
        [SerializeField] private PlayerStateMachine _state;
        [SerializeField] private ArmorSystem _armor;
        [SerializeField] private StarterAssets.ThirdPersonController _move;
        [SerializeField] private Player.MobileInputHandler _input;

        [Header("الإلغاء")]
        [Tooltip("أقل سرعة تعتبر حركة وتلغي الشفاء (م/ث)")]
        [SerializeField] private float _moveCancelSpeed = 0.35f;

        // ── حالة متزامنة ───────────────────────────────────────────
        [SyncVar(hook = nameof(OnHealingChanged))] private bool _healing;
        [SyncVar] private float _duration;
        [SyncVar] private float _startedAt;

        public bool IsHealing => _healing;
        public float Progress01 => !_healing || _duration <= 0f ? 0f : Mathf.Clamp01((float)(NetworkTime.time - _startedAt) / _duration);

        private int _healAmount;
        private int _healCap;
        private float _shieldAmount;
        private string _itemId;
        private double _finishAt;
        private bool _subscribed;

        void Awake()
        {
            if (_state == null) _state = GetComponent<PlayerStateMachine>();
            if (_armor == null) _armor = GetComponent<ArmorSystem>();
            if (_move == null) _move = GetComponent<StarterAssets.ThirdPersonController>();
            if (_input == null) _input = GetComponent<Player.MobileInputHandler>();
        }

        public override void OnStartServer()
        {
            // الضرر بيلغي الشفاء — من نفس الحدث اللي الـHUD بيسمعه
            PlayerStateMachine.OnAnyDamage += HandleAnyDamage;
            _subscribed = true;
        }

        public override void OnStopServer()
        {
            if (_subscribed) PlayerStateMachine.OnAnyDamage -= HandleAnyDamage;
            _subscribed = false;
        }

        void HandleAnyDamage(string victimId, string attackerId, float amount, bool isZone)
        {
            if (!isServer || !_healing) return;
            if (victimId != netId.ToString()) return;
            Cancel("damage");
        }

        /// <summary>بيتنادى من العنصر وقت الاستخدام. كله على السيرفر.</summary>
        [Command]
        public void CmdStartHeal(string itemId, int healAmount, float seconds, int healCap, float shieldAmount)
        {
            if (_healing) { Debug.Log($"HEAL_REJECT reason=busy item={itemId}"); return; }
            if (_state == null || _state.IsDead) { Debug.Log($"HEAL_REJECT reason=dead item={itemId}"); return; }
            if (seconds <= 0f) { Debug.Log($"HEAL_REJECT reason=zero_seconds item={itemId}"); return; }

            _itemId = itemId;
            _healAmount = healAmount;
            _healCap = healCap;
            _shieldAmount = shieldAmount;
            _duration = seconds;
            _startedAt = (float)NetworkTime.time;
            _finishAt = NetworkTime.time + seconds;
            _healing = true;

            Debug.Log($"HEAL_START item={itemId} heal={healAmount} shield={shieldAmount} cap={healCap} seconds={seconds:F1}");
        }

        [Server]
        public void Cancel(string reason)
        {
            if (!_healing) return;
            _healing = false;
            Debug.Log($"HEAL_CANCEL item={_itemId} reason={reason} progress={Progress01:F2}");
        }

        [ServerCallback]
        private void Update()
        {
            if (!isServer || !_healing) return;

            // ١) الحركة بتلغي
            if (_move != null)
            {
                var v = _move.GetComponent<CharacterController>();
                if (v != null && v.velocity.magnitude > _moveCancelSpeed) { Cancel("move"); return; }
            }
            if (_input != null && _input.Move.sqrMagnitude > 0.04f) { Cancel("move"); return; }

            // ٢) الموت بيلغي
            if (_state != null && _state.IsDead) { Cancel("dead"); return; }

            // ٣) خلص
            if (NetworkTime.time >= _finishAt) Finish();
        }

        [Server]
        private void Finish()
        {
            _healing = false;

            if (_healAmount > 0 && _state != null)
            {
                int cap = _healCap > 0 ? _healCap : _state.MaxHP;
                int room = Mathf.Max(0, cap - _state.CurrentHP);
                int applied = Mathf.Min(_healAmount, room);
                _state.ServerHeal(applied);
                Debug.Log($"HEAL_DONE item={_itemId} applied={applied} hp={_state.CurrentHP} cap={cap}");
            }

            if (_shieldAmount > 0f && _armor != null)
            {
                _armor.ServerAddArmor(Mathf.RoundToInt(_shieldAmount));
                Debug.Log($"HEAL_DONE item={_itemId} shield={_shieldAmount:F0} armor={_armor.Armor}");
            }

            if (_healAmount <= 0 && _shieldAmount <= 0f)
                Debug.Log($"HEAL_DONE item={_itemId} applied=0 — العنصر مالوش أثر");
        }

        void OnHealingChanged(bool oldValue, bool newValue)
        {
            Debug.Log(newValue ? $"HEAL_TICK start item={_itemId} seconds={_duration:F1}" : "HEAL_TICK stop");
        }
    }
}
