// ProgressionService.cs — المستويات + الـXP + المكافآت، في مكان واحد لأنهم بيفتحوا على بعض.
// ملف جديد. مابيلمسش أي ملف موجود ومابيعتمدش على أي نظام تاني.
//
// الحفظ: {persistentDataPath}/progress.json
//
// المنحنى: كل مستوى بيحتاج XP أكتر. level 1→2 = 100، وكل مستوى بعده +35% تقريبًا
//          (المعادلة: xpForLevel(n) = round(100 * n^1.35)) — السقف 100 مستوى.
//
// سطور التحقق: XP_ADD · LEVEL_UP · REWARD_*

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Awlamy.BattleRoyale.Progression
{
    public sealed class ProgressionService : MonoBehaviour
    {
        public const int MaxLevel = 100;

        [Serializable]
        public sealed class Reward
        {
            public int level;
            public int coins;
            public string itemId;
            public int itemCount;
            public bool claimed;
        }

        [Serializable]
        sealed class SaveFile
        {
            public int level = 1;
            public int xp;
            public int coins;
            public List<Reward> rewards = new List<Reward>();
        }

        public static ProgressionService Instance { get; private set; }

        public event Action<int, int> OnXpChanged;        // (xp, xpForNext)
        public event Action<int> OnLevelUp;               // (newLevel)
        public event Action<Reward> OnRewardReady;        // (reward)
        public event Action<int> OnCoinsChanged;          // (coins)

        [Header("مكافآت المستويات — تتعدل من الإنسبكتور أو تتساب زي ما هي")]
        [SerializeField] int _coinsPerLevel = 25;
        [SerializeField] int _coinsEveryFifthLevel = 100;
        [SerializeField] string _crateItemId = "crate_common";
        [SerializeField] int _crateEveryTenthLevel = 1;

        [Header("الاستلام")]
        [Tooltip("تشغيل: المكافأة تتستلم لوحدها أول ما اللاعب يصعد. مفيش زرار.")]
        [SerializeField] bool _autoClaim = true;

        SaveFile _save = new SaveFile();
        string _path;

        public int Level => _save.level;
        public int Xp => _save.xp;
        public int Coins => _save.coins;
        public int XpForNext => XpForLevel(_save.level);
        public float Normalized => XpForNext <= 0 ? 0f : Mathf.Clamp01((float)_save.xp / XpForNext);

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _path = Path.Combine(Application.persistentDataPath, "progress.json");
            Load();
            if (_save.rewards.Count == 0) BuildRewards();
            Debug.Log($"PROGRESS_READY level={_save.level} xp={_save.xp}/{XpForNext} coins={_save.coins} rewards={_save.rewards.Count}");
        }

        /// <summary>XP المطلوب للانتقال من المستوى n لـn+1.</summary>
        public static int XpForLevel(int n)
        {
            if (n >= MaxLevel) return 0;
            return Mathf.RoundToInt(100f * Mathf.Pow(Mathf.Max(1, n), 0.45f));
        }

        void BuildRewards()
        {
            _save.rewards.Clear();
            for (int lvl = 2; lvl <= MaxLevel; lvl++)
            {
                var r = new Reward
                {
                    level = lvl,
                    coins = _coinsPerLevel + (lvl % 5 == 0 ? _coinsEveryFifthLevel : 0),
                    itemId = (lvl % 10 == 0) ? _crateItemId : "",
                    itemCount = (lvl % 10 == 0) ? _crateEveryTenthLevel : 0,
                    claimed = false
                };
                _save.rewards.Add(r);
            }
        }

        // ---------- الحفظ ----------

        void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var loaded = JsonUtility.FromJson<SaveFile>(File.ReadAllText(_path));
                if (loaded != null) _save = loaded;
            }
            catch (Exception e) { Debug.LogWarning($"PROGRESS_LOAD_FAIL {e.Message}"); }
        }

        void Save()
        {
            try { File.WriteAllText(_path, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning($"PROGRESS_SAVE_FAIL {e.Message}"); }
        }

        // ---------- الخبرة ----------

        public void AddXp(int amount, string reason = "")
        {
            if (amount <= 0) return;
            if (_save.level >= MaxLevel)
            {
                Debug.Log($"XP_ADD ignored=max_level amount={amount} reason={reason}");
                return;
            }
            _save.xp += amount;
            Debug.Log($"XP_ADD amount={amount} total={_save.xp} level={_save.level} reason={reason}");

            while (_save.level < MaxLevel && _save.xp >= XpForLevel(_save.level))
            {
                _save.xp -= XpForLevel(_save.level);
                _save.level++;
                Debug.Log($"LEVEL_UP level={_save.level} xp={_save.xp} xp_next={XpForNext}");
                OnLevelUp?.Invoke(_save.level);
                var reward = RewardFor(_save.level);
                if (reward != null && !reward.claimed)
                {
                    Debug.Log($"REWARD_READY level={reward.level} coins={reward.coins} item={reward.itemId} count={reward.itemCount}");
                    OnRewardReady?.Invoke(reward);
                    if (_autoClaim) GrantInternal(reward, "auto");
                }
            }

            Save();
            OnXpChanged?.Invoke(_save.xp, XpForNext);
        }

        // ---------- المكافآت ----------

        public Reward RewardFor(int level)
        {
            foreach (var r in _save.rewards) if (r.level == level) return r;
            return null;
        }

        public bool Claim(int level)
        {
            var r = RewardFor(level);
            if (r == null) { Debug.Log($"REWARD reject=unknown level={level}"); return false; }
            if (r.claimed) { Debug.Log($"REWARD reject=already level={level}"); return false; }
            if (level > _save.level) { Debug.Log($"REWARD reject=locked level={level} current={_save.level}"); return false; }
            GrantInternal(r, "manual");
            return true;
        }

        void GrantInternal(Reward r, string via)
        {
            r.claimed = true;
            _save.coins += r.coins;
            Save();
            Debug.Log($"REWARD level={r.level} coins={r.coins} item={r.itemId} count={r.itemCount} claimed=1 via={via} total_coins={_save.coins}");
            OnCoinsChanged?.Invoke(_save.coins);
        }

        public List<Reward> Claimable()
        {
            var list = new List<Reward>();
            foreach (var r in _save.rewards)
                if (!r.claimed && r.level <= _save.level) list.Add(r);
            return list;
        }

        public int AddCoins(int amount, string reason = "")
        {
            if (amount == 0) return _save.coins;
            _save.coins = Mathf.Max(0, _save.coins + amount);
            Save();
            Debug.Log($"COINS add={amount} total={_save.coins} reason={reason}");
            OnCoinsChanged?.Invoke(_save.coins);
            return _save.coins;
        }

        public string Summary()
        {
            var s = $"level={_save.level} xp={_save.xp}/{XpForNext} coins={_save.coins} claimable={Claimable().Count}";
            Debug.Log($"PROGRESS_STATE {s}");
            return s;
        }
    }
}
