using System.Collections.Generic;
using System.Linq;
using Awlamy.Net;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

public class ScoreManager : SceneSingleton<ScoreManager>
{
    // Score config
    private const int KILL_PLAYER = 50;
    private const int KILL_BOT = 50;
    private const int WIN_BONUS = 200;

    
    // ١٠٠ مركز لماتش ١٠٠ لاعب (MirrorMatchManager._maxPlayers == 100).
    // أول ٣٠ قيمة زي ما هي بالحرف — والباقي ١ نقطة مشاركة لكل مركز من ٣١ لـ١٠٠،
    // عشان مفيش لاعب ياخد صفر من ترتيبه زي ما كان بيحصل.
    private static readonly int[] PLACEMENT_POINTS = BuildPlacementTable();

    private static int[] BuildPlacementTable()
    {
        int[] top30 = {
            500, 300, 200, 150, 120, 100, 90, 80, 70, 60,
             55,  50,  45,  40,  35,  30, 25, 20, 18, 16,
             14,  12,  10,   8,   6,   4,  3,  2,  1,  0
        };
        var t = new int[100];
        for (int i = 0; i < 100; i++) t[i] = i < top30.Length ? top30[i] : 1;
        return t;
    }

    public int PlacementPointsFor(int placement)
    {
        if (placement <= 0) return 0;
        int i = placement - 1;
        return i < PLACEMENT_POINTS.Length ? PLACEMENT_POINTS[i] : 1;
    }

    /// <summary>بيطبّق نقاط المركز على أي لاعب — مش الفايز بس (كان عيب: الـ٩٩ التانيين بياخدوا ٠).</summary>
    public void ApplyPlacement(string playerId, int placement)
    {
        if (string.IsNullOrEmpty(playerId)) return;
        string key = ResolveKey(playerId);
        if (!_scores.ContainsKey(key)) RegisterPlayer(key, key);
        AddScore(key, PlacementPointsFor(placement));
    }

    /// <summary>المفتاح المتسجل: نتايج الماتش بتتسجل بـuserId والـnetId بيتبعت من MatchManager — ده بيوحّدهم.</summary>
    public string ResolveKey(string idOrNetId)
    {
        if (string.IsNullOrEmpty(idOrNetId)) return idOrNetId;
        if (_scores.ContainsKey(idOrNetId)) return idOrNetId;
        foreach (var p in NetBridge.Players)
            if (p.userId == idOrNetId || p.nickName == idOrNetId) return p.userId;
        return idOrNetId;
    }

    private Dictionary<string, PlayerMatchData> _scores
        = new Dictionary<string, PlayerMatchData>();

    private int _eliminationOrder = 100;



    void Start()
    {
        EventBus.OnMatchStarted += OnMatchStarted;
    }

    private void OnPlayerKilledHandler(string killerId, string victimId)
    {
        PlayerKilledPlayer(killerId, victimId);
    }
    public void RegisterPlayer(string playerId, string playerName)
    {
        if (_scores.ContainsKey(playerId)) return;
        _scores[playerId] = new PlayerMatchData
        {
            PlayerId = playerId,
            PlayerName = playerName,
            Kills = 0,
            Deaths = 0,
            Score = 0
        };
    }

    public void PlayerKilledBot(string playerId)
    {
        Debug.Log($"[ScoreManager] PlayerKilledBot: {playerId} | Registered: {_scores.ContainsKey(playerId)}");
        if (!_scores.ContainsKey(playerId)) return;
        _scores[playerId].Kills++;
        AddScore(playerId, KILL_BOT);
    }

    public void PlayerKilledPlayer(string killerId, string victimId)
    {

        if (!string.IsNullOrEmpty(killerId) && _scores.ContainsKey(killerId))
        {
            _scores[killerId].Kills++;
            AddScore(killerId, KILL_PLAYER);
        }

    }

    public void PlayerWon(string playerId)
    {
        if (!_scores.ContainsKey(playerId)) return;
        AddScore(playerId, WIN_BONUS + PLACEMENT_POINTS[0]);
        Debug.Log($"[ScoreManager] Winner: {_scores[playerId].PlayerName}");
    }

    private void AddScore(string playerId, int delta)
    {
        if (!_scores.ContainsKey(playerId)) return;
        _scores[playerId].Score += delta;
        _scores[playerId].Score = Mathf.Max(0, _scores[playerId].Score);

        if (playerId == Guard.Or(GameManager.Instance, "GameManager")?.LocalPlayerId)
            EventBus.PlayerScoreChanged(_scores[playerId].Score, delta);
    }

    public List<PlayerMatchData> GetSortedScores()
        => _scores.Values.OrderByDescending(p => p.Score).ToList();

    public PlayerMatchData GetWinner()
        => _scores.Values.OrderByDescending(p => p.Score).FirstOrDefault();

    public int GetScore(string playerId)
        => _scores.ContainsKey(playerId) ? _scores[playerId].Score : 0;

    public void Reset()
    {
        _scores.Clear();
        _eliminationOrder = 100;
    }

    private void OnMatchStarted(int total)
    {
        Reset();

        foreach (var p in NetBridge.Players)
        {
            if (string.IsNullOrEmpty(p.userId)) continue;
            RegisterPlayer(p.userId, p.nickName);
        }
    }

    protected override void OnDestroy()
    {
        EventBus.OnMatchStarted -= OnMatchStarted;
    }

    public int GetKills(string playerId)
    => _scores.ContainsKey(playerId) ? _scores[playerId].Kills : 0;



    //upload score to prefab
    public void SubmitLocalScoreToPlayFab()
    {
        string localId = Guard.Or(GameManager.Instance, "GameManager")?.LocalPlayerId;
        if (string.IsNullOrEmpty(localId)) return;

        int finalScore = GetScore(localId);

        var request = new UpdatePlayerStatisticsRequest
        {
            Statistics = new List<StatisticUpdate>
        {
            new StatisticUpdate
            {
                StatisticName = "TotalScore",
                Value = finalScore
            }
        }
        };

        PlayFabClientAPI.UpdatePlayerStatistics(request,
            result => Debug.Log($"[PlayFab] Score submitted: {finalScore}"),
            error => Debug.LogError($"[PlayFab] Score submission failed: {error.GenerateErrorReport()}")
        );
    }
}