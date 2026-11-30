using RaceReaper.Core;
using RaceReaper.Heat;
using UnityEngine;

namespace RaceReaper.Vehicle
{
    /// <summary>Burnout-style takedowns: hard hits on rivals or pursuers wreck them and pay out.</summary>
    [RequireComponent(typeof(CarController))]
    public class TakedownDetector : MonoBehaviour
    {
        public float minImpactSpeed = 12f;   // m/s relative
        public int rewardMoney = 500;
        public float nitroReward = 1f;
        public ChaseCamera cam;

        CarController _car;

        void Awake() => _car = GetComponent<CarController>();

        void OnCollisionEnter(Collision c)
        {
            float impact = c.relativeVelocity.magnitude;
            if (cam) cam.Shake(Mathf.Clamp01(impact / 30f));
            if (impact < minImpactSpeed) return;

            var victim = c.collider.GetComponentInParent<Wreckable>();
            if (victim == null || victim.IsWrecked) return;

            victim.Wreck(c.relativeVelocity);
            _car.AddNitro(nitroReward);
            if (victim.isPolice)
            {
                PlayerProfile.AddMoney(rewardMoney);
                if (HeatSystem.Instance) HeatSystem.Instance.AddHeat(15f);
            }
            else if (HeatSystem.Instance) HeatSystem.Instance.AddHeat(25f); // hit-and-run on a civilian
        }
    }
}
