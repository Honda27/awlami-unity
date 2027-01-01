// PATH: Assets/_Project/Scripts/Zone/ZoneController.cs
// بيتحقق منه: ٥ تقليصات × (٥٠ انتظار + ٤٠ تقليص) = ٤٥٠ ثانية، ضرر 1+2×مرحلة، على اللي على الأرض بس،
// وبذرة واحدة للماتش هي اللي بتحدد المركز الجديد. السيرفر هو اللي بيحسب، والكلاينت بيستقبل.
// تركيب: عطّل مكوّن ZoneManager في Arena_01 — الملف ده بياخد مكانه بنفس أحداث EventBus.
using Mirror;
using UnityEngine;

/// <summary>
/// تحكم المنطقة الآمنة — أرقام المصدر (main.gd) بالنص:
/// RADII = 240 · 150 · 85 · 45 · 18 · 3 | WAIT = ٥٠ث | SHRINK = ٤٠ث | ضرر = 1 + 2×المرحلة.
/// سطور التحقق: ZONE_READY · ZONE_PHASE · ZONE_DAMAGE · ZONE_FINAL · ZONE_ENDED · ZONE_CLOSING
/// </summary>
public class ZoneController : NetworkBehaviour
{
    public static ZoneController Instance { get; private set; }

    [Header("أنصاف الأقطار — من المصدر main.gd:15")]
    [SerializeField] private float[] _radii = { 240f, 150f, 85f, 45f, 18f, 3f };

    [Header("التوقيت — من المصدر main.gd:16-17")]
    [SerializeField] private float _waitSeconds = 50f;
    [SerializeField] private float _shrinkSeconds = 40f;

    // المصدر (main.gd) عنده خريطة ٥٠٠×٥٠٠، بس Arena_01 عندنا ٨٠٠×٨٠٠:
    // الـTerrain في المشهد على (-400,-400) بمقياس ١ = بيغطي -400..+400،
    // وZoneManager القديم كان _mapSize: 800. فالنص = ٤٠٠ مش ٢٥٠.
    [Header("الخريطة — نص الأرض الفعلي في Arena_01 (٨٠٠×٨٠٠)")]
    [SerializeField] private float _mapHalf = 400f;

    [Header("الضرر — 1 + 2×المرحلة")]
    [SerializeField] private bool _damageEscalates = true;

    [Header("شرط الأرض — اللي في الطيارة أو المظلة مش بيتأثر")]
    [Tooltip("أعلى من الارتفاع ده = في الهوا")]
    [SerializeField] private float _airAltitude = 15f;

    [Header("الحاجز المرئي — اختياري")]
    [SerializeField] private Transform _wall;

    // ── حالة متزامنة ────────────────────────────────────────────────
    [SyncVar] private Vector3 _center;
    [SyncVar] private float _radius;
    [SyncVar] private int _stage;
    [SyncVar] private bool _shrinking;
    [SyncVar] private int _seed;

    private double _startUtcDays;
    private bool _running;
    private bool _finalLogged;
    private float _damageTimer;
    private Vector3 _fromCenter;
    private float _fromRadius;
    private Vector3 _toCenter;
    private float _toRadius;

    public int Stage => _stage;
    public Vector3 Center => _center;
    public float Radius => _radius;
    public bool Shrinking => _shrinking;
    public int Seed => _seed;
    public int ShrinksTotal => Mathf.Max(0, _radii.Length - 1);

    private void Awake() { Instance = this; }

    public override void OnStartServer()
    {
        _seed = ResolveSeed();
        _radius = _radii[0];
        _center = Vector3.zero;
        _stage = 0;
        _shrinking = false;
        _startUtcDays = NowDays();
        _running = true;

        // الحاجز لازم يكون موجود قبل أول تحديث — الدرس اللي اتصلّح في المصدر
        if (_wall == null)
        {
            var found = transform.Find("ZoneWall");
            if (found != null) _wall = found;
        }
        UpdateWall();

        Debug.Log($"ZONE_READY radii={_radii.Length} r={_radius:F0} wait={_waitSeconds:F0}s shrink={_shrinkSeconds:F0}s seed={_seed}");
        EventBus.ZonePhaseChanged(0);
    }

    private int ResolveSeed()
    {
        var mbs = Resources.FindObjectsOfTypeAll<Awlamy.Core.MatchBuildSettings>();
        if (mbs != null && mbs.Length > 0 && mbs[0] != null && mbs[0].seed != 0) return mbs[0].seed;
        if (PhotonNetworkManager.Instance != null && PhotonNetworkManager.Instance.MapSeed != 0)
            return PhotonNetworkManager.Instance.MapSeed;
        return Random.Range(1, int.MaxValue);
    }

    private static double NowDays() => System.DateTime.UtcNow.ToOADate();

    [ServerCallback]
    private void Update()
    {
        if (!_running || !NetBridge.IsServer) return;

        double elapsed = (NowDays() - _startUtcDays) * 86400.0;
        double cycle = _waitSeconds + _shrinkSeconds;

        int stage = Mathf.FloorToInt((float)(elapsed / cycle));
        stage = Mathf.Clamp(stage, 0, ShrinksTotal);

        double inCycle = elapsed - stage * cycle;
        bool shrinking = inCycle >= _waitSeconds && stage < ShrinksTotal;

        if (stage != _stage || shrinking != _shrinking) EnterStage(stage, shrinking);

        if (shrinking) LerpRadius((float)((inCycle - _waitSeconds) / _shrinkSeconds));
        else if (stage == ShrinksTotal && !_finalLogged)
        {
            _finalLogged = true;
            Debug.Log($"ZONE_FINAL r={_radii[_radii.Length - 1]:F0} stage={stage} at={elapsed:F0}s");
        }

        TickDamage();
        UpdateWall();
    }

    // ── الدخول لمرحلة ───────────────────────────────────────────────
    [Server]
    private void EnterStage(int stage, bool shrinking)
    {
        _fromRadius = _radius;
        _fromCenter = _center;

        if (shrinking && stage < ShrinksTotal)
        {
            _toRadius = _radii[stage + 1];
            _toCenter = PlanNextCenter(_center, _fromRadius, _toRadius, stage);
            Debug.Log($"ZONE_PHASE n={stage + 1} r={_toRadius:F0} from={_fromRadius:F0} " +
                      $"center={_toCenter.x:F0},{_toCenter.z:F0} shrink={_shrinkSeconds:F0}s seed={_seed}");
            RpcZoneClosing();
            EventBus.ZoneWarning(_waitSeconds);
            EventBus.ZoneShrinkStarted(_fromCenter, _fromRadius, _toCenter, _toRadius, _shrinkSeconds);
        }

        _stage = stage;
        _shrinking = shrinking;
        EventBus.ZonePhaseChanged(stage);
    }

    [Server]
    private void LerpRadius(float t)
    {
        t = Mathf.Clamp01(t);
        _center = Vector3.Lerp(_fromCenter, _toCenter, t);   // خطي — زي المصدر
        _radius = Mathf.Lerp(_fromRadius, _toRadius, t);
    }

    // ── مكان الدايرة الجاية — من المصدر main.gd:2408-2413 ───────────
    private Vector3 PlanNextCenter(Vector3 current, float currentRadius, float nextRadius, int stage)
    {
        float room = Mathf.Min(currentRadius - nextRadius, _mapHalf * 0.6f);

        var rng = new System.Random(_seed + stage);
        double angle = rng.NextDouble() * System.Math.PI * 2.0;
        double dist = rng.NextDouble() * Mathf.Max(0f, room);

        Vector3 offset = new Vector3((float)System.Math.Cos(angle), 0f, (float)System.Math.Sin(angle)) * (float)dist;
        Vector3 next = current + offset;

        float clamp = _mapHalf * 0.7f;
        next.x = Mathf.Clamp(next.x, -clamp, clamp);
        next.z = Mathf.Clamp(next.z, -clamp, clamp);
        next.y = 0f;
        return next;
    }

    // ── الضرر ───────────────────────────────────────────────────────
    [Server]
    private void TickDamage()
    {
        _damageTimer += Time.deltaTime;
        if (_damageTimer < 1f) return;
        _damageTimer = 0f;

        int dmg = _damageEscalates ? 1 + 2 * _stage : 1;

        var player = GameObject.FindWithTag("Player");
        if (player != null && Outside(player.transform.position))
        {
            if (InAir(player))
            {
                Debug.Log($"ZONE_DAMAGE who=player dmg=0 air=1 stage={_stage}");
            }
            else
            {
                EventBus.ZoneDamageTick(dmg);
                Debug.Log($"ZONE_DAMAGE who=player dmg={dmg} air=0 stage={_stage} out={DistanceOutside(player.transform.position):F0}");
            }
        }

        var bots = GameObject.FindGameObjectsWithTag("Bot");
        foreach (var bot in bots)
        {
            if (bot == null || !Outside(bot.transform.position)) continue;
            if (InAir(bot)) { Debug.Log($"ZONE_DAMAGE who=bot dmg=0 air=1 stage={_stage}"); continue; }
            var sm = bot.GetComponent<BotStateMachine>();
            if (sm == null) continue;
            sm.TakeDamage(dmg);
            Debug.Log($"ZONE_DAMAGE who=bot dmg={dmg} air=0 stage={_stage} out={DistanceOutside(bot.transform.position):F0}");
        }
    }

    /// <summary>في الطيارة أو نازل بالمظلة = مش بيتأثر بالدايرة.</summary>
    private bool InAir(GameObject who)
    {
        if (who.transform.position.y > _airAltitude) return true;

        foreach (var mb in who.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || !mb.enabled) continue;
            var n = mb.GetType().Name;
            if (n.Contains("Parachute") || n.Contains("Plane") || n.Contains("DropPhase") || n.Contains("Skydive"))
                return true;
        }
        return false;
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

    private void UpdateWall()
    {
        if (_wall == null) return;
        _wall.position = new Vector3(_center.x, _wall.position.y, _center.z);
        _wall.localScale = new Vector3(_radius * 2f, _wall.localScale.y, _radius * 2f);
    }

    [ClientRpc]
    private void RpcZoneClosing()
    {
        Debug.Log("ZONE_CLOSING الدائرة بتقفل");
    }

    public override void OnStopServer()
    {
        _running = false;
        Debug.Log($"ZONE_ENDED stage={_stage} r={_radius:F0}");
    }
}
