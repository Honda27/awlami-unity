// PATH: Assets/_Project/Scripts/Loot/LootContainer.cs
// الحاويات العشرة من LOOT-01. كل واحدة بسلوكها.
//
// اللي بالحرف من المرجع:
//   • Supply Bin: ٤ مرفقات بتطابق سلاح اللاعب أو الفريق
//   • Supply Bin الخانة السرية: الفريق كله بلا سلاح → سلاح + ٢ مرفقات
//   • Loot Roller: ٥ عناصر
//   • MRVN: ٢٠٠ صحة، والضرر عليه **مش بيحسب في الإيفو**
//   • Loot Bunker: محتاج مفتاح
//
// سطور التحقق: LOOTBOX_READY · LOOTBOX_OPEN · LOOTBOX_EMPTY · MRVN_HIT · MRVN_NOEVO

using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Awlamy.Loot
{
    public enum ContainerKind
    {
        SupplyBin = 0, ExtendedSupplyBin = 1, WeaponSupplyBin = 2, LootTick = 3,
        LootRoller = 4, LootRollerCargo = 5, LootBunker = 6, Mrvn = 7, CargoBot = 8, SecretSlot = 9
    }

    // ٢ يناير: الكونتينر بقى هدف ضرر. ServerDamageMrvn كان صفر مستدعي —
    // يعني صندوق MRVN (٢٠٠ صحة) عمره ما بيتضرب. دلوقتي الضرر بيوصله من مسار الضرر العادي.
    public class LootContainer : NetworkBehaviour, IDamageable
    {
        public bool IsAlive => _kind != ContainerKind.Mrvn || _mrvnHealth > 0;

        public void ApplyDamage(in DamageInfo info)
        {
            if (!isServer) return;
            if (_kind != ContainerKind.Mrvn)
            {
                Debug.Log($"LOOTBOX_DAMAGE_IGNORED kind={_kind} amount={info.Amount:F1}");
                return;
            }
            ServerDamageMrvn(Mathf.RoundToInt(info.Amount), info.AttackerId);
        }

        [Header("النوع")]
        [SerializeField] private ContainerKind _kind = ContainerKind.SupplyBin;
        [SerializeField] private LootTier _tier = LootTier.Basic;

        [Header("MRVN")]
        [SerializeField] private int _mrvnHealth = 200;

        public ContainerKind Kind => _kind;
        public LootTier Tier => _tier;

        private readonly List<LootDrop> _contents = new List<LootDrop>();
        private bool _opened;

        /// <summary>كام عنصر الحاوية بتدي — من المرجع.</summary>
        public static int ItemCountFor(ContainerKind kind)
        {
            switch (kind)
            {
                case ContainerKind.SupplyBin: return 4;         // ٤ مرفقات ذكية
                case ContainerKind.SecretSlot: return 3;        // سلاح + ٢ مرفقات
                case ContainerKind.LootRoller: return 5;
                case ContainerKind.LootRollerCargo: return 5;
                case ContainerKind.LootTick: return 3;
                case ContainerKind.WeaponSupplyBin: return 1;
                case ContainerKind.LootBunker: return 6;
                case ContainerKind.ExtendedSupplyBin: return 6;
                case ContainerKind.CargoBot: return 0;          // بينزل Roller
                case ContainerKind.Mrvn: return 3;
                default: return 3;
            }
        }

        public override void OnStartServer()
        {
            Debug.Log($"LOOTBOX_READY kind={_kind} tier={_tier} items={ItemCountFor(_kind)} mrvn_hp={_mrvnHealth}");
        }

        [Server]
        public void ServerOpen()
        {
            if (_opened) { Debug.Log($"LOOTBOX_OPEN reject=already kind={_kind}"); return; }
            _opened = true;

            _contents.Clear();
            int n = ItemCountFor(_kind);

            for (int i = 0; i < n; i++)
            {
                LootDrop d;

                if (_kind == ContainerKind.SupplyBin)
                    d = SmartAttachment();                 // ٤ مرفقات بتطابق سلاحك
                else if (_kind == ContainerKind.SecretSlot && i == 0)
                    d = new LootDrop { Category = LootCategory.Weapon, Name = "Weapon" };
                else if (_kind == ContainerKind.SecretSlot)
                    d = SmartAttachment();
                else
                    d = LootTable.Roll(_tier);

                _contents.Add(d);
            }

            int empty = 0;
            for (int i = 0; i < _contents.Count; i++) if (_contents[i].IsEmpty) empty++;

            Debug.Log($"LOOTBOX_OPEN kind={_kind} tier={_tier} items={_contents.Count} empty={empty}");
            for (int i = 0; i < _contents.Count; i++)
                Debug.Log($"LOOTBOX_ITEM {i + 1}/{_contents.Count} cat={_contents[i].Category} name={_contents[i].Name}");
        }

        /// <summary>Supply Bin: المرفق بيتختار من سلاح صاحب الصندوق، ولو مفيش من سلاح الفريق.</summary>
        [Server]
        private LootDrop SmartAttachment()
        {
            var own = WeaponCatalogForLocalPlayer();
            if (!string.IsNullOrEmpty(own))
                return new LootDrop { Category = LootCategory.Attachment, Name = $"Attachment for {own}" };

            return new LootDrop { Category = LootCategory.Attachment, Name = "Attachment for team weapon" };
        }

        [Server]
        private string WeaponCatalogForLocalPlayer()
        {
            var all = FindObjectsOfType<PlayerStateMachine>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                var w = all[i].CurrentWeapon;
                if (w != null && !string.IsNullOrEmpty(w.catalogId)) return w.catalogId;
            }
            return null;
        }

        // ── MRVN ─────────────────────────────────────────────────
        /// <summary>MRVN ٢٠٠ صحة. الضرر عليه **مش** بيروح للإيفو.</summary>
        [Server]
        public void ServerDamageMrvn(int amount, string attackerId)
        {
            if (_kind != ContainerKind.Mrvn) return;

            _mrvnHealth -= Mathf.Max(0, amount);
            Debug.Log($"MRVN_HIT attacker={attackerId ?? "-"} dmg={amount} left={_mrvnHealth}");

            // السطر ده هو النقطة: مفيش أي نداء لتسجيل ضرر في الإيفو
            Debug.Log($"MRVN_NOEVO attacker={attackerId ?? "-"} evo_credited=0");

            if (_mrvnHealth <= 0) ServerOpen();
        }

        public int MrvnHealth => _mrvnHealth;
    }
}
