using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Inventory
{
    /// <summary>
    /// Pure inventory + equipment logic (no UnityEngine, no netcode). Sits on top of the vendored
    /// reshyl/inventory types (Item, ItemSlot, Equipment, EquipmentSlot) and adds the rules a
    /// battle royale needs: stack limits, capacity, equip/unequip with a safe swap, and drop-on-death.
    /// </summary>
    public sealed class InventoryCore
    {
        public struct Slot
        {
            public string ItemId;
            public int Amount;
        }

        readonly Slot[] _slots;
        readonly Dictionary<string, string> _equipped = new Dictionary<string, string>(); // slotId -> itemId

        public InventoryCore(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _slots = new Slot[capacity];
        }

        public int Capacity => _slots.Length;
        // 2027-01-02: قراءة بس — الواجهة محتاجة تشوف المحتوى من غير ما تفرّغه
        public IReadOnlyList<Slot> Slots => _slots;
        public IReadOnlyDictionary<string, string> Equipped => _equipped;

        public event Action OnChanged;

        public int FreeSlotCount()
        {
            int n = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (string.IsNullOrEmpty(_slots[i].ItemId)) n++;
            return n;
        }

        public int CountOf(string itemId)
        {
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].ItemId == itemId) total += _slots[i].Amount;
            return total;
        }

        /// <summary>Add items, filling existing stacks first. Returns how many did not fit.</summary>
        public int Add(string itemId, int amount, int stackLimit)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return amount;
            if (stackLimit <= 0) stackLimit = 1;

            int left = amount;

            for (int i = 0; i < _slots.Length && left > 0; i++)
            {
                if (_slots[i].ItemId != itemId) continue;
                int room = stackLimit - _slots[i].Amount;
                if (room <= 0) continue;
                int move = Math.Min(room, left);
                _slots[i].Amount += move;
                left -= move;
            }

            for (int i = 0; i < _slots.Length && left > 0; i++)
            {
                if (!string.IsNullOrEmpty(_slots[i].ItemId)) continue;
                int move = Math.Min(stackLimit, left);
                _slots[i] = new Slot { ItemId = itemId, Amount = move };
                left -= move;
            }

            if (left != amount) OnChanged?.Invoke();
            return left;
        }

        /// <summary>Remove up to amount. Returns how many were actually removed.</summary>
        public int Remove(string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return 0;
            int removed = 0;

            for (int i = _slots.Length - 1; i >= 0 && removed < amount; i--)
            {
                if (_slots[i].ItemId != itemId) continue;
                int take = Math.Min(_slots[i].Amount, amount - removed);
                _slots[i].Amount -= take;
                removed += take;
                if (_slots[i].Amount <= 0) _slots[i] = default;
            }

            if (removed > 0) OnChanged?.Invoke();
            return removed;
        }

        /// <summary>
        /// Equip an item already in the inventory. Fails (and changes nothing) if the item is not
        /// equippable, does not belong to that equipment slot, is not owned, or the swap has no room.
        /// </summary>
        public bool Equip(string itemId, string equipmentSlotId, bool isEquippable, string itemEquipmentSlot)
        {
            if (!isEquippable) return false;
            if (string.IsNullOrEmpty(equipmentSlotId) || equipmentSlotId != itemEquipmentSlot) return false;
            if (CountOf(itemId) <= 0) return false;

            bool replacing = _equipped.TryGetValue(equipmentSlotId, out string previous);

            if (replacing)
            {
                // make room for the item coming off first, so a full bag cannot eat it
                if (FreeSlotCount() == 0) return false;
                Remove(itemId, 1);
                if (Add(previous, 1, 1) != 0) { Add(itemId, 1, 1); return false; } // roll back
            }
            else
            {
                Remove(itemId, 1);
            }

            _equipped[equipmentSlotId] = itemId;
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>Take an item off. Fails if the bag has no room for it.</summary>
        public bool Unequip(string equipmentSlotId)
        {
            if (!_equipped.TryGetValue(equipmentSlotId, out string itemId)) return false;
            if (Add(itemId, 1, 1) != 0) return false;
            _equipped.Remove(equipmentSlotId);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>Everything the player was carrying, for a death drop.</summary>
        public List<Slot> DrainAll()
        {
            var dropped = new List<Slot>();
            for (int i = 0; i < _slots.Length; i++)
            {
                if (string.IsNullOrEmpty(_slots[i].ItemId)) continue;
                dropped.Add(_slots[i]);
                _slots[i] = default;
            }
            foreach (var kv in _equipped)
                dropped.Add(new Slot { ItemId = kv.Value, Amount = 1 });
            _equipped.Clear();
            OnChanged?.Invoke();
            return dropped;
        }
    }
}
