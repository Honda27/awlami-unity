// AwlamyLoot.cs — تشغيل نظام الغنائم (LRT.Smith.Loot) والمخزن (Reshyl.Inventory) في اللعب.
// المانحين دول محرك لفّات + موديل بيانات، مش أجسام في العالم — فالتوصيل هنا:
// طاولة غنائم + سبونر بيرمي صناديق في الأرينا + التقاط بيحط في مخزن اللاعب + شاشة مخزن.
//
// سطور التحقق: LOOT_TABLE_READY · LOOT_SPAWN n=… · LOOT_PICKUP id=… · INV_UI_TOGGLE open=…

using System.Collections.Generic;
using LRT.Smith.Loot;
using Reshyl.Inventory;
using UnityEngine;

namespace Awlamy.Loot
{
    // ── صفوة نادرة ──────────────────────────────────────────
    public sealed class AwlamyRarity : ILootRarity
    {
        public string id = "common";
        public int defaultWeight = 100;
        public int weight = 100;

        public string Id => id;
        public int DefaultWeight => defaultWeight;
        public bool OverrideDefaultWeight => false;
        public int Weight => weight;

        public AwlamyRarity(string id, int w) { this.id = id; defaultWeight = w; weight = w; }
    }

    // ── عنصر في طاولة الغنائم ────────────────────────────────
    public sealed class AwlamyLootEntry : ScriptableObject, IRarityOwner
    {
        public Reshyl.Inventory.Item item;
        public AwlamyRarity rarity = new AwlamyRarity("common", 100);

        public ILootRarity Rarity => rarity;
    }

    // ── طاولة غنائم ─────────────────────────────────────────
    public sealed class AwlamyLootTable : ScriptableObject, ILootTable
    {
        public List<AwlamyLootEntry> entries = new List<AwlamyLootEntry>();
        public List<CountRoll> countTable = new List<CountRoll> { new CountRoll { itemCount = 2, weight = 1f } };

        public IReadOnlyList<ILootRarity> Rarities
        {
            get
            {
                var r = new List<ILootRarity>();
                foreach (var e in entries) if (e != null && !r.Contains(e.rarity)) r.Add(e.rarity);
                return r;
            }
        }
        public IReadOnlyList<CountRoll> CountTable => countTable;
        public IReadOnlyList<ILootSet> LootEntries
        {
            get
            {
                var s = new AwlamyLootSet { Items = new List<IRarityOwner>() };
                foreach (var e in entries) if (e != null) ((List<IRarityOwner>)s.Items).Add(e);
                return new List<ILootSet> { s };
            }
        }
    }

    public sealed class AwlamyLootSet : ILootSet
    {
        public IReadOnlyList<IRarityOwner> Items { get; set; }
    }

    // ── مخزن اللاعب ─────────────────────────────────────────
    public sealed class PlayerInventory : MonoBehaviour
    {
        public static PlayerInventory Local { get; private set; }
        public readonly List<ItemCollection> items = new List<ItemCollection>();

        void Awake() { Local = this; }

        public void Add(Reshyl.Inventory.Item item, int amount = 1)
        {
            if (item == null) return;
            var slot = items.Find(x => x.item == item);
            if (slot != null) slot.amount += amount;
            else items.Add(new ItemCollection { item = item, amount = amount });
            Debug.Log($"LOOT_PICKUP id={item.id} name={item.displayName} amount={amount} total={items.Count}");
        }
    }

    // ── السفونر: بيرمي الغنائم أول الماتش ────────────────────
    public sealed class LootSpawner : MonoBehaviour
    {
        public static LootSpawner Instance { get; private set; }

        [SerializeField] int _drops = 6;
        [SerializeField] float _radius = 14f;

        AwlamyLootTable _table;
        readonly RandomLootSystem _system = ScriptableObject.CreateInstance<RandomLootSystem>();
        readonly LootState _state = new LootState();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("LootSpawner");
            Instance = go.AddComponent<LootSpawner>();
            DontDestroyOnLoad(go);
        }

        void Start() { BuildTable(); }

        void BuildTable()
        {
            _table = ScriptableObject.CreateInstance<AwlamyLootTable>();
            var found = Resources.LoadAll<Reshyl.Inventory.Item>("");
            int added = 0;
            foreach (var it in found)
            {
                if (it == null) continue;
                var e = ScriptableObject.CreateInstance<AwlamyLootEntry>();
                e.item = it;
                e.rarity = new AwlamyRarity(it.id ?? "common", 100);
                _table.entries.Add(e);
                added++;
            }
            Debug.Log($"LOOT_TABLE_READY entries={added} system={_system.GetType().Name}");
        }

        public void DropAt(Vector3 center)
        {
            if (_table == null || _table.entries.Count == 0) { Debug.Log("LOOT_SKIP no_entries"); return; }
            try
            {
                var result = _system.Resolve<AwlamyLootEntry>(_table, _state);
                int n = 0;
                foreach (var e in result.items)
                {
                    if (e == null || e.item == null) continue;
                    var pos = center + new Vector3(Random.Range(-_radius, _radius), 0.6f, Random.Range(-_radius, _radius));
                    LootPickup.Spawn(e.item, pos);
                    n++;
                }
                Debug.Log($"LOOT_SPAWN n={n} center={center}");
            }
            catch (System.Exception ex) { Debug.Log("LOOT_FAIL spawn :: " + ex.GetType().Name + " " + ex.Message); }
        }

        public void DropAround() { DropAt(Vector3.zero); }
    }

    // ── صندوق غنيمة في العالم ────────────────────────────────
    public sealed class LootPickup : MonoBehaviour
    {
        Reshyl.Inventory.Item _item;

        public static LootPickup Spawn(Reshyl.Inventory.Item item, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Loot_" + (item != null ? item.id : "x");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.5f;
            var col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            var r = go.GetComponent<Renderer>();
            if (r != null && item != null) r.material.color = item.color;
            var p = go.AddComponent<LootPickup>();
            p._item = item;
            return p;
        }

        void Update()
        {
            transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
            // التقاط بالمسافة: أبسط وأضمن من الـtrigger على أندرويد
            var inv = PlayerInventory.Local;
            if (inv == null) return;
            var player = GameObject.FindWithTag("Player");
            if (player == null) return;
            if (Vector3.Distance(player.transform.position, transform.position) > 1.6f) return;
            inv.Add(_item);
            Destroy(gameObject);
        }
    }

    // ── شاشة المخزن ─────────────────────────────────────────
    public sealed class InventoryPanel : MonoBehaviour
    {
        public static InventoryPanel Instance { get; private set; }
        bool _open;
        Rect _rect = new Rect(20, 120, 320, 420);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("InventoryPanel");
            Instance = go.AddComponent<InventoryPanel>();
            DontDestroyOnLoad(go);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.I)) { _open = !_open; Debug.Log($"INV_UI_TOGGLE open={_open}"); }
        }

        void OnGUI()
        {
            var btn = new Rect(Screen.width - 200, 20, 180, 60);
            if (GUI.Button(btn, _open ? "إغلاق المخزن" : "المخزن"))
            {
                _open = !_open;
                Debug.Log($"INV_UI_TOGGLE open={_open}");
            }
            if (!_open) return;
            GUI.Box(_rect, $"المخزن ({PlayerInventory.Local?.items.Count ?? 0})");
            var inv = PlayerInventory.Local;
            if (inv == null) return;
            float y = _rect.y + 30;
            foreach (var slot in inv.items)
            {
                if (slot?.item == null) continue;
                GUI.Label(new Rect(_rect.x + 12, y, 280, 24), $"{slot.item.displayName} ×{slot.amount}");
                y += 26;
            }
        }
    }
}
