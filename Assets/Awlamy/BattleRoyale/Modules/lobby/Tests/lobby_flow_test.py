"""Mirror of Runtime/LobbyFlow.cs. Run: python3 lobby_flow_test.py"""


class LobbyFlow:
    def __init__(self):
        self.state = "Idle"
        self.message = "Press HOST or JOIN"

    @property
    def can_host(self): return self.state in ("Idle", "Failed")

    @property
    def can_join(self): return self.state in ("Idle", "Failed")

    @property
    def can_start(self): return self.state == "Connected"

    def _set(self, s, m):
        self.state, self.message = s, m

    def host(self):
        if not self.can_host: return False
        self._set("Hosting", "Starting host..."); return True

    def join(self, addr):
        if not self.can_join: return False
        if not addr or not addr.strip():
            self._set("Failed", "Enter an address first"); return False
        self._set("Joining", "Connecting to %s..." % addr); return True

    def connected(self, players):
        if self.state not in ("Hosting", "Joining"): return
        self._set("Connected", "Connected - %d player(s)" % players)

    def player_count(self, n):
        if self.state == "Connected":
            self.message = "Connected - %d player(s)" % n

    def start_match(self):
        if not self.can_start: return False
        self._set("MatchStarting", "Starting match..."); return True

    def disconnected(self, reason):
        self._set("Failed", reason or "Disconnected")


def run():
    checks = []
    def ok(n, c): checks.append((n, bool(c)))

    f = LobbyFlow()
    ok("starts idle", f.state == "Idle" and f.can_host and f.can_join)
    ok("cannot start a match from idle", not f.start_match())

    ok("host starts hosting", f.host() and f.state == "Hosting")
    ok("cannot host twice", not f.host())
    ok("cannot join while hosting", not f.join("1.2.3.4"))

    f.connected(1)
    ok("host becomes connected", f.state == "Connected" and "1 player" in f.message)
    ok("match can start when connected", f.can_start)
    f.player_count(4)
    ok("player count updates", "4 player(s)" in f.message)
    ok("start moves to MatchStarting", f.start_match() and f.state == "MatchStarting")

    g = LobbyFlow()
    ok("empty address refused", not g.join("  ") and g.state == "Failed")
    ok("can retry after failure", g.can_host and g.join("192.168.1.5") and g.state == "Joining")

    h = LobbyFlow()
    h.host(); h.disconnected("Host closed")
    ok("disconnect shows the reason", h.state == "Failed" and h.message == "Host closed")

    passed = sum(1 for _, c in checks if c)
    for n, c in checks:
        print(("PASS " if c else "FAIL ") + n)
    print("\n%d/%d lobby checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
