"""Mirror of Runtime/VehicleSeats.cs. Run: python3 vehicle_seats_test.py"""


class VehicleSeats:
    def __init__(self, capacity):
        self.occ = [None] * capacity

    @property
    def capacity(self): return len(self.occ)

    @property
    def occupied(self): return sum(1 for o in self.occ if o)

    @property
    def is_empty(self): return self.occupied == 0

    @property
    def is_full(self): return self.occupied == self.capacity

    def seat_of(self, pid):
        return self.occ.index(pid) if pid and pid in self.occ else -1

    def is_driver(self, pid): return bool(pid) and self.occ[0] == pid

    def enter(self, pid):
        if not pid or self.seat_of(pid) >= 0:
            return -1
        for i, o in enumerate(self.occ):
            if o is None:
                self.occ[i] = pid
                return i
        return -1

    def try_exit(self, pid, speed_kph, max_exit_speed_kph):
        s = self.seat_of(pid)
        if s < 0 or speed_kph > max_exit_speed_kph:
            return False
        self.occ[s] = None
        return True

    def remove(self, pid):
        s = self.seat_of(pid)
        if s < 0:
            return False
        self.occ[s] = None
        return True


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    v = VehicleSeats(4)
    ok("first player takes the driver seat", v.enter("p1") == 0)
    ok("p1 is the driver", v.is_driver("p1"))
    ok("second player takes seat 1", v.enter("p2") == 1)
    ok("double entry refused", v.enter("p1") == -1)

    ok("full vehicle refuses a fifth player",
       all(v.enter(f"p{i}") >= 0 for i in (3, 4)) and v.enter("p5") == -1)
    ok("vehicle reports full", v.is_full)

    ok("exit at 10 kph allowed", v.try_exit("p2", 10, 15))
    ok("exit at 40 kph refused", not v.try_exit("p3", 40, 15))
    ok("p3 is still inside", v.seat_of("p3") == 2)

    ok("dead passenger can be force removed", v.remove("p3") and v.seat_of("p3") == -1)
    ok("non-occupant exit refused", not v.try_exit("ghost", 0, 15))

    # driver leaves: the seat frees up and the next entrant becomes driver
    v.try_exit("p1", 0, 15)
    ok("driver seat is free again", v.seat_of("p1") == -1)
    ok("next entrant becomes the new driver", v.enter("p6") == 0 and v.is_driver("p6"))

    # a passenger is never the driver
    ok("passenger is not the driver", not v.is_driver("p4"))

    # empty vehicle
    v2 = VehicleSeats(1)
    ok("single-seat vehicle starts empty", v2.is_empty)
    v2.enter("solo")
    ok("single-seat vehicle is full with one", v2.is_full)

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d vehicle checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
