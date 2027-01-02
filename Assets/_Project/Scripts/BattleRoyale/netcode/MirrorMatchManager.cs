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

        // عدد اللاعبين: على السيرفر من الاتصالات، وعلى الكلاينت من قيمة متزامنة.
        // قبل كده كان بيقرأ NetworkServer على الكلاينت ويرجع صفر دايماً.
        [SyncVar(hook = nameof(HookPlayerCount))] int _netPlayerCount;
        public int PlayerCount => isServer ? NetworkServer.connections.Count : _netPlayerCount;
        public static event Action<int> OnPlayerCountChanged;
        void HookPlayerCount(int oldValue, int newValue) { OnPlayerCountChanged?.Invoke(newValue); }
        public bool MatchStarted { get; private set; }
        public string CurrentMap { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _squads = new Teams.SquadAssigner(_squadSize);
        }

        [Server]
        void SyncPlayerCount()
        {
            _netPlayerCount = NetworkServer.connections.Count;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            SyncPlayerCount();
            // OnServerConnect/OnServerDisconnect مش موجودين على NetworkBehaviour — دول على NetworkManager.
            // فبنسجّل على أحداث NetworkServer نفسها.
            NetworkServer.OnConnectedEvent += OnServerConnect;
            NetworkServer.OnDisconnectedEvent += OnServerDisconnect;
        }

        public override void OnStopServer()
        {
            NetworkServer.OnConnectedEvent -= OnServerConnect;
            NetworkServer.OnDisconnectedEvent -= OnServerDisconnect;
            base.OnStopServer();
        }

        // أول ما لاعب يتصل: فريق على السيرفر فوراً
        public void OnServerConnect(NetworkConnectionToClient conn)
        {
            string team = AssignTeam(conn);
            Debug.Log("MATCH_CONNECT conn=" + conn.connectionId + " team=" + (team ?? "none")
                      + " players=" + PlayerCount);
        }

        // الفصل: الصف والاتصال بيتشالوا، والخانة بتترجّع للفرق
        public void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            if (conn != null)
            {
                string team;
                if (_teamByConnection.TryGetValue(conn.connectionId, out team))
                {
                    _teamByConnection.Remove(conn.connectionId);
                    _squads?.Leave(conn.connectionId.ToString());
                    Debug.Log("MATCH_DISCONNECT conn=" + conn.connectionId + " team=" + team
                              + " remaining=" + _teamByConnection.Count);
                }
                else Debug.Log("MATCH_DISCONNECT conn=" + conn.connectionId + " team=none");
            }
            SyncPlayerCount();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            OnPlayerCountChanged?.Invoke(_netPlayerCount);
        }

        [Server]
        public string AssignTeam(NetworkConnectionToClient conn)
        {
            if (_teamByConnection.TryGetValue(conn.connectionId, out string existing)) return existing;

            string team = _squads.Assign(conn.connectionId.ToString(), _maxPlayers);
            if (team != null) _teamByConnection[conn.connectionId] = team;
            if (team != null) ApplyTeamToConnection(conn, team);   // ٢ يناير: الفريق كان بيتحسب ومش بيتكتب على اللاعب
            SyncPlayerCount();
            return team;
        }

        /// <summary>
        /// ٢ يناير: AssignTeam كانت بتحفظ الفريق في القاموس بس، وMirrorTeamMember.ServerSetTeam
        /// كان صفر مستدعي — يعني TeamId على اللاعب بيفضل null وIsSameTeamAs بترجع false دايمًا
        /// والضرر على الفريق بيعدّي. الدالة دي بتكتب الفريق على جسم اللاعب فعلًا.
        /// لو اللاعب لسه ما اتعملش (identity = null) بتطبع TEAM_APPLY_DEFERRED وسيبها للدورة الجاية.
        /// </summary>
        [Server]
        public bool ApplyTeamToConnection(NetworkConnectionToClient conn, string team)
        {
            if (conn == null || string.IsNullOrEmpty(team)) return false;
            var identity = conn.identity;
            if (identity == null)
            {
                Debug.Log($"TEAM_APPLY_DEFERRED conn={conn.connectionId} team={team} reason=no_identity");
                return false;
            }

            var member = identity.GetComponent<Awlamy.BattleRoyale.Teams.MirrorTeamMember>();
            if (member == null)
            {
                if (identity.GetComponent<NetworkTeam>() == null) identity.gameObject.AddComponent<NetworkTeam>();
                member = identity.gameObject.AddComponent<Awlamy.BattleRoyale.Teams.MirrorTeamMember>();
                Debug.Log($"TEAM_COMPONENT_ADDED conn={conn.connectionId} netId={identity.netId}");
            }

            if (member.TeamId == team) return true;
            member.ServerSetTeam(team);
            Debug.Log($"TEAM_APPLIED conn={conn.connectionId} netId={identity.netId} team={team}");
            return true;
        }

        /// <summary>بيعيد المحاولة للاتصالات اللي اتأجلت (اللاعب لسه ما اتعملش وقت التعيين).</summary>
        [Server]
        public void ServerReapplyTeams()
        {
            if (!NetworkServer.active) return;
            foreach (var kv in _teamByConnection)
            {
                NetworkConnectionToClient conn;
                if (!NetworkServer.connections.TryGetValue(kv.Key, out conn) || conn == null) continue;
                ApplyTeamToConnection(conn, kv.Value);
            }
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
