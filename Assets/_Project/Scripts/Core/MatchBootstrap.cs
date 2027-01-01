// MatchBootstrap.cs — بيبدأ الماتش على جهاز واحد (host) من غير لوبي، عشان الماتش يبقى قابل للعب
// من غير ما نستنى سيرفر. إضافي بالكامل: لو فيه لوبي شغال وHost متعمل بالفعل، بيسكت.
//
// الترتيب: Host → استنى اللاعب يتعمل Spawn → BotManager.SpawnBots(seed, players)
// وBotManager هو اللي بينادي MatchManager.StartCountdown(totalAlive).
using System.Collections;
using Mirror;
using UnityEngine;

public class MatchBootstrap : MonoBehaviour
{
    [Header("Solo / Host")]
    // القيم دي بقت احتياطية بس: الأصل في Resources/MatchBuildSettings.asset هو اللي بيحكم،
    // والافتراضي في البناء مفيش هوست تلقائي وبذرة عشوائية.
    [SerializeField] private bool _autoHost = false;
    [SerializeField] private int _seed = 0;
    [SerializeField] private int _totalSlots = 100;      // مطابق لـBotManager._totalSlots
    [SerializeField] private float _startDelay = 1.0f;

    private bool _started;

    private void Start()
    {
        ApplyBuildSettings();
        if (!_autoHost || _started) return;
        _started = true;
        StartCoroutine(BootRoutine());
    }

    // إعدادات البناء بتغلب القيم المدفونة في المشهد
    private void ApplyBuildSettings()
    {
        var cfg = Awlamy.Core.MatchBuildSettings.Load();
        if (cfg != null)
        {
            _autoHost = cfg.autoHost;
            _seed = cfg.seed;
            _totalSlots = cfg.totalSlots > 0 ? cfg.totalSlots : _totalSlots;
            Debug.Log("GATE_MATCH settings=asset autoHost=" + _autoHost + " seed=" + _seed);
        }
        else
        {
            Debug.Log("GATE_MATCH settings=default autoHost=" + _autoHost + " seed=" + _seed);
        }

        // 0 = بذرة عشوائية كل ماتش، عشان البوتات واللوت ميتكرروش
        if (_seed == 0) _seed = Random.Range(1, int.MaxValue);
        Debug.Log("GATE_MATCH seed_final=" + _seed);
    }

    private IEnumerator BootRoutine()
    {
        var nm = FindObjectOfType<NetworkManager>();
        if (nm == null) { Debug.Log("GATE_MATCH host=no_network_manager"); yield break; }

        if (!NetworkServer.active && !NetworkClient.active)
        {
            nm.StartHost();
            Debug.Log("GATE_MATCH host=started mode=" + nm.mode);
        }
        else Debug.Log("GATE_MATCH host=already_active server=" + NetworkServer.active + " client=" + NetworkClient.active);

        // استنى لحد ما اللاعب المحلي يتعمل له Spawn (Mirror بيعمله بعد StartHost)
        float t = 0f;
        while (NetworkClient.localPlayer == null && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
        Debug.Log("GATE_MATCH local_player=" + (NetworkClient.localPlayer != null ? "spawned" : "missing") + " wait=" + t.ToString("F2"));

        yield return new WaitForSeconds(_startDelay);

        if (!NetworkServer.active) { Debug.Log("GATE_MATCH bots=skipped_not_server"); yield break; }

        // العالم: WorldBuilder قاعد في Arena_01 كـGameObject شغّال. النداء من هنا بيربطه بنقطة بداية الماتش
        // (البناء idempotent — لو Start سبقه مش بيتكرر).
        var wb = FindObjectOfType<WorldBuilder>();
        if (wb == null) Debug.Log("GATE_WORLD builder=missing");
        else if (!wb.Built) { wb.BuildAll(); Debug.Log("GATE_WORLD built_from=match_bootstrap"); }
        else Debug.Log("GATE_WORLD already_built=1");

        int players = Mathf.Max(1, NetworkServer.connections.Count);
        if (BotManager.Instance != null)
        {
            // اللوت بيبدأ مع الماتش — من غيره الغنائم مش بتظهر أصلاً
            var loot = FindObjectOfType<Awlamy.BattleRoyale.Loot.LootSpawner>();
            if (loot != null) loot.BeginMatch(_seed);
            else Debug.Log("GATE_LOOT no_spawner");

            BotManager.Instance.SpawnBots(_seed, players);
            Debug.Log("GATE_MATCH bots=spawn_requested seed=" + _seed + " players=" + players + " slots=" + _totalSlots);
        }
        else Debug.Log("GATE_MATCH bots=no_bot_manager");
    }
}
