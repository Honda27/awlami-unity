// PATH: Assets/_Project/Scripts/StateMachine/PlayerStateMachine.cs  (v2 — إصلاح مسار الضرر)
//
// ليه الملف ده بيتغير كله مش بسطرين:
//   الصحة كانت بتتحسب على جهاز كل لاعب لوحده، والدرع مكانش بيتخصم غير للهوست.
//   المشكلة مش في سطر — في مين بيملك الحقيقة. الحقيقة بقت على السيرفر.
//
// الستة اللي اتصلحوا:
//   ١. الدرع بيخصم على السيرفر — الضرر بيتطبق هناك، والعميل بيستقبل النتيجة.
//   ٢. CurrentHP بقت [SyncVar] — صحة واحدة للاعب على كل الأجهزة.
//   ٣. التهيئة اتنقلت من Start() لحارس isOwned → OnStartServer / Awake.
//   ٤. الراجدول بيتقفل لكل اللاعبين عن طريق hook على _isDead.
//   ٥. _tpc بيتلقط في Awake — على السيرفر كمان.
//   ٦. ضرر الحلقة بيتطبق على السيرفر.
//
// وزيادة: الدرع بقى بيتخطى في ضرر الحلقة — ده كان عيب رقم ١٢ في سجل العيوب.
//
// سطور التحقق: HP_INIT · HP_HIT · HP_DEAD · HP_REVIVE · ARMOR_TAKEN · ZONE_DAMAGE

using UnityEngine;
using Mirror;
using Awlamy.Net;
using StarterAssets;
using UnityEngine.Animations.Rigging;
using Awlamy.BattleRoyale.Downed;

public class PlayerStateMachine : NetworkBehaviour, IDamageable
{
    [Header("Stats")]
    public int MaxHP = 100;

    // الصحة بقت متزامنة. مفيش رقم محلي تاني.
    [SyncVar(hook = nameof(OnHpChanged))]
    private int _hp;
    public int CurrentHP => _hp;

    // ٢ يناير — اللاعب بقى هدف للضرر الشبكي زي البوت. قبل كده HitboxRouter كان بيرجع false عليه.
    public bool IsAlive { get { return !_isDead; } }
    [SerializeField] private ArmorSystem _armorSystem;

    public void ApplyDamage(in DamageInfo info)
    {
        if (!isServer) return;                  // 2027-01-02: الحساب سيرفر-سلطة، مش على العميل
        if (!IsAlive || !info.IsValid) return;

        int amount = Mathf.RoundToInt(info.Amount);

        // ٢ يناير: الدرع كان صفر مستدعي — ServerAbsorb موجود ومحدش بيناديه، فالضرر بيعدّي كامل.
        if (_armorSystem == null) _armorSystem = GetComponent<ArmorSystem>();
        if (_armorSystem != null)
        {
            int after = _armorSystem.ServerAbsorb(amount, info.Headshot);
            Debug.Log($"DAMAGE_ARMOR netId={netId} before={amount} after={after} headshot={(info.Headshot ? 1 : 0)}");
            amount = after;
        }

        if (amount <= 0) return;
        TakeDamage(amount, info.AttackerId);
    }

    [Header("Weapon")]
    public WeaponBase CurrentWeapon;
    private WeaponSwitcher _switcher;

    [SyncVar(hook = nameof(OnDeadChanged))]
    private bool _isDead;

    // ─── الإنعاش ────────────────────────────────────────────────────────────────
    [Header("الإنعاش")]
    [Tooltip("لو مقفول: الصحة صفر = موت مباشر زي الأول.")]
    public bool AllowDowned = true;
    public float BleedOutSeconds = 60f;
    [Tooltip("مدة النزيف لكل مرة نزول: ٩٠ ← ٦٠ ← ٣٠ ← ١٥. آخر رقم بيتكرر بعد كده.")]
    public float[] BleedOutTiersSeconds = { 90f, 60f, 30f, 15f };
    public float ReviveSeconds = 6f;
    public float ReviveHealthFraction = 0.3f;

    public static event System.Action<string, string, float, bool> OnAnyDamage;
    public static event System.Action<string, string> OnAnyDeath;

    private DownedState _downed;
    public bool IsDead => _isDead;
    public bool IsDowned => _downed != null && _downed.IsDowned;
    public float DownedProgress01 => _downed == null ? 0f : _downed.Progress01;
    public float BleedOutRemaining => _downed == null ? 0f : _downed.BleedOutRemaining;

    // aim
    private Animator _animator;
    private ThirdPersonController _tpc;
    private float _aimTimer;
    private const float AIM_DURATION = 0.5f;
    private AimTargetController _aimTargetController;
    private Transform _spine2;
    private Quaternion _originalSpineRotation;
    [SerializeField] private Vector3 aimRotationOffset = new Vector3(0, 100f, 0);

    private RigBuilder _rigBuilder;
    private Rigidbody[] _ragdollBodies;

    private bool _selfReviveHeld;
    private string _lastKillerId;
    private float _lastBleedSent = -1f;

    // ─── دورة الحياة ───────────────────────────────────────────────────────────

    void Awake()
    {
        // ٥. المراجع بتتلقط هنا — قبل أي حارس، وعلى السيرفر كمان
        _animator = GetComponentInChildren<Animator>();
        _tpc = GetComponent<ThirdPersonController>();
        _aimTargetController = GetComponent<AimTargetController>();
        _ragdollBodies = GetComponentsInChildren<Rigidbody>(true);

        if (_animator != null) _spine2 = _animator.GetBoneTransform(HumanBodyBones.Chest);
        if (_spine2 != null) _originalSpineRotation = _spine2.localRotation;
    }

    public override void OnStartServer()
    {
        // ٣. التهيئة على السيرفر — مش جوّه حارس المالك
        _hp = MaxHP;

        // ٦. ضرر الحلقة على السيرفر
        EventBus.OnZoneDamageTick += ServerZoneTick;

        EnsureDowned();

        Debug.Log($"HP_INIT netId={netId} hp={_hp} max={MaxHP}");
    }

    public override void OnStopServer()
    {
        EventBus.OnZoneDamageTick -= ServerZoneTick;
    }

    public override void OnStartClient()
    {
        // ٤. الراجدول بيتقفل عند الجميع، مش عند صاحبه بس
        FreezeRagdoll(true);
        if (_isDead) ApplyDeathVisuals();
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();
        if (GameManager.Instance != null)
            GameManager.Instance.LocalPlayerId = netId.ToString();
    }

    void OnDestroy()
    {
        if (isServer) EventBus.OnZoneDamageTick -= ServerZoneTick;
    }

    // ─── الصحة ────────────────────────────────────────────────────────────────

    void OnHpChanged(int oldV, int newV)
    {
        EventBus.PlayerHealthChanged(newV, MaxHP);
    }

    /// <summary>السيرفر بس. أي زيادة في الصحة بتمر من هنا.</summary>
    [Server]
    public void ServerHeal(int amount)
    {
        if (amount <= 0 || _isDead) return;
        int before = _hp;
        _hp = Mathf.Min(MaxHP, _hp + amount);
        if (_hp == before) return;
        EventBus.PlayerHealthChanged(_hp, MaxHP);
        Debug.Log($"HP_HEAL netId={netId} before={before} after={_hp} amount={amount}");
    }

    // ─── الضرر ────────────────────────────────────────────────────────────────

    /// <summary>نقطة الدخول الوحيدة للضرر. السيرفر بس.</summary>
    [Server]
    public void ServerApplyDamage(int damage, string attackerId = null, bool isZone = false)
    {
        if (_isDead || damage <= 0) return;

        // وهو نازل: الضرر بينقص مدة النزيف بدل ما يقتله
        if (IsDowned)
        {
            _downed.TakeDamage(damage);
            OnAnyDamage?.Invoke(netId.ToString(), attackerId ?? "", damage, isZone);
            return;
        }

        // ١. الدرع بيخصم هنا — على السيرفر، قبل ما الصحة تتغير
        //    وضرر الحلقة بيتخطى الدرع زي المرجع
        if (!isZone)
        {
            var armor = GetComponent<ArmorSystem>();
            if (armor != null)
            {
                int before = armor.Armor;
                float left = armor.AbsorbServer(damage);
                damage = Mathf.Max(0, Mathf.RoundToInt(left));
                Debug.Log($"ARMOR_TAKEN netId={netId} before={before} after={armor.Armor} absorbed={before - armor.Armor} toHP={damage}");
                if (damage == 0)
                {
                    OnAnyDamage?.Invoke(netId.ToString(), attackerId ?? "", 0, isZone);
                    return;
                }
            }
        }
        else
        {
            Debug.Log($"ZONE_DAMAGE netId={netId} amount={damage} armor={GetComponent<ArmorSystem>()?.Armor ?? -1}");
        }

        // ٢. الصحة بتتغير على السيرفر — و[SyncVar] بتوصلها للكل
        int hpBefore = _hp;
        _hp = Mathf.Max(0, _hp - damage);

        OnAnyDamage?.Invoke(netId.ToString(), attackerId ?? "", damage, isZone);
        Debug.Log($"HP_HIT netId={netId} dmg={damage} before={hpBefore} after={_hp} zone={isZone} attacker={attackerId ?? "-"}");

        if (_hp <= 0 && !TryGoDowned(attackerId)) Die(attackerId);
    }

    /// <summary>متوافقة مع النداءات القديمة. على العميل بتبعت للسيرفر.</summary>
    public void TakeDamage(int damage, string attackerId = null, bool isZone = false)
    {
        if (isServer) { ServerApplyDamage(damage, attackerId, isZone); return; }
        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.RequestDamage(netId, damage, attackerId);
    }

    /// <summary>كانت بتتنادى من الريلاي على المالك. بقت alias — الضرر على السيرفر.</summary>
    public void ApplyDamage(int damage, string attackerId) => TakeDamage(damage, attackerId);

    // ٦. الحلقة بتضرب السيرفر
    private void ServerZoneTick(int damage)
    {
        if (!isServer || _isDead) return;
        ServerApplyDamage(damage, null, true);
    }

    // ─── الإنعاش ──────────────────────────────────────────────────────────────

    void EnsureDowned()
    {
        if (_downed != null) return;

        _downed = new DownedState(MaxHP);
        _downed.BleedOutSeconds = BleedOutSeconds;
        if (BleedOutTiersSeconds != null && BleedOutTiersSeconds.Length > 0)
            _downed.BleedOutTiersSeconds = BleedOutTiersSeconds;
        _downed.ReviveSeconds = ReviveSeconds;
        _downed.ReviveHealthFraction = ReviveHealthFraction;
        _downed.OnRevived += HandleRevived;
        _downed.OnDied += HandleDownedDeath;
    }

    [Server]
    bool TryGoDowned(string killerId)
    {
        if (!AllowDowned) return false;

        _lastKillerId = killerId;
        EnsureDowned();

        if (_downed.IsDowned || _downed.IsDead) return false;

        _downed.ForceDown();
        if (_tpc != null) _tpc.enabled = false;

        RpcDowned(_downed.BleedOutRemaining, _downed.Progress01);
        Debug.Log("REVIVE_DOWNED netId=" + netId + " bleed=" + _downed.BleedOutRemaining
                  + " down=" + _downed.DownCount + " killer=" + (killerId ?? ""));
        return true;
    }

    [Server]
    void HandleDownedDeath() => Die(_lastKillerId);

    [Server]
    void HandleRevived()
    {
        _hp = Mathf.Max(1, Mathf.RoundToInt(MaxHP * ReviveHealthFraction));
        if (_tpc != null) _tpc.enabled = true;
        EventBus.PlayerHealthChanged(_hp, MaxHP);
        RpcRevived(_hp);
        Debug.Log("REVIVE_UP netId=" + netId + " hp=" + _hp);
    }

    /// <summary>للإنعاش في المكان من صندوق الموت.</summary>
    [Server]
    public void ServerReviveAt(Vector3 position, int health)
    {
        if (!_isDead) { Debug.Log($"REVIVE_AT_REJECT netId={netId} reason=alive"); return; }

        if (TryGetComponent<CharacterController>(out var cc)) cc.enabled = false;
        transform.position = position;
        if (TryGetComponent<CharacterController>(out cc)) cc.enabled = true;

        _isDead = false;
        _hp = Mathf.Clamp(health, 1, MaxHP);
        _downed = null;
        EnsureDowned();

        ApplyDeathVisuals();
        EventBus.PlayerHealthChanged(_hp, MaxHP);
        RpcRevived(_hp);

        Debug.Log($"REVIVE_AT netId={netId} hp={_hp} pos={position.x:F1},{position.z:F1}");
    }

    [Server]
    void TickDownedServer()
    {
        if (_downed == null || !_downed.IsDowned) return;

        int revivers = _selfReviveHeld ? 1 : 0;
        float before = _downed.Progress01;
        _downed.Tick(Time.deltaTime, revivers);

        if (Mathf.Abs(_downed.BleedOutRemaining - _lastBleedSent) > 0.5f)
        {
            _lastBleedSent = _downed.BleedOutRemaining;
            RpcDowned(_downed.BleedOutRemaining, _downed.Progress01);
        }

        if (Mathf.Abs(_downed.Progress01 - before) > 0.05f)
            Debug.Log("REVIVE_PROGRESS netId=" + netId + " p=" + _downed.Progress01.ToString("0.00")
                      + " bleed=" + _downed.BleedOutRemaining.ToString("0.0"));
    }

    [Command]
    private void CmdSetReviving(bool held)
    {
        _selfReviveHeld = held;
    }

    // ─── الموت ────────────────────────────────────────────────────────────────

    [Server]
    private void Die(string killerId = null)
    {
        if (_isDead) return;

        _isDead = true;                    // الـhook بيوقف الراجدول عند الجميع
        OnAnyDeath?.Invoke(netId.ToString(), killerId ?? "");

        RpcDied();

        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.ReportDeath(netId, killerId);
        Debug.Log($"HP_DEAD netId={netId} killer={killerId ?? "-"}");
    }

    void OnDeadChanged(bool oldV, bool newV)
    {
        if (newV) ApplyDeathVisuals();
    }

    /// <summary>بيتنفذ على كل الأجهزة — مش على جهاز المالك بس.</summary>
    void ApplyDeathVisuals()
    {
        if (_tpc != null) _tpc.enabled = false;
        if (_animator != null) _animator.enabled = false;
        if (TryGetComponent<CharacterController>(out var cc)) cc.enabled = false;
        FreezeRagdoll(false);
    }

    void FreezeRagdoll(bool kinematic)
    {
        if (_ragdollBodies == null) _ragdollBodies = GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < _ragdollBodies.Length; i++)
            if (_ragdollBodies[i] != null) _ragdollBodies[i].isKinematic = kinematic;
    }

    /// <summary>متوافقة مع النداءات القديمة.</summary>
    public void PlayDeathAnim() => ApplyDeathVisuals();

    // ─── RPCs للواجهة ─────────────────────────────────────────────────────────

    [ClientRpc]
    void RpcDowned(float bleed, float progress)
    {
        EventBus.PlayerDowned(bleed);
        EventBus.DownedTick(bleed, progress);
    }

    [ClientRpc]
    void RpcRevived(int hp) => EventBus.PlayerRevived(hp);

    [ClientRpc]
    void RpcDied() { if (isOwned) EventBus.PlayerDied(); }

    // ─── التحديث ──────────────────────────────────────────────────────────────

    void Update()
    {
        if (isServer && !_isDead) TickDownedServer();
        if (isOwned && !_isDead) OwnerTick();
    }

    void OwnerTick()
    {
        if (IsDowned)
        {
            // الإنعاش الذاتي: زرار R — بيتبعت للسيرفر كحالة، مش بيتحسب محليًا
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool held = kb != null && kb.rKey.isPressed;
            if (held != _selfReviveHeld) { _selfReviveHeld = held; CmdSetReviving(held); }
            return;
        }

        if (_aimTimer > 0)
        {
            _aimTimer -= Time.deltaTime;
            if (_aimTimer <= 0)
            {
                _animator?.SetBool("Aiming", false);
                if (_tpc != null) _tpc.strafe = false;
            }
        }
        if (_aimTimer <= 0)
        {
            _animator?.SetBool("Aiming", false);
            if (_tpc != null) _tpc.strafe = false;
        }
    }

    private void LateUpdate()
    {
        if (!isOwned) return;
        if (_spine2 == null) return;

        if (_aimTimer > 0)
        {
            float pitch = Camera.main.transform.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;

            _spine2.localRotation = Quaternion.Euler(pitch * 0.5f, _originalSpineRotation.eulerAngles.y, _originalSpineRotation.eulerAngles.z);
        }
        else
        {
            _spine2.localRotation = _originalSpineRotation;
        }
    }

    // ─── السلاح ───────────────────────────────────────────────────────────────

    public void TryShoot()
    {
        if (!isOwned) return;
        if (_isDead) return;

        _animator?.SetBool("Aiming", true);
        if (_tpc != null) _tpc.strafe = true;
        _aimTargetController?.SetAiming(true);
        _aimTimer = AIM_DURATION;

        StartCoroutine(ShootNextFrame());
    }

    public void RequestDamage(int damage, string attackerId)
    {
        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.RequestDamage(netId, damage, attackerId);
    }

    private System.Collections.IEnumerator ShootNextFrame()
    {
        yield return new WaitForSeconds(0.2f);

        var w = _switcher != null ? _switcher.Active : CurrentWeapon;
        if (w == null)
        {
            _switcher = GetComponent<WeaponSwitcher>();
            w = _switcher != null ? _switcher.Active : GetComponentInChildren<WeaponBase>(true);
            if (CurrentWeapon == null) CurrentWeapon = w;
            Debug.Log($"PLAYER_WEAPON_AUTOWIRE netId={netId} weapon={(w == null ? "NONE" : w.GetType().Name)}" +
                      $" catalogId={(w == null ? "-" : w.catalogId)}");
        }
        w?.TryShoot();
    }

    public void TakeDamageFromBot(int damage)
    {
        // البوتات بتضرب على السيرفر
        if (isServer) ServerApplyDamage(damage, null);
    }
}
