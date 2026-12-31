using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Maps
{
    public sealed class MapDefinition
    {
        public string Id;
        public string SceneName;
        public string DisplayName;
        public int SpawnPoints;
        public int MaxPlayers;
        public float Weight = 1f;
    }

    public enum MapRejectReason { None, DuplicateId, NoScene, BadWeight, TooFewSpawns }

    /// <summary>
    /// Pure map catalogue for a battle royale: validates each map can actually host the match
    /// (spawn points >= max players), then picks the next map by weight without repeating the
    /// map we just played. No UnityEngine.
    /// </summary>
    public sealed class MapRegistry
    {
        readonly List<MapDefinition> _maps = new List<MapDefinition>();
        readonly Random _rng;
        string _lastPlayed;

        public MapRegistry(int seed = 0) { _rng = new Random(seed); }

        public IReadOnlyList<MapDefinition> Maps => _maps;

        public MapRejectReason TryAdd(MapDefinition map)
        {
            if (map == null) return MapRejectReason.NoScene;
            if (string.IsNullOrEmpty(map.Id) || string.IsNullOrEmpty(map.SceneName)) return MapRejectReason.NoScene;
            if (map.Weight <= 0f) return MapRejectReason.BadWeight;
            if (map.SpawnPoints <= 0 || map.SpawnPoints < map.MaxPlayers) return MapRejectReason.TooFewSpawns;
            if (_maps.Exists(m => m.Id == map.Id)) return MapRejectReason.DuplicateId;

            _maps.Add(map);
            return MapRejectReason.None;
        }

        /// <summary>Can this catalogue run a match of this size at all?</summary>
        public bool CanHost(int players) => _maps.Exists(m => m.MaxPlayers >= players && m.SpawnPoints >= players);

        /// <summary>Pick the next map: weighted, never the same map twice in a row when there is a choice.</summary>
        public MapDefinition PickNext(int players)
        {
            var eligible = _maps.FindAll(m => m.MaxPlayers >= players && m.SpawnPoints >= players);
            if (eligible.Count == 0) return null;
            if (eligible.Count == 1) { _lastPlayed = eligible[0].Id; return eligible[0]; }

            var pool = eligible.FindAll(m => m.Id != _lastPlayed);
            if (pool.Count == 0) pool = eligible;

            float total = 0f;
            foreach (var m in pool) total += m.Weight;

            float pick = (float)_rng.NextDouble() * total;
            float running = 0f;
            foreach (var m in pool)
            {
                running += m.Weight;
                if (pick < running) { _lastPlayed = m.Id; return m; }
            }

            _lastPlayed = pool[pool.Count - 1].Id;
            return pool[pool.Count - 1];
        }
    }
}
