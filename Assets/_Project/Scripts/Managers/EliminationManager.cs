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
        MatchManager.Instance?.OnEliminationReported(eliminatedId, placement, killerId);
    }

    // Called from MatchManager after calculating actual placement
    public void SyncPlacement(string eliminatedId, int actualPlacement, int remaining, string killerId = null)
    {
        NetRpcRelay.Instance?.SyncElimination(eliminatedId, actualPlacement, remaining, killerId);
    }

    public void BroadcastWinner(string winnerId)
    {
        NetRpcRelay.Instance?.BroadcastWinner(winnerId);
    }

    // بتتنادى من NetRpcRelay على كل جهاز (كانت [PunRPC])
    public void ApplyWinner(string winnerId)
    {
        ScoreManager.Instance?.PlayerWon(winnerId);
        EventBus.PlayerWon(winnerId);
    }

    // بتتنادى من NetRpcRelay على كل جهاز (كانت [PunRPC])
    public void ApplyElimination(string eliminatedId, int placement, int playersRemaining, string killerId)
    {
        Debug.Log($"[EliminationManager] RPC: {eliminatedId} eliminated | Placement: {placement} | Remaining: {playersRemaining} | Killer: {killerId}");

        EventBus.PlayersAliveChanged(playersRemaining);

        if (!NetBridge.IsServer)
            MatchManager.Instance?.SyncPlayersAlive(playersRemaining);

        EventBus.PlayerEliminated(eliminatedId, placement);


        bool isBotElimination = eliminatedId != null && eliminatedId.StartsWith("BOT_");
        if (!isBotElimination)
            ScoreManager.Instance?.PlayerKilledPlayer(killerId, eliminatedId);
    }
}