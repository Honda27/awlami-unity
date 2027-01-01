"""Mirror of Runtime/VehicleBlueprint.cs. Run: python3 vehicle_blueprint_test.py"""

def validate(has_body=True, wheels=4, mass=1500.0, seats=4):
    if not has_body: return "NoBody"
    if wheels == 0: return "NoWheels"
    if wheels != 4: return "WrongWheelCount"
    if mass < 300 or mass > 8000: return "BadMass"
    if seats <= 0: return "NoSeats"
    if seats > 8: return "SeatOutOfRange"
    return "None"


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    ok("valid 4-seat car passes", validate() == "None")
    ok("no body rejected", validate(has_body=False) == "NoBody")
    ok("zero wheels rejected", validate(wheels=0) == "NoWheels")
    ok("3 wheels rejected", validate(wheels=3) == "WrongWheelCount")
    ok("6 wheels rejected", validate(wheels=6) == "WrongWheelCount")
    ok("200 kg rejected as too light", validate(mass=200) == "BadMass")
    ok("9000 kg rejected as too heavy", validate(mass=9000) == "BadMass")
    ok("0 seats rejected", validate(seats=0) == "NoSeats")
    ok("9 seats rejected", validate(seats=9) == "SeatOutOfRange")
    ok("4-seat UTV (Livik reference) passes", validate(seats=4) == "None")

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d vehicle blueprint checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
