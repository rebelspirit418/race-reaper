using System.Linq;
using RaceReaper.Core;
using RaceReaper.Economy;
using RaceReaper.Player;
using RaceReaper.Weapons;
using UnityEngine;

namespace RaceReaper.UI
{
    /// <summary>Street store on foot (press F): clothing, weapons and phone exploit kits.</summary>
    public class ClothingStore : ProximityMenu
    {
        public ShopCatalog catalog;
        string _status;

        void Awake() { if (!catalog) catalog = DefaultCatalog.Create(); }

        protected override void DrawBody()
        {
            var p = PlayerProfile.Data;
            GUILayout.Label($"${p.money:N0}   REP {p.reputation:N0}   Hack level {p.hackLevel}", UiState.Text);
            var player = GameObject.FindGameObjectWithTag(playerTag);
            foreach (var item in catalog.items.Where(i => i.category is ShopCategory.Clothing or ShopCategory.Weapon or ShopCategory.HackUpgrade))
            {
                bool owned = ShopSystem.IsOwned(item);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{item.category}: {item.displayName}  ${item.price:N0}{(ShopSystem.IsUnlocked(item) ? "" : $"  (rep {item.reputationRequired})")}", UiState.Text, GUILayout.Width(380));
                if (owned && item.category == ShopCategory.Clothing)
                {
                    if (GUILayout.Button(p.equippedClothing == item.payload ? "Wearing" : "Wear", UiState.Button, GUILayout.Width(80)) && player)
                        player.GetComponent<Wardrobe>()?.Equip(item.payload);
                }
                else if (owned && item.category == ShopCategory.Weapon)
                {
                    if (GUILayout.Button(p.equippedWeapon == item.payload ? "Equipped" : "Equip", UiState.Button, GUILayout.Width(80)) && player)
                        player.GetComponent<WeaponInventory>()?.Select(item.payload);
                }
                else
                {
                    GUI.enabled = !owned && ShopSystem.IsUnlocked(item);
                    if (GUILayout.Button("Buy", UiState.Button, GUILayout.Width(80)))
                    {
                        var r = ShopSystem.Buy(item);
                        _status = r == PurchaseResult.Ok ? $"Bought {item.displayName}." : r.ToString();
                        if (r == PurchaseResult.Ok && player)
                        {
                            if (item.category == ShopCategory.HackUpgrade) { var h = player.GetComponent<Hacking.PhoneHack>(); if (h) h.hackLevel = p.hackLevel; }
                            if (item.category == ShopCategory.Weapon) player.GetComponent<WeaponInventory>()?.Select(item.payload);
                        }
                    }
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }
            if (_status != null) GUILayout.Label(_status, UiState.Text);
        }
    }
}
