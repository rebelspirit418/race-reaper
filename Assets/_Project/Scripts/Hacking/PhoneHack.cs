using System.Collections.Generic;
using RaceReaper.Core;
using RaceReaper.Heat;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.Hacking
{
    /// <summary>
    /// Phone scanner and hacker. Tab toggles scan mode (slows time slightly, highlights hackables in range),
    /// E hacks the target closest to screen center. Each hack gives points; points and money buy hack upgrades.
    /// Works on foot and from the car.
    /// </summary>
    public class PhoneHack : MonoBehaviour
    {
        public int hackLevel = 1;
        public float scanTimeScale = 0.6f;
        public LayerMask hackableMask = ~0;

        public bool Scanning { get; private set; }
        public Hackable Target { get; private set; }
        public int Points { get; private set; }

        readonly List<Hackable> _inRange = new List<Hackable>();
        float _readyAt;

        void Update()
        {
            if (InputReader.ScanPressed) SetScanning(!Scanning);
            if (!Scanning) return;

            RefreshTargets();
            if (InputReader.HackPressed && Target && Time.unscaledTime >= _readyAt) Execute(Target);
        }

        void SetScanning(bool on)
        {
            Scanning = on;
            Time.timeScale = on ? scanTimeScale : 1f;
            if (!on) { foreach (var h in _inRange) if (h) h.SetHighlighted(false); _inRange.Clear(); Target = null; }
        }

        void RefreshTargets()
        {
            foreach (var h in _inRange) if (h) h.SetHighlighted(false);
            _inRange.Clear();
            var cam = Camera.main;
            float best = float.MaxValue;
            Target = null;
            foreach (var c in Physics.OverlapSphere(transform.position, GameRules.HackScanRadius, hackableMask, QueryTriggerInteraction.Collide))
            {
                var h = c.GetComponentInParent<Hackable>();
                if (!h || _inRange.Contains(h) || h.requiredHackLevel > hackLevel) continue;
                _inRange.Add(h);
                h.SetHighlighted(true);
                if (!cam || !h.Available) continue;
                Vector3 vp = cam.WorldToViewportPoint(h.transform.position);
                if (vp.z < 0) continue;
                float d = (new Vector2(vp.x, vp.y) - new Vector2(0.5f, 0.5f)).sqrMagnitude;
                if (d < best) { best = d; Target = h; }
            }
        }

        void Execute(Hackable h)
        {
            _readyAt = Time.unscaledTime + GameRules.HackBaseCooldown / hackLevel;
            switch (h.type)
            {
                case HackType.Atm:
                    PlayerProfile.AddMoney(h.moneyReward > 0 ? h.moneyReward : 300 * hackLevel);
                    if (HeatSystem.Instance) HeatSystem.Instance.AddHeat(20f);
                    break;
                case HackType.Camera:
                    if (HeatSystem.Instance) HeatSystem.Instance.ReduceHeat(h.heatReduction > 0 ? h.heatReduction : 40f);
                    break;
                case HackType.PoliceCar:
                    var car = h.GetComponentInParent<CarController>();
                    var w = h.GetComponentInParent<Wreckable>();
                    if (w) w.Wreck(Vector3.up * 2f);
                    else if (car) { car.aiInput = null; car.playerControlled = false; }
                    break;
                case HackType.TrafficLight:
                    World.TrafficDriver.HoldTraffic(h.transform.position, 45f, 12f);
                    break;
                case HackType.Barrier:
                    foreach (var col in h.GetComponentsInChildren<Collider>()) if (!col.isTrigger) col.enabled = !col.enabled;
                    foreach (var r in h.GetComponentsInChildren<Renderer>()) r.enabled = !r.enabled;
                    break;
                case HackType.SteamPipe:
                    SteamBurst(h.transform.position);
                    break;
            }
            h.Hack();
            Points += h.pointsReward;
            PlayerProfile.AddReputation(h.pointsReward / 2);
        }

        /// <summary>Steam burst: stuns and knocks back everyone nearby and blocks the street for pursuers.</summary>
        void SteamBurst(Vector3 pos)
        {
            foreach (var c in Physics.OverlapSphere(pos, 8f))
            {
                var hp = c.GetComponentInParent<Combat.Health>();
                if (hp && !hp.isPlayer) hp.TakeDamage(10f, gameObject, 3f);
                var brawler = c.GetComponentInParent<Combat.EnemyBrawler>();
                if (brawler) brawler.Knockback((c.transform.position - pos).normalized * 6f);
                var rb = c.attachedRigidbody;
                if (rb && !rb.isKinematic) rb.AddExplosionForce(rb.mass * 8f, pos, 10f, 1f, ForceMode.Impulse);
            }
            var cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cloud.name = "Steam Cloud";
            cloud.transform.position = pos + Vector3.up * 2f;
            cloud.transform.localScale = Vector3.one * 9f;
            Destroy(cloud.GetComponent<Collider>());
            var wall = new GameObject("Steam Block");
            wall.transform.position = pos;
            var box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(10f, 4f, 10f);
            Destroy(cloud, 6f);
            Destroy(wall, 6f);
        }

        public bool TryUpgrade(int cost)
        {
            if (!PlayerProfile.TrySpend(cost)) return false;
            hackLevel++;
            return true;
        }

        void OnDisable() { if (Scanning) SetScanning(false); }
    }
}
