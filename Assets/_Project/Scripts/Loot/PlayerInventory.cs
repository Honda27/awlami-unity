// PATH: Assets/_Project/Scripts/Loot/PlayerInventory.cs
//
// حقيبة لكل لاعب. بدل الاتنين اللي كانوا موجودين — والاتنين كانوا عامّين:
//
//   ١. Awlamy.BattleRoyale.Inventory.InventoryCore + AwlamyInventoryBoot.Core  → static
//   ٢. Awlamy.Loot.PlayerInventory                                              → static Local
//      وAwake() بتاعتها: `Local = this;` — يعني كل لاعب جديد بيولد بيمسح اللي قبله.
//      آخر واحد بيدخل الماتش هو اللي حقيبته شغالة، والباقي بيضيفوا فيها.
//
// الملف ده بيستبدل التانية (نفس الاسم والـnamespace عشان الكود القديم يفضل شغال).
// الحقيقة على السيرفر، والعميل بيشوف نسخة متزامنة.
//
// سطور التحقق: PINV_READY · PINV_ADD · PINV_REJECT · PINV_SYNC · PINV_DRAIN

using System.Collections.Generic;
using System.Text;
using Mirror;
using UnityEngine;
using Awlamy.BattleRoyale.Inventory;

namespace Awlamy.Loot
{
    [RequireComponent(typeof(NetworkIdentity))]
    public class PlayerInventory : NetworkBehaviour
    {
        public const int DefaultCapacity = 40;

        [SerializeField] private int _capacity = DefaultCapacity;

        // ملخّص متزامن: "id:amount|id:amount"
        [SyncVar(hook = nameof(OnPackedChanged))]
        private string _packed = "";

        private InventoryCore _core;

        /// <summary>حقيبة اللاعب المحلي بس — مش آخر واحد دخل.</summary>
        public static PlayerInventory Local { get; private set; }

        /// <summary>النسخة اللي الواجهة بتقرا منها. على السيرفر هي الأصل، وعلى العميل مرآة.</summary>
        public InventoryCore Core => _core;

        // ── دورة الحياة ───────────────────────────────────────────────
        void Awake()
        {
            _core = new InventoryCore(_capacity);
        }

        public override void OnStartServer()
        {
            _packed = Pack();
            Debug.Log($"PINV_READY netId={netId} capacity={_capacity} owner=server");
        }

        public override void OnStartClient()
        {
            Unpack(_packed);
            if (isLocalPlayer)
            {
                Local = this;
                Debug.Log($"PINV_READY netId={netId} capacity={_capacity} owner=local");
            }
        }

        void OnDestroy()
        {
            if (Local == this) Local = null;
        }

        // ── السيرفر ───────────────────────────────────────────────────
        [Server]
        public int ServerAdd(string itemId, int amount, int stackLimit = 99)
        {
            if (_core == null) return 0;

            int rejected = _core.Add(itemId, amount, stackLimit);
            int added = amount - rejected;

            if (added <= 0)
            {
                Debug.Log($"PINV_REJECT reason=full netId={netId} id={itemId} amount={amount}");
                return 0;
            }

            _packed = Pack();
            Debug.Log($"PINV_ADD netId={netId} id={itemId} amount={added} rejected={rejected}");
            return added;
        }

        [Server]
        public bool ServerRemove(string itemId, int amount)
        {
            if (_core == null) return false;
            int removed = _core.Remove(itemId, amount);
            if (removed <= 0) return false;
            _packed = Pack();
            Debug.Log($"PINV_REMOVE netId={netId} id={itemId} amount={removed}");
            return true;
        }

        /// <summary>بيفرّغ الحقيبة ويرجّع محتواها — لصندوق الموت.</summary>
        [Server]
        public List<InventoryCore.Slot> ServerDrainAll()
        {
            if (_core == null) return new List<InventoryCore.Slot>();

            var all = _core.DrainAll();
            _packed = Pack();
            Debug.Log($"PINV_DRAIN netId={netId} items={(all == null ? 0 : all.Count)}");
            return all ?? new List<InventoryCore.Slot>();
        }

        /// <summary>
        /// ٢ يناير: **مش مستخدمة** — مسح الكود الميت لقاها صفر ذكر في المشروع كله.
        /// سايبها مبنية عن قصد (قاعدة: مفيش حاجة تتمسح). البديل المستخدم حاليًا:
        /// `PlayerInventory._core.CountOf(itemId)` مباشرة جوه نفس الملف.
        /// لو احتجتها من برّه، ناديها هي بدل ما تفتح `_core`.
        /// </summary>
        [Server]
        public int ServerCountOf(string itemId) => _core == null ? 0 : _core.CountOf(itemId);

        // ── العميل ────────────────────────────────────────────────────
        /// <summary>الالتقاط بينادي هنا — بيتحوّل لطلب على السيرفر.</summary>
        [Command]
        // 2027-01-02: Mirror بيرفض أي معامل اختياري على [Command] —
        // «CmdAdd cannot have optional parameters». الافتراضي اتشال من التوقيع
        // والقيمة بقت تتبعت من كل مستدعي (٩٩ = نفس الافتراضي القديم بالحرف).
        public void CmdAdd(string itemId, int amount, int stackLimit)
        {
            ServerAdd(itemId, amount, stackLimit);
        }

        // ── المزامنة ──────────────────────────────────────────────────
        [Server]
        private string Pack()
        {
            if (_core == null) return "";

            var sb = new StringBuilder();
            var all = _core.DrainAll();          // بيفرّغ — فبيرجّعها تاني
            for (int i = 0; i < all.Count; i++)
            {
                if (string.IsNullOrEmpty(all[i].ItemId) || all[i].Amount <= 0) continue;
                if (sb.Length > 0) sb.Append('|');
                sb.Append(all[i].ItemId).Append(':').Append(all[i].Amount);
                _core.Add(all[i].ItemId, all[i].Amount, 99);
            }
            return sb.ToString();
        }

        void OnPackedChanged(string oldValue, string newValue)
        {
            Unpack(newValue);
            Debug.Log($"PINV_SYNC netId={netId} packed_len={newValue?.Length ?? 0}");
        }

        private void Unpack(string packed)
        {
            if (_core == null) _core = new InventoryCore(_capacity);
            _core.DrainAll();

            if (string.IsNullOrEmpty(packed)) return;

            var entries = packed.Split('|');
            for (int i = 0; i < entries.Length; i++)
            {
                var parts = entries[i].Split(':');
                if (parts.Length != 2) continue;
                if (!int.TryParse(parts[1], out int amount) || amount <= 0) continue;
                _core.Add(parts[0], amount, 99);
            }
        }
    }
}
