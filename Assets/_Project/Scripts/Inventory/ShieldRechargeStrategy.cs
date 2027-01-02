// PATH: Assets/_Project/Scripts/Inventory/ShieldRechargeStrategy.cs
// شحن الدرع — بندين كانوا ناقصين:
//   خلية الدرع   25 في 2.5 ثانية
//   بطارية الدرع  كامل (100) في 5 ثواني
//
// نفس الـHealingController — الفرق في الأرقام بس. عشان كده استراتيچي منفصل مش كود منفصل.

using UnityEngine;
using Reshyl.Inventory;

namespace Awlamy.Inventory
{
    [CreateAssetMenu(menuName = "Awlamy/Inventory/Shield Recharge", fileName = "ShieldRechargeStrategy")]
    public class ShieldRechargeStrategy : UsageStrategy
    {
        [Tooltip("كام درع بيرجّع. 0 = يرجّع للكامل (البطارية)")]
        public int shieldAmount = 25;

        [Tooltip("ثواني الشحن. الخلية 2.5 · البطارية 5")]
        public float castSeconds = 2.5f;

        public override bool CanUse(GameObject user, Item item)
        {
            if (user == null) return false;

            var heal = user.GetComponent<Player.HealingController>();
            if (heal == null || heal.IsHealing) return false;

            var state = user.GetComponent<PlayerStateMachine>();
            if (state == null || state.IsDead || state.IsDowned) return false;

            var armor = user.GetComponent<ArmorSystem>();
            if (armor == null) return false;

            int amount = shieldAmount > 0 ? shieldAmount : armor.MaxArmor;
            return armor.Armor < armor.MaxArmor && (armor.MaxArmor - armor.Armor) >= Mathf.Min(amount, 1);
        }

        public override void Use(GameObject user, Item item)
        {
            if (!CanUse(user, item)) return;

            var armor = user.GetComponent<ArmorSystem>();
            int amount = shieldAmount > 0 ? shieldAmount : armor.MaxArmor;

            var heal = user.GetComponent<Player.HealingController>();
            heal.CmdStartHeal(item.id, 0, castSeconds, 0, amount);

            Debug.Log($"SHIELD_USE item={item.id} amount={amount} seconds={castSeconds:F1} armor={armor.Armor}/{armor.MaxArmor}");
        }
    }
}
