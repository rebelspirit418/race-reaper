namespace RaceReaper.Core
{
    /// <summary>
    /// Hard project rules from docs/REQUIREMENTS.md expressed as code. Systems read these values
    /// instead of hardcoding their own, so the rules hold everywhere.
    /// </summary>
    public static class GameRules
    {
        // R2 Atmosphere
        public const bool AllowBrightSun = false;
        public const float MaxSunIntensity = 0.75f;        // never a bright clear day
        public const float MinDaytimeFogDensity = 0.018f;  // daytime is always foggy/overcast
        public const float MinStreetWetness = 0.25f;

        // R3 Map
        public const float MapSizeMeters = 6000f;
        public const bool AllowClosedCircuits = false;

        // R6 Races
        public const int OpponentsPerRace = 3;
        public const int BossCount = 5;

        // R7 Police
        public const int HeatTiers = 5;

        // R4 Phone hacking
        public const float HackScanRadius = 40f;
        public const float HackBaseCooldown = 6f;
    }
}
