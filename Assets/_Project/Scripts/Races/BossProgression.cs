using System.Linq;
using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Races
{
    /// <summary>Tracks which of the 5 bosses is next, whether the player qualifies, and grants unlocks.</summary>
    public class BossProgression : MonoBehaviour
    {
        public BossDefinition[] bosses;

        public BossDefinition NextBoss => bosses.OrderBy(b => b.order).FirstOrDefault(b => !IsDefeated(b));

        const string Prefix = "boss_defeated_";

        void OnValidate()
        {
            if (bosses != null && bosses.Length != GameRules.BossCount)
                Debug.LogWarning($"Requirements say {GameRules.BossCount} bosses, currently {bosses.Length}.");
        }

        public bool IsDefeated(BossDefinition b) => PlayerProfile.Data.completedRaces.Contains(Prefix + b.bossId);

        public bool CanChallenge(BossDefinition b)
        {
            var p = PlayerProfile.Data;
            int wins = p.completedRaces.Count(r => !r.StartsWith(Prefix));
            return !IsDefeated(b) && b == NextBoss && p.reputation >= b.reputationRequired && wins >= b.racesWonRequired;
        }

        /// <summary>Call when the last boss race is won.</summary>
        public void MarkDefeated(BossDefinition b)
        {
            if (IsDefeated(b)) return;
            var p = PlayerProfile.Data;
            p.completedRaces.Add(Prefix + b.bossId);
            PlayerProfile.AddMoney(b.prizeMoney);
            if (!string.IsNullOrEmpty(b.prizeCarId) && p.garage.All(c => c.carId != b.prizeCarId))
                p.garage.Add(new OwnedCar { carId = b.prizeCarId, performanceTier = b.carTierUnlocked });
            PlayerProfile.Save();
        }
    }
}
