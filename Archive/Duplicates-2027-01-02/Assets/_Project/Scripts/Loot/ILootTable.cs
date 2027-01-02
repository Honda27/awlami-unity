using System.Collections.Generic;

namespace LRT.Smith.Loot
{
    public interface ILootTable
    {
        IReadOnlyList<ILootRarity> Rarities { get; }
        IReadOnlyList<CountRoll> CountTable { get; }
        IReadOnlyList<ILootSet> LootEntries { get; }
    }
}
