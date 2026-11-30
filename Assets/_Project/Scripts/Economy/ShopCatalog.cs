using System;
using UnityEngine;

namespace RaceReaper.Economy
{
    public enum ShopCategory { BodyPart, Vinyl, Paint, Underglow, Performance, Weapon, Clothing, HackUpgrade, Car }

    [Serializable]
    public class ShopItem
    {
        public string itemId;
        public string displayName;
        public ShopCategory category;
        public int price;
        public int reputationRequired;
        public int bossesRequired;          // unlocked after N bosses (Carbon-style tiers)
        public string payload;              // part id, weapon id, clothing id, car id...
        [TextArea] public string description;
    }

    /// <summary>Everything money can buy (R1, R8): parts, vinyls, neon, performance, weapons, clothing, hack upgrades, cars.</summary>
    [CreateAssetMenu(menuName = "Race Reaper/Shop Catalog")]
    public class ShopCatalog : ScriptableObject
    {
        public ShopItem[] items;

        public ShopItem Find(string id) => Array.Find(items, i => i.itemId == id);
    }
}
