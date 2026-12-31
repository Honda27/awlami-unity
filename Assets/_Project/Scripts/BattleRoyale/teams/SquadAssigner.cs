using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Teams
{
    /// <summary>
    /// Pure squad assignment for a battle royale: fixed squad size, balanced fill, stable ids,
    /// and a rejoin that returns a player to the squad they were in. No UnityEngine, no netcode.
    /// </summary>
    public sealed class SquadAssigner
    {
        readonly int _squadSize;
        readonly Dictionary<string, int> _playerToSquad = new Dictionary<string, int>();
        readonly Dictionary<int, List<string>> _squads = new Dictionary<int, List<string>>();
        int _nextSquad = 1;

        public SquadAssigner(int squadSize)
        {
            if (squadSize <= 0) throw new ArgumentOutOfRangeException(nameof(squadSize));
            _squadSize = squadSize;
        }

        public int SquadSize => _squadSize;
        public int SquadCount => _squads.Count;

        public string TeamIdOf(string playerId) =>
            _playerToSquad.TryGetValue(playerId, out int squad) ? TeamIdFor(squad) : null;

        /// <summary>Assign a player. Returns the squad id they landed in, or null if the match is full.</summary>
        public string Assign(string playerId, int maxPlayers)
        {
            if (string.IsNullOrEmpty(playerId)) return null;
            if (_playerToSquad.TryGetValue(playerId, out int existing)) return TeamIdFor(existing);
            if (_playerToSquad.Count >= maxPlayers) return null;

            // fill the emptiest squad first so squads stay balanced
            int target = -1;
            int bestCount = int.MaxValue;
            foreach (var kv in _squads)
            {
                if (kv.Value.Count >= _squadSize) continue;
                if (kv.Value.Count < bestCount)
                {
                    bestCount = kv.Value.Count;
                    target = kv.Key;
                }
            }

            if (target < 0)
            {
                target = _nextSquad++;
                _squads[target] = new List<string>(_squadSize);
            }

            _squads[target].Add(playerId);
            _playerToSquad[playerId] = target;
            return TeamIdFor(target);
        }

        public bool Leave(string playerId)
        {
            if (!_playerToSquad.TryGetValue(playerId, out int squad)) return false;
            _playerToSquad.Remove(playerId);
            if (_squads.TryGetValue(squad, out var members))
            {
                members.Remove(playerId);
                if (members.Count == 0) _squads.Remove(squad);
            }
            return true;
        }

        public IReadOnlyList<string> MembersOf(string teamId)
        {
            int squad = SquadFromTeamId(teamId);
            return _squads.TryGetValue(squad, out var members) ? members : (IReadOnlyList<string>)Array.Empty<string>();
        }

        public void Clear()
        {
            _playerToSquad.Clear();
            _squads.Clear();
            _nextSquad = 1;
        }

        static string TeamIdFor(int squad) => "T" + squad;

        static int SquadFromTeamId(string teamId)
        {
            if (string.IsNullOrEmpty(teamId) || teamId[0] != 'T') return -1;
            return int.TryParse(teamId.Substring(1), out int squad) ? squad : -1;
        }
    }
}
