# Licensed Unity donors per system (verified 31 Dec 2026)

All verified by cloning and reading the LICENSE file inside the repo.

| System | Repo | Licence | Commit | Paths |
|---|---|---|---|---|
| Loot spawn + pickup | suriyun-mmorpg/UnityMultiplayerARPG_Core | MIT | f950cfb | Scripts/GameData/Item/ItemDrop*.cs, Scripts/Gameplay/Area/ItemDrop*SpawnArea.cs |
| Inventory + equipment | suriyun-mmorpg/UnityMultiplayerARPG_Core | MIT | f950cfb | Scripts/Networking/Messages/Inventory/*, Scripts/GameData/Model/Equipment*.cs |
| Squads/party | suriyun-mmorpg/UnityMultiplayerARPG_Core | MIT | f950cfb | Scripts/Gameplay/Social/Party/*, Scripts/Networking/Extensions/ServerPartyHandlersExtensions.cs |
| Vehicles | suriyun-mmorpg/UnityMultiplayerARPG_Core | MIT | f950cfb | Scripts/Gameplay/VehicleSystems/* |
| Parachute / plane drop | N3VERS4YDIE/parachute-simulation | MIT | 5b09b6e | Assets/Scripts/PlaneController.cs, BoxController.cs, Wind.cs (Unity 2022.3.20f1) |
| Maps | mikewill4/island-survival | MIT | 20eeecc | Island Survival/Assets/Scenes/Island.unity (has AssetStore packs - strip before selling) |
| Maps (mobile FPS) | OrkhanElchuev/Island-War | MIT | ed13800 | Assets/Scenes/GameScene.unity, LobbyScene.unity (Unity 6) |
| 100-player netcode | MirrorNetworking/Mirror | MIT | ff17fbd | Assets/Mirror/Components/InterestManagement/* |
| 100-player netcode alt | FirstGearGames/FishNet | Apache-2.0 (free version) | 0b89e8b | - |
| Anti-cheat | DevsDaddy/GameShield | MIT | 4a36201 | memory protection, injection scanner, speedhack/timehack, captcha |
| Anti-cheat alt | TinyPlay/PixelSecurityToolkit | MIT | f6ea06e | wallhack/teleport/speedhack protectors |
| Vehicles alt | Saarg/Arcade_Car_Physics | MIT | d890a50 | Scripts/WheelVehicle.cs |
| Loot alt | RolandKaechele/ItemManager + Unity-LRTools/Loot | MIT + MIT | 78bfb79 / cf7eced | - |
| Inventory alt | ashblue/unity-elastic-inventory | MIT | 981cc0d | inventory only, no equipment slots |

## No licensed donor found
- Knock/down + revive. Rejected: omeravcioglu/StayInRange (all rights reserved, has ReviveStation.cs),
  Unity-Technologies/com.unity.multiplayer.samples.coop (Unity Companion License), Shadow-RaphaelC/JankyFantasy (no licence).
  Plan: write on Mirror NetworkTeam + suriyun IDeadableModel.

## Rejected for missing licence file
SuperNova911/UnityBattleRoyale, canernurdag/Unity_BattleRoyale_SinglePlayer, ahmedAwedni/Unity-Weighted-Loot-Drop-System,
tiredamage42/OpenWorldFramework, LacudeStudios/stormdrop-royale, SharpWizard/dropzone-99, Rahgnoruk/Hellscape.

Maps bulk assets: Kenney (CC0, https://kenney.nl/support).

---

# Correction + audit (31 Dec 2026, after re-measuring)

My first counts for the suriyun repo counted `.meta` files too. Real numbers, `.cs` only:

| System | .cs files (real) | Lines | Files that reference its core type |
|---|---|---|---|
| ItemDrop / loot | 39 | 723 (the 6 core files) | ItemDrop -> 54 files |
| Inventory | 50 | - | - |
| Equipment | 57 | 300 (Container + Entity) | EquipmentContainer -> 15 files |
| Party | 31 | 89 (PartyData only) | PartyData -> 19 files |
| Vehicle | 46 | 997 | VehicleEntity -> 68 files |

Whole framework: **1591 .cs / 186,281 lines / 23 MB**, plus 5 git submodules (LiteNetLibManager,
CameraAndInput, UnityEditorUtils, AudioManager, DevExtension).

**Verdict:** suriyun is framework-locked, not a drop-in donor. PartyData alone drags 19 files,
VehicleEntity 68. Take it only if we adopt the framework; otherwise prefer small standalone donors.

# Zone-Zero baseline (measured)
- Own code: **61 .cs / 4,462 lines** (out of 467 .cs total in the project).
- Photon coupling: **13 files / 85 lines** of `PhotonNetwork` calls to replace.
- Gap proof: `inventory` 0 hits, `loot` 0 hits, `revive` 0 hits, `vehicle` 0 hits.

# Written, not borrowed
- `revive-module/` - downed + revive, 277 lines C# across 3 files + 15 passing logic checks.

---

# Coupling audit before taking (rule: >20 referencing files = reject)

Measured with `grep -rl <symbol> --include=*.cs <repo> | wc -l` on full clones.

| Donor | .cs | lines | coupling (files referencing the piece) | verdict |
|---|---|---|---|---|
| Unity-LRTools/Loot | 7 | 549 | ILootRarity 5, ILootTable 4, ILootSystem 3 | ACCEPT (self-contained, no external usings) |
| RolandKaechele/ItemManager | 15 | 1,717 | ItemManager 15; 6 files are bridges to 5 sibling frameworks, ItemManager.cs needs paid Sirenix Odin | PARTIAL: take ItemData.cs (199) + ItemPickup.cs (91) + ItemSpawnPoint.cs (55) = 345 clean lines; drop 6 bridges + ItemManager.cs |
| Saarg/Arcade_Car_Physics | 12 | 1,522 | VehicleBehaviour 11, WheelVehicle 7, VehicleInputs 2 | ACCEPT (<20) |
| N3VERS4YDIE/parachute-simulation | 9 (2 = Unity tutorial files) | 586 | PlaneController 3, UIController 3, Wind 2, BoxController 1 | ACCEPT (<20) |
| reshyl/inventory (inventory + equipment slots) | 8 | 375 | self-contained, own namespace only | ACCEPT |
| ashblue/unity-elastic-inventory | 56 | 3,218 | needs CleverCrow.Fluid.* (3 sibling packages), inventory only, no equipment | skip |
| SinlessDevil/TetrisInventorySystem | 701 | 129,382 | Sirenix Odin + Zenject + DOTween Pro + UniRx (paid) | REJECT (paid packs) |
| AleFeng/unity-ale-inventory-system | 178 | 23,058 | own Ale.Toolkit framework packages | REJECT (framework-locked) |

# Revive module on Mirror (delivered)
- Runtime: DownedState.cs 146, IDownedNetworkAdapter.cs 24, DownedReviveController.cs 107,
  ITeamMember.cs 12, MirrorDownedAdapter.cs 129 = **418 lines across 5 files**.
- Mirror design: state in SyncVars (late joiners get the current state), one-shot events in ClientRpcs,
  server authority, teammate filter through ITeamMember (wire to NetworkTeam.teamId later).
- Tests: `Tests/downed_state_test.py` 15/15, `Tests/sync_protocol_test.py` 13/13.
- C# still not compiler-checked (no Unity/dotnet here).
