// LootPickupNet.cs — الالتقاط على السيرفر مش على العميل.
// العميل بيطلب، السيرفر بيتحقق من المسافة ومن إن الغرض لسه موجود، وبعدين
// بيدّيه للاعب وبيشيله من العالم لكل الناس. لاعبين مش هياخدوا نفس الغرض.
//
// سطور التحقق:
//   PICKUP_REQ netId=… item=…
//   PICKUP_REJECT reason=dist|taken|noplayer
//   PICKUP_OK netId=… item=… player=…
//   PICKUP_GRANT id=…            (على جهاز اللي لمّ)

using ItemManager.Runtime;
using Mirror;
using UnityEngine;

namespace Awlamy.Loot
{
    [RequireComponent(typeof(NetworkIdentity))]
    public sealed class LootPickupNet : NetworkBehaviour
    {
        [Tooltip("سيبها فاضية — بتتلقى لوحدها من نفس الجسم")]
        [SerializeField] ItemPickup _pickup;

        [Tooltip("أقصى مسافة يقبلها السيرفر بين اللاعب والغرض")]
        [SerializeField] float _maxDistance = 4f;

        bool _taken;

        void Awake()
        {
            if (_pickup == null) _pickup = GetComponent<ItemPickup>();
        }

        /// <summary>بيناديها العميل اللي شاف التقاط.</summary>
        public void RequestCollect()
        {
            if (_taken) return;
            if (isServer) { ServerTryCollect(connectionToClient); return; }
            CmdRequestCollect();
            Debug.Log("PICKUP_REQ netId=" + netId + " item=" + ItemId());
        }

        [Command(requiresAuthority = false)]
        void CmdRequestCollect(NetworkConnectionToClient sender = null)
        {
            ServerTryCollect(sender);
        }

        void ServerTryCollect(NetworkConnectionToClient sender)
        {
            if (!isServer) return;
            if (_taken) { Debug.Log("PICKUP_REJECT reason=taken netId=" + netId); return; }
            if (sender == null || sender.identity == null) { Debug.Log("PICKUP_REJECT reason=noplayer netId=" + netId); return; }

            float dist = Vector3.Distance(sender.identity.transform.position, transform.position);
            if (dist > _maxDistance)
            {
                Debug.Log("PICKUP_REJECT reason=dist netId=" + netId + " dist=" + dist.ToString("0.00"));
                return;
            }

            _taken = true;
            string id = ItemId();

            // صندوق؟ شغّل التسلسل على السيرفر قبل الشيل
            var spawner = FindObjectOfType<Awlamy.BattleRoyale.Loot.LootSpawner>();
            if (spawner != null) spawner.NotifyPickedUp(gameObject);

            // نوع العنصر من الكتالوج، مش من اسمه
            var spec = ItemCatalog.Get(id);
            if (spec != null) Debug.Log("ITEM_CATALOG id=" + id + " kind=" + spec.Kind + " source=" + spec.Source);
            else Debug.Log("ITEM_CATALOG_NOMATCH id=" + id);

            // ٢ يناير: كان بيتعامل مع Armor بس عبر AddPlate، وHelmet كان بيتساب.
            // دلوقتي الاتنين بيمرّوا على نفس مدخل ArmorSystem.ServerEquipFromLoot.
            if (spec != null && (spec.Kind == ItemCatalog.Kind.Armor || spec.Kind == ItemCatalog.Kind.Helmet))
            {
                var armor = sender.identity.GetComponent<ArmorSystem>();
                if (armor != null)
                {
                    bool helmet = spec.Kind == ItemCatalog.Kind.Helmet;
                    armor.ServerEquipFromLoot(helmet);
                    Debug.Log("PICKUP_ARMOR_EQUIP id=" + id + " kind=" + spec.Kind);
                }
                else Debug.Log("PICKUP_ARMOR_NOCOMPONENT id=" + id + " player=" + sender.identity.netId);
            }

            TargetGranted(sender, id);
            Debug.Log("PICKUP_OK netId=" + netId + " item=" + id + " player=" + sender.identity.netId);

            // للحوض لو فيه سبونر، وإلا تدمير عادي
            if (spawner != null) spawner.Recycle(gameObject);
            else NetworkServer.Destroy(gameObject);
        }

        [TargetRpc]
        void TargetGranted(NetworkConnectionToClient conn, string definitionId)
        {
            var inv = Awlamy.Loot.PlayerInventory.Local;
            if (inv == null) { Debug.Log("PICKUP_GRANT_NOINV id=" + definitionId); return; }

            var item = Resources.Load<Reshyl.Inventory.Item>("Items/" + definitionId);
            if (item == null) { Debug.Log("PICKUP_GRANT_NULL id=" + definitionId); return; }

            inv.CmdAdd(item.id, 1, 99);
            Awlamy.UI.AwlamyInventoryBoot.Add(definitionId, 1);
            Debug.Log("PICKUP_GRANT id=" + definitionId + " amount=1");
        }

        string ItemId() => _pickup != null && _pickup.Definition != null ? _pickup.Definition.id : "";
    }
}
