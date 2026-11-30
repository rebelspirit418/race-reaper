using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Vehicle
{
    public enum PerfCategory { Engine, Turbo, Transmission, Tires, Suspension, Nitrous, Brakes }

    /// <summary>
    /// Carbon-style performance packages. Each category has levels 0..3 bought in the shop.
    /// Applies multipliers on top of the car's base stats; call Apply after a purchase.
    /// Saved as part ids "perf_[category]_[level]" in the car's installed parts.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class PerformanceTuning : MonoBehaviour
    {
        public const int MaxLevel = 3;

        CarController _car;
        float _baseTorque, _baseTopSpeed, _baseBrake, _baseNitroForce, _baseNitroCap, _baseDownforce;
        float[] _baseFwd, _baseSide;
        bool _captured;

        void Awake()
        {
            _car = GetComponent<CarController>();
            Capture();
            var saved = PlayerProfile.ActiveCar;
            if (saved != null && _car.playerControlled) Apply(saved);
        }

        void Capture()
        {
            if (_captured) return;
            _baseTorque = _car.motorTorque; _baseTopSpeed = _car.maxSpeedKmh; _baseBrake = _car.brakeTorque;
            _baseNitroForce = _car.nitroForce; _baseNitroCap = _car.nitroCapacity; _baseDownforce = _car.downforce;
            _baseFwd = new float[_car.wheels.Length]; _baseSide = new float[_car.wheels.Length];
            for (int i = 0; i < _car.wheels.Length; i++)
            {
                _baseFwd[i] = _car.wheels[i].collider.forwardFriction.stiffness;
                _baseSide[i] = _car.wheels[i].collider.sidewaysFriction.stiffness;
            }
            _captured = true;
        }

        public static string PartId(PerfCategory c, int level) => $"perf_{c.ToString().ToLowerInvariant()}_{level}";

        public static int LevelOf(OwnedCar car, PerfCategory c)
        {
            int best = 0;
            if (car == null) return 0;
            for (int l = 1; l <= MaxLevel; l++) if (car.installedParts.Contains(PartId(c, l))) best = l;
            return best;
        }

        public static int Price(PerfCategory c, int level)
        {
            int baseCost = c switch
            {
                PerfCategory.Engine => 2500, PerfCategory.Turbo => 3500, PerfCategory.Nitrous => 2000,
                PerfCategory.Tires => 1500, PerfCategory.Suspension => 1500, PerfCategory.Brakes => 1200, _ => 2000
            };
            return baseCost * level * level;
        }

        public void Apply(OwnedCar saved)
        {
            Capture();
            int eng = LevelOf(saved, PerfCategory.Engine), tur = LevelOf(saved, PerfCategory.Turbo);
            int tra = LevelOf(saved, PerfCategory.Transmission), tir = LevelOf(saved, PerfCategory.Tires);
            int sus = LevelOf(saved, PerfCategory.Suspension), nos = LevelOf(saved, PerfCategory.Nitrous);
            int brk = LevelOf(saved, PerfCategory.Brakes);

            _car.motorTorque = _baseTorque * (1f + 0.12f * eng + 0.15f * tur);
            _car.maxSpeedKmh = _baseTopSpeed + 10f * eng + 12f * tra;
            _car.brakeTorque = _baseBrake * (1f + 0.15f * brk);
            _car.nitroForce = _baseNitroForce * (1f + 0.15f * nos);
            _car.nitroCapacity = _baseNitroCap + nos;
            _car.downforce = _baseDownforce * (1f + 0.15f * sus);
            for (int i = 0; i < _car.wheels.Length; i++)
            {
                var wc = _car.wheels[i].collider;
                var f = wc.forwardFriction; f.stiffness = _baseFwd[i] * (1f + 0.08f * tir); wc.forwardFriction = f;
                var s = wc.sidewaysFriction; s.stiffness = _baseSide[i] * (1f + 0.08f * tir); wc.sidewaysFriction = s;
            }
        }
    }
}
