// PATH: Assets/_Project/Scripts/Inventory/HealStrategy.cs
// أول تنفيذ حقيقي لـUsageStrategy في المشروع. قبل كده كان abstract ومفيش ولا واحد بيورثه.
//
// الأرقام من المرجع (موثّقة في HEALTH-MEASURE):
//   الحقنة      heal=25  seconds=4   cap=0 (بس لحد أقصى الصحة)
//   Med Kit     heal=100 seconds=8   cap=0
//   Phoenix     heal=100 seconds=10  + shield=100 (كامل)
//
// الاستخدام: اعمله asset، وحطه في خانة useStrategy بتاعة العنصر، وفعّل isUsable.

using UnityEngine;
using Reshyl.Inventory;

namespace Awlamy.Inventory
{
    [CreateAssetMenu(menuName = "Awlamy/Inventory/Heal Strategy", fileName = "HealStrategy")]
    public class HealStrategy : UsageStrategy
    {
        [Header("الشفاء")]
        [Tooltip("كام صحة بيرجّع. 0 = مش بيعالج صحة")]
        public int healAmount = 25;

        [Tooltip("كام درع بيرجّع. 0 = مش بيرجّع درع")]
        public int shieldAmount = 0;

        [Header("الوقت")]
        [Tooltip("ثواني الاستخدام. الحقنة 4 · Med Kit 8 · Phoenix 10")]
        public float castSeconds = 4f;

        [Header("سقف")]
        [Tooltip("أقصى صحة ممكن يوصلها. 0 = أقصى صحة اللاعب (100)")]
        public int healCap = 0;

        public override bool CanUse(GameObject user, Item item)
        {
            if (user == null) return false;

            var heal = user.GetComponent<Player.HealingController>();
            if (heal == null) return false;
            if (heal.IsHealing) return false;

            var state = user.GetComponent<PlayerStateMachine>();
            if (state == null || state.IsDead || state.IsDowned) return false;

            // مفيش فايدة لو الصحة كاملة والدرع كامل
            int cap = healCap > 0 ? healCap : state.MaxHP;
            bool hpFull = healAmount <= 0 || state.CurrentHP >= cap;

            var armor = user.GetComponent<ArmorSystem>();
            bool armorFull = shieldAmount <= 0 || armor == null || armor.Armor >= armor.MaxArmor;

            return !(hpFull && armorFull);
        }

        public override void Use(GameObject user, Item item)
        {
            if (!CanUse(user, item)) return;

            var heal = user.GetComponent<Player.HealingController>();
            heal.CmdStartHeal(item.id, healAmount, castSeconds, healCap, shieldAmount);

            Debug.Log($"HEAL_USE item={item.id} heal={healAmount} shield={shieldAmount} seconds={castSeconds:F1}");
        }
    }
}
