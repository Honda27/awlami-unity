"""Mirror of Runtime/InventoryCore.cs. Run: python3 inventory_core_test.py"""


class InventoryCore:
    def __init__(self, capacity):
        self.slots = [None] * capacity          # None or {"item": id, "amount": n}
        self.equipped = {}                      # slotId -> itemId

    def free_slots(self):
        return sum(1 for s in self.slots if s is None)

    def count_of(self, item_id):
        return sum(s["amount"] for s in self.slots if s and s["item"] == item_id)

    def add(self, item_id, amount, stack_limit):
        if not item_id or amount <= 0:
            return amount
        stack_limit = max(1, stack_limit)
        left = amount
        for s in self.slots:                     # top up existing stacks
            if left <= 0:
                break
            if s and s["item"] == item_id and s["amount"] < stack_limit:
                move = min(stack_limit - s["amount"], left)
                s["amount"] += move
                left -= move
        for i, s in enumerate(self.slots):       # then fill empty slots
            if left <= 0:
                break
            if s is None:
                move = min(stack_limit, left)
                self.slots[i] = {"item": item_id, "amount": move}
                left -= move
        return left

    def remove(self, item_id, amount):
        removed = 0
        for i in range(len(self.slots) - 1, -1, -1):
            if removed >= amount:
                break
            s = self.slots[i]
            if s and s["item"] == item_id:
                take = min(s["amount"], amount - removed)
                s["amount"] -= take
                removed += take
                if s["amount"] <= 0:
                    self.slots[i] = None
        return removed

    def equip(self, item_id, equipment_slot_id, is_equippable, item_equipment_slot):
        if not is_equippable:
            return False
        if not equipment_slot_id or equipment_slot_id != item_equipment_slot:
            return False
        if self.count_of(item_id) <= 0:
            return False
        previous = self.equipped.get(equipment_slot_id)
        if previous is not None:
            if self.free_slots() == 0:
                return False
            self.remove(item_id, 1)
            if self.add(previous, 1, 1) != 0:
                self.add(item_id, 1, 1)
                return False
        else:
            self.remove(item_id, 1)
        self.equipped[equipment_slot_id] = item_id
        return True

    def unequip(self, equipment_slot_id):
        item_id = self.equipped.get(equipment_slot_id)
        if item_id is None:
            return False
        if self.add(item_id, 1, 1) != 0:
            return False
        del self.equipped[equipment_slot_id]
        return True

    def drain_all(self):
        out = [s for s in self.slots if s]
        out += [{"item": v, "amount": 1} for v in self.equipped.values()]
        self.slots = [None] * len(self.slots)
        self.equipped.clear()
        return out


def run():
    checks = []
    def ok(name, cond): checks.append((name, bool(cond)))

    # 1 stacking
    inv = InventoryCore(4)
    left = inv.add("ammo", 50, 30)
    ok("50 rounds with stack 30 -> no leftover", left == 0)
    ok("uses two slots (30+20)", sorted(s["amount"] for s in inv.slots if s) == [20, 30])

    # 2 capacity overflow returns leftover
    inv = InventoryCore(2)
    left = inv.add("medkit", 5, 1)
    ok("capacity 2 takes 2 medkits, returns 3", left == 3)

    # 3 equip happy path
    inv = InventoryCore(3)
    inv.add("helmet", 1, 1)
    ok("equip helmet into head slot", inv.equip("helmet", "head", True, "head"))
    ok("helmet left the bag", inv.count_of("helmet") == 0)
    ok("helmet is on the body", inv.equipped.get("head") == "helmet")

    # 4 non-equippable rejected
    inv2 = InventoryCore(2); inv2.add("bandage", 3, 5)
    ok("non-equippable item rejected", not inv2.equip("bandage", "head", False, "head"))

    # 5 wrong slot rejected
    inv3 = InventoryCore(2); inv3.add("helmet", 1, 1)
    ok("helmet rejected in the chest slot", not inv3.equip("helmet", "chest", True, "head"))

    # 6 swap returns the old item to the bag
    inv4 = InventoryCore(3); inv4.add("helmet1", 1, 1); inv4.add("helmet2", 1, 1)
    inv4.equip("helmet1", "head", True, "head")
    ok("swap equips helmet2", inv4.equip("helmet2", "head", True, "head"))
    ok("helmet1 came back to the bag", inv4.count_of("helmet1") == 1)

    # 7 swap with a full bag is refused and nothing is lost
    inv5 = InventoryCore(1); inv5.add("helmet1", 1, 1)
    inv5.equip("helmet1", "head", True, "head")
    inv5.add("helmet2", 1, 1)          # bag now has exactly 1 free slot used by helmet2
    before = inv5.count_of("helmet1"), inv5.count_of("helmet2")
    ok("swap refused when the bag is full", not inv5.equip("helmet2", "head", True, "head"))
    ok("nothing lost on a refused swap",
       (inv5.count_of("helmet1"), inv5.count_of("helmet2")) == before)

    # 8 unequip with room
    inv6 = InventoryCore(2); inv6.add("armor", 1, 1); inv6.equip("armor", "chest", True, "chest")
    ok("unequip returns the item", inv6.unequip("chest") and inv6.count_of("armor") == 1)

    # 9 unequip with a full bag refused
    inv7 = InventoryCore(1); inv7.add("armor", 1, 1); inv7.equip("armor", "chest", True, "chest")
    inv7.add("medkit", 1, 1)
    ok("unequip refused when the bag is full", not inv7.unequip("chest"))

    # 10 remove partial
    inv8 = InventoryCore(2); inv8.add("ammo", 40, 30)
    ok("remove 50 of 40 removes 40", inv8.remove("ammo", 50) == 40 and inv8.count_of("ammo") == 0)

    # 11 death drop drains bag + equipment
    inv9 = InventoryCore(2); inv9.add("helmet", 1, 1); inv9.equip("helmet", "head", True, "head")
    inv9.add("medkit", 2, 5)
    dropped = inv9.drain_all()
    ok("death drop returns everything", sum(d["amount"] for d in dropped) == 3)
    ok("bag is empty after the drop", inv9.free_slots() == 2 and not inv9.equipped)

    passed = sum(1 for _, c_ in checks if c_)
    for name, c_ in checks:
        print(("PASS " if c_ else "FAIL ") + name)
    print("\n%d/%d inventory checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
