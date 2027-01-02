// PATH: Assets/_Project/Scripts/BattleRoyale/deathbox/DeathBoxSpawner.cs
//
// بيربط الموت بالصندوق. قبل كده الموت كان بيعمل راجدول وبس،
// وAwlamyInventoryBoot.OnDied كان بيفرّغ الحقيبة ويرمي المحتوى (سطر لوج وبس).
//
// دلوقتي: الموت → الصندوق بيتولد بمحتوى اللاعب → المحتوى بيتبعت للصندوق.
//
// سطور التحقق: DBOXSPAWN_READY · DBOXSPAWN_ONE · DBOXSPAWN_SKIP

using System.Collections.Generic;
using Mirror;
using UnityEngine;
using Awlamy.BattleRoyale.Inventory;

namespace Awlamy.BattleRoyale.DeathBox
{
    /// <summary>سينجلتون على السيرفر — بيسمع الوفيات ويولّد الصناديق.</summary>
    public class DeathBoxSpawner : NetworkBehaviour
    {
        public static DeathBoxSpawner Instance { get; private set; }

        [Header("الشكل")]
        [SerializeField] private GameObject _boxPrefab;
        [SerializeField] private float _boxSize = 0.9f;

        [Header("القواعد")]
        [Tooltip("البانر بيرجع للفريق — لو مقفول، الصندوق بيتولد من غير بانر")]
        [SerializeField] private bool _bannerEnabled = true;

        void Awake()
        {
            if (Instance == null) Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public override void OnStartServer()
        {
            PlayerStateMachine.OnAnyDeath += HandleDeath;
            Debug.Log($"DBOXSPAWN_READY banner={_bannerEnabled} prefab={(_boxPrefab == null ? "code" : _boxPrefab.name)}");
        }

        public override void OnStopServer()
        {
            PlayerStateMachine.OnAnyDeath -= HandleDeath;
        }

        [Server]
        private void HandleDeath(string victimId, string killerId)
        {
            if (!uint.TryParse(victimId, out uint netId)) return;
            if (!NetworkServer.spawned.TryGetValue(netId, out var identity)) return;

            Vector3 pos = identity.transform.position;

            // 2027-01-02: محتوى الصندوق من حقيبة اللي مات بالظبط — مش الحقيبة المحلية.
            // الحقيبة بقت NetworkBehaviour على اللاعب، فالسيرفر بيوصلها من الـnetId بتاعه.
            List<InventoryCore.Slot> contents = null;
            try
            {
                var victimInv = identity.GetComponent<Awlamy.Loot.PlayerInventory>();
                if (victimInv != null && victimInv.Core != null)
                {
                    contents = victimInv.Core.DrainAll();
                    Debug.Log($"DBOXSPAWN_INV victim={victimId} items={(contents == null ? 0 : contents.Count)}");
                }
                else
                {
                    Debug.Log($"DBOXSPAWN_SKIP reason=no_player_inventory victim={victimId}");
                }
            }
            catch (System.Exception e) { Debug.Log($"DBOXSPAWN_SKIP reason=inventory {e.GetType().Name}"); }

            var box = SpawnBox(pos);
            if (box == null) { Debug.Log("DBOXSPAWN_SKIP reason=no_box"); return; }

            box.ServerInit(victimId, contents, _bannerEnabled, 0);
            Debug.Log($"DBOXSPAWN_ONE victim={victimId} killer={killerId ?? "-"} items={(contents == null ? 0 : contents.Count)}");
        }

        [Server]
        private DeathBox SpawnBox(Vector3 pos)
        {
            GameObject go;

            if (_boxPrefab != null)
            {
                go = Instantiate(_boxPrefab, pos, Quaternion.identity);
            }
            else
            {
                // مفيش prefab → بنبنيه من الكود. مفيش شغل فني مطلوب.
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * _boxSize;
                go.name = "DeathBox";

                var mat = new Material(Shader.Find("Standard"));
                mat.EnableKeyword("_EMISSION");
                go.GetComponent<MeshRenderer>().material = mat;
            }

            if (go.GetComponent<NetworkIdentity>() == null) go.AddComponent<NetworkIdentity>();
            if (go.GetComponent<DeathBox>() == null) go.AddComponent<DeathBox>();

            NetworkServer.Spawn(go);
            return go.GetComponent<DeathBox>();
        }
    }
}
