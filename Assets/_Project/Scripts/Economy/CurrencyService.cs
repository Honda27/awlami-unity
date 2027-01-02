// PATH: Assets/_Project/Scripts/Economy/CurrencyService.cs
//
// العملات. المشروع كان فيه **محفظة واحدة** (رقم واحد) — والمرجع فيه **٥ عملات أساسية + ٧ عملات أحداث**.
// كل رقم هنا من CURRENCY-01 (٣٠ بند).
//
// اللي متعمول:
//   • ٥ عملات أساسية بأسعارها
//   • Legend Tokens: ٦٠٠ لكل ليفل بداية من ليفل ٤ · ليجند بـ١٢٬٠٠٠
//   • Apex Coins: ليجند ٧٥٠ · باك ١٠٠ · أسطوري ١٬٨٠٠ …
//   • Crafting Metals: ٣٠/٦٠/١٦٠/٤٠٠/٨٠٠/١٬٢٠٠/٢٬٤٠٠ · المكرر = ٥٠٪ · سقف الموسم ١٬٢٠٠
//   • Heirloom: أقل من ١٪ لكل باك · **ضمان عند ٥٠٠ باك**
//   • رول التحدي اليومي: ٠ → ٢٠٠ → ٥٠٠ → ١٬٠٠٠
//   • ٧ عملات أحداث — كل واحدة مقيّدة بحدثها
//
// سطور التحقق: CUR_READY · CUR_GRANT · CUR_SPEND · CUR_DUP_METAL
//             · CUR_HEIRLOOM · CUR_PITY · CUR_REROLL · CUR_EVENT_SCOPE

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.Economy
{
    public enum Currency { ApexCoins = 0, CraftingMetals = 1, LegendTokens = 2, HeirloomShards = 3, ExoticShards = 4 }

    /// <summary>عملات الأحداث السبعة — كل واحدة بتشتغل جوه حدثها بس.</summary>
    public enum EventCurrency { Crowns = 0, Nodes = 1, CamoChips = 2, Reputation = 3, BountyBucks = 4, Status = 5, Honor = 6 }

    public sealed class CurrencyService : MonoBehaviour
    {
        // ── أسعار Apex Coins ─────────────────────────────────────────
        public const int LegendCoinPrice = 750;
        public const int ApexPackCoins = 100;
        public const int EventPackCoins = 500;
        public const int ThematicPackCoins = 400;
        public const int EventPackCoins2 = 700;
        public const int LegendarySkinCoins = 1800;
        public const int LegendaryCharmCoins = 700;
        public const int EpicSkinCoins = 1000;
        public const int EpicCharmCoins = 500;
        public const int RareSkinCoins = 500;

        // ── أسعار Crafting Metals ────────────────────────────────────
        public const int MetalCommon = 30;
        public const int MetalRare = 60;
        public const int MetalRareHigh = 160;
        public const int MetalEpic = 400;
        public const int MetalEpicHigh = 800;
        public const int MetalLegendary = 1200;
        public const int MetalLegendaryHigh = 2400;
        public const float DuplicateFraction = 0.5f;     // المكرر = نص سعره
        public const int SeasonMetalCap = 1200;          // سقف الباس

        // ── Legend Tokens ────────────────────────────────────────────
        public const int TokensPerLevel = 600;
        public const int TokensFirstLevel = 4;           // أول ٣ ليفلز بلا توكن
        public const int LegendTokenPrice = 12000;
        public const int LegendaryRecolorTokens = 10500;

        // ── رول التحدي اليومي ────────────────────────────────────────
        public static readonly int[] RerollCost = { 0, 200, 500, 1000 };

        // ── Heirloom ─────────────────────────────────────────────────
        public const float HeirloomChance = 0.01f;       // أقل من ١٪
        public const int HeirloomShardsPerDrop = 150;
        public const int HeirloomPityPacks = 500;
        public const int HeirloomEventPieces = 24;

        public static CurrencyService Instance { get; private set; }

        // الرصيد محلي للعرض — الحقيقة على السيرفر في ناكاما
        private readonly Dictionary<Currency, int> _balance = new Dictionary<Currency, int>();
        private readonly Dictionary<EventCurrency, int> _event = new Dictionary<EventCurrency, int>();

        private int _packsSinceHeirloom;
        private int _seasonMetal;
        private int _rerollsToday;
        private int _lastRerollDay = -1;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            foreach (Currency c in Enum.GetValues(typeof(Currency))) _balance[c] = 0;
            foreach (EventCurrency c in Enum.GetValues(typeof(EventCurrency))) _event[c] = 0;

            Debug.Log($"CUR_READY currencies=5 event_currencies=7 legend_coins={LegendCoinPrice} legend_tokens={LegendTokenPrice} pity={HeirloomPityPacks}");
        }

        public int Of(Currency c) => _balance.TryGetValue(c, out int v) ? v : 0;
        public int OfEvent(EventCurrency c) => _event.TryGetValue(c, out int v) ? v : 0;

        // ── المنح ────────────────────────────────────────────────────
        public void Grant(Currency c, int amount, string reason)
        {
            if (amount <= 0) return;

            // سقف معدن الموسم — من الباس
            if (c == Currency.CraftingMetals)
            {
                int room = Mathf.Max(0, SeasonMetalCap - _seasonMetal);
                if (room <= 0) { Debug.Log($"CUR_GRANT reject=season_cap currency={c} reason={reason}"); return; }
                amount = Mathf.Min(amount, room);
                _seasonMetal += amount;
            }

            _balance[c] = Of(c) + amount;
            Debug.Log($"CUR_GRANT currency={c} amount={amount} balance={_balance[c]} reason={reason}");
        }

        /// <summary>توكن الليجند: ٦٠٠ لكل ليفل بداية من ٤.</summary>
        public void GrantLevelTokens(int newLevel)
        {
            if (newLevel < TokensFirstLevel)
            {
                Debug.Log($"CUR_GRANT reject=before_level_{TokensFirstLevel} level={newLevel}");
                return;
            }
            Grant(Currency.LegendTokens, TokensPerLevel, $"level_{newLevel}");
        }

        // ── الصرف ────────────────────────────────────────────────────
        public bool Spend(Currency c, int amount, string what)
        {
            if (amount <= 0) return false;
            if (Of(c) < amount) { Debug.Log($"CUR_SPEND reject=insufficient currency={c} need={amount} have={Of(c)} what={what}"); return false; }

            _balance[c] = Of(c) - amount;
            Debug.Log($"CUR_SPEND currency={c} amount={amount} balance={_balance[c]} what={what}");
            return true;
        }

        /// <summary>المكرر بيتحول معدن = نص سعره الأصلي.</summary>
        public void DuplicateToMetal(int originalMetalValue, string itemId)
        {
            int refund = Mathf.RoundToInt(originalMetalValue * DuplicateFraction);
            Debug.Log($"CUR_DUP_METAL item={itemId} original={originalMetalValue} refund={refund} rate={DuplicateFraction:P0}");
            Grant(Currency.CraftingMetals, refund, $"duplicate:{itemId}");
        }

        // ── Heirloom ─────────────────────────────────────────────────
        /// <summary>فتح باك. الضمان عند ٥٠٠ باك مهما كان الاحتمال.</summary>
        public bool OpenPack(System.Random rng = null)
        {
            _packsSinceHeirloom++;
            var r = rng ?? new System.Random();
            bool hit = r.NextDouble() < HeirloomChance;

            if (!hit && _packsSinceHeirloom >= HeirloomPityPacks)
            {
                hit = true;
                Debug.Log($"CUR_PITY packs={_packsSinceHeirloom} :: الضمان اشتغل");
            }

            if (!hit) return false;

            Grant(Currency.HeirloomShards, HeirloomShardsPerDrop, "heirloom_pack");
            Debug.Log($"CUR_HEIRLOOM packs={_packsSinceHeirloom} shards={HeirloomShardsPerDrop} balance={Of(Currency.HeirloomShards)}");
            _packsSinceHeirloom = 0;
            return true;
        }

        // ── رول التحدي اليومي ────────────────────────────────────────
        public bool RerollDailyChallenge(int todayIndex)
        {
            if (todayIndex != _lastRerollDay) { _lastRerollDay = todayIndex; _rerollsToday = 0; }

            int idx = Mathf.Clamp(_rerollsToday, 0, RerollCost.Length - 1);
            int cost = RerollCost[idx];

            if (cost > 0 && !Spend(Currency.LegendTokens, cost, "daily_reroll")) return false;

            _rerollsToday++;
            Debug.Log($"CUR_REROLL n={_rerollsToday} cost={cost} next={(RerollCost[Mathf.Clamp(_rerollsToday, 0, RerollCost.Length - 1)])}");
            return true;
        }

        // ── عملات الأحداث ────────────────────────────────────────────
        /// <summary>عملة الحدث بتشتغل جوه حدثها بس — بترفض لو الحدث مش مفتوح.</summary>
        public void GrantEvent(EventCurrency c, int amount, string activeEventId)
        {
            if (string.IsNullOrEmpty(activeEventId)) { Debug.Log($"CUR_EVENT_SCOPE reject=no_event currency={c}"); return; }
            if (!IsCurrencyOfEvent(c, activeEventId)) { Debug.Log($"CUR_EVENT_SCOPE reject=wrong_event currency={c} event={activeEventId}"); return; }

            _event[c] = OfEvent(c) + amount;
            Debug.Log($"CUR_EVENT_GRANT currency={c} amount={amount} event={activeEventId} balance={_event[c]}");
        }

        static bool IsCurrencyOfEvent(EventCurrency c, string eventId)
        {
            switch (c)
            {
                case EventCurrency.Crowns: return eventId == "iron_crown";
                case EventCurrency.Nodes: return eventId == "neon_network";
                case EventCurrency.CamoChips: return eventId == "post_malone";
                case EventCurrency.Reputation: return eventId == "shadow_society";
                case EventCurrency.BountyBucks: return eventId == "space_hunt";
                case EventCurrency.Status: return eventId == "haute_shot";
                case EventCurrency.Honor: return eventId == "galactic_games";
                default: return false;
            }
        }

        // ── موسم جديد ────────────────────────────────────────────────
        public void OnSeasonStart()
        {
            _seasonMetal = 0;
            _packsSinceHeirloom = 0;
            _rerollsToday = 0;
            _lastRerollDay = -1;
            foreach (EventCurrency c in Enum.GetValues(typeof(EventCurrency))) _event[c] = 0;
            Debug.Log("CUR_SEASON_RESET metal_cap=0 event_currencies=0");
        }

        public string Stats() =>
            $"CUR_STATS coins={Of(Currency.ApexCoins)} metal={Of(Currency.CraftingMetals)}/{SeasonMetalCap} tokens={Of(Currency.LegendTokens)} heirloom={Of(Currency.HeirloomShards)} exotic={Of(Currency.ExoticShards)} packs_to_pity={HeirloomPityPacks - _packsSinceHeirloom}";
    }
}
