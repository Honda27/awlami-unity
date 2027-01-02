using System.Collections;
using Awlamy.Net;
using Mirror;
using UnityEngine;

public class MatchManager : SceneSingleton<MatchManager>
{
    public bool IsMatchActive { get; private set; }
    public float MatchStartTime { get; private set; }
    public int PlayersAlive { get; private set; }

    // ── 2027-01-02: تقرير الماتش — المدة والمركز ──────────────────────
    // المركز من نفس مصدر Placement (PlayersAlive + 1)، والمدة من MatchStartTime.
    int _localPlacement;          // ٠ = لسه مش معروف
    bool _matchReported;
    string _matchId;
    IDataService _data;

    /// <summary>ثواني من بداية الماتش. صفر قبل ما يبدأ.</summary>
    public int MatchSeconds => MatchStartTime <= 0f ? 0 : Mathf.Max(0, Mathf.RoundToInt(Time.time - MatchStartTime));

    /// <summary>دقايق الماتش — السيرفر بيرفض أي حاجة فوق ٣٠.</summary>
    public int MatchMinutes => Mathf.Clamp(MatchSeconds / 60, 0, 30);

    /// <summary>مركز اللاعب المحلي وقت ما خرج. صفر لو لسه بيلعب.</summary>
    public int LocalPlacement => _localPlacement;

    IDataService Data
    {
        get
        {
            if (_data == null)
            {
                var provider = FindObjectOfType<NakamaLobbyProvider>();
                if (provider != null) _data = new DataService(provider);
            }
            return _data;
        }
    }

    string LocalPlayerKey
    {
        get
        {
            var lp = NetworkClient.localPlayer;
            if (lp == null) return null;
            string raw = lp.netId.ToString();
            var sm = ScoreManager.Instance;
            return sm != null ? sm.ResolveKey(raw) : raw;
        }
    }

    void ReportMatchResult(string why)
    {
        if (_matchReported) return;

        string key = LocalPlayerKey;
        if (string.IsNullOrEmpty(key)) { Debug.Log($"MATCH_REPORT_SKIP reason=no_local_player why={why}"); return; }

        var data = Data;
        if (data == null) { Debug.Log($"MATCH_REPORT_SKIP reason=no_data_service why={why}"); return; }

        int place = _localPlacement > 0 ? _localPlacement : Mathf.Max(1, PlayersAlive + 1);
        int minutes = MatchMinutes;
        int kills = 0, deaths = 0, score = 0;
        bool won = false;

        var sm = ScoreManager.Instance;
        if (sm != null)
        {
            var all = sm.GetSortedScores();
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e == null || e.PlayerId != key) continue;
                kills = e.Kills; deaths = e.Deaths; score = e.Score; won = e.IsWinner;
                break;
            }
        }

        _matchReported = true;
        Debug.Log($"MATCH_REPORT_SEND place={place} minutes={minutes} kills={kills} deaths={deaths} score={score} won={won} why={why}");
        data.UpdateScoreAfterMatch(key, _matchId, kills, deaths, score, won, place, minutes,
            () => Debug.Log($"MATCH_REPORT_OK place={place} minutes={minutes}"),
            () => Debug.Log($"MATCH_REPORT_FAIL place={place} minutes={minutes}"));
    }

    void Start()
    {


        EventBus.PlayersAliveChanged(PlayersAlive);
    }

    public void StartCountdown(int totalPlayers)
    {
        PlayersAlive = totalPlayers;
        StartCoroutine(CountdownRoutine());
        
    }

    private IEnumerator CountdownRoutine()
    {
        for (int i = 3; i > 0; i--)
        {
            Debug.Log($"[MatchManager] Starting in {i}...");
            yield return new WaitForSeconds(1f);
        }
        StartMatch();
    }

    private void StartMatch()
    {
        IsMatchActive = true;
        MatchStartTime = Time.time;
        _matchId = System.Guid.NewGuid().ToString("N");
        _localPlacement = 0;
        _matchReported = false;
        Debug.Log($"[MatchManager] MATCH_ID {_matchId}");
        EventBus.MatchStarted(PlayersAlive);
        Debug.Log("[MatchManager] Match Started!");
    }





    // Master client calls this when any player or bot is dead.
    public void OnEliminationReported(string eliminatedId, int placement, string killerId = null)
    {

        Debug.Log($"[MatchManager] BEFORE decrement: PlayersAlive={PlayersAlive}, eliminatedId={eliminatedId}, killerId={killerId}");
        PlayersAlive--;
        PlayersAlive = Mathf.Max(0, PlayersAlive);

        // rank
        int actualPlacement = PlayersAlive + 1;

        Debug.Log($"[MatchManager] Elimination reported: {eliminatedId} | Killer: {killerId} | Remaining: {PlayersAlive}");

        // ١-١: نقاط المركز بتتطبق على كل لاعب مش الفايز بس (كان عيب مقيس)
        Guard.Or(ScoreManager.Instance, "ScoreManager")?.ApplyPlacement(eliminatedId, actualPlacement);
        EventBus.PlayersAliveChanged(PlayersAlive);

        
        Guard.Or(EliminationManager.Instance, "EliminationManager")?.SyncPlacement(eliminatedId, actualPlacement, PlayersAlive, killerId);

        // اللاعب المحلي خرج قبل النهاية → التقرير بيتبعت بالمركز الحالي
        string localKey = LocalPlayerKey;
        if (!string.IsNullOrEmpty(localKey) && eliminatedId == localKey)
        {
            _localPlacement = actualPlacement;
            ReportMatchResult("eliminated");
        }

        CheckWinCondition();
    }



    // Non-master clients call this to sync PlayersAlive from RPC.
    public void SyncPlayersAlive(int count)
    {
        PlayersAlive = count;
    }

    //Win condition

    private void CheckWinCondition()
    {
        if (!IsMatchActive) return;
        if (PlayersAlive > 1) return;
        IsMatchActive = false;

        // find last surviving player
        var survivors = GameObject.FindGameObjectsWithTag("Player");
        if (survivors.Length > 0)
        {
            var survivor = survivors[0].GetComponent<NetworkIdentity>();
            string rawId = survivor != null ? survivor.netId.ToString() : "Unknown";
            // ١-١: النتايج متسجلة بـuserId والـnetId مختلف — بنوحّدهم قبل ما نعلن الفايز
            string winnerId = ScoreManager.Instance != null ? ScoreManager.Instance.ResolveKey(rawId) : rawId;
            Guard.Or(EliminationManager.Instance, "EliminationManager")?.BroadcastWinner(winnerId);
            Debug.Log($"[MatchManager] Winner: {winnerId}");

            string localKey = LocalPlayerKey;
            if (!string.IsNullOrEmpty(localKey) && winnerId == localKey) _localPlacement = 1;
            ReportMatchResult("match_end");
        }
        else
        {
            // no players alive — last bot won or edge case
            Guard.Or(EliminationManager.Instance, "EliminationManager")?.BroadcastWinner("Unknown");
            ReportMatchResult("match_end_no_survivor");
        }
    }

    // هبوط بالمظلة أول الماتش — على أساس مانح parachute-simulation
    public void BeginDrop()
    {
        try
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) Awlamy.Match.ParachuteDrop.Instance?.Begin(p.transform);
            else Debug.Log("PARA_SKIP no_player_tag");
        }
        catch (System.Exception e) { Debug.Log("PARA_FAIL :: " + e.GetType().Name); }
    }

    public void EndMatch()
    {
        IsMatchActive = false;
        var winner = Guard.Or(ScoreManager.Instance, "ScoreManager")?.GetWinner();
        if (winner != null)
            EventBus.PlayerWon(winner.PlayerId);

        // ١-١: الحدث كان بيروح في الفاضي واللاعب واقف في الأرينا
        Guard.Or(ResultsManager.Instance, "ResultsManager")?.Show(winner != null ? winner.PlayerId : null);

        // اللوت بيقف مع نهاية الماتش — من غيرها بيفضل يتفرّخ بعد النهاية
        var loot = FindObjectOfType<Awlamy.BattleRoyale.Loot.LootSpawner>();
        if (loot != null) { loot.EndMatch(); Debug.Log("LOOT_END ok=1"); }
        else Debug.Log("LOOT_END no_spawner");

        // إعلان بيني بعد نهاية الماتش — وحدة ZoneBetweenMatches من حساب صاحب المشروع
        try { Awlamy.Ads.AdsController.ShowInterstitial("ZoneBetweenMatches"); }
        catch (System.Exception e) { Debug.Log("ADS_FAIL interstitial_hook :: " + e.GetType().Name); }
    }
 

    protected override void OnDestroy()
    {
       
        base.OnDestroy();
    }
}