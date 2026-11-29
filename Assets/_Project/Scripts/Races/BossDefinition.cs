using UnityEngine;

namespace RaceReaper.Races
{
    /// <summary>One of the 5 bosses (GameRules.BossCount). Beating a boss unlocks the next district and car tier.</summary>
    [CreateAssetMenu(menuName = "Race Reaper/Boss")]
    public class BossDefinition : ScriptableObject
    {
        public int order = 1;                 // 1..5
        public string bossId;
        public string displayName;
        [TextArea] public string bio;
        public Texture2D portrait;
        public string districtUnlocked;
        public int carTierUnlocked = 2;
        public int reputationRequired = 1000;
        public int racesWonRequired = 5;
        public int prizeMoney = 15000;
        public string prizeCarId;              // boss car you can win
        public RaceManager[] bossRaces;        // usually 2-3 races, all vs 3 opponents
    }
}
