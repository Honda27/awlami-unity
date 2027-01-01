using UnityEngine;
using Awlamy.Net;

public class EliminationManager : SceneSingleton<EliminationManager>
{
    // Player Elimination
    public void ReportElimination(string eliminatedId, int placement, string killerId = null)
    {
        if (!NetBridge.IsServer)
        {
            Debug.LogWarning("[EliminationManager] ReportElimination called on non-master. Ignored.");
            return;
        }
        Debug.Log($"[EliminationManager] Eliminated: {eliminatedId} | Placement: {placement} | Killer: {killerId}");
        // calls matchmanager and tells to calculate placement and  call syncPlacement
        Guard.Or(MatchManager.Instance, "MatchManager")?.OnEliminationReported(eliminatedId, placement, killerId);
    }

    // Called from MatchManager after calculating actual placement
    public void SyncPlacement(string eliminatedId, int actualPlacement, int remaining, string killerId = null)
    {
        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.SyncElimination(eliminatedId, actualPlacement, remaining, killerId);
    }

    public void BroadcastWinner(string winnerId)
    {
        Guard.Or(NetRpcRelay.Instance, "NetRpcRelay")?.BroadcastWinner(winnerId);
    }

    // بتتنادى من NetRpcRelay على كل جهاز (كانت [PunRPC])
    public void ApplyWinner(string winnerId)
    {
        Guard.Or(ScoreManager.Instance, "ScoreManager")?.PlayerWon(winnerId);
        EventBus.PlayerWon(winnerId);
        Awlamy.Feel.EliminationEvents.RaiseWinner(winnerId);
    }

    // بتتنادى من NetRpcRelay على كل جهاز (كانت [PunRPC])
    public void ApplyElimination(string eliminatedId, int placement, int playersRemaining, string killerId)
    {
        Debug.Log($"[EliminationManager] RPC: {eliminatedId} eliminated | Placement: {placement} | Remaining: {playersRemaining} | Killer: {killerId}");

        EventBus.PlayersAliveChanged(playersRemaining);

        if (!NetBridge.IsServer)
            Guard.Or(MatchManager.Instance, "MatchManager")?.SyncPlayersAlive(playersRemaining);

        EventBus.PlayerEliminated(eliminatedId, placement);
        Awlamy.Feel.EliminationEvents.Raise(eliminatedId, killerId, placement);


        bool isBotElimination = eliminatedId != null && eliminatedId.StartsWith("BOT_");
        if (!isBotElimination)
            Guard.Or(ScoreManager.Instance, "ScoreManager")?.PlayerKilledPlayer(killerId, eliminatedId);
    }
}