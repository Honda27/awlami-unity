// PlayerHealth.cs — صحة اللاعب، سيرفر-سلطة. ده مصدر الحقيقة الوحيد لصحة اللاعب في مسار الضرر الجديد.
//
// الأرقام المحسوبة من القيم الموجودة في الريبو (مش تخمين):
//   RifleWeapon: Damage=20 · FireRate=8/ث → 160 ضرر/ث
//   WeaponBase/Pistol: Damage=25 · FireRate=2/ث → 50 ضرر/ث
//   على 150 صحة: البندقية 150/160 = 0.94 ث للقتل (8 طلقات) — الرقم اللي اتقرر لباتل رويال 100 لاعب.
//   على 100 صحة كان هيبقى 0.63 ث (5 طلقات) = سريع جدًا.
//   _maxHealth = 150 هو القرار. ضرر الأسلحة ما اتلمسش.
using System;
using Awlamy.BattleRoyale.Downed;
using Awlamy.Net;
using Mirror;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int _maxHealth = 150;     // القرار: 150 (TTK 0.94 ث على البندقية)
    [SerializeField] private float _downedAt = 0f;     // نسبة الصحة اللي عندها اللاعب ينزل (0 = مقفول)

    [SyncVar] private int _health;
    [SyncVar] private bool _alive = true;

    [Header("Revive")]
    [SerializeField] private bool _useDownedState = true;
    [SerializeField] private float _bleedOutSeconds = 60f;

    private DownedState _downed;
    private ArmorSystem _armor;

    public int MaxHealth => _maxHealth;
    public int Health => _health;
    public bool IsAlive => _alive;
    public bool IsDowned => _downed != null && _downed.IsDowned;
    public float Normalized => _maxHealth <= 0 ? 0f : Mathf.Clamp01((float)_health / _maxHealth);

    // أحداث ثابتة: الـtracker بيسمعها من غير ما يمسك كل لاعب بنفسه
    public static event Action<string, string, float, bool> OnAnyDamage;  // (victimId, attackerId, amount, isZone)
    public static event Action<string, string> OnAnyDeath;                // (victimId, killerId)

    public event Action<int, int> OnHealthChanged;   // (current, max)
    public event Action<DamageInfo> OnDamaged;
    public event Action<string> OnDied;              // killerId

    private void Awake()
    {
        _health = _maxHealth;
        _armor = GetComponent<ArmorSystem>();
        if (_useDownedState)
        {
            _downed = new DownedState(_maxHealth);
            _downed.BleedOutSeconds = _bleedOutSeconds;
            _downed.OnDied += HandleBleedOut;
        }
    }

    public override void OnStartServer()
    {
        _health = _maxHealth;
        _alive = true;
        Debug.Log($"[PlayerHealth] spawned netId={netId} hp={_health}/{_maxHealth}");
    }

    public override void OnStartClient()
    {
        OnHealthChanged?.Invoke(_health, _maxHealth);
    }

    // ── الضرر: السيرفر بس هو اللي بينفّذ ────────────────────────────────
    public void ApplyDamage(in DamageInfo info)
    {
        if (!isServer)
        {
            Debug.LogWarning("[PlayerHealth] ApplyDamage على عميل — مرفوض (سيرفر-سلطة)");
            return;
        }
        if (!_alive || !info.IsValid) return;

        int before = _health;
        int incoming = Mathf.RoundToInt(info.Amount);
        // الدرع والخوذة بيخصموا قبل الصحة (character.gd ٥٢٦–٥٧٥)
        if (_armor != null) incoming = _armor.ServerAbsorb(incoming, info.Headshot);
        _health = Mathf.Max(0, _health - incoming);
        OnDamaged?.Invoke(info);
        bool zoneHit = string.IsNullOrEmpty(info.AttackerId) || info.AttackerId == "zone";
        OnAnyDamage?.Invoke(netId.ToString(), info.AttackerId, info.Amount, zoneHit);
        SendHealthToOwner();
        Debug.Log($"[PlayerHealth] netId={netId} -{info.Amount} → {_health}/{_maxHealth} by={(string.IsNullOrEmpty(info.AttackerId) ? "world" : info.AttackerId)}");

        // ضرر المنطقة ما بينزّلش اللاعب — بينزّل صحته وبس
        bool zone = string.IsNullOrEmpty(info.AttackerId) || info.AttackerId == "zone";

        if (_downed != null && !zone && _downedAt > 0f && _health <= _maxHealth * _downedAt && !_downed.IsDowned)
        {
            _downed.ForceDown();
            Debug.Log($"[PlayerHealth] netId={netId} downed at {_health}/{_maxHealth}");
            return;
        }

        if (_health <= 0 && before > 0)
            Die(info.AttackerId);
    }

    private void Die(string killerId)
    {
        if (!_alive) return;
        _alive = false;
        OnAnyDeath?.Invoke(netId.ToString(), killerId);
        OnDied?.Invoke(killerId);
        SendDeathToOwner();
        ReportElimination(killerId);
        Debug.Log($"[PlayerHealth] netId={netId} DEAD killer={(string.IsNullOrEmpty(killerId) ? "world" : killerId)}");
    }

    private void HandleBleedOut()
    {
        if (!isServer) return;
        Die(string.Empty);
    }

    private void ReportElimination(string killerId)
    {
        if (!isServer) return;
        int alive = Mathf.Max(1, NetworkServer.connections.Count);
        Guard.Or(EliminationManager.Instance, "EliminationManager")?.ReportElimination(netId.ToString(), alive, killerId);
    }

    public void ServerHeal(int amount)
    {
        if (!isServer || !_alive || amount <= 0) return;
        _health = Mathf.Min(_maxHealth, _health + amount);
        SendHealthToOwner();
    }

    // ── الشبكة: للمالك بس ────────────────────────────────────────────────
    // كان [ClientRpc] = بيتبعت لكل العملاء، فشريط الصحة عند أي عميل كان بيتغيّر لصحة
    // اللي اتضرب، وأي عميل كان بينزل وضع المراقب لما أي لاعب يموت. [TargetRpc] بيوصل
    // لصاحب اللاعب بس (connectionToClient)، فكل عميل بيشوف صحته وموته هو.
    private void SendHealthToOwner()
    {
        if (!isServer || connectionToClient == null) return;
        TargetOnHealthChanged(connectionToClient, _health, _maxHealth);
    }

    private void SendDeathToOwner()
    {
        if (!isServer || connectionToClient == null) return;
        TargetOnDied(connectionToClient);
    }

    [TargetRpc]
    private void TargetOnHealthChanged(NetworkConnectionToClient target, int current, int max)
    {
        OnHealthChanged?.Invoke(current, max);
        EventBus.PlayerHealthChanged(current, max);
    }

    [TargetRpc]
    private void TargetOnDied(NetworkConnectionToClient target)
    {
        EventBus.PlayerDied();
    }

    private void Update()
    {
        if (!isServer || _downed == null || !_downed.IsDowned) return;
        _downed.Tick(Time.deltaTime, 0);
    }
}
