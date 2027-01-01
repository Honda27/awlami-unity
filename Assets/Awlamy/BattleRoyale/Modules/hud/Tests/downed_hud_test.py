"""Mirror of Runtime/DownedHudModel.cs. Run: python3 downed_hud_test.py"""


def clamp01(v): return 0.0 if v < 0 else (1.0 if v > 1 else v)


def format_seconds(sec):
    sec = max(0.0, sec)
    total = int(sec) if sec == int(sec) else int(sec) + 1     # Math.Ceiling
    return "%d:%02d" % (total // 60, total % 60)


def build(is_downed, is_dead, progress, bleed, health, max_health, mate):
    view = {"visible": is_downed or is_dead,
            "health_fraction": 0.0 if max_health <= 0 else clamp01(health / max_health)}
    if is_dead:
        view.update(prompt="Dead", bar=0.0, countdown="0:00")
        return view
    if not is_downed:
        view.update(prompt="None", bar=0.0, countdown=format_seconds(bleed))
        return view
    view["bar"] = clamp01(progress)
    view["countdown"] = format_seconds(bleed)
    if progress > 0:
        view["prompt"] = "Reviving"
    elif mate:
        view["prompt"] = "HoldToRevive"
    else:
        view["prompt"] = "WaitingForHelp"
    return view


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    v = build(False, False, 0, 0, 100, 100, False)
    ok("healthy player sees no downed HUD", not v["visible"] and v["prompt"] == "None")

    v = build(True, False, 0, 60, 0, 100, False)
    ok("downed alone -> waiting for help", v["visible"] and v["prompt"] == "WaitingForHelp")
    ok("countdown shows 1:00 at 60 s", v["countdown"] == "1:00")

    v = build(True, False, 0, 60, 0, 100, True)
    ok("teammate in range -> hold to revive", v["prompt"] == "HoldToRevive")

    v = build(True, False, 0.5, 40, 0, 100, True)
    ok("revive in progress -> bar half + reviving", abs(v["bar"] - 0.5) < 1e-6 and v["prompt"] == "Reviving")

    v = build(True, False, 0.2, 6, 0, 100, False)
    ok("countdown floors up (6 s -> 0:06)", v["countdown"] == "0:06")

    v = build(False, True, 0, 0, 0, 100, False)
    ok("dead -> death screen, no bar", v["prompt"] == "Dead" and v["bar"] == 0 and v["countdown"] == "0:00")

    v = build(True, False, 1.4, 30, 0, 100, True)
    ok("bar clamped to 1.0", v["bar"] == 1.0)

    v = build(False, False, 0, 0, 35, 100, False)
    ok("health fraction 35%", abs(v["health_fraction"] - 0.35) < 1e-6)

    v = build(True, False, 0, 75, 0, 100, False)
    ok("75 s countdown formats as 1:15", v["countdown"] == "1:15")

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d hud checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
