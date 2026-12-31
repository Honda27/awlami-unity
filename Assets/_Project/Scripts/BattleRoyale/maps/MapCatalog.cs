using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Maps
{
    /// <summary>
    /// The maps we actually ship, with the numbers the registry validates against.
    /// Every map must be able to seat 100 players: 100 spawn points, 100 max players.
    /// </summary>
    public static class MapCatalog
    {
        public const int SpawnTarget = 100;

        public static List<MapDefinition> Build()
        {
            return new List<MapDefinition>
            {
                new MapDefinition
                {
                    Id = "arena01", SceneName = "Arena_01", DisplayName = "Arena 01",
                    SpawnPoints = SpawnTarget, MaxPlayers = SpawnTarget, Weight = 1f,
                },
                new MapDefinition
                {
                    Id = "island", SceneName = "Island", DisplayName = "Island",
                    SpawnPoints = SpawnTarget, MaxPlayers = SpawnTarget, Weight = 2f,
                },
                new MapDefinition
                {
                    Id = "islandwar", SceneName = "GameScene", DisplayName = "Island War",
                    SpawnPoints = SpawnTarget, MaxPlayers = SpawnTarget, Weight = 1f,
                },
                new MapDefinition
                {
                    Id = "snowvillage", SceneName = "SnowVillage", DisplayName = "Snow Village",
                    SpawnPoints = SpawnTarget, MaxPlayers = SpawnTarget, Weight = 1f,
                },
            };
        }

        public static MapRegistry BuildRegistry(int seed = 0)
        {
            var registry = new MapRegistry(seed);
            foreach (var map in Build())
                registry.TryAdd(map);
            return registry;
        }
    }
}
