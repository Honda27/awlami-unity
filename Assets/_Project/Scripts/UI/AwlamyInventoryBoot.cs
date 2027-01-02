// AwlamyInventoryBoot.cs — بيعمل InventoryCore ويربطه بالواجهة.
// من غير الملف ده الكلاس موجود ومحدش بيعمل منه instance، فالحقيبة فاضية دايماً.
//
// سطور التحقق: INVENTORY_CORE_OK capacity=… bound=1 · INVENTORY_ADD id=… amount=…

using Awlamy.BattleRoyale.Inventory;
using UnityEngine;

namespace Awlamy.UI
{
    public static class AwlamyInventoryBoot
    {
        public static InventoryCore Core { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Core != null) return;

            Core = new InventoryCore(InventoryUI.Capacity);

            InventoryUI ui = null;
            try { ui = Object.FindObjectOfType<InventoryUI>(); } catch { }
            if (ui != null) ui.Bind(Core, KnownItems());

            // الموت بيسقّط اللي في الجيب — من غيرها الغرض بيختفي مع اللاعب
            // 2027-01-02: اتشال — EventBus.OnPlayerDied بقى [ClientRpc] بينطلق على كل جهاز.
            // لو سايبه، كل جهاز بيفرّغ الحقيبة والصندوق يتولد فاضي. التفريغ بقى مسؤولية DeathBoxSpawner على السيرفر.

            Debug.Log("INVENTORY_CORE_OK capacity=" + Core.Capacity + " bound=" + (ui != null ? 1 : 0));
        }

        static void OnDied()
        {
            if (Core == null) return;
            var dropped = Core.DrainAll();
            Debug.Log("INVENTORY_DRAIN dropped=" + (dropped == null ? 0 : dropped.Count));
        }

        static string[] KnownItems()
        {
            return new[]
            {
                "awlamy.weapon.rifle", "awlamy.armor.vest", "awlamy.coins.100", "awlamy.boost.speed"
            };
        }

        /// <summary>إضافة غرض للحقيبة. بترجّع الكمية اللي اتحطت فعلاً.</summary>
        public static int Add(string itemId, int amount = 1, int stackLimit = 99)
        {
            if (Core == null) { Debug.Log("INVENTORY_ADD_NOCORE id=" + itemId); return 0; }
            int added = Core.Add(itemId, amount, stackLimit);
            Debug.Log("INVENTORY_ADD id=" + itemId + " amount=" + added);
            return added;
        }
    }
}
