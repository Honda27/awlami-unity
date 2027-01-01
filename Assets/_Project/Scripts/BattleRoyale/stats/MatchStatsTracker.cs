// MatchStatsTracker.cs — بيجمع إحصاءات الماتش على السيرفر بس (زي المواصفة: if (!isServer) return).
// مفيش نسخة تانية من الإحصاءات: بيقرأ من EventBus ومن PlayerStateMachine، وبيسجّل في جدول واحد.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class MatchStatsTracker : NetworkBehaviour
{
    public static MatchStatsTracker Instance { get; private set; }

    [SerializeField] private float _distanceSampleSeconds = 0.5f;   // ٢ هرتز، مش كل فريم

    private readonly Dictionary<string, PlayerMatchStats> _rows = new Dictionary<string, PlayerMatchStats>();
    private readonly Dictionary<string, Vector3> _lastPos = new Dictionary<string, Vector3>();
    private float _sampleTimer;

    public bool IsTracking { get; private set; }
    public int Count => _rows.Count;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(this); return; }
    }

    private void OnEnable()
    {
        EventBus.OnMatchStarted += HandleMatchStarted;
        EventBus.OnWeaponFired += HandleWeaponFired;
        EventBus.OnPlayerEliminated += HandleEliminated;
        PlayerStateMachine.OnAnyDamage += HandleDamage;
        PlayerStateMachine.OnAnyDeath += HandleDeath;
    }

    private void OnDisable()
    {
        EventBus.OnMatchStarted -= HandleMatchStarted;
        EventBus.OnWeaponFired -= HandleWeaponFired;
        EventBus.OnPlayerEliminated -= HandleEliminated;
        PlayerStateMachine.OnAnyDamage -= HandleDamage;
        PlayerStateMachine.OnAnyDeath -= HandleDeath;
    }

    private void HandleMatchStarted(int totalPlayers)
    {
        if (!isServer) return;
        _rows.Clear();
        _lastPos.Clear();
        IsTracking = true;
        Debug.Log("[MatchStatsTracker] بدأ التتبّع — players=" + totalPlayers);
    }

    private PlayerMatchStats Row(string id)
    {
        if (string.IsNullOrEmpty(id)) id = "world";
        if (!_rows.TryGetValue(id, out var r))
        {
            r = new PlayerMatchStats { PlayerId = id, Placement = 0 };
            _rows[id] = r;
        }
        return r;
    }

    private void HandleWeaponFired(string weaponType)
    {
        if (!isServer) return;
        // مش عارفين الضارب من الحدث (نص بس) — بنحسبه على اللاعب المحلي/السيرفر
        string id = NetworkServer.localConnection != null ? "server" : "local";
        var r = Row(id); r.ShotsFired++; _rows[id] = r;
    }

    private void HandleDamage(string victimId, string attackerId, float amount, bool zone)
    {
        if (!isServer) return;
        if (!zone && !string.IsNullOrEmpty(attackerId))
        {
            var a = Row(attackerId); a.DamageDealt += amount; a.ShotsHit++; _rows[attackerId] = a;
        }
        var v = Row(victimId); v.DamageTaken += amount; _rows[victimId] = v;
    }

    private void HandleEliminated(string playerId, int placement)
    {
        if (!isServer) return;
        var r = Row(playerId);
        r.Placement = placement;
        if (MatchManager.Instance != null && MatchManager.Instance.MatchStartTime > 0f)
            r.SurvivalSeconds = Time.time - MatchManager.Instance.MatchStartTime;
        _rows[playerId] = r;
    }

    private void HandleDeath(string playerId, string killerId)
    {
        if (!isServer) return;
        var d = Row(playerId); d.Deaths++; _rows[playerId] = d;
        if (!string.IsNullOrEmpty(killerId))
        {
            var k = Row(killerId); k.Kills++; _rows[killerId] = k;
        }
    }

    private void Update()
    {
        if (!isServer || !IsTracking) return;
        _sampleTimer += Time.deltaTime;
        if (_sampleTimer < _distanceSampleSeconds) return;
        _sampleTimer = 0f;

        foreach (var ph in FindObjectsOfType<PlayerStateMachine>())
        {
            string id = ph.netId.ToString();
            Vector3 p = ph.transform.position;
            if (_lastPos.TryGetValue(id, out var last))
            {
                var r = Row(id);
                r.DistanceMeters += Vector3.Distance(last, p);
                _rows[id] = r;
            }
            _lastPos[id] = p;
        }
    }

    public void RecordPlacement(string playerId, int placement) => HandleEliminated(playerId, placement);

    public List<PlayerMatchStats> Snapshot()
    {
        var list = new List<PlayerMatchStats>(_rows.Values);
        list.Sort((a, b) => b.DamageDealt.CompareTo(a.DamageDealt));
        return list;
    }

    public void StopTracking() => IsTracking = false;
}
