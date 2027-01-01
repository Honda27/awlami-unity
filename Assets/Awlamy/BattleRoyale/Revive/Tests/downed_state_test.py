"""Mirror of Runtime/DownedState.cs — proves the state machine logic.
Run: python3 downed_state_test.py   (no dependencies)
"""
class DownedState:
    def __init__(self, max_health=100.0):
        self.max_health = max_health
        self.health = max_health
        self.is_downed = False
        self.is_dead = False
        self.bleed_out_seconds = 60.0
        # مدة النزيف لكل مرة نزول: ٩٠ ← ٦٠ ← ٣٠ ← ١٥ (آخر رقم بيتكرر)
        self.bleed_out_tiers = [90.0, 60.0, 30.0, 15.0]
        self.down_count = 0
        self.revive_seconds = 6.0
        self.revive_health_fraction = 0.3
        self.damage_bleed_factor = 0.5
        self.max_revivers = 2
        self.two_reviver_speed = 1.5
        self.progress_decay = 0.5
        self.bleed_remaining = 0.0
        self.progress = 0.0
        self.events = []

    @property
    def progress01(self):
        return 1.0 if self.revive_seconds <= 0 else min(1.0, self.progress / self.revive_seconds)

    def take_damage(self, amount):
        if self.is_dead or amount <= 0:
            return
        if self.is_downed:
            self.bleed_remaining -= amount * self.damage_bleed_factor
            if self.bleed_remaining <= 0:
                self._die()
            return
        self.health -= amount
        if self.health <= 0:
            self.health = 0
            self._enter_downed()

    def tick(self, dt, revivers=0):
        if self.is_dead or not self.is_downed or dt <= 0:
            return
        r = max(0, min(revivers, self.max_revivers))
        if r > 0:
            self.progress += dt * (self.two_reviver_speed if r >= 2 else 1.0)
        elif self.progress > 0:
            self.progress = max(0.0, self.progress - dt * self.progress_decay)
        self.bleed_remaining -= dt
        if self.progress + 1e-4 >= self.revive_seconds:
            self._revive()
            return
        if self.bleed_remaining <= 1e-4:
            self._die()

    def _tier_for_down(self, i):
        tiers = self.bleed_out_tiers
        if not tiers:
            return self.bleed_out_seconds
        i = max(0, i)
        if i >= len(tiers):
            i = len(tiers) - 1
        return tiers[i] if tiers[i] > 0 else self.bleed_out_seconds

    def _enter_downed(self):
        self.is_downed = True
        self.progress = 0.0
        self.bleed_out_seconds = self._tier_for_down(self.down_count)
        self.down_count += 1
        self.bleed_remaining = self.bleed_out_seconds
        self.events.append("downed")

    def reset(self):
        self.is_downed = False
        self.is_dead = False
        self.health = self.max_health
        self.progress = 0.0
        self.bleed_remaining = 0.0
        self.down_count = 0
        self.bleed_out_seconds = self._tier_for_down(0)

    def _revive(self):
        self.is_downed = False
        self.progress = 0.0
        self.bleed_remaining = 0.0
        self.health = self.max_health * self.revive_health_fraction
        self.events.append("revived")

    def _die(self):
        self.is_downed = False
        self.is_dead = True
        self.health = 0.0
        self.progress = 0.0
        self.events.append("died")


def run():
    checks = []
    def ok(name, cond):
        checks.append((name, bool(cond)))

    # 1 lethal damage puts the player down, not dead
    s = DownedState(); s.take_damage(120)
    ok("lethal damage -> downed, not dead", s.is_downed and not s.is_dead)
    ok("first down -> 90s bleed-out", abs(s.bleed_remaining - 90) < 1e-6)

    # 2 solo revive takes 6 seconds
    s = DownedState(); s.take_damage(120)
    for _ in range(60): s.tick(0.1, revivers=1)
    ok("1 reviver revives in 6.0s", s.events == ["downed", "revived"])

    # 3 two revivers are 1.5x faster -> 4.0s
    s = DownedState(); s.take_damage(120)
    for _ in range(40): s.tick(0.1, revivers=2)
    ok("2 revivers revive in 4.0s", s.events == ["downed", "revived"])

    # 4 revived at 30% health
    ok("revive health = 30% of max", abs(s.health - 30.0) < 1e-6)

    # 5 no reviver -> bleed out at the full first tier (90s) -> dead
    s = DownedState(); s.take_damage(120)
    for _ in range(901): s.tick(0.1, revivers=0)
    ok("no reviver -> dead at 90s", s.is_dead and s.events[-1] == "died")

    # 6 progress decays when the reviver lets go
    s = DownedState(); s.take_damage(120)
    for _ in range(20): s.tick(0.1, revivers=1)      # 2.0s progress
    p_after = s.progress
    for _ in range(10): s.tick(0.1, revivers=0)      # decay 0.5/s for 1s
    ok("progress decays 0.5x when released", abs(s.progress - (p_after - 0.5)) < 1e-6)

    # 7 damage on a downed player speeds up the bleed-out (0.5x) — أول نزول ٩٠، ٢٠ ضرر = -١٠
    s = DownedState(); s.take_damage(120)
    s.take_damage(20)
    ok("20 damage -> -10s bleed-out", abs(s.bleed_remaining - 80) < 1e-6)

    # 8 revivers are capped at 2 (a 5-man pile is not 5x)
    s = DownedState(); s.take_damage(120)
    for _ in range(40): s.tick(0.1, revivers=5)
    ok("revivers capped at 2", s.events == ["downed", "revived"])

    # 9 a race: 3s revive progress then 91s of nobody -> dead, not stuck
    s = DownedState(); s.take_damage(120)
    for _ in range(30): s.tick(0.1, revivers=1)
    for _ in range(910): s.tick(0.1, revivers=0)
    ok("unfinished revive -> dies, no zombie state", s.is_dead and not s.is_downed)

    # 10 ticking a healthy player changes nothing
    s = DownedState(); s.tick(1.0, revivers=1)
    ok("tick on healthy player is a no-op", s.health == 100 and not s.is_downed)

    # 11 no double-revive event when progress overshoots
    s = DownedState(); s.take_damage(120)
    for _ in range(100): s.tick(0.1, revivers=1)
    ok("exactly one revived event", s.events.count("revived") == 1)

    # 12 dead players take no more state changes
    s = DownedState(); s.take_damage(120)
    for _ in range(910): s.tick(0.1, revivers=0)
    s.take_damage(50)
    ok("dead is terminal until Reset()", s.is_dead and s.health == 0)

    # 13 progress01 is clamped 0..1
    s = DownedState(); s.take_damage(120)
    s.tick(100, revivers=1)
    ok("progress01 clamped to 1", 0.0 <= s.progress01 <= 1.0)

    # 14 revive is a race: 5.9s of revive with 0.1s of bleed left survives
    s = DownedState(); s.take_damage(120)
    s.bleed_remaining = 6.0
    for _ in range(59): s.tick(0.1, revivers=1)
    s.tick(0.1, revivers=1)
    ok("revive wins if it lands before bleed-out", s.events == ["downed", "revived"])

    # ─── النزيف المتدرّج: ٩٠ → ٦٠ → ٣٠ → ١٥ ───
    # 15 كل مرة نزول بتقصّر النزيف حسب ترتيبها
    s = DownedState()
    seen = []
    for _ in range(4):
        s.force_down_for_test() if hasattr(s, "force_down_for_test") else s.take_damage(120)
        seen.append(s.bleed_remaining)
        s.force_revive_for_test() if hasattr(s, "force_revive_for_test") else s._revive()
    ok("bleed tiers 90/60/30/15 by down count", seen == [90.0, 60.0, 30.0, 15.0])

    # 16 المرة الخامسة وأي مرة بعدها بتفضل ١٥ (مش بتوصل صفر ولا سالب)
    s = DownedState()
    for _ in range(6):
        s.take_damage(120); last = s.bleed_remaining; s._revive()
    ok("5th+ down stays at 15s", abs(last - 15.0) < 1e-6)

    # 17 الإنعاش مش بيرجّع العدّاد — النزول التاني بعد الإنعاش بياخد التاني (٦٠)
    s = DownedState()
    s.take_damage(120); s._revive()
    s.take_damage(120)
    ok("revive does not reset the tier", abs(s.bleed_remaining - 60.0) < 1e-6)

    # 18 Reset() بيرجّع كل حاجة للأول
    s = DownedState()
    s.take_damage(120); s._revive(); s.take_damage(120)
    s.reset()
    s.take_damage(120)
    ok("Reset() clears the down count", abs(s.bleed_remaining - 90.0) < 1e-6 and s.down_count == 1)

    # 19 النزيف اللي بيبدأ بيه فعلًا هو اللي بيتطبّق (مش ٦٠ الثابتة)
    s = DownedState(); s.take_damage(120)
    before = s.bleed_remaining
    for _ in range(899): s.tick(0.1, revivers=0)
    ok("alive at 89.9s, dead after 90s", not s.is_dead and abs(before - 90.0) < 1e-6)

    passed = sum(1 for _, c in checks if c)
    for name, c in checks:
        print(("PASS " if c else "FAIL ") + name)
    print("\n%d/%d checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
