using System.Linq;
using RaceReaper.Core;
using RaceReaper.Customization;
using RaceReaper.Economy;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.UI
{
    /// <summary>
    /// Garage / tuning shop (drive in, press E). Tabs: performance, paint, neon, vinyls, body kits, repair.
    /// Paint and neon apply live to the car. Everything is bought through ShopSystem.
    /// </summary>
    public class GarageMenu : ProximityMenu
    {
        public ShopCatalog catalog;
        static readonly ShopCategory[] Tabs = { ShopCategory.Performance, ShopCategory.Paint, ShopCategory.Underglow, ShopCategory.Vinyl, ShopCategory.BodyPart };
        int _tab;
        string _status;

        void Awake()
        {
            if (!catalog) catalog = DefaultCatalog.Create();
            openKey = UnityEngine.InputSystem.Key.E;
        }

        CarController PlayerCar()
        {
            var p = GameObject.FindGameObjectWithTag(playerTag);
            return p ? p.GetComponent<CarController>() : null;
        }

        protected override void OnOpened() => _status = null;

        protected override void DrawBody()
        {
            var car = PlayerCar();
            var profile = PlayerProfile.Data;
            GUILayout.Label($"${profile.money:N0}   REP {profile.reputation:N0}   Bosses {ShopSystem.BossesDefeated}/{GameRules.BossCount}", UiState.Text);
            if (!car) { GUILayout.Label("Bring your car inside.", UiState.Text); return; }

            GUILayout.BeginHorizontal();
            for (int i = 0; i < Tabs.Length; i++)
                if (GUILayout.Toggle(_tab == i, Tabs[i].ToString(), UiState.Button)) _tab = i;
            GUILayout.EndHorizontal();

            var dmg = car.GetComponent<CarDamage>();
            if (dmg && dmg.Health < dmg.maxHealth && GUILayout.Button($"Repair car  ${dmg.RepairCost}", UiState.Button))
                _status = dmg.TryRepair() ? "Repaired." : "Not enough money.";

            foreach (var item in catalog.items.Where(i => i.category == Tabs[_tab]))
            {
                bool owned = ShopSystem.IsOwned(item);
                bool unlocked = ShopSystem.IsUnlocked(item);
                GUILayout.BeginHorizontal();
                string lockText = unlocked ? "" : item.bossesRequired > ShopSystem.BossesDefeated ? $"  (beat {item.bossesRequired} bosses)" : $"  (rep {item.reputationRequired})";
                GUILayout.Label($"{item.displayName}  ${item.price:N0}{lockText}{(owned ? "  [owned]" : "")}", UiState.Text, GUILayout.Width(380));
                GUI.enabled = unlocked && !owned;
                if (GUILayout.Button("Buy", UiState.Button, GUILayout.Width(80)))
                {
                    var r = ShopSystem.Buy(item, car);
                    _status = r == PurchaseResult.Ok ? $"Installed {item.displayName}." : r.ToString();
                    if (r == PurchaseResult.Ok) ApplyLooks(car);
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (_status != null) GUILayout.Label(_status, UiState.Text);
        }

        public static void ApplyLooks(CarController car)
        {
            var saved = PlayerProfile.ActiveCar;
            var custom = car ? car.GetComponent<CarCustomization>() : null;
            if (saved == null || !custom) return;
            if (ColorUtility.TryParseHtmlString(saved.paintHex, out var paint)) custom.SetPaint(paint, PaintFinish.Metallic);
            if (custom.underglowLight && !string.IsNullOrEmpty(saved.underglowHex) && ColorUtility.TryParseHtmlString(saved.underglowHex, out var glow))
            {
                custom.underglowLight.enabled = true;
                custom.underglowLight.color = glow;
            }
        }
    }
}
