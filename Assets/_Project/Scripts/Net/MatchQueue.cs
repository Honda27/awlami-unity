// PATH: Assets/_Project/Scripts/Net/MatchQueue.cs
// بيتحقق منه: اللاعب بيدوس «العب» فيدخل طابور، والسيرفر بيبدأ الماتش لما العدد يكفي أو بعد ٣٠ ثانية ببوتات.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

/// <summary>
/// طابور المطابقة — سيرفر بس. بيجمع اللاعبين اللي داسوا «العب»،
/// وبيبدأ الماتش لما العدد يوصل الحد، أو بعد مهلة بيكمّل ببوتات.
/// مش بيمس غرف الكود الموجودة — بيشتغل على قايمته لوحده.
/// سطور التحقق: QUEUE_READY · QUEUE_JOIN · QUEUE_LEFT · QUEUE_MATCH · QUEUE_TIMEOUT
/// </summary>
public class MatchQueue : NetworkBehaviour
{
    public static MatchQueue Instance { get; private set; }

    [Header("الإعدادات")]
    [Tooltip("أقل عدد لاعبين حقيقيين لبداية ماتش من غير بوتات")]
    [SerializeField] private int _minPlayers = 10;
    [Tooltip("أقصى انتظار بالثواني قبل ما نكمّل ببوتات")]
    [SerializeField] private float _maxWaitSeconds = 30f;
    [Tooltip("أقصى عدد كلي في الماتش")]
    [SerializeField] private int _maxPlayers = 100;

    [Header("الربط")]
    [Tooltip("بريفاب البوت — بيتعمل Spawn للسيرفر")]
    [SerializeField] private GameObject _botPrefab;
    [Tooltip("اسم مشهد الماتش")]
    [SerializeField] private string _arenaScene = "Arena_01";

    private class Entry
    {
        public NetworkConnectionToClient Conn;
        public double JoinedAt;
        public string Name;
    }

    private readonly List<Entry> _queue = new List<Entry>();
    private bool _starting;

    private void Awake() { Instance = this; }

    public override void OnStartServer()
    {
        Debug.Log($"QUEUE_READY min={_minPlayers} maxWait={_maxWaitSeconds:F0}s max={_maxPlayers}");
    }

    public int Count => _queue.Count;

    // ── الانضمام والخروج ────────────────────────────────────────────
    [Server]
    public void ServerJoin(NetworkConnectionToClient conn, string playerName)
    {
        if (_starting) { Debug.Log("QUEUE_REJECTED reason=starting"); return; }
        foreach (var e in _queue)
            if (e.Conn == conn) { Debug.Log($"QUEUE_DUPLICATE conn={conn.connectionId}"); return; }

        _queue.Add(new Entry { Conn = conn, JoinedAt = NetworkTime.time, Name = playerName });

        // الفريق بيتعيّن من هنا — مسار خارجي حقيقي لميرور ماتش مانجر
        var mm = Awlamy.BattleRoyale.Netcode.MirrorMatchManager.Instance;
        string team = mm != null ? mm.AssignTeam(conn) : null;

        Debug.Log($"QUEUE_JOIN conn={conn.connectionId} name={playerName} count={_queue.Count} team={team ?? "none"}");
    }

    [Server]
    public void ServerLeave(NetworkConnectionToClient conn)
    {
        for (int i = 0; i < _queue.Count; i++)
        {
            if (_queue[i].Conn != conn) continue;
            _queue.RemoveAt(i);
            Debug.Log($"QUEUE_LEFT conn={conn.connectionId} count={_queue.Count}");
            return;
        }
    }

    // ── الفحص الدوري ────────────────────────────────────────────────
    [ServerCallback]
    private void Update()
    {
        if (_starting || _queue.Count == 0) return;

        // شيل اللي اتصاله قطع
        for (int i = _queue.Count - 1; i >= 0; i--)
            if (_queue[i].Conn == null || !_queue[i].Conn.isReady)
            {
                Debug.Log($"QUEUE_LEFT conn=gone count={_queue.Count - 1}");
                _queue.RemoveAt(i);
            }

        if (_queue.Count == 0) return;

        if (_queue.Count >= _minPlayers) { StartMatch(_queue.Count, 0); return; }

        double waited = NetworkTime.time - _queue[0].JoinedAt;
        if (waited >= _maxWaitSeconds)
        {
            int bots = Mathf.Max(0, _minPlayers - _queue.Count);
            Debug.Log($"QUEUE_TIMEOUT waited={waited:F1}s players={_queue.Count} bots={bots}");
            StartMatch(_queue.Count, bots);
        }
    }

    // ── بداية الماتش ────────────────────────────────────────────────
    [Server]
    private void StartMatch(int players, int bots)
    {
        _starting = true;
        int total = Mathf.Min(players + bots, _maxPlayers);
        Debug.Log($"QUEUE_MATCH players={players} bots={bots} total={total}");

        SpawnBots(bots);

        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.StartCountdown(total);
            Debug.Log($"QUEUE_COUNTDOWN total={total}");
        }

        if (!string.IsNullOrEmpty(_arenaScene))
            NetworkManager.singleton.ServerChangeScene(_arenaScene);

        _queue.Clear();
        Invoke(nameof(ResetStarting), 5f);
    }

    [Server]
    private void SpawnBots(int count)
    {
        if (count <= 0) return;
        if (_botPrefab == null) { Debug.Log("QUEUE_BOTS_SKIP reason=no_prefab"); return; }

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = new Vector3(Random.Range(-40f, 40f), 1f, Random.Range(-40f, 40f));
            var go = Instantiate(_botPrefab, pos, Quaternion.identity);
            NetworkServer.Spawn(go);
        }
        Debug.Log($"QUEUE_BOTS_SPAWNED count={count}");
    }

    private void ResetStarting() { _starting = false; }
}
