using System;
using System.Collections.Generic;

namespace Awlamy.BattleRoyale.Loot
{
    /// <summary>
    /// Pure loot maths: rarity by weight, item count by table, and a pity counter that forces a
    /// high-rarity drop after N dry rolls. No UnityEngine reference, deterministic with a seed.
    /// Sits on top of LRT.Smith.Loot (ILootSystem) — that package owns the tables, this owns the rules
    /// a battle royale needs on top: pity, per-match reset, and a hard cap per roll.
    /// </summary>
    public sealed class LootRoller
    {
        public struct RarityWeight
        {
            public string Id;
            public float Weight;
            public RarityWeight(string id, float weight) { Id = id; Weight = weight; }
        }

        readonly RarityWeight[] _rarities;
        readonly int _minCount;
        readonly int _maxCount;
        readonly int _maxPerRoll;
        readonly int _pityThreshold;
        readonly Random _rng;

        int _dryRolls;

        public LootRoller(RarityWeight[] rarities, int minCount, int maxCount, int maxPerRoll,
                          int pityThreshold = 20, int seed = 0)
        {
            if (rarities == null || rarities.Length == 0) throw new ArgumentException("rarities");
            if (minCount < 0) minCount = 0;
            if (maxCount < minCount) maxCount = minCount;
            if (maxPerRoll <= 0) maxPerRoll = 1;

            _rarities = rarities;
            _minCount = minCount;
            _maxCount = maxCount;
            _maxPerRoll = maxPerRoll;
            _pityThreshold = pityThreshold;
            _rng = new Random(seed);
        }

        public int DryRolls => _dryRolls;

        /// <summary>Reset the pity counter. Call at match start so every match starts fair.</summary>
        public void ResetPity() { _dryRolls = 0; }

        /// <summary>One loot roll: which rarity, and how many items.</summary>
        public string RollRarity(out int count)
        {
            count = RollCount();
            _dryRolls++;

            if (_pityThreshold > 0 && _dryRolls >= _pityThreshold)
            {
                _dryRolls = 0;
                return TopRarity();
            }

            float total = 0f;
            for (int i = 0; i < _rarities.Length; i++) total += _rarities[i].Weight;
            if (total <= 0f) return _rarities[0].Id;

            float pick = (float)_rng.NextDouble() * total;
            float running = 0f;
            for (int i = 0; i < _rarities.Length; i++)
            {
                running += _rarities[i].Weight;
                if (pick < running) return _rarities[i].Id;
            }
            return _rarities[_rarities.Length - 1].Id;
        }

        public int RollCount()
        {
            if (_maxCount <= _minCount) return Math.Min(_minCount, _maxPerRoll);
            int n = _rng.Next(_minCount, _maxCount + 1);
            return Math.Min(n, _maxPerRoll);
        }

        string TopRarity()
        {
            int best = 0;
            for (int i = 1; i < _rarities.Length; i++)
                if (_rarities[i].Weight < _rarities[best].Weight) best = i; // rarest = lowest weight
            return _rarities[best].Id;
        }
    }
}
