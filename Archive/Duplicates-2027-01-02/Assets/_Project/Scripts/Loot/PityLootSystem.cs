using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LRT.Smith.Loot
{
    public class LootState { }

    public class PityState : LootState
    {
        public int RarityMissCount { get; set; } = 0;
    }

    [CreateAssetMenu(menuName = "Smith/Loot/Pity")]
    public class PityLootSystem : BaseLootSystem
    {
        public bool enableCountPity = true;
        public bool enableRarityPity = true;
        public float pityRarityWeightIncrement = 0.1f;

        public override LootState DefaultState { get => new PityState(); }

        protected override ILootRarity RollRarity(IReadOnlyList<ILootRarity> rarities, LootState state)
        {
            if (state is not PityState pityState)
                throw new System.ArgumentException("State must be of type PityState", nameof(state));

            if (rarities == null || rarities.Count == 0)
                return null;

            ILootRarity rarestRarity = enableRarityPity ? GetRarestRarity(rarities) : null;

            float total = 0f;
            foreach (var rarity in rarities)
                total += GetEffectiveRarityWeight(rarity, rarestRarity, pityState);

            float roll = UnityEngine.Random.value * total;
            float cumulative = 0f;
            ILootRarity result = rarities[^1];

            foreach (var rarity in rarities)
            {
                cumulative += GetEffectiveRarityWeight(rarity, rarestRarity, pityState);

                if (roll <= cumulative)
                {
                    result = rarity;
                    break;
                }
            }

            UpdatePityState(result, rarestRarity, pityState);
            return result;
        }

        protected virtual float GetEffectiveRarityWeight(ILootRarity rarity, ILootRarity rarestRarity, PityState state)
        {
            float baseWeight = rarity.OverrideDefaultWeight ? rarity.Weight : rarity.DefaultWeight;

            if (enableRarityPity && rarestRarity != null && rarity.Id.Equals(rarestRarity.Id))
                baseWeight += state.RarityMissCount * pityRarityWeightIncrement;

            return baseWeight;
        }

        protected virtual ILootRarity GetRarestRarity(IReadOnlyList<ILootRarity> rarities)
        {
            ILootRarity rarest = rarities[0];
            float rarestWeight = rarest.OverrideDefaultWeight ? rarest.Weight : rarest.DefaultWeight;

            for (int i = 1; i < rarities.Count; i++)
            {
                float w = rarities[i].OverrideDefaultWeight ? rarities[i].Weight : rarities[i].DefaultWeight;
                if (w < rarestWeight)
                {
                    rarest = rarities[i];
                    rarestWeight = w;
                }
            }

            return rarest;
        }

        protected virtual void UpdatePityState(ILootRarity result, ILootRarity rarestRarity, PityState state)
        {
            if (!enableRarityPity || rarestRarity == null) 
                return;

            state.RarityMissCount = result.Id.Equals(rarestRarity.Id) ? 0 : state.RarityMissCount + 1;
        }

        protected override int RollCount(IReadOnlyList<CountRoll> countTable, LootState state)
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

        protected override T RollEntry<T>(List<T> set, ILootRarity rarity, LootState state)
        {
            return LootSystemExtensions.RollEntry(set, rarity);
        }
    }
}