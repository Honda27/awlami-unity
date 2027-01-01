# Downed / Revive module (fills category 6 of the 9-category table)

No MIT/Apache/GPL Unity repo with a working "downed + revive" was found (see ../donors.md),
so this module is written rather than borrowed. It is self-contained: no third-party packages.

## Files
| File | Lines | What it is |
|---|---|---|
| `Runtime/DownedState.cs` | 146 | Pure C# state machine: bleed-out, revive progress, 2-reviver speed-up, progress decay, terminal death. No UnityEngine reference. |
| `Runtime/IDownedNetworkAdapter.cs` | 24 | The only network seam. Implement once per netcode. |
| `Runtime/DownedReviveController.cs` | 107 | MonoBehaviour glue: authority tick, damage entry point, event hooks, remote-state apply methods. |
| `Tests/downed_state_test.py` | - | Mirror of the state machine with 15 checks (python3, no deps). |

## Behaviour (measured by the test suite)
- Lethal damage puts the player **down**, not dead, with a 60 s bleed-out.
- One reviver: 6.0 s. Two revivers: 4.0 s (1.5x). More than two: capped at two.
- Releasing the revive input decays progress at 0.5x.
- Damage taken while downed removes 0.5 s of bleed-out per point.
- A finished revive restores 30% health. An unfinished one still dies at bleed-out.
- Death is terminal until `Reset()`. A healthy player ticked does nothing.

## Status
- **Logic: verified — 15/15 checks pass** (`cd Tests && python3 downed_state_test.py`).
- **C#: not compiled.** There is no Unity editor and no dotnet/mono on this box, so the C# has
  had a read-through but not a compiler pass. Expect at most small fixes on the first compile.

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
Bleed-out 60 s, revive 6 s, range 4 m, revive health 30%, damage-to-bleed 0.5x, progress decay 0.5x.
