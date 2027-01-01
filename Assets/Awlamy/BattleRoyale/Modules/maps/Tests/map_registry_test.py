"""Mirror of Runtime/MapRegistry.cs. Run: python3 map_registry_test.py"""
import random
from collections import Counter


class MapRegistry:
    def __init__(self, seed=0):
        self.maps = []
        self.rng = random.Random(seed)
        self.last = None

    def try_add(self, m):
        if not m or not m.get("id") or not m.get("scene"):
            return "NoScene"
        if m.get("weight", 1.0) <= 0:
            return "BadWeight"
        if m.get("spawns", 0) <= 0 or m["spawns"] < m.get("max_players", 0):
            return "TooFewSpawns"
        if any(x["id"] == m["id"] for x in self.maps):
            return "DuplicateId"
        self.maps.append(m)
        return "None"

    def can_host(self, players):
        return any(m["max_players"] >= players and m["spawns"] >= players for m in self.maps)

    def pick_next(self, players):
        elig = [m for m in self.maps if m["max_players"] >= players and m["spawns"] >= players]
        if not elig:
            return None
        if len(elig) == 1:
            self.last = elig[0]["id"]
            return elig[0]
        pool = [m for m in elig if m["id"] != self.last] or elig
        total = sum(m["weight"] for m in pool)
        pick = self.rng.random() * total
        run = 0.0
        for m in pool:
            run += m["weight"]
            if pick < run:
                self.last = m["id"]
                return m
        self.last = pool[-1]["id"]
        return pool[-1]


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    r = MapRegistry(seed=5)
    ok("rejects a map with no scene", r.try_add({"id": "x", "scene": ""}) == "NoScene")
    ok("rejects a zero weight", r.try_add({"id": "y", "scene": "Y", "weight": 0}) == "BadWeight")
    ok("rejects fewer spawns than players",
       r.try_add({"id": "z", "scene": "Z", "spawns": 20, "max_players": 50}) == "TooFewSpawns")

    arena = {"id": "arena01", "scene": "Arena_01", "spawns": 30, "max_players": 30, "weight": 1.0}
    island = {"id": "island", "scene": "Island", "spawns": 60, "max_players": 40, "weight": 2.0}
    war = {"id": "islandwar", "scene": "GameScene", "spawns": 40, "max_players": 20, "weight": 1.0}
    ok("accepts a valid map", r.try_add(arena) == "None")
    r.try_add(island); r.try_add(war)
    ok("rejects a duplicate id", r.try_add(dict(arena)) == "DuplicateId")
    ok("3 maps registered", len(r.maps) == 3)

    # capacity: what can our current maps actually host?
    ok("catalogue cannot host 100 players", not r.can_host(100))
    ok("catalogue can host 30 players", r.can_host(30))

    # weighted rotation over 4000 picks (matches of 20 players -> all 3 eligible).
    # The no-repeat rule means the long-run frequency is NOT the raw weight: a map that was just
    # played is out of the pool, so the heavy map wins less often than its weight suggests.
    # Compare against the stationary distribution of that chain, computed by iteration.
    weights = {m["id"]: m["weight"] for m in r.maps}
    ids = list(weights)
    pi = {i: 1 / len(ids) for i in ids}
    for _ in range(500):                      # power iteration on P(j|i) = w_j / (W - w_i)
        W = sum(weights.values())
        nxt = {j: 0.0 for j in ids}
        for i in ids:
            for j in ids:
                if i != j:
                    nxt[j] += pi[i] * weights[j] / (W - weights[i])
        pi = nxt
    picks = Counter(r.pick_next(20)["id"] for _ in range(4000))
    worst = max(abs(picks[i] / 4000 - pi[i]) for i in ids)
    ok("rotation matches its stationary distribution within 3%% (worst %.3f)" % worst, worst < 0.03)
    raw = {i: weights[i] / sum(weights.values()) for i in ids}
    ok("heavy map still picked most often", picks.most_common(1)[0][0] == max(raw, key=raw.get))

    # no immediate repeat
    seq = [r.pick_next(20)["id"] for _ in range(200)]
    ok("never the same map twice in a row", all(a != b for a, b in zip(seq, seq[1:])))

    # a 40-player match only has the island
    only = [r.pick_next(40)["id"] for _ in range(10)]
    ok("40 players -> island only", set(only) == {"island"})

    # no map big enough -> no pick, no crash
    ok("no eligible map returns None", r.pick_next(120) is None)

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d map checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
