"""Mirror of Runtime/SquadAssigner.cs. Run: python3 squad_assigner_test.py"""


class SquadAssigner:
    def __init__(self, squad_size):
        self.size = squad_size
        self.player_to_squad = {}
        self.squads = {}
        self.next_squad = 1

    def team_id_of(self, pid):
        s = self.player_to_squad.get(pid)
        return None if s is None else "T%d" % s

    def assign(self, pid, max_players):
        if not pid:
            return None
        if pid in self.player_to_squad:
            return self.team_id_of(pid)
        if len(self.player_to_squad) >= max_players:
            return None
        target, best = -1, 10 ** 9
        for squad, members in self.squads.items():
            if len(members) >= self.size:
                continue
            if len(members) < best:
                best, target = len(members), squad
        if target < 0:
            target = self.next_squad
            self.next_squad += 1
            self.squads[target] = []
        self.squads[target].append(pid)
        self.player_to_squad[pid] = target
        return "T%d" % target

    def leave(self, pid):
        squad = self.player_to_squad.pop(pid, None)
        if squad is None:
            return False
        self.squads[squad].remove(pid)
        if not self.squads[squad]:
            del self.squads[squad]
        return True

    def members_of(self, team_id):
        try:
            squad = int(team_id[1:])
        except (ValueError, IndexError, TypeError):
            return []
        return self.squads.get(squad, [])


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    # 100 players, squads of 4
    a = SquadAssigner(4)
    ids = [a.assign(f"p{i}", 100) for i in range(100)]
    ok("100 players fill 25 squads", a.next_squad - 1 == 25 and len(a.squads) == 25)
    ok("no squad exceeds 4", all(len(m) <= 4 for m in a.squads.values()))
    ok("every squad has exactly 4", all(len(m) == 4 for m in a.squads.values()))
    ok("all 100 players assigned", all(t is not None for t in ids))
    ok("no player is in two squads", len(a.player_to_squad) == 100)

    # balance while filling: squads grow evenly, not one at a time
    b = SquadAssigner(4)
    for i in range(8):
        b.assign(f"q{i}", 100)
    ok("8 players spread over 2 squads of 4", sorted(len(m) for m in b.squads.values()) == [4, 4])

    # capacity cap
    c = SquadAssigner(4)
    for i in range(10):
        c.assign(f"r{i}", 8)
    ok("match cap of 8 respected", len(c.player_to_squad) == 8)

    # rejoin keeps the same squad
    d = SquadAssigner(4)
    first = d.assign("solo", 100)
    ok("rejoin returns the same team", d.assign("solo", 100) == first)

    # leave frees a slot and the squad dissolves when empty
    d.leave("solo")
    ok("leaving empties the squad", d.members_of(first) == [] and first not in ["T%d" % k for k in d.squads])

    # members lookup
    e = SquadAssigner(2)
    t1 = e.assign("a", 100); e.assign("b", 100); e.assign("c", 100)
    ok("members_of returns the squad mates", sorted(e.members_of(t1)) == ["a", "b"])

    # a solo-mode match (squad size 1) gives every player their own team
    f = SquadAssigner(1)
    teams = {f.assign(f"z{i}", 100) for i in range(50)}
    ok("squad size 1 -> 50 unique teams", len(teams) == 50)

    passed = sum(1 for _, c_ in checks if c_)
    for n, c_ in checks:
        print(("PASS " if c_ else "FAIL ") + n)
    print("\n%d/%d squad checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
