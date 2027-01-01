// AwlamyItemBridge.cs — بيربط ItemManager (عناصر في العالم) بالجرد والغنائم.
// من غير الجسر ده العناصر بتتولد في العالم ومحدش بياخدها، والجرد بيفضل فاضي.
//
// سطور التحقق في اللوج:
//   ITEMSPAWN_OK spawned=n defs=4     ← العناصر اتولدت في العالم
//   ITEMCOLLECT_OK id=… granted=1     ← العنصر اتلم واتحط في الجرد
//   ITEM_NULL id=…                    ← أصل العنصر مش موجود في Resources/Items
//   ITEMS_FAIL :: …                   ← الجسر فشل

using System.Collections.Generic;
using System.Reflection;
using ItemManager.Runtime;
using IMItem = ItemManager.Runtime.ItemManager;
using UnityEngine;

namespace Awlamy.Items
{
    [DefaultExecutionOrder(-2000)]
    [DisallowMultipleComponent]
    public sealed class AwlamyItemBridge : MonoBehaviour
    {
        sealed class Def
        {
            public string id;
            public string label;
            public Vector3 pos;
            public Def(string id, string label, Vector3 pos) { this.id = id; this.label = label; this.pos = pos; }
        }

        // نفس معرّفات ItemDefinitions.cs بالحرف — أي اختلاف هنا يعني أصل مش موجود.
        static readonly Def[] Defs =
        {
            new Def("awlamy.weapon.rifle", "بندقية أولامي", new Vector3(3f, 0.8f, 4f)),
            new Def("awlamy.armor.vest",   "درع واقي",      new Vector3(-3f, 0.8f, 4f)),
            new Def("awlamy.coins.100",    "١٠٠ عملة",       new Vector3(0f, 0.8f, 6f)),
            new Def("awlamy.boost.speed",  "تعزيز سرعة",     new Vector3(0f, 0.8f, 8f)),
        };

        const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic;


        // يتنصب لوحده بعد تحميل أول مشهد — عشان يشتغل من غير أي تعديل في المشاهد.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoInstall()
        {
            if (FindObjectOfType<AwlamyItemBridge>() != null) return;
            var go = new GameObject("AwlamyItemBridge");
            go.AddComponent<AwlamyItemBridge>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            var im = Ensure();
            if (im == null) { Debug.Log("ITEMS_FAIL :: ItemManager مش موجود ومقدرتش أعمله"); return; }

            im.OnCollectedCallback += OnCollected;

            int spawned = 0;
            for (int i = 0; i < Defs.Length; i++)
                if (!string.IsNullOrEmpty(im.SpawnItem(Defs[i].id))) spawned++;

            Debug.Log("ITEMSPAWN_OK spawned=" + spawned + " defs=" + Defs.Length);
        }

        void OnDestroy()
        {
            if (IMItem.Instance != null) IMItem.Instance.OnCollectedCallback -= OnCollected;
        }

        static ItemManager Ensure()
        {
            if (IMItem.Instance != null) return IMItem.Instance;

            // لازم نعمل الـGameObject مقفول: ItemManager بيبني فهرسه في Awake،
            // فلو اتفتح قبل ما نملأ التعريفات الفهرسين بيفضل فاضي.
            var go = new GameObject("AwlamyItemManager");
            go.SetActive(false);

            var im = go.AddComponent<ItemManager>();
            var field = typeof(ItemManager).GetField("definitions", BF);
            var list = field == null ? null : field.GetValue(im) as List<ItemWorldDefinition>;
            if (list == null)
            {
                Debug.Log("ITEMS_FAIL :: مقدرتش أوصل لحقل definitions في ItemManager");
                Destroy(go);
                return null;
            }

            for (int i = 0; i < Defs.Length; i++)
            {
                list.Add(new ItemWorldDefinition
                {
                    id = Defs[i].id,
                    label = Defs[i].label,
                    inventoryItemId = Defs[i].id,
                    quantity = 1,
                    worldPosition = Defs[i].pos,
                    mapIds = new List<string>(),
                });
            }

            go.SetActive(true);   // هنا Awake بيشتغل على التعريفات الكاملة
            return im;
        }

        static Def Find(string id)
        {
            for (int i = 0; i < Defs.Length; i++) if (Defs[i].id == id) return Defs[i];
            return null;
        }

        void OnCollected(string definitionId, string instanceId, GameObject go)
        {
            var d = Find(definitionId);
            if (d == null) return;

            var item = Resources.Load<Reshyl.Inventory.Item>("Items/" + d.id);
            if (item == null) { Debug.Log("ITEM_NULL id=" + d.id); return; }

            if (Awlamy.Loot.PlayerInventory.Local != null)
            {
                Awlamy.Loot.PlayerInventory.Local.Add(item, 1);
                Debug.Log("ITEMCOLLECT_OK id=" + definitionId + " granted=1");
            }
            else
            {
                Debug.Log("ITEMCOLLECT_NOINV id=" + definitionId);
            }
        }
    }
}
