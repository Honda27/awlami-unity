using UnityEngine;
using Mirror;
using Awlamy.Net;
using StarterAssets;
using UnityEngine.Animations.Rigging;
using Awlamy.BattleRoyale.Downed;

public class PlayerStateMachine : NetworkBehaviour
{
    [Header("Stats")]
    public int MaxHP = 100;
    public int CurrentHP { get; private set; }

    [Header("Weapon")]
    public WeaponBase CurrentWeapon;
    private WeaponSwitcher _switcher;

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

    // أحداث عامة للـHUD وأرقام الضرر — بديل ما كان PlayerHealth بيطلّعه
    public static event System.Action<string, string, float, bool> OnAnyDamage; // (victimId, attackerId, amount, isZone)
    public static event System.Action<string, string> OnAnyDeath;               // (victimId, killerId)

    private DownedState _downed;
    public bool IsDead => _isDead;
    public bool IsDowned => _downed != null && _downed.IsDowned;

    // 2027-01-02: حالة الشفاء — HealingController بيحطها في Start()
    public bool IsHealing => _healing != null && _healing.IsHealing;
    private Awlamy.Player.HealingController _healing;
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


    void Start()
    {
        _healing = GetComponent<Awlamy.Player.HealingController>();
        if (!isOwned) return;

        CurrentHP = MaxHP;
        EventBus.PlayerHealthChanged(CurrentHP, MaxHP);

        _animator = GetComponentInChildren<Animator>();

        _spine2 = _animator.GetBoneTransform(HumanBodyBones.Chest);

        if (_spine2 != null)
        {
            _originalSpineRotation = _spine2.localRotation;
        }

        _animator = GetComponentInChildren<Animator>();
        _tpc = GetComponent<ThirdPersonController>();
        _aimTargetController = GetComponent<AimTargetController>();

        

        // disable ragdoll on start
        foreach (var rb in GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = true;
    }   

    void Update()
    {
        if (!isOwned) return;
        if (_isDead) return;

        TickDowned();
        if (IsDowned) return;

        // reset aim after shooting stops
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
            //_aimTargetController?.SetAiming(false);
        }
    }

    private void LateUpdate()
    {
        if (!isOwned) return;
        if (_spine2 == null) return;

        if (_aimTimer > 0)
        {
            float pitch = Camera.main.transform.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f; // convert to -180..180 range
            pitch = Mathf.Clamp(pitch, -40f, 40f); // limit so the spine doesn't over-rotate

            _spine2.localRotation = _originalSpineRotation * Quaternion.Euler(pitch, 50, 0);
        }
        else
        {
            _spine2.localRotation = _originalSpineRotation;
        }
    }

    void OnEnable()
    {
        if (!isOwned) return;
        EventBus.OnZoneDamageTick += TakeDamageFromZone;
    }

    void OnDisable()
    {
        EventBus.OnZoneDamageTick -= TakeDamageFromZone;
    }

    // zone tick passes only int damage — wrapper keeps that signature intact
    private void TakeDamageFromZone(int damage)
    {
        TakeDamage(damage, null, true);
    }

    public void TakeDamage(int damage, string attackerId = null, bool isZone = false)
    {
        if (!isOwned) return;
        if (_isDead) return;

        // وهو نازل: الضرر بينقص مدة النزيف بدل ما يقتله
        if (IsDowned) { _downed.TakeDamage(damage); OnAnyDamage?.Invoke(netId.ToString(), attackerId ?? "", damage, isZone); return; }

        // الدرع بيمتص قبل الصحة، والحساب على السيرفر بس
        if (isServer)
        {
            var armor = GetComponent<ArmorSystem>();
            if (armor != null)
            {
                float left = armor.AbsorbServer(damage);
                damage = Mathf.Max(0, Mathf.RoundToInt(left));
                if (damage == 0)
                {
                    OnAnyDamage?.Invoke(netId.ToString(), attackerId ?? "", 0, isZone);
                    EventBus.PlayerHealthChanged(CurrentHP, MaxHP);
                    return;
                }
            }
        }

        CurrentHP -= damage;
        CurrentHP = Mathf.Max(0, CurrentHP);
        EventBus.PlayerHealthChanged(CurrentHP, MaxHP);

        OnAnyDamage?.Invoke(netId.ToString(), attackerId ?? "", damage, isZone);

        // الصحة صفر: ينزل الأول (لو الإنعاش مفتوح)، والموت بس لو النزيف خلص
        if (CurrentHP <= 0 && !TryGoDowned(attackerId)) Die(attackerId);
    }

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

    // called remotely by shooter (runs on shooter's client, targets victim by netId)
    public void RequestDamage(int damage, string attackerId)
    {
        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.RequestDamage(netId, damage, attackerId);
    }

    // بتتنادى من NetRpcRelay على المالك بس (كانت [PunRPC])
    public void ApplyDamage(int damage, string attackerId)
    {
        TakeDamage(damage, attackerId);
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();
        // الهوية الشبكية = netId، والاسم للعرض بس
        if (GameManager.Instance != null)
            GameManager.Instance.LocalPlayerId = netId.ToString();
    }

    private System.Collections.IEnumerator ShootNextFrame()
    {
        yield return new WaitForSeconds(0.2f);

        // لو الحقل مش متوصّل في البريفاب، نلقط السلاح من اللاعب نفسه بدل ما الطلقة تروح فاضي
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

    // ─── الإنعاش: الصحة صفر بتنزّل اللاعب بدل ما تموّته ───────────────────────
    bool TryGoDowned(string killerId)
    {
        if (!AllowDowned || !isOwned) return false;

        // القاتل بيتخزن كل مرة — الـclosure القديم كان بيمسك أول قاتل للأبد
        _lastKillerId = killerId;

        if (_downed == null)
        {
            _downed = new DownedState(MaxHP);
            _downed.BleedOutSeconds = BleedOutSeconds;
            if (BleedOutTiersSeconds != null && BleedOutTiersSeconds.Length > 0)
                _downed.BleedOutTiersSeconds = BleedOutTiersSeconds;
            _downed.ReviveSeconds = ReviveSeconds;
            _downed.ReviveHealthFraction = ReviveHealthFraction;
            _downed.OnRevived += HandleRevived;
            _downed.OnDied += HandleDownedDeath;
        }
        if (_downed.IsDowned || _downed.IsDead) return false;

        _downed.ForceDown();
        if (_tpc != null) _tpc.enabled = false;
        EventBus.PlayerDowned(_downed.BleedOutRemaining);
        Debug.Log("REVIVE_DOWNED netId=" + netId + " bleed=" + _downed.BleedOutRemaining
                  + " down=" + _downed.DownCount + " killer=" + (killerId ?? ""));
        return true;
    }

    string _lastKillerId;

    void HandleDownedDeath()
    {
        Die(_lastKillerId);
    }

    void HandleRevived()
    {
        CurrentHP = Mathf.Max(1, Mathf.RoundToInt(MaxHP * ReviveHealthFraction));
        if (_tpc != null) _tpc.enabled = true;
        EventBus.PlayerHealthChanged(CurrentHP, MaxHP);
        EventBus.PlayerRevived(CurrentHP);
        Debug.Log("REVIVE_UP netId=" + netId + " hp=" + CurrentHP);
    }

    void TickDowned()
    {
        if (_downed == null || !_downed.IsDowned) return;

        // الإنعاش الذاتي: زرار R من الـInput System الجديد (القديم مقفول في المشروع)
        int revivers = 0;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.rKey.isPressed) revivers = 1;
        float before = _downed.Progress01;
        _downed.Tick(Time.deltaTime, revivers);
        // الـHUD بيقرا النزيف والتقدم من هنا — مش بيعرض شاشة الموت وهو نازل
        EventBus.DownedTick(_downed.BleedOutRemaining, _downed.Progress01);

        if (Mathf.Abs(_downed.Progress01 - before) > 0.05f)
            Debug.Log("REVIVE_PROGRESS netId=" + netId + " p=" + _downed.Progress01.ToString("0.00")
                      + " bleed=" + _downed.BleedOutRemaining.ToString("0.0"));
    }

    private void Die(string killerId = null)
    {
        if (_isDead) return;
        _isDead = true;
        OnAnyDeath?.Invoke(netId.ToString(), killerId ?? "");

        // disable movement
        if (_tpc != null) _tpc.enabled = false;

        // play death anim locally
        PlayDeathAnim();

        // fire local event for HUD death screen
        if (isOwned)
            EventBus.PlayerDied();

        // notify all clients via the relay — the server reports the elimination there
        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.ReportDeath(netId, killerId);
    }

    // عامة لأن الريلاي بيناديها على كل جهاز
    public void PlayDeathAnim()
    {
        // disable animator
        var anim = GetComponentInChildren<Animator>();
        if (anim != null) anim.enabled = false;

        // disable character controller
        var cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        // enable ragdoll
        foreach (var rb in GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = false;
    }

    public void TakeDamageFromBot(int damage)
    {
        if (!isOwned) return;
        TakeDamage(damage, null);
    }

    /// <summary>شفاء على السيرفر بس. CurrentHP سترها private — من هنا بس تتزوّد.</summary>
    [Server]
    public void ServerHeal(int amount)
    {
        if (amount <= 0 || IsDead) return;
        int before = CurrentHP;
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        if (CurrentHP == before) return;
        EventBus.PlayerHealthChanged(CurrentHP, MaxHP);
        Debug.Log($"HP_HEAL netId={netId} before={before} after={CurrentHP} amount={amount}");
    }
}