using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LRT.Smith.Loot
{
    public abstract class BaseLootSystem : ScriptableObject, ILootSystem
    {
        public abstract LootState DefaultState { get; }

        public LootResult<T> Resolve<T>(ILootTable table, LootState state)
        {
            var items = new List<T>();
            int count = RollCount(table.CountTable, state);
            var set = LootSystemExtensions.FlattenLootEntries(table.LootEntries);
            var rarities = LootSystemExtensions.FetchAvailableRarity(table.LootEntries);

            for (int i = 0; i < count; i++)
            {
                var rarity = RollRarity(rarities, state);
                var entry = RollEntry(set, rarity, state);

                if (entry is T payload)
                    items.Add(payload);
                else
                    Debug.LogWarning($"[LootSystem] Entry payload '{entry}' is not of type {typeof(T)}.");
            }

            return new LootResult<T>(items);
        }

        public virtual void ResetState(LootState state) { }

        protected abstract int RollCount(IReadOnlyList<CountRoll> countTable, LootState state);
        protected abstract ILootRarity RollRarity(IReadOnlyList<ILootRarity> rarities, LootState state);
        protected abstract T RollEntry<T>(List<T> set, ILootRarity rarity, LootState state) where T : IRarityOwner;
    }

    [CreateAssetMenu(menuName = "Smith/Loot/Random")]
    public class RandomLootSystem : BaseLootSystem
    {
        public sealed override LootState DefaultState { get => new LootState(); }

        protected sealed override int RollCount(IReadOnlyList<CountRoll> countTable, LootState state)
        {
            return LootSystemExtensions.RollCount(countTable);
        }

        protected sealed override ILootRarity RollRarity(IReadOnlyList<ILootRarity> rarities, LootState state)
        {
            if (rarities == null || rarities.Count == 0)
                return null;

            float total = rarities.Sum(r => r.OverrideDefaultWeight ? r.Weight : r.DefaultWeight);
            float roll = UnityEngine.Random.value * total;
            float cumulative = 0f;

            foreach (var rarity in rarities)
            {
                cumulative += rarity.OverrideDefaultWeight ? rarity.Weight : rarity.DefaultWeight;

                if (roll <= cumulative)
                    return rarity;
            }

            return rarities[^1];
        }

        protected sealed override T RollEntry<T>(List<T> set, ILootRarity rarity, LootState state)
        {
            return LootSystemExtensions.RollEntry(set, rarity);
        }
    }

    public static class LootSystemExtensions
    {
        public static int RollCount(IReadOnlyList<CountRoll> countTable)
        {
            if (countTable == null || countTable.Count == 0)
                return 1;

            float total = countTable.Sum(t => t.weight);

            float roll = UnityEngine.Random.value * total;
            float cumulative = 0f;
            foreach (var c in countTable)
            {
                cumulative += c.weight;
                if (roll <= cumulative)
                    return c.itemCount;
            }

            return countTable[^1].itemCount;
        }

        public static List<IRarityOwner> FlattenLootEntries(IReadOnlyList<ILootSet> lootEntries)
        {
            if (lootEntries == null || lootEntries.Count == 0)
                throw new InvalidOperationException("Loot table has no entries.");

            return lootEntries.SelectMany(t => t.Items).ToList();
        }

        public static IReadOnlyList<ILootRarity> FetchAvailableRarity(IReadOnlyList<ILootSet> sets)
        {
            var rarities = new HashSet<ILootRarity>();

            foreach (var set in sets)
            {
                foreach (var item in set.Items)
                {
                    if (item.Rarity != null)
                        rarities.Add(item.Rarity);
                }
            }

            return rarities.ToList();
        }

        public static T RollEntry<T>(List<T> set, ILootRarity rarity) where T : IRarityOwner
        {
            if (set == null || set.Count == 0)
                throw new InvalidOperationException("Loot set is null or empty.");

            var filteredSet = set.Where(item => item.Rarity.Id == rarity.Id).ToList();

            if (filteredSet == null || filteredSet.Count == 0)
                throw new InvalidOperationException("No valid entries found for the selected rarity.");

            int randomIndex = UnityEngine.Random.Range(0, filteredSet.Count);

            return filteredSet[randomIndex];
        }
    }
}