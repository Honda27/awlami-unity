# Patch notes - Honda27/awlami-unity

**Everything in this patch is NEW. Zero existing files are modified.**
So it applies on any commit of `main` without conflicts, and it cannot break code that is already there.

- files added: **46** (this notes file included)
- lines added: **3398**
- C# files: **24** (1753 lines)
- files modified: **0**

## Every touch, file:line

| file | lines | kind |
|---|---|---|
| `Assets/Awlamy/BattleRoyale/Docs/PHOTON-TO-MIRROR.md` | `1-38` | new file |
| `Assets/Awlamy/BattleRoyale/Docs/base-decision.md` | `1-17` | new file |
| `Assets/Awlamy/BattleRoyale/Docs/benchmark.md` | `1-24` | new file |
| `Assets/Awlamy/BattleRoyale/Docs/donors.md` | `1-84` | new file |
| `Assets/Awlamy/BattleRoyale/Docs/revive-search-log.md` | `1-32` | new file |
| `Assets/Awlamy/BattleRoyale/EVIDENCE.md` | `1-15` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/VENDOR.md` | `1-32` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/choices/Runtime/PlayerChoices.cs` | `1-90` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/choices/Tests/player_choices_test.py` | `1-84` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/drop/Runtime/DropPhases.cs` | `1-79` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/drop/Tests/drop_phases_test.py` | `1-104` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/hud/Runtime/DownedHud.cs` | `1-69` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/hud/Runtime/DownedHudModel.cs` | `1-77` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/hud/Tests/downed_hud_test.py` | `1-74` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/inventory/Runtime/InventoryCore.cs` | `1-154` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/inventory/Tests/inventory_core_test.py` | `1-161` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/loot/Runtime/LootRoller.cs` | `1-92` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/loot/Runtime/LootSpawner.cs` | `1-85` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/loot/Tests/loot_roller_test.py` | `1-102` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/maps/Editor/SpawnPointBaker.cs` | `1-54` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/maps/Runtime/MapCatalog.cs` | `1-48` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/maps/Runtime/MapRegistry.cs` | `1-73` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/maps/Runtime/SpawnPointPlanner.cs` | `1-69` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/maps/Tests/map_registry_test.py` | `1-110` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/maps/Tests/spawn_planner_test.py` | `1-72` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/netcode/PHOTON-TO-MIRROR.md` | `1-38` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/netcode/Runtime/MirrorMatchManager.cs` | `1-68` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/teams/Runtime/MirrorTeamMember.cs` | `1-30` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/teams/Runtime/SquadAssigner.cs` | `1-93` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/teams/Tests/squad_assigner_test.py` | `1-106` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/vehicles/Editor/VehicleSetupMenu.cs` | `1-43` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/vehicles/Runtime/VehicleBlueprint.cs` | `1-31` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/vehicles/Runtime/VehicleFactory.cs` | `1-55` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/vehicles/Runtime/VehicleSeatController.cs` | `1-52` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/vehicles/Runtime/VehicleSeats.cs` | `1-73` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/vehicles/Tests/vehicle_blueprint_test.py` | `1-37` | new file |
| `Assets/Awlamy/BattleRoyale/Modules/vehicles/Tests/vehicle_seats_test.py` | `1-93` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/README.md` | `1-39` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/Runtime/DownedReviveController.cs` | `1-107` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/Runtime/DownedState.cs` | `1-146` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/Runtime/IDownedNetworkAdapter.cs` | `1-24` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/Runtime/ITeamMember.cs` | `1-12` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/Runtime/MirrorDownedAdapter.cs` | `1-129` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/Tests/downed_state_test.py` | `1-161` | new file |
| `Assets/Awlamy/BattleRoyale/Revive/Tests/sync_protocol_test.py` | `1-150` | new file |
| `Assets/Awlamy/BattleRoyale/PATCH-NOTES.md` | (this file) | new file |

## Wiring still to do once the Zone-Zero base is in this repo

These are the only places that would touch existing code. They are **not** in this patch because those files do not exist in the repo yet:

| existing file (Zone-Zero) | touch |
|---|---|
| `Assets/_Project/Scripts/UI/HUDController.cs` | route damage through `DownedReviveController.ApplyDamage()`; add `DownedHud` to the canvas |
| `Assets/_Project/Scripts/Managers/PhotonNetworkManager.cs` | replace with `MirrorMatchManager` - see `Docs/PHOTON-TO-MIRROR.md` (69 call sites / 23 members) |
| `Assets/_Project/Prefabs/Player.prefab` | add `DownedReviveController` + `MirrorDownedAdapter` + `MirrorTeamMember` (implements `ITeamMember`) |
| `Assets/_Project/Scripts/Managers/ZoneManager.cs` | 1 call site: move the shrink tick behind `isServer` |
| `Assets/_Project/Scenes/Arena_01.unity` | run **Awlamy > Battle Royale > Bake 100 Spawn Points** (30 -> 100) |
