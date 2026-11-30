using System.Collections.Generic;
using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Weapons
{
    /// <summary>Owned weapons (from the profile), X cycles, equips into WeaponHandler. Stats defined here until assets exist.</summary>
    [RequireComponent(typeof(WeaponHandler))]
    public class WeaponInventory : MonoBehaviour
    {
        WeaponHandler _handler;
        readonly Dictionary<string, WeaponDefinition> _defs = new Dictionary<string, WeaponDefinition>();

        void Awake()
        {
            _handler = GetComponent<WeaponHandler>();
            Define("pistol_9mm", "9mm Pistol", WeaponClass.Pistol, 20f, 4f, 12, 1, 2f, 60f, 1.4f, 0f, 4f);
            Define("taser", "Taser", WeaponClass.Taser, 5f, 1f, 2, 1, 1f, 12f, 2f, 3f, 1f);
            Define("smg", "SMG", WeaponClass.Smg, 11f, 12f, 30, 1, 4f, 45f, 1.8f, 0f, 3f);
            Define("shotgun", "Shotgun", WeaponClass.Shotgun, 70f, 1.1f, 6, 8, 7f, 22f, 2.4f, 0.4f, 6f);
        }

        void Define(string id, string name, WeaponClass cls, float dmg, float rate, int mag, int pellets, float spread, float range, float reload, float stun, float heat)
        {
            var w = ScriptableObject.CreateInstance<WeaponDefinition>();
            w.weaponId = id; w.displayName = name; w.weaponClass = cls; w.damage = dmg; w.fireRate = rate; w.magazine = mag;
            w.pellets = pellets; w.spreadDegrees = spread; w.range = range; w.reloadTime = reload; w.stun = stun; w.heatPerShot = heat;
            _defs[id] = w;
        }

        void Start()
        {
            var p = PlayerProfile.Data;
            if (!p.ownedWeapons.Contains("pistol_9mm")) p.ownedWeapons.Add("pistol_9mm");
            Select(string.IsNullOrEmpty(p.equippedWeapon) ? "pistol_9mm" : p.equippedWeapon);
        }

        void Update()
        {
            if (!InputReader.CycleWeaponPressed) return;
            var owned = PlayerProfile.Data.ownedWeapons;
            if (owned.Count == 0) return;
            int i = owned.IndexOf(PlayerProfile.Data.equippedWeapon);
            Select(owned[(i + 1) % owned.Count]);
        }

        public void Select(string weaponId)
        {
            if (!_defs.TryGetValue(weaponId, out var def) || !PlayerProfile.Data.ownedWeapons.Contains(weaponId)) return;
            PlayerProfile.Data.equippedWeapon = weaponId;
            _handler.Equip(def);
        }
    }
}
