"""Simulates the Mirror adapter protocol: SyncVars + ClientRpc, server authority.
Mirrors Runtime/MirrorDownedAdapter.cs. Run: python3 sync_protocol_test.py
"""


class Client:
    """What a Mirror client sees: SyncVar snapshots + one-shot RPCs."""

    def __init__(self):
        self.downed = False
        self.bleed = 0.0
        self.progress = 0.0
        self.events = []          # hook fires
        self.rpcs = []            # one-shot rpcs

    def apply_sync(self, field, value):
        # Mirror calls the hook only when the value actually changes
        if field == "downed":
            if self.downed == value:
                return
            self.downed = value
            self.events.append(("downed", value))
        elif field == "progress":
            if self.progress == value:
                return
            self.progress = value
            self.events.append(("progress", value))
        elif field == "bleed":
            self.bleed = value


class Server:
    def __init__(self):
        self.downed = False
        self.bleed = 0.0
        self.progress = 0.0
        self.clients = []
        self.pending_rpc = []

    def add_client(self):
        c = Client()
        # late join / spawn: full SyncVar snapshot, no hooks for initial state in Mirror
        c.downed, c.bleed, c.progress = self.downed, self.bleed, self.progress
        self.clients.append(c)
        return c

    def _set(self, field, value):
        setattr(self, field, value)
        for c in self.clients:
            c.apply_sync(field, value)

    # IDownedNetworkAdapter on the server
    def broadcast_downed(self, is_downed, bleed):
        self._set("downed", is_downed)
        self._set("bleed", bleed)

    def broadcast_progress(self, p01):
        self._set("progress", min(1.0, max(0.0, p01)))

    def broadcast_revived(self, health):
        self._set("downed", False)
        self._set("progress", 0.0)
        for c in self.clients:
            c.rpcs.append(("revived", health))

    def broadcast_died(self):
        self._set("downed", False)
        self._set("progress", 0.0)
        for c in self.clients:
            c.rpcs.append(("died", None))

    # a client calling Broadcast must be a no-op (authority guard)
    def client_broadcast_downed(self, is_downed, bleed):
        return  # !isServer -> return


def run():
    checks = []

    def ok(name, cond):
        checks.append((name, bool(cond)))

    s = Server()
    a = s.add_client()
    b = s.add_client()

    # 1 downed reaches every client
    s.broadcast_downed(True, 60.0)
    ok("downed reaches all clients", a.downed and b.downed)

    # 2 bleed-out is replicated
    ok("bleed-out replicated", abs(a.bleed - 60.0) < 1e-6)

    # 3 progress replicates in order
    for p in (0.1, 0.25, 0.5, 0.9):
        s.broadcast_progress(p)
    ok("progress converges to server", abs(a.progress - 0.9) < 1e-6 and abs(b.progress - 0.9) < 1e-6)

    # 4 same value twice does not fire the hook twice (no UI spam)
    before = len(a.events)
    s.broadcast_progress(0.9)
    ok("duplicate sync does not re-fire hook", len(a.events) == before)

    # 5 late joiner receives the current state on spawn
    late = s.add_client()
    ok("late joiner gets downed state", late.downed and abs(late.progress - 0.9) < 1e-6)

    # 6 revived: state clears + exactly one rpc per client
    s.broadcast_revived(30.0)
    ok("revive clears downed on all clients", not a.downed and not late.downed)
    ok("revive resets progress", a.progress == 0.0)
    ok("exactly one revive rpc per client",
       all([r[0] for r in c.rpcs].count("revived") == 1 for c in s.clients))
    ok("revive carries health", a.rpcs[-1] == ("revived", 30.0))

    # 7 died: state clears + rpc
    s.broadcast_downed(True, 5.0)
    s.broadcast_died()
    ok("death clears downed + sends rpc",
       not b.downed and b.rpcs[-1] == ("died", None))

    # 8 a client cannot drive state
    s2 = Server()
    c = s2.add_client()
    s2.client_broadcast_downed(True, 60.0)
    ok("client broadcast is a no-op", not c.downed and not s2.downed)

    # 9 progress clamped to 1.0
    s3 = Server()
    d = s3.add_client()
    s3.broadcast_progress(1.7)
    ok("progress clamped to 1.0", d.progress == 1.0)

    # 10 revive progress never goes backwards on the client from a stale value
    s4 = Server()
    e = s4.add_client()
    s4.broadcast_progress(0.8)
    s4.broadcast_progress(0.2)  # ordered channel: this is a real server value, not a stale packet
    ok("client follows server even downwards", e.progress == 0.2)

    passed = sum(1 for _, c_ in checks if c_)
    for name, c_ in checks:
        print(("PASS " if c_ else "FAIL ") + name)
    print("\n%d/%d protocol checks passed" % (passed, len(checks)))
    return passed == len(checks)


if __name__ == "__main__":
    import sys
    sys.exit(0 if run() else 1)
