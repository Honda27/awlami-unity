using Mirror;
using UnityEngine;

namespace Awlamy.BattleRoyale.Teams
{
    /// <summary>
    /// Bridges Mirror's NetworkTeam (string teamId, server-only setter) to the game's ITeamMember.
    /// DownedRevive uses it to decide who counts as a reviving teammate.
    /// </summary>
    [RequireComponent(typeof(NetworkTeam))]
    public sealed class MirrorTeamMember : NetworkBehaviour, Downed.ITeamMember
    {
        NetworkTeam _team;

        public string TeamId => _team != null ? _team.teamId : null;

        void Awake() { _team = GetComponent<NetworkTeam>(); }

        /// <summary>Server only: put this player in a squad. Mirror throws if a client tries.</summary>
        [Server]
        public void ServerSetTeam(string teamId)
        {
            if (_team == null) _team = GetComponent<NetworkTeam>();
            _team.teamId = teamId;
        }

        public bool IsSameTeamAs(Downed.ITeamMember other) =>
            other != null && !string.IsNullOrEmpty(TeamId) && TeamId == other.TeamId;
    }
}
