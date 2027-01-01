"""Mirror of Runtime/PlayerChoices.cs. Run: python3 player_choices_test.py"""

SYSTEMS = ["Character", "Loadout", "Weapon", "Map", "Team", "DropPoint", "Vehicle", "Revive", "Loot"]


class Point:
    def __init__(self, system, pid, changeable, options):
        self.system, self.id, self.changeable = system, pid, changeable
        self.options = options
        self.selected = None

    def select(self, opt, in_match):
        if in_match and not self.changeable:
            return False
        if opt not in self.options:
            return False
        self.selected = opt
        return True


def default():
    return [
        Point("Character", "character", True, ["ranger", "medic", "scout"]),
        Point("Loadout", "primary", True, ["ar", "smg", "shotgun", "sniper"]),
        Point("Loadout", "secondary", True, ["pistol", "smg", "shotgun"]),
        Point("Loadout", "armor", True, ["none", "lvl1", "lvl2", "lvl3"]),
        Point("Loadout", "backpack", True, ["none", "lvl1", "lvl2", "lvl3"]),
        Point("Loot", "pickup", True, ["auto", "manual"]),
        Point("Weapon", "attachments", True, ["scope", "mag", "grip", "muzzle"]),
        Point("Map", "map", False, ["arena01", "island"]),
        Point("Team", "squad", False, ["solo", "duo", "squad"]),
        Point("Team", "mates", False, ["auto-fill", "friends"]),
        Point("DropPoint", "jump", True, ["plane-path"]),
        Point("Vehicle", "seat", True, ["driver", "passenger"]),
        Point("Revive", "revive", True, ["hold", "ignore"]),
    ]


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    pts = default()
    ok("9 systems covered", sorted({p.system for p in pts}) == sorted(SYSTEMS))
    ok("13 choice points", len(pts) == 13)
    ok("10 changeable in match", sum(1 for p in pts if p.changeable) == 10)
    ok("lobby-only: map, squad size, squad mates",
       [p.id for p in pts if not p.changeable] == ["map", "squad", "mates"])

    total_options = sum(len(p.options) for p in pts)
    ok("36 options across all systems", total_options == 36)
    in_match_options = sum(len(p.options) for p in pts if p.changeable)
    ok("29 options reachable in match", in_match_options == 29)

    # behaviour: in-match swaps work where they should
    primary = next(p for p in pts if p.id == "primary")
    ok("swap weapon mid-match", primary.select("sniper", in_match=True) and primary.selected == "sniper")

    character = next(p for p in pts if p.id == "character")
    ok("change character mid-match", character.select("medic", in_match=True))

    map_point = next(p for p in pts if p.id == "map")
    ok("map cannot change mid-match", not map_point.select("island", in_match=True))
    ok("map can be chosen in the lobby", map_point.select("island", in_match=False))

    squad = next(p for p in pts if p.id == "squad")
    ok("squad size cannot change mid-match", not squad.select("duo", in_match=True))

    ok("unknown option rejected", not primary.select("bazooka", in_match=True))

    # every system has at least one in-match choice except Map and Team
    lobby_only = {p.system for p in pts if not p.changeable}
    ok("lobby-only systems are exactly Map + Team", lobby_only == {"Map", "Team"})

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d choice checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
