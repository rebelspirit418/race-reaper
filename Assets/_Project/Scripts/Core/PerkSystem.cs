using System;
using RaceReaper.Combat;
using RaceReaper.Hacking;
using RaceReaper.Heat;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Core
{
    [Serializable]
    public class PerkDef
    {
        public string perkId;
        public string displayName;
        public string description;
        public int cost = 1;
    }

    /// <summary>Spend perk points (earned from big combos) on permanent upgrades. Applied on start and after buying.</summary>
    public class PerkSystem : MonoBehaviour
    {
        public static PerkSystem Instance { get; private set; }

        public PerkDef[] perks =
        {
            new PerkDef { perkId = "long_combo", displayName = "Rhythm", description = "Combo window +40%." },
            new PerkDef { perkId = "iron_fists", displayName = "Iron Fists", description = "Melee damage +25%." },
            new PerkDef { perkId = "thick_skin", displayName = "Thick Skin", description = "On-foot health +40." },
            new PerkDef { perkId = "big_tank", displayName = "Big Tank", description = "Nitrous capacity +1.5 s." , cost = 2 },
            new PerkDef { perkId = "long_reach", displayName = "Long Reach", description = "Phone scan radius x1.5 (hack level +1).", cost = 2 },
            new PerkDef { perkId = "ghost", displayName = "Ghost", description = "Escape cooldown 30% shorter.", cost = 3 },
        };

        public CarController car;
        public ComboMeter combo;
        public MeleeCombat melee;
        public Health footHealth;
        public PhoneHack phone;

        void Awake() => Instance = this;
        void Start() => ApplyAll();

        public bool Owns(string id) => PlayerProfile.Data.perks.Contains(id);

        public bool Buy(PerkDef p)
        {
            var d = PlayerProfile.Data;
            if (Owns(p.perkId) || d.perkPoints < p.cost) return false;
            d.perkPoints -= p.cost;
            d.perks.Add(p.perkId);
            PlayerProfile.Save();
            Apply(p.perkId);
            return true;
        }

        void ApplyAll()
        {
            foreach (var id in PlayerProfile.Data.perks) Apply(id);
        }

        void Apply(string id)
        {
            switch (id)
            {
                case "long_combo": if (combo) combo.comboWindow *= 1.4f; break;
                case "iron_fists":
                    if (melee)
                    {
                        foreach (var m in melee.lightString) m.damage *= 1.25f;
                        foreach (var m in melee.heavyString) m.damage *= 1.25f;
                    }
                    break;
                case "thick_skin": if (footHealth) { footHealth.maxHealth += 40f; footHealth.Revive(); } break;
                case "big_tank": if (car) car.nitroCapacity += 1.5f; break;
                case "long_reach": if (phone) phone.hackLevel += 1; break;
                case "ghost": if (HeatSystem.Instance) HeatSystem.Instance.cooldownDuration *= 0.7f; break;
            }
        }
    }
}
