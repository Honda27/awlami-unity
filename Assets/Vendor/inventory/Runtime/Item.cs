// 2027-01-01: Reshyl.Stats مش في الريبو ولا في أي DLL — المواضع اللي بتستعمله متعطّلة بـguard، والملفات مكانها.
#if AWLAMI_RESHYL_STATS_PRESENT
using Reshyl.Stats;
#endif
using System.Collections.Generic;
using UnityEngine;

namespace Reshyl.Inventory
{
    [CreateAssetMenu(menuName = "Inventory/Item")]
    public class Item : ScriptableObject
    {
        [Header("Meta Data")]
        public string id = "item-id";
        public string displayName = "Item Name";
        [TextArea] public string description;
        public Sprite icon;
        public Color color = Color.white;

        [Header("Properties")]
#if AWLAMI_RESHYL_STATS_PRESENT
        [SerializeField] protected StatsContainer stats;
#endif
        [SerializeField] public int stackLimit = 1;
#if AWLAMI_RESHYL_STATS_PRESENT
        [SerializeField] protected StatField weight;
        [SerializeField] protected StatField price;
#endif

        [Header("Usage")]
        public bool isUsable = false;
        public bool consumeOnUse = true;
        [SerializeField] protected UsageStrategy useStrategy;

        [Header("Equipment")]
        public bool isEquippable = false;
        public EquipmentSlot equipmentSlot;
        [SerializeField] protected EquipmentStrategy equipStrategy;

        [Header("Crafting")]
        public bool isCraftable = false;
        public List<ItemCollection> craftingRequirements;
        public bool isDismantlable = false;
        public List<ItemCollection> dismanteResults;

#if AWLAMI_RESHYL_STATS_PRESENT
        public StatsContainer Stats { get; protected set; }
#endif
        public UsageStrategy UsageStrategy { get; protected set; }
        public EquipmentStrategy EquipmentStrategy { get; protected set; }

#if AWLAMI_RESHYL_STATS_PRESENT
        public float Price => price.GetValue(Stats);
        public float Weight => weight.GetValue(Stats);
#endif

        /// <summary>
        /// Is this a runtime instance of the Item? Automatically set when GetRuntimeCopy() is used.
        /// </summary>
        public bool Instanced {  get; protected set; }

        public virtual Item GetRuntimeCopy()
        {
            var item = ScriptableObject.Instantiate<Item>(this);

#if AWLAMI_RESHYL_STATS_PRESENT
            if (stats != null)
                item.Stats = stats.GetRuntimeCopy();
#endif
            
            if (isUsable)
                item.UsageStrategy = useStrategy.GetRuntimeCopy();
            
            if (isEquippable)
                item.EquipmentStrategy = equipStrategy.GetRuntimeCopy();

            item.Instanced = true;
            return item;
        }
    }
}