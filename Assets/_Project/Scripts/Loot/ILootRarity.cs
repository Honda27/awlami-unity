namespace LRT.Smith.Loot
{
    public interface ILootRarity
    {
        string Id { get; }
        int DefaultWeight { get; }
        bool OverrideDefaultWeight { get; }
        int Weight { get; }
    }
}
