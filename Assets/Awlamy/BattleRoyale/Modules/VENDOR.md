# Donor copy list (what to bring in, from where, at which commit)

Rule applied: a donor is only used if the piece we need is referenced by <= 20 files.
Copy these files as-is; our glue in `*/Runtime` is written by us and has no third-party dependencies.

## loot/  -  Unity-LRTools/Loot @ cf7eced (MIT)
Copy: `Runtime/ILootSystem.cs`, `Runtime/ILootTable.cs`, `Runtime/ILootRarity.cs`,
`Runtime/CountRoll.cs`, `Runtime/RandomLootSystem.cs`, `Runtime/PityLootSystem.cs`
(549 lines, 7 files; coupling 5). Skip `Editor/LootSimulatorWindow.cs` (231 lines, editor-only).
Plus from RolandKaechele/ItemManager @ 78bfb79 (MIT): `Runtime/ItemData.cs` (199),
`Runtime/ItemPickup.cs` (91), `Runtime/ItemSpawnPoint.cs` (55) = 345 lines.
Do NOT copy the 6 bridge files (EventManager/MapLoader/Cutscene/State/Save/Inventory) nor
`ItemManager.cs` (needs paid Sirenix Odin).

## inventory/  -  reshyl/inventory @ 2e2b1d3 (MIT)
Copy all 8 files (375 lines): `Item.cs`, `ItemSlot.cs`, `ItemCollection.cs`, `Equipment.cs`,
`EquipmentSlot.cs`, `EquipmentStrategy.cs`, `UsageStrategy.cs`, `ItemCollectionDrawer.cs`.
**Patch needed:** `Item.cs` has `using Reshyl.Stats;` and uses `StatsContainer`/`StatField` for
weight and price - that package is NOT in the repo. Replace the two fields with `public float weight;`
and `public float price;` (1 file, 2 fields).

## vehicles/  -  Saarg/Arcade_Car_Physics @ d890a50 (MIT)
Copy `Scripts/` (12 files, 1,522 lines; coupling: VehicleBehaviour 11, WheelVehicle 7).
Our `VehicleSeatController` drives `WheelVehicle.Throttle/Steering/Handbrake/Boost`.
`VehicleInputs` uses the old Input Manager axis names - Zone-Zero runs the new Input System,
so feed `WheelVehicle` from `MobileInputHandler` instead of from `VehicleInputs`.

## drop/  -  N3VERS4YDIE/parachute-simulation @ 5b09b6e (MIT)
Copy `Assets/Scripts/PlaneController.cs`, `PlaneUIController.cs`, `BoxController.cs`, `Wind.cs`,
`CameraController.cs`, `UIController.cs` (586 lines incl. 2 Unity tutorial files we skip; coupling 3).
The donor is an airdrop simulator (plane drops crates), not a player skydive. Our `DropPhases`
adds the player entry flow: plane -> jump -> freefall -> canopy -> land, with auto-open.
