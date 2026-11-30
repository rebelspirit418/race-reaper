using System.Collections.Generic;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.World
{
    /// <summary>
    /// Civilian traffic driver: follows the road grid node to node, keeps to the right lane, slows for corners
    /// and brakes for obstacles ahead. Works as ICarInput for CarController.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class TrafficDriver : MonoBehaviour, ICarInput
    {
        public float cruiseKmh = 45f;
        public float laneOffset = 3.4f;
        public float nodeSpacing = 74f;
        public List<Vector3> nodes;          // shared road grid node positions (world)

        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Steer { get; private set; }
        public bool Handbrake => false;
        public bool Nitro => false;

        struct Hold { public Vector3 pos; public float radius, until; }
        static readonly List<Hold> Holds = new List<Hold>();

        /// <summary>Red light from a phone hack: traffic near pos stops for a while.</summary>
        public static void HoldTraffic(Vector3 pos, float radius, float seconds)
        {
            Holds.RemoveAll(h => h.until < Time.time);
            Holds.Add(new Hold { pos = pos, radius = radius, until = Time.time + seconds });
        }

        static bool IsHeld(Vector3 p)
        {
            foreach (var h in Holds) if (h.until > Time.time && (p - h.pos).sqrMagnitude < h.radius * h.radius) return true;
            return false;
        }

        CarController _car;
        Vector3 _from, _to;
        bool _hasRoute;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _car.playerControlled = false;
            _car.aiInput = this;
        }

        public void Begin(Vector3 from, Vector3 to)
        {
            _from = from; _to = to; _hasRoute = true;
        }

        void FixedUpdate()
        {
            if (!_hasRoute || _car.aiInput != (ICarInput)this) { Throttle = 0; Brake = 1; return; }

            Vector3 dir = (_to - _from).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 target = _to - dir * 6f + right * laneOffset;
            Vector3 flatPos = new Vector3(transform.position.x, _to.y, transform.position.z);

            if (Vector3.Distance(flatPos, _to + right * laneOffset) < 9f) PickNext();

            Vector3 local = transform.InverseTransformPoint(new Vector3(target.x, transform.position.y, target.z));
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            Steer = Mathf.Clamp(angle / 30f, -1f, 1f);

            float wanted = Mathf.Abs(angle) > 25f ? cruiseKmh * 0.45f : cruiseKmh;
            bool blocked = Physics.Raycast(transform.position + Vector3.up * 0.8f + transform.forward * 2.5f, transform.forward, 12f);
            if (blocked || IsHeld(transform.position)) wanted = 0f;
            Throttle = _car.SpeedKmh < wanted ? 0.6f : 0f;
            Brake = _car.SpeedKmh > wanted + 8f || wanted == 0f ? 0.8f : 0f;
        }

        void PickNext()
        {
            Vector3 prev = _from;
            _from = _to;
            var options = new List<Vector3>();
            foreach (var n in nodes)
            {
                float d = Vector3.Distance(n, _from);
                if (d > nodeSpacing * 0.5f && d < nodeSpacing * 1.5f && Vector3.Distance(n, prev) > 1f) options.Add(n);
            }
            if (options.Count == 0) options.Add(prev); // dead end: U-turn
            _to = options[Random.Range(0, options.Count)];
        }
    }
}
