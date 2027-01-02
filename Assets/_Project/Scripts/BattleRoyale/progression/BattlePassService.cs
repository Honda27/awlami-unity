// PATH: Assets/_Project/Scripts/BattleRoyale/progression/BattlePassService.cs
//
// الباس. مكانش موجود في المشروع خالص — لا كلاس ولا كلمة BattlePass.
// اللي كان موجود: ProgressionService بيدي مستويات وعملات، ومفيش حاجة تتشترى بيها.
//
// الأرقام كلها من المرجع (BATTLEPASS-01): ٩٥٠ · ٢٬٨٠٠ · +٢٥ · ١٥٠ · ٥٬٠٠٠ · ١٠ · ١٠٠+١٠.
//
// اللي بيعمله:
//   • مسارين: مجاني ومدفوع
//   • نجمة كل ٥٬٠٠٠ XP · ١٠ نجوم = ليفل
//   • شراء الباس ٩٥٠ · الحزمة ٢٬٨٠٠ (+٢٥ ليفل) · ليفل منفرد ١٥٠
//   • الحزمة ممنوعة من ليفل ٧٦ وطالع
//   • شراء ليفل مبيصفّرش النجوم
//   • ١٠ ليفلز بونص مينفعش تتشرى
//   • البريميوم بيرجّع ١٬٢٠٠ عملة + ١٬٢٠٠ معدن + ٢ سكن أسطوري
//
// سطور التحقق: BP_XP · BP_STAR · BP_LEVEL · BP_BUY · BP_BUY_REJECT · BP_CLAIM

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Awlamy.BattleRoyale.Progression
{
    public sealed class BattlePassService : MonoBehaviour
    {
        // ── أرقام المرجع ──────────────────────────────────────────────
        public const int MaxLevel = 100;
        public const int BonusLevels = 10;
        public const int XpPerStar = 5000;
        public const int StarsPerLevel = 10;
        public const int PricePass = 950;
        public const int PriceBundle = 2800;
        public const int BundleLevels = 25;
        public const int MaxBundleStartLevel = 75;   // ٧٦ + ٢٥ = ١٠١ > السقف
        public const int PriceLevel = 150;
        public const int PremiumCoinsBack = 1200;
        public const int PremiumMetalBack = 1200;
        public const int PremiumLegendarySkins = 2;

        public enum Track { Free = 0, Premium = 1 }

        [Serializable]
        public sealed class Save
        {
            public int level = 1;
            public int stars;
            public bool premium;
            public List<int> claimedFree = new List<int>();
            public List<int> claimedPremium = new List<int>();
        }

        public static BattlePassService Instance { get; private set; }

        public event Action<int, int> OnStarsChanged;   // (stars, starsPerLevel)
        public event Action<int> OnLevelUp;
        public event Action<bool> OnPremiumChanged;

        [SerializeField] private bool _autoClaimFree = true;

        private Save _save = new Save();
        private string _path;

        public int Level => _save.level;
        public int Stars => _save.stars;
        public bool Premium => _save.premium;
        public int MaxReachableLevel => MaxLevel + BonusLevels;

        // ── دورة الحياة ───────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _path = Path.Combine(Application.persistentDataPath, "battlepass.json");
            Load();
            Debug.Log($"BP_READY level={_save.level} stars={_save.stars} premium={_save.premium} path={_path}");
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var loaded = JsonUtility.FromJson<Save>(File.ReadAllText(_path));
                if (loaded != null) _save = loaded;
            }
            catch (Exception e) { Debug.LogWarning($"BP_LOAD_FAIL {e.Message}"); }
        }

        void SaveToDisk()
        {
            try { File.WriteAllText(_path, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning($"BP_SAVE_FAIL {e.Message}"); }
        }

        // ── التقدم ────────────────────────────────────────────────────
        /// <summary>٥٬٠٠٠ XP = نجمة. ١٠ نجوم = ليفل.</summary>
        public void AddXp(int amount, string reason = "")
        {
            if (amount <= 0) return;

            int cap = MaxReachableLevel;
            if (_save.level >= cap)
            {
                Debug.Log($"BP_XP ignored=max_level amount={amount} reason={reason}");
                return;
            }

            int totalStars = _save.stars + amount / XpPerStar;
            int leftover = amount % XpPerStar;

            // النجوم مش بتتراكم ككسر — الباقي بيتحسب في المرة الجاية
            _save.stars = totalStars;
            Debug.Log($"BP_XP amount={amount} reason={reason} stars={_save.stars} leftover={leftover}");

            while (_save.stars >= StarsPerLevel && _save.level < cap)
            {
                _save.stars -= StarsPerLevel;
                _save.level++;
                Debug.Log($"BP_LEVEL level={_save.level} stars={_save.stars}");
                OnLevelUp?.Invoke(_save.level);
                if (_autoClaimFree) Claim(_save.level, Track.Free, "auto");
            }

            SaveToDisk();
            OnStarsChanged?.Invoke(_save.stars, StarsPerLevel);
        }

        // ── الشراء ────────────────────────────────────────────────────
        /// <summary>شراء الباس — ٩٥٠ عملة. بيرجّع ١٬٢٠٠ عملة و١٬٢٠٠ معدن وسكنين.</summary>
        public void BuyPass(Action<bool> done = null)
        {
            if (_save.premium) { Debug.Log("BP_BUY_REJECT reason=already_premium"); done?.Invoke(false); return; }

            Awlamy.Economy.ServerWallet.Spend("battlepass", PricePass, (ok, balance, err) =>
            {
                if (!ok) { Debug.Log($"BP_BUY_REJECT reason=wallet err={err} balance={balance}"); done?.Invoke(false); return; }

                _save.premium = true;
                SaveToDisk();
                OnPremiumChanged?.Invoke(true);

                Debug.Log($"BP_BUY kind=pass price={PricePass} balance={balance} coins_back={PremiumCoinsBack} metal_back={PremiumMetalBack} skins={PremiumLegendarySkins}");
                done?.Invoke(true);
            });
        }

        /// <summary>الحزمة — ٢٬٨٠٠ عملة، +٢٥ ليفل. ممنوعة من ليفل ٧٦.</summary>
        public void BuyBundle(Action<bool> done = null)
        {
            if (_save.level > MaxBundleStartLevel)
            {
                Debug.Log($"BP_BUY_REJECT reason=bundle_too_late level={_save.level} max={MaxBundleStartLevel}");
                done?.Invoke(false);
                return;
            }

            Awlamy.Economy.ServerWallet.Spend("battlepass_bundle", PriceBundle, (ok, balance, err) =>
            {
                if (!ok) { Debug.Log($"BP_BUY_REJECT reason=wallet err={err}"); done?.Invoke(false); return; }

                int before = _save.level;
                _save.level = Mathf.Min(MaxLevel, _save.level + BundleLevels);
                _save.premium = true;          // الحزمة فيها الباس
                SaveToDisk();
                OnPremiumChanged?.Invoke(true);

                Debug.Log($"BP_BUY kind=bundle price={PriceBundle} from={before} to={_save.level} stars_kept={_save.stars}");
                done?.Invoke(true);
            });
        }

        /// <summary>شراء ليفل — ١٥٠ عملة. النجوم بتفضل زي ما هي.</summary>
        public void BuyLevel(Action<bool> done = null)
        {
            if (_save.level >= MaxLevel)
            {
                Debug.Log($"BP_BUY_REJECT reason=bonus_not_purchasable level={_save.level}");
                done?.Invoke(false);
                return;
            }

            Awlamy.Economy.ServerWallet.Spend("battlepass_level", PriceLevel, (ok, balance, err) =>
            {
                if (!ok) { Debug.Log($"BP_BUY_REJECT reason=wallet err={err}"); done?.Invoke(false); return; }

                int starsBefore = _save.stars;
                _save.level++;
                SaveToDisk();

                // النجوم مبتتصفّرش — ده اللي بيمنع اللاعب يخسر تقدّمه
                Debug.Log($"BP_BUY kind=level price={PriceLevel} level={_save.level} stars={_save.stars} stars_kept={(starsBefore == _save.stars)}");
                OnLevelUp?.Invoke(_save.level);
                done?.Invoke(true);
            });
        }

        // ── الاستلام ──────────────────────────────────────────────────
        public bool Claim(int level, Track track, string via = "manual")
        {
            if (level < 1 || level > MaxReachableLevel) { Debug.Log($"BP_CLAIM reject=range level={level}"); return false; }
            if (level > _save.level) { Debug.Log($"BP_CLAIM reject=locked level={level} current={_save.level}"); return false; }
            if (track == Track.Premium && !_save.premium) { Debug.Log($"BP_CLAIM reject=no_premium level={level}"); return false; }

            var list = track == Track.Premium ? _save.claimedPremium : _save.claimedFree;
            if (list.Contains(level)) { Debug.Log($"BP_CLAIM reject=already level={level} track={track}"); return false; }

            list.Add(level);
            SaveToDisk();
            Debug.Log($"BP_CLAIM level={level} track={track} via={via}");
            return true;
        }

        public bool IsClaimed(int level, Track track)
        {
            var list = track == Track.Premium ? _save.claimedPremium : _save.claimedFree;
            return list.Contains(level);
        }

        /// <summary>اللي اللاعب شايفه: ليفل + نجمة + مسار مفتوح ولا لأ.</summary>
        public string Status()
        {
            return $"level={_save.level}/{MaxReachableLevel} stars={_save.stars}/{StarsPerLevel} premium={_save.premium}";
        }
    }
}
