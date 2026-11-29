using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Heat
{
    /// <summary>
    /// Pursuit driver: chases the player, tries to ram/box, busts the player when they are stopped and surrounded.
    /// Works as ICarInput for CarController.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class PursuitAI : MonoBehaviour, ICarInput
    {
        public Transform target;
        public HeatSystem heat;
        public float aggression = 0.7f;
        public float lookAhead = 0.6f;    // seconds of target velocity prediction
        public float bustRadius = 7f;
        public float bustTime = 3f;
        public float bustMaxPlayerSpeedKmh = 8f;
        public float obstacleProbe = 12f;

        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Steer { get; private set; }
        public bool Handbrake { get; private set; }
        public bool Nitro { get; private set; }

        CarController _car;
        Rigidbody _targetRb;
        bool _disengaged;
        float _bustTimer;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _car.playerControlled = false;
            _car.aiInput = this;
        }

        public void Disengage() => _disengaged = true;

        void FixedUpdate()
        {
            if (!target) { Throttle = 0; Brake = 1; return; }
            if (!_targetRb) _targetRb = target.GetComponentInParent<Rigidbody>();

            Vector3 aim = target.position;
            if (_targetRb) aim += _targetRb.linearVelocity * lookAhead;

            if (_disengaged)
            {
                // Drive away from the player and let the manager despawn.
                aim = transform.position + (transform.position - target.position);
            }

            Vector3 local = transform.InverseTransformPoint(aim);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            Steer = Mathf.Clamp(angle / 35f, -1f, 1f);

            // Simple obstacle avoidance.
            if (Physics.Raycast(transform.position + Vector3.up * 0.7f, transform.forward, out var hit, obstacleProbe)
                && hit.rigidbody != _targetRb)
            {
                Steer += transform.InverseTransformPoint(hit.point).x > 0f ? -0.6f : 0.6f;
                Steer = Mathf.Clamp(Steer, -1f, 1f);
            }

            float dist = local.magnitude;
            bool behind = local.z < 0;
            Throttle = behind ? 0.4f : Mathf.Lerp(0.6f, 1f, aggression);
            Brake = behind && dist < 20f ? 0.6f : 0f;
            Handbrake = Mathf.Abs(angle) > 70f && _car.SpeedKmh > 50f;
            Nitro = !behind && dist > 60f && aggression > 0.5f;

            UpdateBust(dist);
        }

        void UpdateBust(float dist)
        {
            if (_disengaged || heat == null || _targetRb == null) return;
            bool playerStopped = _targetRb.linearVelocity.magnitude * 3.6f < bustMaxPlayerSpeedKmh;
            if (dist < bustRadius && playerStopped)
            {
                _bustTimer += Time.fixedDeltaTime;
                if (_bustTimer >= bustTime) { _bustTimer = 0f; heat.Bust(); }
            }
            else _bustTimer = Mathf.Max(0f, _bustTimer - Time.fixedDeltaTime * 2f);
        }
    }
}
