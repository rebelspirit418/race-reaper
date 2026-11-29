using System;
using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Heat
{
    [Serializable]
    public class HeatTier
    {
        public string name;
        public float threshold;          // heat value needed to reach this tier
        public float spawnInterval = 12f;
        public int maxActiveUnits = 2;
        public GameObject[] unitPrefabs;
        public bool roadblocks;
        public bool helicopter;
        public bool agentsOnFoot;
    }

    /// <summary>
    /// Escalating pursuit: City patrol -> City units + air -> State interceptors -> Federal task force -> Black-ops cleaners.
    /// Heat rises from crimes, drops only after breaking line of sight and surviving the cooldown.
    /// </summary>
    public class HeatSystem : MonoBehaviour
    {
        public static HeatSystem Instance { get; private set; }

        public HeatTier[] tiers =
        {
            new HeatTier { name = "City Patrol",        threshold = 1f,   spawnInterval = 15f, maxActiveUnits = 2 },
            new HeatTier { name = "City Units",         threshold = 100f, spawnInterval = 10f, maxActiveUnits = 4, roadblocks = true, helicopter = true },
            new HeatTier { name = "State Interceptors", threshold = 250f, spawnInterval = 8f,  maxActiveUnits = 6, roadblocks = true, helicopter = true },
            new HeatTier { name = "Federal Task Force", threshold = 500f, spawnInterval = 7f,  maxActiveUnits = 7, roadblocks = true, helicopter = true, agentsOnFoot = true },
            new HeatTier { name = "Cleaners",           threshold = 900f, spawnInterval = 6f,  maxActiveUnits = 8, helicopter = true, agentsOnFoot = true },
        };

        [Header("Escape")]
        public float cooldownDuration = 20f;
        public float sightRange = 120f;
        public LayerMask sightBlockers = ~0;

        [Header("Decay")]
        public float heatDecayPerSecondWhenHidden = 2f;

        public float Heat { get; private set; }
        public int Tier { get; private set; }          // 0 = no pursuit, 1..tiers.Length
        public bool InPursuit => Tier > 0;
        public float Cooldown01 => _cooldown / cooldownDuration;
        public bool Spotted { get; private set; }
        public HeatTier CurrentTier => Tier > 0 ? tiers[Tier - 1] : null;

        public Transform player;
        public Func<Transform[]> getActivePursuers; // provided by PursuitManager

        float _cooldown;

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void SetPlayer(Transform t) => player = t;

        public void AddHeat(float amount)
        {
            bool wasInPursuit = InPursuit;
            Heat += amount;
            _cooldown = 0f;
            RecalculateTier();
            if (!wasInPursuit && InPursuit) GameEvents.RaisePursuitStarted();
        }

        /// <summary>Called by combo rewards or hide spots.</summary>
        public void ReduceHeat(float amount)
        {
            Heat = Mathf.Max(0f, Heat - amount);
            RecalculateTier();
        }

        void Update()
        {
            if (!InPursuit || !player) return;

            Spotted = AnyPursuerSeesPlayer();
            if (Spotted)
            {
                _cooldown = 0f;
                Heat += Time.deltaTime * (1f + Tier * 0.5f); // pursuit time slowly escalates
                RecalculateTier();
                return;
            }

            _cooldown += Time.deltaTime;
            Heat = Mathf.Max(tiers[0].threshold, Heat - heatDecayPerSecondWhenHidden * Time.deltaTime);
            if (_cooldown >= cooldownDuration) Escape();
        }

        bool AnyPursuerSeesPlayer()
        {
            var pursuers = getActivePursuers?.Invoke();
            if (pursuers == null) return false;
            Vector3 p = player.position + Vector3.up;
            foreach (var u in pursuers)
            {
                if (!u) continue;
                Vector3 from = u.position + Vector3.up * 1.5f;
                Vector3 dir = p - from;
                if (dir.magnitude > sightRange) continue;
                if (!Physics.Raycast(from, dir.normalized, out var hit, dir.magnitude, sightBlockers, QueryTriggerInteraction.Ignore))
                    return true;
                if (hit.transform.root == player.root) return true;
            }
            return false;
        }

        void Escape()
        {
            _cooldown = 0f;
            Heat = 0f;
            RecalculateTier();
            PlayerProfile.AddReputation(50 * Mathf.Max(1, Tier));
            GameEvents.RaisePursuitEscaped();
        }

        public void Bust()
        {
            int fine = 1000 * Mathf.Max(1, Tier);
            PlayerProfile.AddMoney(-fine);
            Heat = 0f;
            RecalculateTier();
            GameEvents.RaisePlayerBusted();
        }

        void RecalculateTier()
        {
            int newTier = 0;
            for (int i = 0; i < tiers.Length; i++)
                if (Heat >= tiers[i].threshold) newTier = i + 1;
            if (newTier != Tier)
            {
                Tier = newTier;
                GameEvents.RaiseHeatTierChanged(Tier);
            }
        }
    }
}
