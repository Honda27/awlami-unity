using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Awlamy.BattleRoyale.Netcode
{
    /// <summary>
    /// Server-authoritative match manager: replaces Zone-Zero's PhotonNetworkManager.
    /// The host owns the lobby, the squad assignment, the map pick and the match clock;
    /// clients only send intent. Nothing here runs on a client.
    /// </summary>
    public sealed class MirrorMatchManager : NetworkBehaviour
    {
        public static MirrorMatchManager Instance { get; private set; }

        [SerializeField] int _maxPlayers = 100;
        [SerializeField] int _squadSize = 4;
        [SerializeField] float _countdownSeconds = 5f;

        readonly Dictionary<int, string> _teamByConnection = new Dictionary<int, string>();
        Teams.SquadAssigner _squads;

        public int PlayerCount => NetworkServer.connections.Count;
        public bool MatchStarted { get; private set; }
        public string CurrentMap { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _squads = new Teams.SquadAssigner(_squadSize);
        }

        [Server]
        public string AssignTeam(NetworkConnectionToClient conn)
        {
            if (_teamByConnection.TryGetValue(conn.connectionId, out string existing)) return existing;

            string team = _squads.Assign(conn.connectionId.ToString(), _maxPlayers);
            if (team != null) _teamByConnection[conn.connectionId] = team;
            return team;
        }

        [Server]
        public bool TryStartMatch(string mapScene)
        {
            if (MatchStarted) return false;
            if (PlayerCount == 0) return false;
            if (string.IsNullOrEmpty(mapScene)) return false;

            MatchStarted = true;
            CurrentMap = mapScene;
            RpcMatchStarting(mapScene, _countdownSeconds);
            return true;
        }

        [ClientRpc]
        void RpcMatchStarting(string mapScene, float countdown)
        {
            MatchStarted = true;
            CurrentMap = mapScene;
        }

        public string TeamOf(int connectionId) =>
            _teamByConnection.TryGetValue(connectionId, out string team) ? team : null;
    }
}
