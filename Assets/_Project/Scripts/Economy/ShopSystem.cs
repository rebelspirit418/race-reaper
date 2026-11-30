using System.Linq;
using RaceReaper.Core;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Economy
{
    public enum PurchaseResult { Ok, NotEnoughMoney, Locked, AlreadyOwned, NoActiveCar, Unknown }

    /// <summary>
    /// Single entry point for buying anything. Validates money, reputation and boss tier, writes to the profile,
    /// and applies the effect (performance to the car, hack level, weapon ownership...).
    /// </summary>
    public static class ShopSystem
    {
        public static int BossesDefeated => PlayerProfile.Data.completedRaces.Count(r => r.StartsWith("boss_defeated_"));

        public static bool IsUnlocked(ShopItem item) =>
            PlayerProfile.Data.reputation >= item.reputationRequired && BossesDefeated >= item.bossesRequired;

        public static bool IsOwned(ShopItem item)
        {
            var p = PlayerProfile.Data;
            var car = PlayerProfile.ActiveCar;
            return item.category switch
            {
                ShopCategory.Weapon => p.ownedWeapons.Contains(item.payload),
                ShopCategory.Clothing => p.ownedClothing.Contains(item.payload),
                ShopCategory.HackUpgrade => p.ownedUpgrades.Contains(item.itemId),
                ShopCategory.Vinyl => car != null && car.vinyls.Exists(v => v.vinylId == item.payload),
                ShopCategory.Car => p.garage.Any(c => c.carId == item.payload),
                ShopCategory.BodyPart or ShopCategory.Performance => car != null && car.installedParts.Contains(item.payload),
                _ => false
            };
        }

        public static PurchaseResult Buy(ShopItem item, CarController activeCar = null)
        {
            if (item == null) return PurchaseResult.Unknown;
            if (!IsUnlocked(item)) return PurchaseResult.Locked;
            if (IsOwned(item)) return PurchaseResult.AlreadyOwned;
            var p = PlayerProfile.Data;
            var car = PlayerProfile.ActiveCar;
            bool needsCar = item.category is ShopCategory.BodyPart or ShopCategory.Performance or ShopCategory.Vinyl
                or ShopCategory.Paint or ShopCategory.Underglow;
            if (needsCar && car == null) return PurchaseResult.NoActiveCar;
            if (!PlayerProfile.TrySpend(item.price)) return PurchaseResult.NotEnoughMoney;

            switch (item.category)
            {
                case ShopCategory.Weapon: p.ownedWeapons.Add(item.payload); if (string.IsNullOrEmpty(p.equippedWeapon)) p.equippedWeapon = item.payload; break;
                case ShopCategory.Clothing: p.ownedClothing.Add(item.payload); break;
                case ShopCategory.HackUpgrade: p.hackLevel++; p.ownedUpgrades.Add(item.itemId); break;
                case ShopCategory.Car: p.garage.Add(new OwnedCar { carId = item.payload }); break;
                case ShopCategory.Paint: car.paintHex = item.payload; break;
                case ShopCategory.Underglow: car.underglowHex = item.payload; break;
                case ShopCategory.Vinyl: car.vinyls.Add(new VinylLayerData { vinylId = item.payload }); break;
                case ShopCategory.BodyPart:
                case ShopCategory.Performance:
                    car.installedParts.Add(item.payload);
                    if (activeCar && item.category == ShopCategory.Performance)
                    {
                        var tuning = activeCar.GetComponent<PerformanceTuning>();
                        if (tuning) tuning.Apply(car);
                    }
                    break;
            }
            PlayerProfile.Save();
            return PurchaseResult.Ok;
        }

        /// <summary>Makes sure a new profile has a starter car so tuning works from minute one.</summary>
        public static void EnsureStarterCar(string carId = "starter_coupe")
        {
            var p = PlayerProfile.Data;
            if (p.garage.Count == 0) p.garage.Add(new OwnedCar { carId = carId, paintHex = "#3A0A55" });
            if (string.IsNullOrEmpty(p.activeCarId)) p.activeCarId = p.garage[0].carId;
        }
    }
}
