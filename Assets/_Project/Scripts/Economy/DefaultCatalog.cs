using System.Collections.Generic;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Economy
{
    /// <summary>
    /// Built-in shop content so the game is playable before designers author a ShopCatalog asset.
    /// Prices follow a Carbon-like curve; better items unlock with reputation and defeated bosses.
    /// </summary>
    public static class DefaultCatalog
    {
        public static readonly (string id, string name, string hex)[] Paints =
        {
            ("paint_midnight", "Midnight Black", "#0A0A0F"), ("paint_violet", "Violet Pearl", "#3A0A55"),
            ("paint_blood", "Blood Red", "#5A0508"), ("paint_ice", "Ice Silver", "#9AA4B0"),
            ("paint_toxic", "Toxic Green", "#2F6A12"), ("paint_ocean", "Deep Ocean", "#0A2A55"),
            ("paint_sunset", "Sunset Orange", "#B4460A"), ("paint_white", "Ghost White", "#D8D8DC"),
        };

        public static readonly (string id, string name, string hex)[] Neons =
        {
            ("neon_purple", "Purple Neon", "#9933FF"), ("neon_cyan", "Cyan Neon", "#22E5FF"),
            ("neon_pink", "Pink Neon", "#FF2FAF"), ("neon_red", "Red Neon", "#FF1A1A"),
            ("neon_green", "Green Neon", "#33FF55"), ("neon_white", "White Neon", "#EEEEFF"),
        };

        public static readonly (string id, string name, int price)[] Weapons =
        {
            ("pistol_9mm", "9mm Pistol", 800), ("taser", "Taser", 1200), ("smg", "SMG", 4500), ("shotgun", "Shotgun", 6500),
        };

        public static readonly (string id, string name, string hex)[] Clothes =
        {
            ("hoodie_black", "Black Hoodie", "#141418"), ("jacket_leather", "Leather Jacket", "#2A1A12"),
            ("bomber_olive", "Olive Bomber", "#2E3320"), ("trench_grey", "Grey Trench", "#3A3A40"),
            ("track_purple", "Purple Tracksuit", "#3A1450"), ("tactical", "Tactical Vest", "#1E2226"),
        };

        public static readonly string[] Vinyls =
        {
            "tribal_01", "tribal_02", "flames_01", "flames_02", "stripes_racing", "stripes_side", "skull", "reaper_scythe",
            "kanji_speed", "digital_rain", "graffiti_tag", "barcode", "crosshair", "wings", "lightning", "star_burst",
        };

        public static ShopCatalog Create()
        {
            var items = new List<ShopItem>();
            foreach (PerfCategory c in System.Enum.GetValues(typeof(PerfCategory)))
                for (int l = 1; l <= PerformanceTuning.MaxLevel; l++)
                    items.Add(new ShopItem
                    {
                        itemId = PerformanceTuning.PartId(c, l), displayName = $"{c} Stage {l}", category = ShopCategory.Performance,
                        price = PerformanceTuning.Price(c, l), reputationRequired = (l - 1) * 600, bossesRequired = l - 1,
                        payload = PerformanceTuning.PartId(c, l)
                    });
            foreach (var p in Paints) items.Add(new ShopItem { itemId = p.id, displayName = p.name, category = ShopCategory.Paint, price = 500, payload = p.hex });
            foreach (var n in Neons) items.Add(new ShopItem { itemId = n.id, displayName = n.name, category = ShopCategory.Underglow, price = 900, payload = n.hex });
            for (int i = 0; i < Vinyls.Length; i++)
                items.Add(new ShopItem { itemId = "vinyl_" + Vinyls[i], displayName = Vinyls[i].Replace('_', ' '), category = ShopCategory.Vinyl, price = 350 + i * 40, reputationRequired = i * 120, payload = Vinyls[i] });
            string[] slots = { "front_bumper", "rear_bumper", "skirts", "spoiler", "hood", "rims", "exhaust" };
            foreach (var slot in slots)
                for (int k = 1; k <= 3; k++)
                    items.Add(new ShopItem { itemId = $"kit_{slot}_{k}", displayName = $"{slot.Replace('_', ' ')} kit {k}", category = ShopCategory.BodyPart, price = 700 * k, reputationRequired = (k - 1) * 400, bossesRequired = k - 1, payload = $"kit_{slot}_{k}" });
            for (int i = 0; i < Weapons.Length; i++)
                items.Add(new ShopItem { itemId = Weapons[i].id, displayName = Weapons[i].name, category = ShopCategory.Weapon, price = Weapons[i].price, reputationRequired = i * 300, payload = Weapons[i].id });
            foreach (var c in Clothes) items.Add(new ShopItem { itemId = c.id, displayName = c.name, category = ShopCategory.Clothing, price = 400, payload = c.id });
            for (int h = 1; h <= 3; h++)
                items.Add(new ShopItem { itemId = $"hack_upgrade_{h}", displayName = $"Phone Exploit Kit {h}", category = ShopCategory.HackUpgrade, price = 2000 * h, reputationRequired = h * 500 });
            items.Add(new ShopItem { itemId = "car_interceptor_x", displayName = "Interceptor X (car)", category = ShopCategory.Car, price = 45000, bossesRequired = 2, payload = "interceptor_x" });
            items.Add(new ShopItem { itemId = "car_phantom_gt", displayName = "Phantom GT (car)", category = ShopCategory.Car, price = 90000, bossesRequired = 4, payload = "phantom_gt" });

            var cat = ScriptableObject.CreateInstance<ShopCatalog>();
            cat.items = items.ToArray();
            return cat;
        }

        public static string ClothingHex(string id)
        {
            foreach (var c in Clothes) if (c.id == id) return c.hex;
            return null;
        }
    }
}
