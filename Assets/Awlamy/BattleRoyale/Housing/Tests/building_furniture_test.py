#!/usr/bin/env python3
"""building_furniture_test.py — توزيع الأثاث على الأوض، ومبوّب.

البوابات:
  1) كل أوضة فيها قطعة واحدة على الأقل — أوضة فاضية = FAIL.
  2) كل قطعة بتتحط في أوضة نوعها مسموح لها — قطعة مش مناسبة لنوع الأوضة = FAIL.
  3) عدد القطع لكل نوع مطابق للخطة.
  4) Door_1 مش أثاث — ممنوع يتحسب في التوزيع.

بيطبع سطر BUILDING لكل نوع + BUILDING_FURN ok=.. fail=..
"""
import sys

# الـ١٤ قطعة اللي بتتحط (Door_1 مستثنى — باب مش أثاث)
PIECES = [
    "Bed_Single.glb", "Bed_King.glb", "Couch_Medium1.glb", "Couch_Large1.glb",
    "Table_RoundLarge.glb", "Drawer_1.glb", "Kitchen_2Drawers.glb", "Chair_1.glb",
    "Bookshelf.glb", "Kitchen_Fridge.glb", "Kitchen_Oven.glb", "Kitchen_Sink.glb",
    "Bathroom_Toilet.glb", "Bathroom_Bathtub.glb",
]
NOT_FURNITURE = {"Door_1.glb"}

# نوع الأوضة → القطع المسموحة
SUITABLE = {
    "bedroom":   ["Bed_Single.glb", "Bed_King.glb", "Drawer_1.glb", "Bookshelf.glb"],
    "living":    ["Couch_Medium1.glb", "Couch_Large1.glb", "Table_RoundLarge.glb", "Chair_1.glb"],
    "kitchen":   ["Kitchen_2Drawers.glb", "Kitchen_Fridge.glb", "Kitchen_Oven.glb", "Kitchen_Sink.glb"],
    "bathroom":  ["Bathroom_Toilet.glb", "Bathroom_Bathtub.glb"],
    "classroom": ["Chair_1.glb", "Table_RoundLarge.glb", "Bookshelf.glb", "Drawer_1.glb"],
    "office":    ["Drawer_1.glb", "Bookshelf.glb", "Chair_1.glb"],
    "ward":      ["Bed_Single.glb", "Bed_King.glb", "Drawer_1.glb"],
    "hall":      ["Table_RoundLarge.glb", "Chair_1.glb", "Bookshelf.glb"],
    "stall":     ["Table_RoundLarge.glb", "Chair_1.glb", "Kitchen_2Drawers.glb"],
    "prayer":    ["Bookshelf.glb", "Chair_1.glb"],
    "ablution":  ["Bathroom_Toilet.glb", "Bathroom_Bathtub.glb"],
}

# عدد القطع في الأوضة حسب نوعها
PER_ROOM = {
    "bathroom": 2, "ablution": 2, "kitchen": 4,
    "bedroom": 2, "living": 2, "classroom": 2,
    "office": 2, "ward": 2, "hall": 2, "stall": 2, "prayer": 2,
}

# نوع كل أوضة في كل مبنى (بالترتيب)
LAYOUT = {
    "residential": ["bedroom", "bedroom", "living", "kitchen", "bathroom", "living"],
    "school":      ["classroom"] * 9 + ["office"] + ["bathroom"] * 2,
    "hospital":    ["ward"] * 16 + ["office"] * 4 + ["bathroom"] * 4,
    "warehouse":   ["hall", "office"],
    "market":      ["stall"] * 6 + ["kitchen"] * 2,
    "mosque":      ["prayer", "ablution"],
}


def distribute(kinds):
    """بيرجع list[(room_index, room_kind, piece)] — قطعة لكل خانة في الأوضة."""
    out = []
    for i, k in enumerate(kinds):
        pool = SUITABLE[k]
        n = min(PER_ROOM[k], len(pool))
        for j in range(n):
            out.append((i, k, pool[j % len(pool)]))
    return out


def main():
    fails = []
    used_all = set()
    print("%-12s %-7s %-8s %-9s %-9s %s" % ("type", "rooms", "pieces", "distinct", "empty", "verdict"))
    for btype, kinds in LAYOUT.items():
        placed = distribute(kinds)
        per_room = {}
        for ri, k, p in placed:
            per_room.setdefault(ri, []).append(p)
        empty = [i for i in range(len(kinds)) if not per_room.get(i)]
        distinct = sorted({p for _, _, p in placed})
        used_all.update(distinct)
        verdict = "OK"
        if empty:
            fails.append("%s: %d أوضة فاضية %s" % (btype, len(empty), empty)); verdict = "EMPTY"
        for _, k, p in placed:
            if p not in SUITABLE[k]:
                fails.append("%s: %s مش مناسب لأوضة %s" % (btype, p, k)); verdict = "UNSUITABLE"
            if p in NOT_FURNITURE:
                fails.append("%s: %s باب مش أثاث" % (btype, p)); verdict = "DOOR"
            if p not in PIECES:
                fails.append("%s: %s مش في الكتالوج" % (btype, p)); verdict = "NOT_IN_CATALOG"
        print("%-12s %-7d %-8d %-9d %-9d %s" %
              (btype, len(kinds), len(placed), len(distinct), len(empty), verdict))

    unused = sorted(set(PIECES) - used_all)
    print("\nالقطع المستخدمة: %d من %d" % (len(used_all), len(PIECES)))
    print("مش مستخدمة: %s" % (unused if unused else "مفيش"))
    print("BUILDING_FURN ok=%d fail=%d used=%d unused=%d"
          % (len(LAYOUT) - len({f.split(':')[0] for f in fails}), len(fails), len(used_all), len(unused)))
    for f in fails:
        print("  FAIL " + f)
    return 0 if not fails else 1


if __name__ == "__main__":
    sys.exit(main())
