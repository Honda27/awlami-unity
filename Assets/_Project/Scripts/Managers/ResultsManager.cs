// ResultsManager.cs — بيسمع نهاية الماتش، يجهّز MatchResult، ويحمّل مشهد النتائج.
// سيرفر + كل العملاء: كل واحد يشوف مركزه هو. البيانات كلها من الذاكرة (ScoreManager + MatchStatsTracker)
// فمفيش طلبات شبكة، والشاشة بتظهر في أقل من نص ثانية.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultsManager : SceneSingleton<ResultsManager>
{
    public const string RESULTS_SCENE = "Results";
    public const string LOBBY_SCENE   = "Lobby";

    public struct MatchResult
    {
        public string WinnerId;
        public string WinnerName;
        public int MyPlacement;
        public int MyKills;
        public float MyDamage;
        public float MySurvivalSeconds;
        public List<PlayerMatchData> Rows;
        public List<PlayerMatchStats> Stats;
        public bool Disconnected;      // انقطعت قبل النهاية
    }

    public static MatchResult Current { get; private set; }
    public static bool HasResult { get; private set; }

    [SerializeField] private float _minMatchSeconds = 5f;
    private bool _shown;

    private void OnEnable()  => EventBus.OnPlayerWon += HandlePlayerWon;
    private void OnDisable() => EventBus.OnPlayerWon -= HandlePlayerWon;

    private void HandlePlayerWon(string winnerId)
    {
        Debug.Log("[ResultsManager] OnPlayerWon winner=" + winnerId);
        Show(winnerId);
    }

    // احتياطي: لو EndMatch اتندهت ومافيش OnPlayerWon
    private void Update()
    {
        if (_shown) return;
        var mm = MatchManager.Instance;
        if (mm == null || !mm.IsMatchActive) return;
        if (mm.MatchStartTime + _minMatchSeconds > Time.time) return;
        if (mm.PlayersAlive > 1) return;
        Show(null);
    }

    public void Show(string winnerId = null)
    {
        if (_shown) return;
        _shown = true;

        var sm = ScoreManager.Instance;
        var rows = sm != null ? sm.GetSortedScores() : new List<PlayerMatchData>();
        var tracker = MatchStatsTracker.Instance;
        var stats = tracker != null ? tracker.Snapshot() : new List<PlayerMatchStats>();
        tracker?.StopTracking();

        string myId = GameManager.Instance != null ? GameManager.Instance.LocalPlayerId : null;
        if (string.IsNullOrEmpty(myId) && NetworkIdLocal() is string nid) myId = nid;

        var result = new MatchResult
        {
            WinnerId = winnerId ?? (rows.Count > 0 ? rows[0].PlayerId : "Unknown"),
            WinnerName = rows.Count > 0 ? rows[0].PlayerName : "Unknown",
            Rows = rows,
            Stats = stats,
            Disconnected = rows.Count == 0
        };

        foreach (var r in rows)
            if (r.PlayerId == myId) { result.MyPlacement = rows.IndexOf(r) + 1; result.MyKills = r.Kills; break; }

        foreach (var s in stats)
            if (s.PlayerId == myId) { result.MyDamage = s.DamageDealt; result.MySurvivalSeconds = s.SurvivalSeconds; if (result.MyPlacement == 0) result.MyPlacement = s.Placement; break; }

        Current = result;
        HasResult = true;

        Debug.Log($"GATE_RESULTS show=true winner={result.WinnerId} rows={rows.Count} myPlacement={result.MyPlacement}");

        var reporter = FindObjectOfType<MatchStatsReporter>(true);
        if (reporter != null) reporter.ReportAtEndOfMatch();

        // تحميل المشهد — لازم يكون في EditorBuildSettings
        if (Application.CanStreamedLevelBeLoaded(RESULTS_SCENE))
            SceneManager.LoadScene(RESULTS_SCENE);
        else
            Debug.Log("GATE_RESULTS show=false why=scene_not_in_build_settings");
    }

    private static string NetworkIdLocal()
    {
        var lp = Mirror.NetworkClient.localPlayer;
        return lp != null ? lp.netId.ToString() : null;
    }

    public void BackToLobby()
    {
        if (Application.CanStreamedLevelBeLoaded(LOBBY_SCENE)) SceneManager.LoadScene(LOBBY_SCENE);
        else Debug.Log("GATE_RESULTS lobby_missing_in_build_settings");
    }
}
