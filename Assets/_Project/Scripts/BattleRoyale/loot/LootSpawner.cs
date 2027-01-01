using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Awlamy.BattleRoyale.Loot
{
    /// <summary>
    /// Server-side loot spawner for a battle royale: fills spawn points up to a cap, respawns on a
    /// timer, and stops spawning once the match is over. Works with any netcode; Mirror users can
    /// turn it into a NetworkBehaviour and spawn the prefab with NetworkServer.Spawn.
    /// </summary>
    /// <summary>بس عشان الحوض يعرف الغرض ده رجع من أنهي prefab.</summary>
    public sealed class LootPoolTag : MonoBehaviour { public int PrefabKey; }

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

        // حوض إعادة الاستخدام: نفس الأجسام بترجع تاني بدل Instantiate كل ٤٥ ثانية
        readonly Dictionary<int, Stack<GameObject>> _pools = new Dictionary<int, Stack<GameObject>>();
        int _created, _rented;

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
            Debug.Log("LOOT_START ok=1 seed=" + seed + " rarities=" + rarities.Length
                      + " maxAlive=" + _maxAlive + " points=" + (_spawnPoints == null ? 0 : _spawnPoints.Length));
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
                Rent(prefab, point);
                _alive++;
            }
        }

        // ── الحوض ────────────────────────────────────────────────────────
        GameObject Rent(GameObject prefab, Transform point)
        {
            int key = prefab.GetInstanceID();
            Stack<GameObject> stack;
            if (_pools.TryGetValue(key, out stack) && stack.Count > 0)
            {
                var pooled = stack.Pop();
                pooled.transform.SetPositionAndRotation(point.position, point.rotation);
                pooled.SetActive(true);

                var pickup = pooled.GetComponent<ItemManager.Runtime.ItemPickup>();
                if (pickup != null) pickup.ResetPickup();

                var niPooled = pooled.GetComponent<NetworkIdentity>();
                if (niPooled != null && NetworkServer.active) NetworkServer.Spawn(pooled);

                _rented++;
                Debug.Log("LOOT_POOL rented=" + _rented + " created=" + _created + " live=" + _alive);
                return pooled;
            }

            var go = Instantiate(prefab, point.position, point.rotation);
            var tagNew = go.GetComponent<LootPoolTag>();
            if (tagNew == null) tagNew = go.AddComponent<LootPoolTag>();
            tagNew.PrefabKey = key;

            var ni = go.GetComponent<NetworkIdentity>();
            if (ni != null && NetworkServer.active) NetworkServer.Spawn(go);

            _created++;
            Debug.Log("LOOT_POOL created=" + _created + " live=" + _alive);
            return go;
        }

        /// <summary>إرجاع الغرض للحوض بدل تدميره. بيتنادى من LootPickupNet على السيرفر.</summary>
        public void Recycle(GameObject go)
        {
            if (go == null) return;

            var ni = go.GetComponent<NetworkIdentity>();
            if (ni != null && NetworkServer.active) NetworkServer.UnSpawn(go);

            go.SetActive(false);

            int key = 0;
            var tag = go.GetComponent<LootPoolTag>();
            if (tag != null) key = tag.PrefabKey;

            if (key != 0)
            {
                Stack<GameObject> stack;
                if (!_pools.TryGetValue(key, out stack)) { stack = new Stack<GameObject>(); _pools[key] = stack; }
                stack.Push(go);
                Debug.Log("LOOT_RECYCLE key=" + key + " pool=" + stack.Count);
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
