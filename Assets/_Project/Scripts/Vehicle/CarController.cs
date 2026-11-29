using RaceReaper.Core;
using UnityEngine;

namespace RaceReaper.Vehicle
{
    [System.Serializable]
    public class Wheel
    {
        public WheelCollider collider;
        public Transform visual;
        public bool steer;
        public bool drive;
        public bool handbrake;
    }

    /// <summary>
    /// Arcade car physics on top of WheelColliders: 2000s-style handling with drift assist,
    /// nitrous, downforce and speed-sensitive steering. Works for player and AI (via ICarInput).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        [Header("Wheels")]
        public Wheel[] wheels;
        public Transform centerOfMass;

        [Header("Engine")]
        public float motorTorque = 1800f;
        public float brakeTorque = 4000f;
        public float maxSpeedKmh = 260f;
        public AnimationCurve torqueBySpeed = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.25f);

        [Header("Steering")]
        public float maxSteerAngle = 32f;
        public float minSteerAngleAtTopSpeed = 8f;
        public float steerSpeed = 6f;

        [Header("Drift")]
        [Range(0f, 1f)] public float driftAssist = 0.6f;
        public float handbrakeSideStiffness = 0.45f;
        public float driftYawAssist = 2.5f;

        [Header("Nitrous")]
        public float nitroForce = 9000f;
        public float nitroCapacity = 4f;
        public float nitroRefillPerSecond = 0.25f;

        [Header("Stability")]
        public float downforce = 80f;
        public float antiRoll = 6000f;

        public bool playerControlled = true;
        public ICarInput aiInput;

        public float SpeedKmh => _rb.linearVelocity.magnitude * 3.6f;
        public float ForwardSpeedKmh => Vector3.Dot(_rb.linearVelocity, transform.forward) * 3.6f;
        public float DriftAngle { get; private set; }
        public bool IsDrifting => Mathf.Abs(DriftAngle) > 15f && SpeedKmh > 40f;
        public float Nitro01 => _nitro / nitroCapacity;
        public bool NitroActive { get; private set; }
        public Rigidbody Body => _rb;

        Rigidbody _rb;
        float _steer;
        float _nitro;
        float[] _baseSideStiffness;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (centerOfMass) _rb.centerOfMass = centerOfMass.localPosition;
            _nitro = nitroCapacity;
            _baseSideStiffness = new float[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
                _baseSideStiffness[i] = wheels[i].collider.sidewaysFriction.stiffness;
        }

        void FixedUpdate()
        {
            ReadInput(out float throttle, out float brake, out float steer, out bool handbrake, out bool nitro);

            float speed01 = Mathf.Clamp01(SpeedKmh / maxSpeedKmh);
            float steerLimit = Mathf.Lerp(maxSteerAngle, minSteerAngleAtTopSpeed, speed01);
            _steer = Mathf.MoveTowards(_steer, steer * steerLimit, steerSpeed * maxSteerAngle * Time.fixedDeltaTime);

            bool reversing = brake > 0.1f && ForwardSpeedKmh < 5f;
            float drive = reversing ? -brake * 0.5f : throttle;
            float torque = SpeedKmh < maxSpeedKmh ? motorTorque * torqueBySpeed.Evaluate(speed01) * drive : 0f;
            float brakeForce = (!reversing && brake > 0.1f) ? brake * brakeTorque : 0f;

            int driveWheels = 0;
            foreach (var w in wheels) if (w.drive) driveWheels++;

            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                if (w.steer) w.collider.steerAngle = _steer;
                w.collider.motorTorque = w.drive && driveWheels > 0 ? torque / driveWheels : 0f;
                w.collider.brakeTorque = brakeForce + (handbrake && w.handbrake ? brakeTorque * 1.5f : 0f);

                var side = w.collider.sidewaysFriction;
                float target = handbrake && w.handbrake ? _baseSideStiffness[i] * handbrakeSideStiffness : _baseSideStiffness[i];
                side.stiffness = Mathf.Lerp(side.stiffness, target, 10f * Time.fixedDeltaTime);
                w.collider.sidewaysFriction = side;
            }

            UpdateDrift(steer);
            UpdateNitro(nitro && throttle > 0.1f);
            ApplyAntiRoll();
            _rb.AddForce(-transform.up * downforce * _rb.linearVelocity.magnitude);
        }

        void Update()
        {
            foreach (var w in wheels)
            {
                if (!w.visual) continue;
                w.collider.GetWorldPose(out var pos, out var rot);
                w.visual.SetPositionAndRotation(pos, rot);
            }
        }

        void ReadInput(out float throttle, out float brake, out float steer, out bool handbrake, out bool nitro)
        {
            if (playerControlled)
            {
                throttle = InputReader.Throttle; brake = InputReader.Brake; steer = InputReader.Steer;
                handbrake = InputReader.Handbrake; nitro = InputReader.Nitro;
            }
            else if (aiInput != null)
            {
                throttle = aiInput.Throttle; brake = aiInput.Brake; steer = aiInput.Steer;
                handbrake = aiInput.Handbrake; nitro = aiInput.Nitro;
            }
            else
            {
                throttle = 0; brake = 1; steer = 0; handbrake = true; nitro = false;
            }
        }

        void UpdateDrift(float steerInput)
        {
            Vector3 v = _rb.linearVelocity;
            if (v.sqrMagnitude < 4f) { DriftAngle = 0f; return; }
            DriftAngle = Vector3.SignedAngle(transform.forward, v.normalized, Vector3.up);

            // Help the car hold a slide like classic arcade racers instead of spinning out.
            if (IsDrifting)
            {
                _rb.AddTorque(Vector3.up * steerInput * driftYawAssist * driftAssist, ForceMode.Acceleration);
                // Gently rotate velocity toward the nose so slides stay controllable.
                Vector3 desired = Quaternion.AngleAxis(-DriftAngle * driftAssist * 0.02f, Vector3.up) * v;
                _rb.linearVelocity = Vector3.Lerp(v, desired, 0.5f);
            }
        }

        void UpdateNitro(bool wantNitro)
        {
            NitroActive = wantNitro && _nitro > 0f;
            if (NitroActive)
            {
                _nitro = Mathf.Max(0f, _nitro - Time.fixedDeltaTime);
                _rb.AddForce(transform.forward * nitroForce);
            }
            else
            {
                _nitro = Mathf.Min(nitroCapacity, _nitro + nitroRefillPerSecond * Time.fixedDeltaTime);
            }
        }

        public void AddNitro(float seconds) => _nitro = Mathf.Min(nitroCapacity, _nitro + seconds);

        void ApplyAntiRoll()
        {
            // Pairs wheels 0-1 (front) and 2-3 (rear) if present.
            for (int pair = 0; pair + 1 < wheels.Length; pair += 2)
            {
                var a = wheels[pair].collider;
                var b = wheels[pair + 1].collider;
                float travelA = 1f, travelB = 1f;
                bool groundedA = a.GetGroundHit(out var hitA);
                bool groundedB = b.GetGroundHit(out var hitB);
                if (groundedA) travelA = (-a.transform.InverseTransformPoint(hitA.point).y - a.radius) / a.suspensionDistance;
                if (groundedB) travelB = (-b.transform.InverseTransformPoint(hitB.point).y - b.radius) / b.suspensionDistance;
                float force = (travelA - travelB) * antiRoll;
                if (groundedA) _rb.AddForceAtPosition(a.transform.up * -force, a.transform.position);
                if (groundedB) _rb.AddForceAtPosition(b.transform.up * force, b.transform.position);
            }
        }
    }

    public interface ICarInput
    {
        float Throttle { get; }
        float Brake { get; }
        float Steer { get; }
        bool Handbrake { get; }
        bool Nitro { get; }
    }
}
