# Smith Loot System

Lightweight, interface-driven loot table system for Unity — part of the Smith tooling suite.

Implement four small interfaces on your existing item and rarity classes, and you get a full loot table pipeline: a pluggable resolution system and a built-in editor simulator for balancing drop rates before you ship.

## Features

- **Interface-driven** — plug into your own types through four interfaces, no forced base classes.
- **Pluggable resolution** — ships with a default random `ILootSystem`; swap in a pity system or any custom logic without touching your tables.
- **Editor simulator** — run large batches of test rolls on any table/system pair and inspect the resulting stats before shipping.
- **Lightweight** — minimal footprint, no external dependencies.

## Installation

### Via Git URL (Unity Package Manager)

1. Open **Window → Package Manager**
2. Click **+** → *Add package from git URL…*
3. Enter :
```
https://github.com/Unity-LRTools/Loot.git
```

## Core Interfaces

Four interfaces, implemented on your own types, from the smallest concept to the top-level table.

### `ILootRarity`

The rarity of an object in your game (Common, Rare, Legendary...). Implement it on a concrete class of your own.

```csharp
public class ItemRarity : ILootRarity
{
    // name, weight, color... whatever your rarity needs
}
```

### `IRarityOwner`

Implemented by any object in your game that has a rarity, so the system can identify it and retrieve it.

```csharp
public class WeaponItem : IRarityOwner
{
    public ILootRarity Rarity => rarity;
}
```

### `ILootSet`

A collection of `IRarityOwner`. It groups your droppable objects together so the system can pull the right number of objects at the right rarity.

### `ILootTable`

The top-level definition: the fetchable rarities (a list of `ILootRarity`) and the objects available for fetch (one or more `ILootSet`). This is what carries all the information a loot system needs to produce a result.

## Resolving Loot with `ILootSystem`

`ILootSystem` is what turns an `ILootTable` into an actual result — implement it when you need custom resolution logic (a pity system instead of pure randomness, for example):

```csharp
public class PityLootSystem : ILootSystem
{
    // your custom resolution logic: pity counters,
    // guaranteed drops, weighted history, etc.
}
```

A default random implementation ships with the package. Create one via:

> Right-click in the Project window → **Create → Smith → Loot → Random**

Your `ILootTable` doesn't change depending on which system resolves it — only the logic driving the resolution does, so systems stay freely interchangeable.

## Loot Simulator

An editor window for testing a loot table / loot system pair before you ship: run a chosen number of rolls and review the resulting stats and distribution.

> **Unity menu → Smith → Loot Simulator**

## Quick Start

1. Implement `ILootRarity` on your rarity type.
2. Implement `IRarityOwner` on whatever should be droppable.
3. Group your droppable objects into one or more `ILootSet`.
4. Create an `ILootTable` asset referencing your rarities and sets.
5. Create a loot system: **Create → Smith → Loot → Random** for the default, or your own `ILootSystem` for custom logic.
6. Resolve loot at runtime:

```csharp
var result = lootSystem.Resolve<WeaponItem>(lootTable);
```

7. Validate your drop rates with **Smith → Loot Simulator** before shipping.