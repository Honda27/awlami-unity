namespace Awlamy.BattleRoyale.Downed
{
    /// <summary>
    /// Thin seam between the state machine and whatever netcode the game runs on.
    /// Implement it once per netcode (Mirror, Photon, NGO). The state machine never sees the network.
    /// </summary>
    public interface IDownedNetworkAdapter
    {
        /// <summary>True on the machine that owns the authoritative state (server / master client / host).</summary>
        bool IsAuthority { get; }

        /// <summary>Authority to clients: this player just went down, with N seconds of bleed-out left.</summary>
        void BroadcastDowned(bool isDowned, float bleedOutRemaining);

        /// <summary>Authority to clients: revive progress 0..1, so clients can draw the bar.</summary>
        void BroadcastReviveProgress(float progress01);

        /// <summary>Authority to clients: the player is back on their feet at this health.</summary>
        void BroadcastRevived(float health);

        /// <summary>Authority to clients: the player bled out.</summary>
        void BroadcastDied();
    }
}
