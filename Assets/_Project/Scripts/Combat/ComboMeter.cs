using RaceReaper.Core;
using RaceReaper.Heat;
using UnityEngine;

namespace RaceReaper.Combat
{
    /// <summary>
    /// Counts consecutive hits. When the chain ends, pays out based on hits and variety:
    /// cash multiplier, heat reduction, perk points. Max combo unlocks a slow-motion finisher.
    /// </summary>
    public class ComboMeter : MonoBehaviour
    {
        public float comboWindow = 2.2f;
        public int finisherThreshold = 15;
        public int moneyPerHit = 40;
        public float heatReductionPerHit = 3f;
        public int perkPointEvery = 25;

        public int Hits { get; private set; }
        public float Multiplier { get; private set; } = 1f;
        public bool FinisherReady => Hits >= finisherThreshold;
        public float Window01 => Hits > 0 ? Mathf.Clamp01(_timer / comboWindow) : 0f;

        float _timer;
        string _lastMove;
        int _variety;

        public void RegisterHit(string moveId)
        {
            Hits++;
            if (moveId != _lastMove) _variety++;
            _lastMove = moveId;
            _timer = comboWindow;
            Multiplier = 1f + Hits * 0.1f + _variety * 0.05f;
            GameEvents.RaiseComboChanged(Hits);
        }

        /// <summary>Getting hit breaks the chain without reward.</summary>
        public void Break()
        {
            Hits = 0; _variety = 0; _lastMove = null; Multiplier = 1f;
            GameEvents.RaiseComboChanged(0);
        }

        void Update()
        {
            if (Hits == 0) return;
            _timer -= Time.unscaledDeltaTime;
            if (_timer <= 0f) Cashout();
        }

        public void Cashout()
        {
            if (Hits == 0) return;
            int money = Mathf.RoundToInt(Hits * moneyPerHit * Multiplier);
            PlayerProfile.AddMoney(money);
            PlayerProfile.AddReputation(Hits);
            if (Hits >= perkPointEvery) PlayerProfile.Data.perkPoints += Hits / perkPointEvery;
            if (HeatSystem.Instance) HeatSystem.Instance.ReduceHeat(Hits * heatReductionPerHit);
            GameEvents.RaiseComboFinished(Hits, Multiplier);
            Break();
        }
    }
}
