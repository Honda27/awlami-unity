// PATH: Assets/_Project/Scripts/Zone/ZoneController.cs
// بيتحقق منه: ٥ تقليصات × (٥٠ انتظار + ٤٠ تقليص) = ٤٥٠ ثانية، ضرر 1+2×مرحلة ×معامل وقت جوه الزون، على اللي على الأرض بس،
// وبذرة واحدة للماتش هي اللي بتحدد المركز الجديد. السيرفر هو اللي بيحسب، والكلاينت بيستقبل.
// تركيب: عطّل مكوّن ZoneManager في Arena_01 — الملف ده بياخد مكانه بنفس أحداث EventBus.
//
// تعديل ٢ يناير (عيب ٤): `_mapHalf` بقى بيقرا من `Awlamy.World.MapBounds` — مصدر واحد للخريطة.
// كان ٢٥٠ (خريطة ٥٠٠ من مصدر Godot) والخريطة الحقيقية ٨٠٠، فالزون كان بيغطي ٢٨٪ بدل ٧٢٪.
using Mirror;
using UnityEngine;
using Awlamy.Core;
using Awlamy.Net;

/// <summary>
/// تحكم المنطقة الآمنة — أرقام المصدر (main.gd) بالنص:
/// RADII = 240 · 150 · 85 · 45 · 18 · 3 | WAIT = ٥٠ث | SHRINK = ٤٠ث | ضرر = 1 + 2×المرحلة.
/// سطور التحقق: ZONE_READY · ZONE_PHASE · ZONE_DAMAGE · ZONE_FINAL · ZONE_ENDED · ZONE_CLOSING
/// </summary>
public class ZoneController : NetworkBehaviour
{
    public static ZoneController Instance { get; private set; }

    // ٢ يناير (main ١:٤١): الأنصاف كانت أرقام مطلقة من Godot على خريطة ٢٥٠.
    // على خريطة ٨٠٠ بقت ٢٤٠ = ٣٦٪ من المساحة بدل ٩٢٪ ⇒ ٦٤٪ من الخريطة برّه الدايرة من أول ثانية.
    // الحل: نسبة من نصف الخريطة، مش رقم. النسب دي هي نسب Godot نفسها (٢٤٠/٢٥٠ = ٠.٩٦ …).
    private static readonly float[] RadiusRatios = { 0.96f, 0.60f, 0.34f, 0.18f, 0.072f, 0.012f };

    [Header("أنصاف الأقطار — نسبة من نصف الخريطة (مش أرقام مطلقة)")]
    [Tooltip("بتتحسب من MapBounds.Half في OnStartServer. القيم المعروضة على خريطة ٨٠٠ للتوضيح بس.")]
    [SerializeField] private float[] _radii = { 384f, 240f, 136f, 72f, 28.8f, 4.8f };

    [Header("التوقيت — من المصدر main.gd:16-17")]
    [SerializeField] private float _waitSeconds = 50f;
    [SerializeField] private float _shrinkSeconds = 40f;

    [Header("الخريطة — من MapBounds، مفيش رقم مكتوب بالإيد")]
    [Tooltip("٤٠٠ = خريطة ٨٠٠×٨٠٠. لو اتغيّرت في MapBounds، القيمة دي بتتزامن معاها في OnStartServer.")]
    [SerializeField] private float _mapHalf = Awlamy.World.MapBounds.Half;

    [Header("الضرر — 1 + 2×المرحلة (من المصدر، متغيّرش)")]
    [SerializeField] private bool _damageEscalates = true;

    [Header("معامل الوقت جوه الزون — ٣ ثوابت في ZoneDamageMath")]
    [Tooltip("كل ٥ ثواني جوه الزون الضرر بيزيد ٥٠٪ · سقف ×٤ · بيتصفّر لحظة الدخول")]
    [SerializeField] private bool _exposureScales = true;

    [Header("شرط الأرض — اللي في الطيارة أو المظلة مش بيتأثر")]
    [Tooltip("أعلى من الارتفاع ده = في الهوا")]
    [SerializeField] private float _airAltitude = 15f;

    [Header("الحاجز المرئي — اختياري")]
    [SerializeField] private Transform _wall;

    [Header("حرس سرعة الزون — قرار ٢ يناير")]
    [Tooltip("أقصى سرعة حيطة مسموحة كنسبة من سرعة مشي اللاعب. فوقها = الزون بيقفل على لاعب بيمشي.")]
    [SerializeField] private float _maxWallSpeedRatio = 0.6f;
    [Tooltip("سرعة مشي اللاعب المرجعية — ٥٫٠٧ من apexlegends.wiki/wiki/Movement. كانت ٢٫٠.")]
    [SerializeField] private float _playerWalkSpeed = 5.07f;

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
    private float _playerExposure;
    private readonly System.Collections.Generic.Dictionary<GameObject, float> _botExposure
        = new System.Collections.Generic.Dictionary<GameObject, float>();
    private readonly System.Collections.Generic.List<GameObject> _prune
        = new System.Collections.Generic.List<GameObject>();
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

    /// <summary>
    /// ٢ يناير: الأنصاف بتتحسب من نصف الخريطة كل مرة — مستحيل تبقى أكبر من الخريطة.
    /// سطر التحقق: ZONE_RADII half=… r0=… rN=… ratios=…
    /// </summary>
    private void RebuildRadiiFromMap()
    {
        if (_radii == null || _radii.Length != RadiusRatios.Length)
            _radii = new float[RadiusRatios.Length];
        for (int i = 0; i < RadiusRatios.Length; i++)
            _radii[i] = _mapHalf * RadiusRatios[i];
        Debug.Log($"ZONE_RADII half={_mapHalf:F0} r0={_radii[0]:F1} rN={_radii[_radii.Length - 1]:F1} n={_radii.Length} exposure_pct={(Mathf.PI * _radii[0] * _radii[0]) / (Awlamy.World.MapBounds.Size * Awlamy.World.MapBounds.Size) * 100f:F1}");
    }

    public override void OnStartServer()
    {
        // الخريطة من مصدر واحد — مش رقم مدفون في المشهد
        _mapHalf = Awlamy.World.MapBounds.Half;
        RebuildRadiiFromMap();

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

        Debug.Log($"ZONE_READY radii={_radii.Length} r={_radius:F0} wait={_waitSeconds:F0}s shrink={_shrinkSeconds:F0}s seed={_seed} exposure={( _exposureScales ? "on" : "off")} step={ZoneDamageMath.ExposureStepSeconds:F0}s cap=x{ZoneDamageMath.ExposureCap:F0}");
        CheckWallSpeed();
        EventBus.ZonePhaseChanged(0);
    }

    private int ResolveSeed()
    {
        var mbs = Resources.FindObjectsOfTypeAll<MatchBuildSettings>();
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
    // التعرض بيتعدّ كل فريم (وقت حقيقي)، والضرر بيتطبّق كل ثانية.
    // الفصل ده مقصود: لو عدّينا التعرض في باكت الثانية كان هيتقرّب ويضيع الفرق.
    [Server]
    private void TickDamage()
    {
        // ١) عدّاد التعرض — بيزيد بره الدايرة، وبيتصفّر جواها أو في الهوا
        var player = GameObject.FindWithTag("Player");
        if (player != null)
            _playerExposure = StepExposure(_playerExposure, player);

        var bots = GameObject.FindGameObjectsWithTag("Bot");
        foreach (var bot in bots)
        {
            if (bot == null) continue;
            float e;
            _botExposure.TryGetValue(bot, out e);
            _botExposure[bot] = StepExposure(e, bot);
        }
        PruneBots();

        // ٢) الضرر — كل ثانية
        _damageTimer += Time.deltaTime;
        if (_damageTimer < 1f) return;
        _damageTimer = 0f;

        if (player != null && Outside(player.transform.position))
        {
            if (InAir(player))
            {
                Debug.Log($"ZONE_DAMAGE who=player dmg=0 air=1 stage={_stage}");
            }
            else
            {
                int dmg = DamageFor(_playerExposure);
                EventBus.ZoneDamageTick(dmg);
                Debug.Log($"ZONE_DAMAGE who=player dmg={dmg} base={ZoneDamageMath.BaseDamage(_stage, _damageEscalates)} " +
                          $"exp={_playerExposure:F1}s mult={ZoneDamageMath.ExposureMultiplier(_playerExposure):F2} " +
                          $"stage={_stage} air=0 out={DistanceOutside(player.transform.position):F0}");
            }
        }

        foreach (var bot in bots)
        {
            if (bot == null || !Outside(bot.transform.position)) continue;
            if (InAir(bot)) { Debug.Log($"ZONE_DAMAGE who=bot dmg=0 air=1 stage={_stage}"); continue; }
            var sm = bot.GetComponent<BotStateMachine>();
            if (sm == null) continue;
            float e;
            _botExposure.TryGetValue(bot, out e);
            int dmg = DamageFor(e);
            sm.TakeDamage(dmg);
            Debug.Log($"ZONE_DAMAGE who=bot dmg={dmg} base={ZoneDamageMath.BaseDamage(_stage, _damageEscalates)} " +
                      $"exp={e:F1}s mult={ZoneDamageMath.ExposureMultiplier(e):F2} " +
                      $"stage={_stage} air=0 out={DistanceOutside(bot.transform.position):F0}");
        }
    }

    /// <summary>التعرض = وقت متصل بره الدايرة وعلى الأرض. أي حاجة تانية ⇒ صفر فورًا.</summary>
    private float StepExposure(float exposure, GameObject who)
    {
        bool exposed = Outside(who.transform.position) && !InAir(who);
        return ZoneDamageMath.Advance(exposure, Time.deltaTime, exposed);
    }

    private int DamageFor(float exposure)
    {
        if (!_exposureScales) return ZoneDamageMath.BaseDamage(_stage, _damageEscalates);
        return ZoneDamageMath.Damage(_stage, exposure, _damageEscalates);
    }

    /// <summary>بوت مات = مفتاح ميت في القاموس. بنشيله كل فريم عشان مفيش تسريب.</summary>
    private void PruneBots()
    {
        if (_botExposure.Count == 0) return;
        _prune.Clear();
        foreach (var kv in _botExposure)
            if (kv.Key == null) _prune.Add(kv.Key);
        foreach (var k in _prune) _botExposure.Remove(k);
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

    /// <summary>
    /// بيقيس سرعة الحيطة في كل مرحلة مقابل سرعة مشي اللاعب، وبيحذّر لو الزون بقى أسرع منه.
    /// السبب: قبل ٢ يناير كان اللاعب بيمشي ٢٫٠ والحيطة بتتحرك ٢٫٢٥ — يعني الزون بيقفل عليه وهو مشي.
    /// </summary>
    [Server]
    private void CheckWallSpeed()
    {
        if (_radii == null || _radii.Length < 2 || _shrinkSeconds <= 0f) return;

        float worst = 0f;
        int worstStage = 0;
        for (int i = 0; i < _radii.Length - 1; i++)
        {
            float drop = _radii[i] - _radii[i + 1];
            float speed = drop / _shrinkSeconds;
            if (speed > worst) { worst = speed; worstStage = i + 1; }
        }

        float ratio = _playerWalkSpeed <= 0.01f ? 99f : worst / _playerWalkSpeed;
        string verdict = ratio <= _maxWallSpeedRatio ? "ok" : "WARN";

        float firstCoverage = Awlamy.World.MapBounds.CircleCoverage(_radii[0]);
        Debug.Log($"ZONE_MAP half={_mapHalf:F0} first_radius={_radii[0]:F0} coverage={firstCoverage:P0} " +
                  $"map_area_m2={Awlamy.World.MapBounds.Area:F0}");

        Debug.Log($"ZONE_SPEED {verdict} wall_max={worst:F2}m/s stage={worstStage} " +
                  $"player_walk={_playerWalkSpeed:F2} ratio={ratio:P0} limit={_maxWallSpeedRatio:P0}");

        if (ratio > _maxWallSpeedRatio)
        {
            Debug.LogWarning($"ZONE_SPEED_WARN :: الحيطة أسرع من {_maxWallSpeedRatio:P0} من مشي اللاعب " +
                             $"({worst:F2} مقابل {_playerWalkSpeed:F2}) — الزون هيقفل على اللي بيمشي. " +
                             "يا تتطوّل shrink أو يتغيّر نصف القطر.");
        }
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
