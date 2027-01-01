"""Mirror of Runtime/SpawnPointPlanner.cs. Run: python3 spawn_planner_test.py"""
import math
import random


def plan(width, depth, count, min_sep, seed=1):
    if count <= 0:
        raise ValueError("count")
    rng = random.Random(seed)
    pts = []
    min_sqr = min_sep * min_sep
    cols = max(1, math.ceil(math.sqrt(count * (width / depth))))
    rows = max(1, math.ceil(count / cols))
    cell_w, cell_d = width / cols, depth / rows
    attempts, max_attempts = 0, count * 200
    while len(pts) < count and attempts < max_attempts:
        attempts += 1
        cell = len(pts) % (cols * rows)
        cx, cy = cell % cols, cell // cols
        x = -width / 2 + cell_w * (cx + 0.5) + (rng.random() - 0.5) * cell_w * 0.6
        z = -depth / 2 + cell_d * (cy + 0.5) + (rng.random() - 0.5) * cell_d * 0.6
        if any((p[0] - x) ** 2 + (p[1] - z) ** 2 < min_sqr for p in pts):
            continue
        pts.append((x, z))
    if len(pts) < count:
        raise RuntimeError("could only place %d/%d" % (len(pts), count))
    return pts


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    # Arena_01 style: 1000 x 1000 m, 100 players, 15 m apart
    pts = plan(1000, 1000, 100, 15)
    ok("plans exactly 100 points", len(pts) == 100)
    ok("all points inside the bounds",
       all(-500 <= x <= 500 and -500 <= z <= 500 for x, z in pts))
    d = min(math.dist(a, b) for i, a in enumerate(pts) for b in pts[i + 1:])
    ok("minimum separation >= 15 m (actual %.2f)" % d, d >= 15)

    # deterministic
    ok("same seed -> same plan", plan(1000, 1000, 100, 15) == pts)

    # island: 2000 x 2000 m, 100 players
    big = plan(2000, 2000, 100, 20)
    ok("2000 m island still gives 100 points", len(big) == 100)
    ok("island spacing >= 20 m",
       min(math.dist(a, b) for i, a in enumerate(big) for b in big[i + 1:]) >= 20)

    # tight map: asking for more spacing than fits must fail loudly, not silently return fewer
    try:
        plan(200, 200, 100, 60)
        ok("impossible spacing raises", False)
    except RuntimeError:
        ok("impossible spacing raises", True)

    # spread check: the plan covers the map, not one corner
    xs = [p[0] for p in pts]; zs = [p[1] for p in pts]
    ok("covers the full width", max(xs) - min(xs) > 900)
    ok("covers the full depth", max(zs) - min(zs) > 900)

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d spawn planner checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
