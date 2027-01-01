// Wallet.cs — محفظة واحدة. اللعب يكسب منها، والمتجر يصرف منها. مفيش محفظتين.
// قرارات التصميم:
//   • الرصيد مش ممكن يبقى سالب — أي صرف أكبر من الرصيد بيترفض ويرجع false.
//   • كل حركة بتتسجل في سجل (آخر ٥٠) بسببها ومصدرها، عشان أي رقم يبقى قابل للتفسير.
//   • الحفظ في PlayerPrefs كـJSON صغير — مفيش نظام حفظ كامل، ده المطلوب بالظبط.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.Economy
{
    public enum WalletReason { MatchReward, Kill, Placement, Purchase, Refund, Admin }

    [Serializable]
    public struct LedgerEntry
    {
        public long at;          // unix seconds
        public int delta;        // + كسب، − صرف
        public int balanceAfter;
        public WalletReason reason;
        public string note;
    }

    public static class Wallet
    {
        private const string KEY = "awlamy.wallet.v1";
        private const int MAX_LEDGER = 50;

        public static int Balance { get; private set; }
        public static event Action<int> Changed;   // الرصيد الجديد

        private static readonly List<LedgerEntry> _ledger = new List<LedgerEntry>();
        public static IReadOnlyList<LedgerEntry> Ledger => _ledger;

        private static bool _loaded;

        [Serializable]
        private class SaveData
        {
            public int balance;
            public List<LedgerEntry> ledger = new List<LedgerEntry>();
        }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            var raw = PlayerPrefs.GetString(KEY, null);
            if (string.IsNullOrEmpty(raw)) return;
            try
            {
                var s = JsonUtility.FromJson<SaveData>(raw);
                Balance = Mathf.Max(0, s.balance);
                _ledger.Clear();
                if (s.ledger != null) _ledger.AddRange(s.ledger);
            }
            catch (Exception e)
            {
                // حفظ تالف ما يضيّعش الرصيد بالسكوت — بنسجّل ونبدأ من صفر
                Debug.LogError($"[Wallet] حفظ تالف: {e.GetType().Name} — بدأنا من صفر");
            }
        }

        public static bool Spend(int amount, WalletReason reason, string note = null)
        {
            EnsureLoaded();
            if (amount <= 0) return false;
            if (Balance < amount)
            {
                Debug.Log($"GATE_WALLET spend=refused need={amount} have={Balance} reason={reason}");
                return false;
            }
            Apply(-amount, reason, note);
            return true;
        }

        /// <summary>إعلان مكافأة مقابل عملات — وحدة ZoneCoins من حساب صاحب المشروع.</summary>
        public static void EarnFromRewardedAd(int amount = 50)
        {
            Awlamy.Ads.AdsController.ShowRewarded("ZoneCoins", () =>
                Earn(amount, WalletReason.MatchReward, "rewarded_ad"));
        }

        public static void Earn(int amount, WalletReason reason, string note = null)
        {
            EnsureLoaded();
            if (amount <= 0) return;
            Apply(amount, reason, note);
        }

        private static void Apply(int delta, WalletReason reason, string note)
        {
            Balance = Mathf.Max(0, Balance + delta);
            _ledger.Insert(0, new LedgerEntry
            {
                at = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                delta = delta,
                balanceAfter = Balance,
                reason = reason,
                note = note ?? ""
            });
            if (_ledger.Count > MAX_LEDGER) _ledger.RemoveRange(MAX_LEDGER, _ledger.Count - MAX_LEDGER);

            Save();
            Changed?.Invoke(Balance);
            Debug.Log($"GATE_WALLET delta={delta} balance={Balance} reason={reason} note={note}");
        }

        public static void Save()
        {
            var s = new SaveData { balance = Balance, ledger = _ledger };
            PlayerPrefs.SetString(KEY, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        // للسيرفر: مكافأة الماتش بقت قاعدة واحدة، مش أرقام مبثوثة في الكود
        public static int RewardForMatch(int placement, int kills)
        {
            int baseReward = 50;
            int perKill = 10;
            int placementBonus = Mathf.Max(0, 100 - placement * 10); // الأول ١٠٠، العاشر ٠
            return baseReward + kills * perKill + placementBonus;
        }
    }
}
