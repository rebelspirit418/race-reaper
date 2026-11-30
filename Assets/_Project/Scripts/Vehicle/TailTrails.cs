using UnityEngine;

namespace RaceReaper.Vehicle
{
    /// <summary>Red tail-light streaks that appear above a speed, the classic night-racer light trail.</summary>
    public class TailTrails : MonoBehaviour
    {
        public CarController car;
        public TrailRenderer[] trails;
        public float showAboveKmh = 110f;

        void Update()
        {
            if (!car) return;
            bool on = car.SpeedKmh > showAboveKmh;
            foreach (var t in trails) if (t) t.emitting = on;
        }
    }
}
