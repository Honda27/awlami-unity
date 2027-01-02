using System;

namespace LRT.Smith.Loot
{
    [Serializable]
    public struct CountRoll
    {
        public int itemCount;
        public float weight;

        public override string ToString()
        {
            return itemCount + " (" + weight + ")";
        }
    }
}
