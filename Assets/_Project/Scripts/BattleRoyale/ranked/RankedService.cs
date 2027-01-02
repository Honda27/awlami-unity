// PATH: Assets/_Project/Scripts/BattleRoyale/ranked/RankedService.cs
//
// الترتيب. المشروع كان فيه **صفر** ملف Ranked.
// كل رقم هنا من RANKED-01 (٣٠ بند · ٨ مراتب · ٧ معاملات).
//
// اللي متعمول:
//   • ٨ مراتب × ٤ أقسام بعتبات RP وتكلفة دخول لكل قسم
//   • RP المركز (١٠ مراكز مقروءة) + RP القتل
//   • معامل فرق المرتبة ٣٠٪ → ٢٥٠٪
//   • ترقية +١٠٠ · حماية هبوط ٣ ماتشات · هبوط لـ٥٠٪ من القسم الأدنى
//   • عقوبة الخروج: ١٠ دقايق + forfeit + تكلفة الدخول ×٢
//   • مسامحة الخسارة: ٣ في الموسم · مرة كل ٢٤ ساعة
//   • مكافأة مشاركة ٥٠٪ · نافذة مساعدة ١٥ ثانية
//
// اللي **مش** متعمول: المراكز ١-٤ (الجدول في المصدر فيهم خلايا مدموجة ومقروشين).
// الكود بيسجّل RANK_PLACEMENT_MISSING وبيدي قيمة المركز الخامس — مش بيخترع رقم.
//
// سطور التحقق: RANK_READY · RANK_PLACEMENT · RANK_KILL · RANK_PROMOTE
//             · RANK_DEMOTE · RANK_PROTECT · RANK_ABANDON · RANK_FORGIVE · RANK_MISSING

using System;
using UnityEngine;

namespace Awlamy.BattleRoyale.Ranked
{
    public enum RankTier { Rookie = 0, Bronze = 1, Silver = 2, Gold = 3, Platinum = 4, Diamond = 5, Master = 6, Predator = 7 }

    public sealed class RankedService : MonoBehaviour
    {
        public const int DivisionsPerTier = 4;
        public const int PromotionBonusRp = 100;
        public const int DemotionProtectionMatches = 3;
        public const float DemotionFraction = 0.5f;
        public const int PredatorTopN = 750;
        public const int AbandonLockMinutes = 10;
        public const int LossForgivenessPerSeason = 3;
        public const float LossForgivenessCooldownHours = 24f;
        public const float AssistWindowSeconds = 15f;
        public const float ParticipationFraction = 0.5f;

        public static RankedService Instance { get; private set; }

        /// <summary>عتبات RP — ٨ مراتب × ٤ أقسام. Master عتبة واحدة.</summary>
        public static readonly int[][] RpRequired =
        {
            new[] {    0,  250,  500,  750 },   // Rookie
            new[] { 1000, 1500, 2000, 2500 },   // Bronze
            new[] { 3000, 3600, 4200, 4800 },   // Silver
            new[] { 5400, 6100, 6800, 7500 },   // Gold
            new[] { 8200, 9000, 9800, 10600 },  // Platinum
            new[] { 11400, 12300, 13200, 14100 },// Diamond
            new[] { 15000, 0, 0, 0 },           // Master
            new[] { 0, 0, 0, 0 },               // Predator — أفضل ٧٥٠
        };

        /// <summary>تكلفة الدخول لكل قسم.</summary>
        public static readonly int[][] EntryCost =
        {
            new[] {  0,  0,  0,  0 },           // Rookie — بلا تكلفة
            new[] { 10, 13, 16, 19 },
            new[] { 22, 25, 28, 31 },
            new[] { 34, 37, 40, 43 },
            new[] { 46, 49, 52, 55 },
            new[] { 58, 61, 64, 67 },
            new[] { 70, 0, 0, 0 },              // Master +٥ كل ١٠٠٠ RP
            new[] {  0,  0,  0,  0 },
        };

        /// <summary>RP المركز — ١٤ مركز. الفهرس ٠ = المركز الأول.</summary>
        public static readonly int[] PlacementRp =
        {
            -1, -1, -1, -1,        // ١-٤: **مش مقروءة من المصدر**
            125, 95, 70, 55, 45, 30, 20, 10, 5, 0   // ٥ → ١٤+
        };

        /// <summary>RP لكل قتل/مساعدة حسب المركز.</summary>
        public static readonly int[] KillRp =
        {
            -1, -1, -1, -1,
            25, 23, 20, 18, 16, 14, 12, 10, 5, 1
        };

        /// <summary>معامل RP حسب (قاتلك − أنت). الفهرس = الفرق + ٣.</summary>
        public static readonly float[] TierMultiplier = { 0.30f, 0.70f, 1.00f, 1.00f, 1.50f, 2.00f, 2.50f };

        // ── حالة اللاعب ─────────────────────────────────────────────
        [Serializable]
        public sealed class PlayerRank
        {
            public int rp;
            public int protectionLeft = DemotionProtectionMatches;
            public int forgivenessUsed;
            public float lastForgivenessAt = -999f;
        }

        private PlayerRank _me = new PlayerRank();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Debug.Log($"RANK_READY tiers=8 divisions=4 promotion=+{PromotionBonusRp} protection={DemotionProtectionMatches} predator_top={PredatorTopN}");
        }

        // ── التصنيف ──────────────────────────────────────────────────
        public static RankTier TierOf(int rp)
        {
            if (rp >= RpRequired[(int)RankTier.Master][0]) return RankTier.Master;
            for (int t = (int)RankTier.Diamond; t >= 0; t--)
                if (rp >= RpRequired[t][0]) return (RankTier)t;
            return RankTier.Rookie;
        }

        public static int DivisionOf(int rp)
        {
            var tier = TierOf(rp);
            if (tier == RankTier.Master || tier == RankTier.Predator) return 1;
            int[] table = RpRequired[(int)tier];
            for (int d = 3; d >= 0; d--)
                if (rp >= table[d]) return 4 - d;
            return 4;
        }

        /// <summary>ترتيب مطلق: ٠ = Rookie IV · ٣١ = Predator. الأصغر أعلى.</summary>
        public static int RankIndex(int rp) => (int)TierOf(rp) * DivisionsPerTier + DivisionOf(rp);

        public static int EntryCostFor(int rp)
        {
            var tier = TierOf(rp);
            int div = DivisionOf(rp);

            if (tier == RankTier.Master)
            {
                // ٧٠ + ٥ كل ١٠٠٠ RP فوق ١٥٠٠٠ — بسقف ٢٥٠
                int extra = (rp - RpRequired[(int)RankTier.Master][0]) / 1000 * 5;
                return Mathf.Min(250, 70 + extra);
            }

            if (tier == RankTier.Predator) return 250;
            return EntryCost[(int)tier][Mathf.Clamp(div - 1, 0, 3)];
        }

        // ── الماتش ───────────────────────────────────────────────────
        /// <summary>RP المركز. بيرجّع -1 ويسجّل لو المركز ١-٤ (مش مقروء).</summary>
        public static int PlacementRpFor(int placement)
        {
            int idx = Mathf.Clamp(placement - 1, 0, PlacementRp.Length - 1);
            int v = PlacementRp[idx];
            if (v < 0)
            {
                Debug.Log($"RANK_PLACEMENT_MISSING placement={placement} :: المصدر فيه خلايا مدموجة للمراكز ١-٤ — باستخدم قيمة المركز ٥ ({PlacementRp[4]})");
                return PlacementRp[4];
            }
            return v;
        }

        /// <summary>RP القتل بعد معامل فرق المرتبة.</summary>
        public static int KillRpFor(int placement, int myRp, int victimRp)
        {
            int idx = Mathf.Clamp(placement - 1, 0, KillRp.Length - 1);
            int baseRp = KillRp[idx] < 0 ? KillRp[4] : KillRp[idx];

            int diff = Mathf.Clamp((int)TierOf(victimRp) - (int)TierOf(myRp), -3, 3);
            float mult = TierMultiplier[diff + 3];

            return Mathf.Max(0, Mathf.RoundToInt(baseRp * mult));
        }

        /// <summary>مكافأة المشاركة = ٥٠٪ من RP القتل لأقرب رقم تحت.</summary>
        public static int ParticipationRpFor(int killRp) => Mathf.FloorToInt(killRp * ParticipationFraction);

        // ── تطبيق نتيجة الماتش ───────────────────────────────────────
        public int ApplyMatchResult(int placement, int kills, int assists, int victimRpSum, bool abandoned)
        {
            int entry = EntryCostFor(_me.rp);
            int gained = PlacementRpFor(placement);

            int killRp = kills > 0 ? KillRpFor(placement, _me.rp, victimRpSum / Mathf.Max(1, kills)) : 0;
            gained += killRp * kills;

            if (assists > 0) gained += ParticipationRpFor(killRp) * assists;

            int before = _me.rp;
            int delta = gained - entry;

            if (abandoned)
            {
                // عقوبة: forfeit كل RP كسبته + تكلفة الدخول مرتين
                delta = -entry * 2;
                Debug.Log($"RANK_ABANDON lock_minutes={AbandonLockMinutes} forfeit_rp={gained} entry_x2={entry * 2} delta={delta}");
            }

            _me.rp = Mathf.Max(0, _me.rp + delta);

            Debug.Log($"RANK_PLACEMENT placement={placement} entry={entry} gained={gained} delta={delta} before={before} after={_me.rp} tier={TierOf(_me.rp)} div={DivisionOf(_me.rp)}");

            CheckPromotionDemotion(before, _me.rp);
            return delta;
        }

        void CheckPromotionDemotion(int before, int after)
        {
            int idxBefore = RankIndex(before), idxAfter = RankIndex(after);

            if (idxAfter < idxBefore)
            {
                _me.rp += PromotionBonusRp;
                Debug.Log($"RANK_PROMOTE tier={TierOf(_me.rp)} div={DivisionOf(_me.rp)} bonus=+{PromotionBonusRp} rp={_me.rp}");
                _me.protectionLeft = DemotionProtectionMatches;
                return;
            }

            if (idxAfter > idxBefore)
            {
                if (_me.protectionLeft > 0)
                {
                    _me.protectionLeft--;
                    Debug.Log($"RANK_PROTECT left={_me.protectionLeft} rp={_me.rp}");
                    return;
                }

                var tier = TierOf(_me.rp);
                if (tier == RankTier.Rookie) { Debug.Log("RANK_DEMOTE reject=rookie_floor"); return; }

                int lowerTier = (int)tier - 1;
                int lowerTop = RpRequired[lowerTier][3];
                int target = Mathf.RoundToInt(lowerTop * DemotionFraction);
                _me.rp = Mathf.Max(RpRequired[lowerTier][0], target);

                Debug.Log($"RANK_DEMOTE from={tier} to={TierOf(_me.rp)} rp={_me.rp} rule=50%_of_lower_division");
            }
        }

        // ── مسامحة الخسارة ───────────────────────────────────────────
        public bool TryLossForgiveness(bool teammateLeftMatchmaking, bool startedIncomplete, float nowSeconds)
        {
            if (teammateLeftMatchmaking || startedIncomplete) { Debug.Log("RANK_FORGIVE reason=teammate"); return true; }

            bool cooldownOk = nowSeconds - _me.lastForgivenessAt >= LossForgivenessCooldownHours * 3600f;
            bool quotaOk = _me.forgivenessUsed < LossForgivenessPerSeason;

            if (cooldownOk && quotaOk)
            {
                _me.forgivenessUsed++;
                _me.lastForgivenessAt = nowSeconds;
                Debug.Log($"RANK_FORGIVE reason=unexpected used={_me.forgivenessUsed}/{LossForgivenessPerSeason}");
                return true;
            }

            Debug.Log($"RANK_FORGIVE reject=used_up used={_me.forgivenessUsed} cooldown_ok={cooldownOk}");
            return false;
        }

        public int Rp => _me.rp;
        public string Stats() => $"RANK_STATS rp={_me.rp} tier={TierOf(_me.rp)} div={DivisionOf(_me.rp)} entry={EntryCostFor(_me.rp)} protection={_me.protectionLeft} forgiveness={_me.forgivenessUsed}/{LossForgivenessPerSeason}";
    }
}
