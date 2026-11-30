using RaceReaper.Core;
using RaceReaper.Heat;
using UnityEngine;

namespace RaceReaper.Vehicle
{
    /// <summary>
    /// Arcade car damage: hard impacts cost health; at zero the car is totaled (counts as busted during a pursuit).
    /// Light damage slowly self-repairs over time; full repair costs money in a garage.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarDamage : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float minImpact = 8f;           // m/s
        public float damagePerMs = 2.2f;
        public float selfRepairPerSecond = 0.6f;
        public float selfRepairFloor = 60f;    // self repair never goes above this
        public GameObject smokeFx;

        public float Health { get; private set; }
        public float Health01 => Health / maxHealth;
        public bool Totaled => Health <= 0f;
        public event System.Action Wrecked;

        CarController _car;
        GameObject _smoke;

        void Awake()
        {
            _car = GetComponent<CarController>();
            Health = maxHealth;
        }

        void OnCollisionEnter(Collision c)
        {
            if (Totaled) return;
            float impact = c.relativeVelocity.magnitude;
            if (impact < minImpact) return;
            Health = Mathf.Max(0f, Health - (impact - minImpact) * damagePerMs);
            if (Health < 40f && smokeFx && !_smoke) _smoke = Instantiate(smokeFx, transform);
            if (Totaled) Wreck();
        }

        void Update()
        {
            if (!Totaled && Health < selfRepairFloor) Health = Mathf.Min(selfRepairFloor, Health + selfRepairPerSecond * Time.deltaTime);
        }

        void Wreck()
        {
            _car.playerControlled = false;
            _car.aiInput = null;
            if (HeatSystem.Instance && HeatSystem.Instance.InPursuit) HeatSystem.Instance.Bust();
            Wrecked?.Invoke();
        }

        public int RepairCost => Mathf.RoundToInt((maxHealth - Health) * 15f);

        public bool TryRepair()
        {
            if (!PlayerProfile.TrySpend(RepairCost)) return false;
            Health = maxHealth;
            if (_smoke) Destroy(_smoke);
            return true;
        }

        public void RepairFree()
        {
            Health = maxHealth;
            if (_smoke) Destroy(_smoke);
        }
    }
}
