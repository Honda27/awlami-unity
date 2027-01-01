using UnityEngine;
using Mirror;
using Awlamy.Net;
using StarterAssets;
using UnityEngine.Animations.Rigging;

public class PlayerStateMachine : NetworkBehaviour
{
    [Header("Stats")]
    public int MaxHP = 100;
    public int CurrentHP { get; private set; }

    [Header("Weapon")]
    public WeaponBase CurrentWeapon;

    private bool _isDead;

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
        TakeDamage(damage, null);
    }

    public void TakeDamage(int damage, string attackerId = null)
    {
        if (!isOwned) return;
        if (_isDead) return;

        CurrentHP -= damage;
        CurrentHP = Mathf.Max(0, CurrentHP);
        EventBus.PlayerHealthChanged(CurrentHP, MaxHP);

        if (CurrentHP <= 0) Die(attackerId);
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
        CurrentWeapon?.TryShoot();
    }

    private void Die(string killerId = null)
    {
        if (_isDead) return;
        _isDead = true;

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
}