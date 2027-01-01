// PATH: Assets/_Project/Scripts/Zone/ZoneController.cs
// بيتحقق منه: الدايرة بتقفل على ٦ مراحل بوقت السيرفر، والضرر بيزيد كل مرحلة، وكل حاجة بتتسجل باللوج.
// ملاحظة تركيب: عطّل مكوّن ZoneManager في مشهد Arena_01 — الملف ده بياخد مكانه بنفس أحداث EventBus.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

/// <summary>
/// تحكم المنطقة الآمنة — السيرفر بس بيحسب، والكلاينتس بتستقبل المركز ونصف القطر.
/// المراحل مربوطة بساعة السيرفر (ServerClock) مش بساعة الجهاز: كل لاعب بيشوف نفس المرحلة في نفس اللحظة.
/// سطور التحقق: ZONE_READY · ZONE_PHASE · ZONE_DAMAGE · ZONE_FINAL · ZONE_ENDED
/// </summary>
public class ZoneController : NetworkBehaviour
{
    public static ZoneController Instance { get; private set; }

    [Header("المراحل — نصف القطر بالمتر")]
    [SerializeField] private float[] _radiusSteps = { 400f, 300f, 200f, 120f, 70f, 30f, 0f };

    [Header("توقيت كل مرحلة بالثواني")]
    [Tooltip("هدوء قبل التحذير")]
    [SerializeField] private float _holdSeconds = 45f;
    [Tooltip("تحذير قبل التقلص")]
    [SerializeField] private float _warningSeconds = 30f;
    [Tooltip("مدة التقلص نفسه")]
    [SerializeField] private float _shrinkSeconds = 25f;

    [Header("الضرر لكل مرحلة — بيزيد مع كل مرحلة")]
    [SerializeField] private int[] _damagePerPhase = { 1, 2, 4, 7, 10, 15, 20 };

    [Header("الخريطة")]
    [SerializeField] private float _mapSize = 800f;

    // حالة متزامنة — الكلاينت بيرسم بيها
    [SyncVar(hook = nameof(OnPhaseChanged))] private int _phase;
    [SyncVar] private Vector3 _center;
    [SyncVar] private float _radius;
    [SyncVar] private bool _ended;

    private double _matchStartUtc;
    private bool _started;
    private Vector3 _nextCenter;
    private float _nextRadius;
    private float _damageTimer;

    public int Phase => _phase;
    public Vector3 Center => _center;
    public float Radius => _radius;
    public bool Ended => _ended;
    public Vector3 NextCenter => _nextCenter;
    public float NextRadius => _nextRadius;
    public float PhaseSeconds => _holdSeconds + _warningSeconds + _shrinkSeconds;

    private void Awake() { Instance = this; }

    public override void OnStartServer()
    {
        _center = Vector3.zero;
        _radius = _radiusSteps[0];
        _phase = 0;
        _ended = false;
        _matchStartUtc = ServerClock.IsSynced ? ServerClock.UtcNow.ToOADate() : NowDays();
        _started = true;
        Debug.Log($"ZONE_READY phases={_radiusSteps.Length} r={_radius:F0} clock={(ServerClock.IsSynced ? "server" : "local_fallback")}");
        EventBus.ZonePhaseChanged(0);
    }

    [ServerCallback]
    private void Update()
    {
        if (!_started || _ended) return;
        if (!NetBridge.IsServer) return;

        double now = ServerClock.IsSynced ? ServerClock.UtcNow.ToOADate() : NowDays();
        double elapsed = (now - _matchStartUtc) * 86400.0;   // ثواني

        int phase = Mathf.FloorToInt((float)(elapsed / PhaseSeconds));
        if (phase >= _radiusSteps.Length) phase = _radiusSteps.Length - 1;

        if (phase != _phase) AdvanceTo(phase, elapsed);

        TickDamage(elapsed);
    }

    private static double NowDays() => System.DateTime.UtcNow.ToOADate();

    // ── التقدّم بين المراحل ─────────────────────────────────────────
    [Server]
    private void AdvanceTo(int phase, double elapsed)
    {
        float from = _radiusSteps[Mathf.Max(0, phase - 1)];
        float to = _radiusSteps[phase];

        _nextRadius = to;
        _nextCenter = PickNextCenter(_center, from, to, phase);

        Debug.Log($"ZONE_PHASE n={phase} r={to:F0} from={from:F0} at={elapsed:F0}s center={_nextCenter.x:F0},{_nextCenter.z:F0}");

        EventBus.ZoneWarning(_warningSeconds);
        EventBus.ZoneShrinkStarted(_center, from, _nextCenter, to, _shrinkSeconds);
        EventBus.ZonePhaseChanged(phase);

        _phase = phase;
        _center = _nextCenter;
        _radius = to;

        if (to <= 0.5f)
        {
            _ended = true;
            Debug.Log($"ZONE_FINAL r=0 phase={phase}");
            Debug.Log("ZONE_ENDED");
        }
    }

    private Vector3 PickNextCenter(Vector3 current, float currentRadius, float nextRadius, int phase)
    {
        float maxOffset = Mathf.Max(0f, currentRadius - nextRadius);
        int seed = 12345;
        if (PhotonNetworkManager.Instance != null) seed = PhotonNetworkManager.Instance.MapSeed;
        var rng = new System.Random(seed + phase);
        float x = (float)(rng.NextDouble() * 2 - 1) * maxOffset;
        float z = (float)(rng.NextDouble() * 2 - 1) * maxOffset;
        return current + new Vector3(x, 0f, z);
    }

    // ── الضرر ───────────────────────────────────────────────────────
    [Server]
    private void TickDamage(double elapsed)
    {
        _damageTimer += Time.deltaTime;
        if (_damageTimer < 1f) return;
        _damageTimer = 0f;

        int dmg = _damagePerPhase[Mathf.Clamp(_phase, 0, _damagePerPhase.Length - 1)];

        // اللاعب
        var player = GameObject.FindWithTag("Player");
        if (player != null && Outside(player.transform.position))
        {
            EventBus.ZoneDamageTick(dmg);
            Debug.Log($"ZONE_DAMAGE who=player dmg={dmg} phase={_phase} dist={DistanceOutside(player.transform.position):F0}");
        }

        // البوتات
        var bots = GameObject.FindGameObjectsWithTag("Bot");
        foreach (var bot in bots)
        {
            if (bot == null || !Outside(bot.transform.position)) continue;
            var sm = bot.GetComponent<BotStateMachine>();
            if (sm == null) continue;
            sm.TakeDamage(dmg);
            Debug.Log($"ZONE_DAMAGE who=bot dmg={dmg} phase={_phase} dist={DistanceOutside(bot.transform.position):F0}");
        }
    }

    private bool Outside(Vector3 p)
    {
        var a = new Vector3(p.x, 0f, p.z);
        var b = new Vector3(_center.x, 0f, _center.z);
        return Vector3.Distance(a, b) > _radius;
    }

    private float DistanceOutside(Vector3 p)
    {
        var a = new Vector3(p.x, 0f, p.z);
        var b = new Vector3(_center.x, 0f, _center.z);
        return Mathf.Max(0f, Vector3.Distance(a, b) - _radius);
    }

    private void OnPhaseChanged(int oldPhase, int newPhase)
    {
        Debug.Log($"ZONE_SYNC phase={newPhase} r={_radius:F0}");
    }
}
