using System;
using UnityEngine;

namespace RaceReaper.Core
{
    /// <summary>Global event bus. Systems talk through events instead of direct references.</summary>
    public static class GameEvents
    {
        public static event Action<int> HeatTierChanged;
        public static event Action PursuitStarted;
        public static event Action PursuitEscaped;
        public static event Action PlayerBusted;

        public static event Action<int> ComboChanged;
        public static event Action<int, float> ComboFinished; // hits, multiplier

        public static event Action<int> MoneyChanged;
        public static event Action<int> ReputationChanged;

        public static event Action<GameObject> PlayerEnteredVehicle;
        public static event Action<GameObject> PlayerExitedVehicle;

        public static event Action<string, int> RaceFinished; // raceId, position

        public static void RaiseHeatTierChanged(int tier) => HeatTierChanged?.Invoke(tier);
        public static void RaisePursuitStarted() => PursuitStarted?.Invoke();
        public static void RaisePursuitEscaped() => PursuitEscaped?.Invoke();
        public static void RaisePlayerBusted() => PlayerBusted?.Invoke();
        public static void RaiseComboChanged(int hits) => ComboChanged?.Invoke(hits);
        public static void RaiseComboFinished(int hits, float mult) => ComboFinished?.Invoke(hits, mult);
        public static void RaiseMoneyChanged(int v) => MoneyChanged?.Invoke(v);
        public static void RaiseReputationChanged(int v) => ReputationChanged?.Invoke(v);
        public static void RaisePlayerEnteredVehicle(GameObject car) => PlayerEnteredVehicle?.Invoke(car);
        public static void RaisePlayerExitedVehicle(GameObject car) => PlayerExitedVehicle?.Invoke(car);
        public static void RaiseRaceFinished(string id, int pos) => RaceFinished?.Invoke(id, pos);
    }
}
