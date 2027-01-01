using UnityEngine;

namespace Awlamy.BattleRoyale.Loot
{
    /// <summary>
    /// Server-side loot spawner for a battle royale: fills spawn points up to a cap, respawns on a
    /// timer, and stops spawning once the match is over. Works with any netcode; Mirror users can
    /// turn it into a NetworkBehaviour and spawn the prefab with NetworkServer.Spawn.
    /// </summary>
    public sealed class LootSpawner : MonoBehaviour
    {
        [SerializeField] Transform[] _spawnPoints;
        [SerializeField] GameObject[] _itemPrefabsByRarity;   // index matches LootRoller rarity order
        [SerializeField] int _maxAlive = 40;
        [SerializeField] float _respawnSeconds = 45f;
        [SerializeField] int _minCount = 1;
        [SerializeField] int _maxCount = 2;
        [SerializeField] int _maxPerRoll = 3;
        [SerializeField] int _pityThreshold = 20;

        LootRoller _roller;
        int _alive;
        float _nextSpawnAt;
        bool _matchActive;

        public int Alive => _alive;

        public void BeginMatch(int seed)
        {
            var rarities = new LootRoller.RarityWeight[_itemPrefabsByRarity.Length];
            for (int i = 0; i < rarities.Length; i++)
                rarities[i] = new LootRoller.RarityWeight(i.ToString(), WeightForIndex(i));

            _roller = new LootRoller(rarities, _minCount, _maxCount, _maxPerRoll, _pityThreshold, seed);
            _alive = 0;
            _nextSpawnAt = Time.time;
            _matchActive = true;
        }

        public void EndMatch() { _matchActive = false; }

        void Update()
        {
            if (!_matchActive || _roller == null) return;
            if (Time.time < _nextSpawnAt || _alive >= _maxAlive) return;

            SpawnOne();
            _nextSpawnAt = Time.time + _respawnSeconds;
        }

        void SpawnOne()
        {
            if (_spawnPoints == null || _spawnPoints.Length == 0) return;

            string rarity = _roller.RollRarity(out int count);
            if (!int.TryParse(rarity, out int index)) return;
            if (index < 0 || index >= _itemPrefabsByRarity.Length) return;

            var prefab = _itemPrefabsByRarity[index];
            if (prefab == null) return;

            for (int i = 0; i < count && _alive < _maxAlive; i++)
            {
                var point = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
                Instantiate(prefab, point.position, point.rotation);
                _alive++;
            }
        }

        /// <summary>Call from the pickup code when a loot item leaves the world.</summary>
        public void NotifyPickedUp() { if (_alive > 0) _alive--; }

        /// <summary>
        /// نفس النداء بس ومعاه الجسم اللي اتاخد: لو عليه (أو على أبوه) تسلسل فتح صندوق،
        /// بيتشغّل. الأصل بدون باراميتر سايب زي ما هو.
        /// </summary>
        public void NotifyPickedUp(GameObject picked)
        {
            if (picked != null)
            {
                var crate = picked.GetComponentInParent<CrateOpenSequence>();
                if (crate != null) crate.Open();
            }
            NotifyPickedUp();
        }

        static float WeightForIndex(int index)
        {
            // common, uncommon, rare, epic -> 60 / 25 / 12 / 3
            switch (index)
            {
                case 0: return 60f;
                case 1: return 25f;
                case 2: return 12f;
                default: return 3f;
            }
        }
    }
}
