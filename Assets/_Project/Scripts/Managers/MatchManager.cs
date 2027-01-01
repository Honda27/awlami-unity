using System.Collections;
using Mirror;
using UnityEngine;

public class MatchManager : SceneSingleton<MatchManager>
{
    public bool IsMatchActive { get; private set; }
    public float MatchStartTime { get; private set; }
    public int PlayersAlive { get; private set; }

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
        }
        else
        {
            // no players alive — last bot won or edge case
            Guard.Or(EliminationManager.Instance, "EliminationManager")?.BroadcastWinner("Unknown");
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