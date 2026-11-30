using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Heat
{
    /// <summary>Temporary tire damage from spike strips.</summary>
    [RequireComponent(typeof(CarController))]
    public class FlatTires : MonoBehaviour
    {
        CarController _car;
        float _until, _baseTop;
        bool _active;

        void Awake() { _car = GetComponent<CarController>(); }

        public void Puncture(float seconds)
        {
            if (!_active) { _baseTop = _car.maxSpeedKmh; SetGrip(0.55f); _car.maxSpeedKmh = _baseTop * 0.55f; _active = true; }
            _until = Time.time + seconds;
        }

        void Update()
        {
            if (!_active || Time.time < _until) return;
            SetGrip(1f / 0.55f);
            _car.maxSpeedKmh = _baseTop;
            _active = false;
        }

        void SetGrip(float mul)
        {
            foreach (var w in _car.wheels)
            {
                var s = w.collider.sidewaysFriction; s.stiffness *= mul; w.collider.sidewaysFriction = s;
                var f = w.collider.forwardFriction; f.stiffness *= mul; w.collider.forwardFriction = f;
            }
        }
    }
}
