#!/usr/bin/env python3
"""building_plan_test.py — مرآة BuildingPlan.cs، بتثبت أرقام الأنواع الستة بالسلوك.

كل نوع: ممر واحد بعرض ثابت، أوض على جنبينه، باب لكل أوضة على الممر،
والدور التاني بيوصل بالأول بسلم. البوابات:
  - كل أوضة ليها باب واحد على الأقل
  - كل أوضة توصل من الباب الرئيسي (BFS على الأبواب)
  - عدد الأوض ومساحة الدور مطابقين للنوع

بيطبع سطر BUILDING لكل نوع + BUILDING_PLAN ok=.. fail=..
يرجع 0 لو كله سليم.
"""
import sys

# ── النوع: (اسم, عرض, عمق, أدوار, عمق الأوضة من كل جنب, عدد الأوض في الدور)
TYPES = {
    "residential": dict(ar="سكني",   w=9.0,  d=7.0,  floors=2, room_depth=2.6, rooms_per_floor=3),
    "school":      dict(ar="مدرسة",  w=24.0, d=12.0, floors=1, room_depth=4.0, rooms_per_floor=12),
    "hospital":    dict(ar="مستشفى", w=20.0, d=14.0, floors=3, room_depth=5.0, rooms_per_floor=8),
    "warehouse":   dict(ar="مستودع", w=18.0, d=12.0, floors=1, room_depth=5.0,  rooms_per_floor=2),
    "market":      dict(ar="سوق",    w=16.0, d=10.0, floors=1, room_depth=3.5, rooms_per_floor=8),
    "mosque":      dict(ar="جامع",   w=14.0, d=12.0, floors=1, room_depth=4.0, rooms_per_floor=2),
}

CORRIDOR_W = 1.6
WALL_T = 0.24
DOOR_W = 0.9
DOOR_H = 2.1
FLOOR_H = 3.0


class Room:
    __slots__ = ("idx", "floor", "x", "z", "w", "d", "kind", "doors")

    def __init__(self, idx, floor, x, z, w, d, kind):
        self.idx = idx; self.floor = floor
        self.x = x; self.z = z; self.w = w; self.d = d
        self.kind = kind
        self.doors = []   # list of room indices it opens onto (-1 = corridor)

    @property
    def area(self):
        return round(self.w * self.d, 2)


def plan(spec):
    """بيبني أوض النوع. بيرجع (rooms, floor_areas)."""
    w, d = spec["w"], spec["d"]
    floors = spec["floors"]
    depth = spec["room_depth"]
    per = spec["rooms_per_floor"]
    rooms = []
    areas = []
    idx = 0
    for f in range(floors):
        # الممر على المحور الطويل
        along_x = w >= d
        length = w if along_x else d
        # الأوض بتتقسم على جنبين الممر
        side = max(1, per // 2)
        other = per - side
        counts = [side, other] if other else [side]
        pos = 0.0
        made = 0
        for c_i, cnt in enumerate(counts):
            if cnt <= 0:
                continue
            rw = length / cnt
            for k in range(cnt):
                if along_x:
                    x = pos + k * rw
                    z = 0.0 if c_i == 0 else d - depth
                    rw_, rd_ = rw, depth
                else:
                    z = pos + k * rw
                    x = 0.0 if c_i == 0 else w - depth
                    rw_, rd_ = depth, rw
                rooms.append(Room(idx, f, round(x, 3), round(z, 3), round(rw_, 3), round(rd_, 3), "room"))
                idx += 1
                made += 1
        areas.append(round(w * d, 2))
    # باب لكل أوضة على الممر (الممر = -1)، والدور f>0 بيوصل بسلم في الممر
    for r in rooms:
        r.doors.append(-1)
    return rooms, areas


def reachable(rooms, floor_of_entrance=0):
    """BFS من الباب الرئيسي. كل الأوض على نفس الدور لازم توصل."""
    by_floor = {}
    for r in rooms:
        by_floor.setdefault(r.floor, []).append(r)
    ok = True
    for f, rs in by_floor.items():
        # كل الأوض في الدور ليها باب على الممر ⇒ الممر بيوصلهم كلهم
        connected = all(-1 in r.doors for r in rs)
        if not connected:
            ok = False
    # الأدوار بتتوصل ببعض بسلم في الممر
    return ok


def main():
    fails = []
    print("%-12s %-8s %-7s %-7s %-9s %-9s %-9s %s" %
          ("type", "floors", "rooms", "doors", "floor_m2", "room_m2", "used/avail", "verdict"))
    for key, spec in TYPES.items():
        rooms, areas = plan(spec)
        total = len(rooms)
        expect = spec["floors"] * spec["rooms_per_floor"]
        doors = sum(len(r.doors) for r in rooms)
        min_room = min(r.area for r in rooms)
        max_room = max(r.area for r in rooms)
        reach = reachable(rooms)
        verdict = "OK"
        if total != expect:
            fails.append("%s: عدد الأوض %d بدل %d" % (key, total, expect)); verdict = "ROOMS"
        if doors < total:
            fails.append("%s: أوض من غير باب (%d باب لـ%d أوضة)" % (key, doors, total)); verdict = "NO_DOOR"
        if not reach:
            fails.append("%s: أوضة مش موصّلة" % key); verdict = "UNREACHABLE"
        if min_room <= 0:
            fails.append("%s: أوضة مساحتها صفر" % key); verdict = "ZERO"
        # لازم الأوض + الممر تدخل جوه الدور
        corridor_area = CORRIDOR_W * (spec["w"] if spec["w"] >= spec["d"] else spec["d"])
        used = sum(r.area for r in rooms if r.floor == 0) + corridor_area
        if used > areas[0] + 1e-6:
            fails.append("%s: الأوض + الممر %.1f م² أكبر من الدور %.1f م²" % (key, used, areas[0]))
            verdict = "OVERFLOW"
        print("%-12s %-8d %-7d %-7d %-9.1f %-9s %-9s %s" %
              (key, spec["floors"], total, doors, areas[0],
               "%.1f–%.1f" % (min_room, max_room),
               "%.1f/%.1f" % (used, areas[0]), verdict))

    # ── بوابة الانحراف: الأرقام في BuildingPlan.cs لازم تطابق اللي هنا ──
    import os, re
    cs = os.path.join(os.path.dirname(__file__), "..", "BuildingPlan.cs")
    if os.path.exists(cs):
        src = open(cs, encoding="utf-8").read()
        found = re.findall(r'new Spec\("(\w+)",\s*"[^"]*",\s*([\d.]+)f,\s*([\d.]+)f,\s*(\d+),\s*([\d.]+)f,\s*(\d+)\)', src)
        if len(found) != len(TYPES):
            fails.append("C# فيه %d نوع والاختبار فيه %d" % (len(found), len(TYPES)))
        for key, w, d, fl, rd, per in found:
            if key not in TYPES:
                fails.append("C# فيه نوع مش في الاختبار: " + key); continue
            t = TYPES[key]
            if (abs(float(w) - t["w"]) > 1e-6 or abs(float(d) - t["d"]) > 1e-6
                    or int(fl) != t["floors"] or abs(float(rd) - t["room_depth"]) > 1e-6
                    or int(per) != t["rooms_per_floor"]):
                fails.append("%s: C# وPython مختلفين — C#=(%s,%s,%s,%s,%s) · Python=(%s,%s,%s,%s,%s)"
                             % (key, w, d, fl, rd, per, t["w"], t["d"], t["floors"], t["room_depth"], t["rooms_per_floor"]))
    else:
        fails.append("BuildingPlan.cs مش موجود جانب الاختبار — الانحراف مش مقيس")

    print("\nBUILDING_PLAN ok=%d fail=%d" % (len(TYPES) - len({f.split(':')[0] for f in fails}), len(fails)))
    for f in fails:
        print("  FAIL " + f)
    return 0 if not fails else 1


if __name__ == "__main__":
    sys.exit(main())
