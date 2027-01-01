"""Mirror of Runtime/DropPhases.cs. Run: python3 drop_phases_test.py"""


class DropPhases:
    def __init__(self, auto_open_altitude=120.0, max_freefall_seconds=45.0):
        self.auto_open = auto_open_altitude
        self.max_freefall = max_freefall_seconds
        self.phase = "InPlane"
        self.freefall_time = 0.0
        self.fall_distance = 0.0
        self.events = []

    def _set(self, p):
        if self.phase != p:
            self.phase = p
            self.events.append(p)

    def jump(self):
        if self.phase != "InPlane":
            return False
        self._set("Freefall")
        return True

    def tick(self, dt, altitude, fall_speed):
        if self.phase == "Landed" or dt <= 0:
            return
        if self.phase == "Freefall":
            self.freefall_time += dt
            self.fall_distance += max(0.0, fall_speed) * dt
            if altitude <= self.auto_open or self.freefall_time >= self.max_freefall:
                self._set("Parachute")
        elif self.phase == "Parachute":
            self.fall_distance += max(0.0, fall_speed) * dt
            if altitude <= 0.5:
                self._set("Landed")

    def open_early(self):
        if self.phase != "Freefall":
            return False
        self._set("Parachute")
        return True

    def reset(self):
        self.phase, self.freefall_time, self.fall_distance = "InPlane", 0.0, 0.0


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    d = DropPhases()
    ok("starts in the plane", d.phase == "InPlane")
    ok("cannot open the canopy inside the plane", not d.open_early())
    ok("jump moves to freefall", d.jump() and d.phase == "Freefall")
    ok("double jump ignored", not d.jump())

    # freefall from 1000 m, auto-open at 120 m
    alt = 1000.0
    while d.phase == "Freefall" and alt > 0:
        alt -= 20.0
        d.tick(0.5, alt, 40.0)
    ok("canopy opens at the auto-open altitude", d.phase == "Parachute" and alt <= 120.0)
    ok("freefall distance recorded", d.fall_distance > 500.0)

    # descend to the ground
    while d.phase == "Parachute" and alt > 0:
        alt -= 3.0
        d.tick(0.5, alt, 6.0)
    ok("landing ends the phase", d.phase == "Landed")
    ok("no further transitions after landing",
       (d.tick(1.0, 0.0, 0.0), d.phase == "Landed")[1])

    # manual early open
    d2 = DropPhases()
    d2.jump()
    d2.tick(0.1, 800.0, 40.0)
    ok("early open works", d2.open_early() and d2.phase == "Parachute")

    # a player who never touches the key still lands (timeout open)
    d3 = DropPhases(auto_open_altitude=1.0, max_freefall_seconds=3.0)
    d3.jump()
    for _ in range(10):
        d3.tick(0.5, 900.0, 30.0)   # altitude never drops below the auto-open line
    ok("timeout opens the canopy", d3.phase == "Parachute")

    # phase events fire once each, in order
    d4 = DropPhases()
    d4.jump(); d4.tick(1, 100, 40); d4.tick(1, 0.0, 5)
    ok("phases in order", d4.events == ["Freefall", "Parachute", "Landed"])

    # reset for the next match
    d4.reset()
    ok("reset returns to the plane", d4.phase == "InPlane" and d4.freefall_time == 0)

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d drop checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
