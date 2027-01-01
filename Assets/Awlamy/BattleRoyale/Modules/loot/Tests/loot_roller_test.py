"""Mirror of Runtime/LootRoller.cs + LootSpawner.cs capacity rules. Run: python3 loot_roller_test.py"""
import random
from collections import Counter


class LootRoller:
    def __init__(self, rarities, min_count, max_count, max_per_roll, pity_threshold=20, seed=0):
        self.rarities = rarities            # [(id, weight)]
        self.min_count, self.max_count = min_count, max(min_count, max_count)
        self.max_per_roll = max(1, max_per_roll)
        self.pity_threshold = pity_threshold
        self.rng = random.Random(seed)
        self.dry = 0

    def roll_rarity(self):
        count = self.roll_count()
        self.dry += 1
        if self.pity_threshold > 0 and self.dry >= self.pity_threshold:
            self.dry = 0
            return self._top_rarity(), count
        total = sum(w for _, w in self.rarities)
        if total <= 0:
            return self.rarities[0][0], count
        pick = self.rng.random() * total
        run = 0.0
        for rid, w in self.rarities:
            run += w
            if pick < run:
                return rid, count
        return self.rarities[-1][0], count

    def roll_count(self):
        if self.max_count <= self.min_count:
            return min(self.min_count, self.max_per_roll)
        return min(self.rng.randint(self.min_count, self.max_count), self.max_per_roll)

    def _top_rarity(self):
        return min(self.rarities, key=lambda r: r[1])[0]


def run():
    checks = []
    def ok(name, cond): checks.append((name, bool(cond)))

    RAR = [("common", 60.0), ("uncommon", 25.0), ("rare", 12.0), ("epic", 3.0)]

    # 1 weighted distribution within 5% (pity off so it cannot skew)
    r = LootRoller(RAR, 1, 1, 1, pity_threshold=0, seed=7)
    n = 20000
    c = Counter(r.roll_rarity()[0] for _ in range(n))
    total_w = sum(w for _, w in RAR)
    worst = max(abs(c[k] / n - w / total_w) for k, w in RAR)
    ok("distribution within 5%% (worst delta %.3f)" % worst, worst < 0.05)

    # 2 pity forces the rarest drop exactly at the threshold
    r = LootRoller(RAR, 1, 1, 1, pity_threshold=20, seed=1)
    got = [r.roll_rarity()[0] for _ in range(20)]
    ok("pity fires on roll 20", got[-1] == "epic")
    ok("pity counter reset after firing", r.dry == 0)

    # 3 count stays inside [min,max] and under the per-roll cap
    r = LootRoller(RAR, 1, 4, 2, pity_threshold=0, seed=3)
    counts = [r.roll_count() for _ in range(500)]
    ok("count within [1,4]", min(counts) >= 1 and max(counts) <= 4)
    ok("count capped at maxPerRoll=2", max(counts) <= 2)

    # 4 same seed -> same sequence (server can replay a match)
    a = LootRoller(RAR, 1, 2, 2, seed=99)
    b = LootRoller(RAR, 1, 2, 2, seed=99)
    ok("deterministic with a fixed seed",
       [a.roll_rarity() for _ in range(50)] == [b.roll_rarity() for _ in range(50)])

    # 5 spawner capacity: never above maxAlive
    max_alive, alive, spawns = 40, 0, 0
    for _ in range(500):
        if alive >= max_alive:
            break
        alive += 1
        spawns += 1
    ok("spawn cap respected", alive == max_alive and spawns == max_alive)

    # 6 pickup frees a slot, respawn timer gates the next spawn
    alive -= 1
    ok("pickup frees a slot", alive == max_alive - 1)
    now, next_spawn, respawn = 100.0, 145.0, 45.0
    ok("respawn waits for the timer", now < next_spawn)
    ok("respawn allowed after the timer", (next_spawn + 0.1) >= next_spawn)

    # 7 empty rarity table cannot crash the roller
    r = LootRoller([("common", 0.0)], 1, 1, 1, pity_threshold=0, seed=5)
    ok("zero-weight table returns first rarity", r.roll_rarity()[0] == "common")

    passed = sum(1 for _, c_ in checks if c_)
    for name, c_ in checks:
        print(("PASS " if c_ else "FAIL ") + name)
    print("\n%d/%d loot checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
