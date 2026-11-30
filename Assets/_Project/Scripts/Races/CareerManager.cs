using System;
using System.Linq;
using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Races
{
    [Serializable]
    public class BossEntry
    {
        public string bossId;
        public string displayName;
        [TextArea] public string taunt;
        public string raceId;            // race that decides the duel (must be won in 1st place)
        public int reputationRequired;
        public int winsRequired;
        public int prizeMoney;
        public string prizeCarId;
    }

    /// <summary>
    /// Career: counts wins, unlocks the 5 bosses (R6) in order, marks them defeated when their race is won
    /// and pays out. Boss races are locked in RaceStarter until CanChallenge is true.
    /// </summary>
    public class CareerManager : MonoBehaviour
    {
        public static CareerManager Instance { get; private set; }
        public BossEntry[] bosses =
        {
            new BossEntry { bossId = "boss_wraith",  displayName = "Wraith",  taunt = "You drive like you still have something to lose.", raceId = "boss_wraith_race",  reputationRequired = 500,  winsRequired = 2,  prizeMoney = 10000 },
            new BossEntry { bossId = "boss_vandal",  displayName = "Vandal",  taunt = "My crew owns the harbor. You're just passing through.", raceId = "boss_vandal_race",  reputationRequired = 1500, winsRequired = 5,  prizeMoney = 20000, prizeCarId = "interceptor_x" },
            new BossEntry { bossId = "boss_mirage", displayName = "Mirage", taunt = "Blink and the bridge is behind me.", raceId = "boss_mirage_race", reputationRequired = 3000, winsRequired = 8,  prizeMoney = 35000 },
            new BossEntry { bossId = "boss_hex",    displayName = "Hex",    taunt = "I own every camera on your route.", raceId = "boss_hex_race",    reputationRequired = 5000, winsRequired = 12, prizeMoney = 50000 },
            new BossEntry { bossId = "boss_sovereign", displayName = "Sovereign", taunt = "The city answers to me. Tonight, so do you.", raceId = "boss_sovereign_race", reputationRequired = 8000, winsRequired = 16, prizeMoney = 100000, prizeCarId = "phantom_gt" },
        };

        const string DefeatedPrefix = "boss_defeated_";
        public event Action<BossEntry> BossDefeated;

        void Awake()
        {
            Instance = this;
            if (bosses.Length != GameRules.BossCount) Debug.LogWarning($"Requirements: {GameRules.BossCount} bosses.");
        }

        void OnEnable() => GameEvents.RaceFinished += OnRaceFinished;
        void OnDisable() => GameEvents.RaceFinished -= OnRaceFinished;

        public int Wins => PlayerProfile.Data.completedRaces.Count(r => !r.StartsWith(DefeatedPrefix));
        public bool IsDefeated(BossEntry b) => PlayerProfile.Data.completedRaces.Contains(DefeatedPrefix + b.bossId);
        public BossEntry NextBoss => bosses.FirstOrDefault(b => !IsDefeated(b));
        public BossEntry BossForRace(string raceId) => bosses.FirstOrDefault(b => b.raceId == raceId);

        public bool CanChallenge(BossEntry b) =>
            b != null && b == NextBoss && PlayerProfile.Data.reputation >= b.reputationRequired && Wins >= b.winsRequired;

        public string LockReason(BossEntry b)
        {
            if (b == null) return null;
            if (IsDefeated(b)) return "already beaten";
            if (b != NextBoss) return $"beat {NextBoss?.displayName} first";
            if (PlayerProfile.Data.reputation < b.reputationRequired) return $"need {b.reputationRequired} rep";
            if (Wins < b.winsRequired) return $"need {b.winsRequired} wins";
            return null;
        }

        void OnRaceFinished(string raceId, int position)
        {
            var b = BossForRace(raceId);
            if (b == null || position != 1 || IsDefeated(b)) return;
            var p = PlayerProfile.Data;
            p.completedRaces.Add(DefeatedPrefix + b.bossId);
            PlayerProfile.AddMoney(b.prizeMoney);
            PlayerProfile.AddReputation(500);
            if (!string.IsNullOrEmpty(b.prizeCarId) && p.garage.All(c => c.carId != b.prizeCarId))
                p.garage.Add(new OwnedCar { carId = b.prizeCarId });
            PlayerProfile.Save();
            BossDefeated?.Invoke(b);
        }
    }
}
