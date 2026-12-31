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
        [SerializeField] public int stackLimit = 1;
        // ٣١-١٢: Reshyl.Stats مش في الريبو — الوزن والسعر بقوا أرقام مباشرة (باتش VENDOR.md)
        [SerializeField] protected float weight = 1f;
        [SerializeField] protected float price = 0f;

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

        public UsageStrategy UsageStrategy { get; protected set; }
        public EquipmentStrategy EquipmentStrategy { get; protected set; }

        public float Price => price;
        public float Weight => weight;

        /// <summary>
        /// Is this a runtime instance of the Item? Automatically set when GetRuntimeCopy() is used.
        /// </summary>
        public bool Instanced {  get; protected set; }

        public virtual Item GetRuntimeCopy()
        {
            var item = ScriptableObject.Instantiate<Item>(this);

            if (stats != null)
            
            if (isUsable)
                item.UsageStrategy = useStrategy.GetRuntimeCopy();
            
            if (isEquippable)
                item.EquipmentStrategy = equipStrategy.GetRuntimeCopy();

            item.Instanced = true;
            return item;
        }
    }
}