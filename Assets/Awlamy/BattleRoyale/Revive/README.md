# Downed / Revive module (fills category 6 of the 9-category table)

No MIT/Apache/GPL Unity repo with a working "downed + revive" was found (see ../donors.md),
so this module is written rather than borrowed. It is self-contained: no third-party packages.

## Files
| File | Lines | What it is |
|---|---|---|
| `Runtime/DownedState.cs` | 174 | Pure C# state machine: tiered bleed-out, revive progress, 2-reviver speed-up, progress decay, terminal death. No UnityEngine reference. |
| `Runtime/IDownedNetworkAdapter.cs` | 24 | The only network seam. Implement once per netcode. |
| `Runtime/DownedReviveController.cs` | 107 | MonoBehaviour glue: authority tick, damage entry point, event hooks, remote-state apply methods. |
| `Tests/downed_state_test.py` | - | Mirror of the state machine with 15 checks (python3, no deps). |

## Behaviour (measured by the test suite)
- Lethal damage puts the player **down**, not dead.
- **Bleed-out is not a constant.** It steps down per down-count: **90 s → 60 s → 30 s → 15 s**, and the last value repeats for every later down. `DownCount` resets only with `Reset()`; a revive does **not** reset it.
- One reviver: 6.0 s. Two revivers: 4.0 s (1.5x). More than two: capped at two.
- Releasing the revive input decays progress at 0.5x.
- Damage taken while downed removes 0.5 s of bleed-out per point.
- A finished revive restores 30% health. An unfinished one still dies at bleed-out.
- Death is terminal until `Reset()`. A healthy player ticked does nothing.

## Gate — the rule fails if this fails
```
cd Assets/Awlamy/BattleRoyale/Revive/Tests && python3 downed_state_test.py
```
Must print `20/20 checks passed` and exit 0. The suite mirrors the state machine and asserts every
line above, including the 90/60/30/15 step-down, the 5th-down cap at 15 s, and that a revive does
not reset the tier.

## Status
- **Logic: verified — 20/20 checks pass** (`cd Tests && python3 downed_state_test.py`).
- **C#: not compiled.** There is no Unity editor and no dotnet/mono on this box, so the C# has
  had a read-through but not a compiler pass. The compile proof is the `unity compile` gate in
  `codemagic.yaml` (line 48).

## Wiring into Zone-Zero (Photon today, Mirror after the netcode swap)
1. Add `DownedReviveController` to the `Player` prefab next to the existing health handling.
2. Replace the direct "you died" path in `Assets/_Project/Scripts/UI/HUDController.cs` with
   `controller.ApplyDamage(amount)` so damage goes through the state machine.
3. Implement `IDownedNetworkAdapter` once:
   - Photon PUN: `Broadcast*` -> `photonView.RPC("OnDowned", RpcTarget.Others, ...)`; receive -> `ApplyRemote*`.
   - Mirror: `Broadcast*` -> `[Command]`/`[ClientRpc]`; receive -> `ApplyRemote*`.
4. `CountReviversInRange` = teammates within `_reviveRangeMeters` holding the revive button.
   Zone-Zero has no team layer yet; until Mirror's `NetworkTeam` lands, return 0 and the player bleeds out.
5. HUD: subscribe to `OnStateChanged`, draw `State.Progress01` and `State.BleedOutRemaining`.

## Tuning defaults
Bleed-out tiers 90 / 60 / 30 / 15 s by down count, revive 6 s, range 4 m, revive health 30%, damage-to-bleed 0.5x, progress decay 0.5x.
