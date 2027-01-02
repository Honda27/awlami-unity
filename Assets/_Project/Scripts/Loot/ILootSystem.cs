using System.Collections.Generic;

namespace LRT.Smith.Loot
{
    public interface ILootSystem
    {
        LootResult<T> Resolve<T>(ILootTable table, LootState state);
        void ResetState(LootState state);
        LootState DefaultState { get; }
    }

    public interface IRarityOwner
    {
        ILootRarity Rarity { get; }
    }

    public interface ILootSet 
    {
        IReadOnlyList<IRarityOwner> Items { get; }
    }

    public struct LootResult<T>
    {
        public List<T> items;

        public LootResult(List<T> items)
        {
            this.items = items;
        }
    }
}
