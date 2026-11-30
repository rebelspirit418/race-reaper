using System.Collections.Generic;
using RaceReaper.Combat;
using RaceReaper.Heat;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.World
{
    /// <summary>
    /// Keeps people walking the sidewalks around the player: each one loops the edge of a city block,
    /// some turn back now and then. Hitting one with a car at speed knocks them down and adds heat.
    /// Bodies come from HumanoidVisuals (skinned walker, or the procedural fallback).
    /// </summary>
    public class Pedestrians : MonoBehaviour
    {
        public Transform player;
        public int count = 22;
        public float spawnRadius = 140f, despawnRadius = 190f;
        public float inset = 1.6f;          // distance from the curb
        public float heatPerHit = 20f;

        class Walker
        {
            public GameObject go;
            public Bounds block;
            public float t, speed, dir;
            public Health health;
            public float deadFor;
        }

        readonly List<Bounds> _blocks = new List<Bounds>();
        readonly List<Walker> _walkers = new List<Walker>();
        float _timer;

        void Start()
        {
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.gameObject.name == "Sidewalk") _blocks.Add(r.bounds);
        }

        void Update()
        {
            if (!player || !player.gameObject.activeInHierarchy)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (!p) return;
                player = p.transform;
            }
            float dt = Time.deltaTime;
            for (int i = _walkers.Count - 1; i >= 0; i--)
            {
                var w = _walkers[i];
                if (!w.go) { _walkers.RemoveAt(i); continue; }
                if (w.health && w.health.IsDead)
                {
                    w.deadFor += dt;
                    if (w.deadFor > 10f) { Destroy(w.go); _walkers.RemoveAt(i); }
                    continue;
                }
                if (Vector3.Distance(w.go.transform.position, player.position) > despawnRadius) { Destroy(w.go); _walkers.RemoveAt(i); continue; }
                Step(w, dt);
            }

            _timer += dt;
            if (_timer < 0.4f || _walkers.Count >= count || _blocks.Count == 0) return;
            _timer = 0f;
            var near = _blocks.FindAll(b => { float d = Vector3.Distance(b.center, player.position); return d > 25f && d < spawnRadius; });
            if (near.Count == 0) return;
            Spawn(near[Random.Range(0, near.Count)]);
        }

        void Spawn(Bounds block)
        {
            var go = new GameObject("Pedestrian");
            var w = new Walker { go = go, block = block, t = Random.value, speed = Random.Range(1.1f, 1.6f), dir = Random.value < 0.5f ? 1f : -1f };
            go.transform.position = Point(w) + Vector3.up;
            var col = go.AddComponent<CapsuleCollider>();
            col.isTrigger = true; col.height = 1.8f; col.radius = 0.4f;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            w.health = go.AddComponent<Health>();
            w.health.maxHealth = 20f;
            go.AddComponent<PedestrianHit>().owner = this;
            Animation.HumanoidVisuals.Attach(go, null, h => h.skinColor = new Color(Random.Range(0.4f, 0.8f), Random.Range(0.3f, 0.6f), Random.Range(0.25f, 0.5f)), Random.Range(0.94f, 1.04f));
            _walkers.Add(w);
        }

        // Point on the block's sidewalk loop for parameter t in [0,1).
        Vector3 Point(Walker w)
        {
            var b = w.block;
            float x0 = b.min.x + inset, x1 = b.max.x - inset, z0 = b.min.z + inset, z1 = b.max.z - inset;
            float wdt = x1 - x0, dep = z1 - z0, per = 2f * (wdt + dep);
            float d = Mathf.Repeat(w.t, 1f) * per;
            Vector3 p;
            if (d < wdt) p = new Vector3(x0 + d, 0f, z0);
            else if ((d -= wdt) < dep) p = new Vector3(x1, 0f, z0 + d);
            else if ((d -= dep) < wdt) p = new Vector3(x1 - d, 0f, z1);
            else { d -= wdt; p = new Vector3(x0, 0f, z1 - d); }
            p.y = b.max.y;
            return p;
        }

        void Step(Walker w, float dt)
        {
            var b = w.block;
            float per = 2f * ((b.size.x - 2 * inset) + (b.size.z - 2 * inset));
            Vector3 before = Point(w);
            w.t += w.dir * w.speed * dt / Mathf.Max(1f, per);
            if (Random.value < 0.0008f) w.dir = -w.dir;   // occasionally turn around
            Vector3 after = Point(w);
            var tr = w.go.transform;
            tr.position = after + Vector3.up;
            Vector3 move = after - before; move.y = 0f;
            if (move.sqrMagnitude > 1e-6f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(move), 8f * dt);
        }

        public void OnHitByCar(Health h, CarController car)
        {
            if (!h || h.IsDead || car.SpeedKmh < 25f) return;
            h.TakeDamage(999f, car.gameObject);
            if (car.playerControlled && HeatSystem.Instance) HeatSystem.Instance.AddHeat(heatPerHit);
        }
    }
}
