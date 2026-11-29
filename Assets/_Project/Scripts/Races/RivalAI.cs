using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Races
{
    /// <summary>Race opponent: follows checkpoint route, brakes for sharp turns, rubber-bands to keep races close.</summary>
    [RequireComponent(typeof(CarController))]
    public class RivalAI : MonoBehaviour, ICarInput
    {
        [Range(0.5f, 1.2f)] public float skill = 0.9f;
        public float rubberBandDistance = 80f;
        public Transform player;

        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Steer { get; private set; }
        public bool Handbrake { get; private set; }
        public bool Nitro { get; private set; }

        CarController _car;
        Transform[] _route;
        bool _loop;
        int _i;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _car.playerControlled = false;
            _car.aiInput = this;
        }

        public void SetRoute(Transform[] route, bool loop) { _route = route; _loop = loop; _i = 0; }

        void FixedUpdate()
        {
            if (_route == null || _route.Length == 0) { Throttle = 0; Brake = 1; return; }
            Transform cp = _route[_i];
            Vector3 local = transform.InverseTransformPoint(cp.position);
            if (local.magnitude < 15f)
            {
                _i++;
                if (_i >= _route.Length) { if (_loop) _i = 0; else { _i = _route.Length - 1; Throttle = 0; Brake = 1; return; } }
            }

            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            Steer = Mathf.Clamp(angle / 30f, -1f, 1f);

            float cornerFactor = Mathf.Clamp01(Mathf.Abs(angle) / 60f);
            float wantedSpeed = Mathf.Lerp(_car.maxSpeedKmh, 70f, cornerFactor) * skill;

            if (player)
            {
                float d = Vector3.Dot(player.position - transform.position, transform.forward);
                if (d > rubberBandDistance) wantedSpeed *= 1.15f;
                else if (d < -rubberBandDistance) wantedSpeed *= 0.85f;
            }

            Throttle = _car.SpeedKmh < wantedSpeed ? 1f : 0f;
            Brake = _car.SpeedKmh > wantedSpeed + 20f ? 0.7f : 0f;
            Handbrake = cornerFactor > 0.8f && _car.SpeedKmh > 60f;
            Nitro = cornerFactor < 0.1f && skill > 0.85f;
        }
    }
}
