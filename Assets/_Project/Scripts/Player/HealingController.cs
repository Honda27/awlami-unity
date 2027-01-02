// PATH: Assets/_Project/Scripts/Player/HealingController.cs
// بيحقق: «حالة بتتعالج» — البند اللي مكانش موجود خالص في اللعبة.
// الشفاء في المرجع: بيمنع الحركة وأي فعل تاني، وينفع يتلغي.
//
// التصميم:
//   • الحالة على السيرفر ([Command] يبدأ، السيرفر بيعدّ الوقت، السيرفر بيطبّق).
//   • بتتلغي فورًا لو: اللاعب اتحرك · اللاعب خد ضرر · اللاعب مات.
//   • العميل بيشوف التقدم من [SyncVar] عشان الشريط يتعرض.
//
// التوقيعات متأكد منها من الكود (main 4b94b2b):
//   PlayerStateMachine.OnAnyDamage  → Action<string victimId, string attackerId, float amount, bool isZone>
//   PlayerStateMachine.IsDead / IsDowned / CurrentHP / MaxHP
//   ArmorSystem.Armor / MaxArmor / ServerAddArmor(int)
//   MobileInputHandler.MoveInput    → Vector2
//   StarterAssets.ThirdPersonController
//
// سطور التحقق: HEAL_START · HEAL_CANCEL · HEAL_DONE · HEAL_REJECT · HEAL_TICK

using Mirror;
using UnityEngine;
using StarterAssets;

/// <summary>حالة الشفاء. السيرفر بيعدّ، والعميل بيرسم.</summary>
[RequireComponent(typeof(NetworkIdentity))]
public class HealingController : NetworkBehaviour
{
    [Header("المراجع")]
    [SerializeField] private PlayerStateMachine _state;
    [SerializeField] private ArmorSystem _armor;
    [SerializeField] private ThirdPersonController _move;
    private CharacterController _cc;
    [SerializeField] private MobileInputHandler _input;

    [Header("الإلغاء")]
    [Tooltip("أقل سرعة تعتبر حركة وتلغي الشفاء (م/ث)")]
    [SerializeField] private float _moveCancelSpeed = 0.35f;

    // ── حالة متزامنة ───────────────────────────────────────────
    [SyncVar(hook = nameof(OnHealingChanged))] private bool _healing;
    [SyncVar] private float _duration;
    [SyncVar] private float _startedAt;

    public bool IsHealing => _healing;
    public float Progress01 => !_healing || _duration <= 0f
        ? 0f
        : Mathf.Clamp01((float)(NetworkTime.time - _startedAt) / _duration);

    private int _healAmount;
    private int _healCap;
    private int _shieldAmount;
    private string _itemId = "";
    private double _finishAt;
    private bool _subscribed;

    void Awake()
    {
        if (_state == null) _state = GetComponent<PlayerStateMachine>();
        if (_armor == null) _armor = GetComponent<ArmorSystem>();
        if (_move == null) _move = GetComponent<ThirdPersonController>();
        if (_move != null && _cc == null) _cc = _move.GetComponent<CharacterController>();
        if (_input == null) _input = GetComponent<MobileInputHandler>();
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
        Cancel(isZone ? "zone" : "damage");
    }

    /// <summary>بيتنادى من الاستراتيچي وقت الاستخدام. كله على السيرفر.</summary>
    [Command]
    public void CmdStartHeal(string itemId, int healAmount, float seconds, int healCap, int shieldAmount)
    {
        if (_healing) { Debug.Log($"HEAL_REJECT reason=busy item={itemId}"); return; }
        if (_state == null || _state.IsDead) { Debug.Log($"HEAL_REJECT reason=dead item={itemId}"); return; }
        if (_state.IsDowned) { Debug.Log($"HEAL_REJECT reason=downed item={itemId}"); return; }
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
            var cc = _cc;
            if (cc != null && cc.velocity.magnitude > _moveCancelSpeed) { Cancel("move"); return; }
        }
        if (_input != null && _input.MoveInput.sqrMagnitude > 0.04f) { Cancel("move"); return; }

        // ٢) الموت بيلغي
        if (_state != null && (_state.IsDead || _state.IsDowned)) { Cancel("dead"); return; }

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

        if (_shieldAmount > 0 && _armor != null)
        {
            _armor.ServerAddArmor(_shieldAmount);
            Debug.Log($"HEAL_DONE item={_itemId} shield={_shieldAmount} armor={_armor.Armor}/{_armor.MaxArmor}");
        }

        if (_healAmount <= 0 && _shieldAmount <= 0)
            Debug.Log($"HEAL_DONE item={_itemId} applied=0 — العنصر مالوش أثر");

        // ٢ يناير: العنصر كان **مش بيتشال** من الجرد بعد الاستخدام —
        // PlayerInventory.ServerRemove كان صفر مستدعي، وهو المستدعي الوحيد لـ_core.Remove
        // في المشروع كله. يعني علاج بلا نهاية. دلوقتي الاستهلاك بيحصل على السيرفر عند الإتمام.
        var inv = _state != null ? _state.GetComponent<Awlamy.Loot.PlayerInventory>() : null;
        if (inv != null && !string.IsNullOrEmpty(_itemId))
        {
            bool removed = inv.ServerRemove(_itemId, 1);
            Debug.Log($"HEAL_CONSUME item={_itemId} removed={(removed ? 1 : 0)} netId={_state.netId}");
        }
        else Debug.Log($"HEAL_CONSUME_SKIP item={_itemId} reason=no_inventory");
    }

    void OnHealingChanged(bool oldValue, bool newValue)
    {
        Debug.Log(newValue
            ? $"HEAL_TICK start item={_itemId} seconds={_duration:F1}"
            : "HEAL_TICK stop");
    }
}
