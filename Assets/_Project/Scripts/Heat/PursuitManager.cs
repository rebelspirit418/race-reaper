using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RaceReaper.Heat
{
    /// <summary>Spawns pursuers for the current heat tier out of the player's view and tracks them.</summary>
    [RequireComponent(typeof(HeatSystem))]
    public class PursuitManager : MonoBehaviour
    {
        public float spawnMinDistance = 80f;
        public float spawnMaxDistance = 160f;
        public float despawnDistance = 350f;
        public LayerMask groundMask = ~0;
        public Transform[] roadSpawnPoints; // optional: place along roads in the city

        [Header("Escalation extras")]
        public float roadblockInterval = 35f;
        public float roadblockDistance = 130f;
        public float footPoliceInterval = 18f;
        public Material officerMaterial;

        readonly List<PursuitAI> _units = new List<PursuitAI>();
        readonly List<Combat.EnemyBrawler> _officers = new List<Combat.EnemyBrawler>();
        PoliceHelicopter _heli;
        float _roadblockTimer, _footTimer;
        HeatSystem _heat;
        float _timer;
        Camera _cam;

        void Awake()
        {
            _heat = GetComponent<HeatSystem>();
            _heat.getActivePursuers = () => _units.Where(u => u).Select(u => u.transform)
                .Concat(_officers.Where(o => o).Select(o => o.transform))
                .Concat(_heli ? new[] { _heli.transform } : new Transform[0]).ToArray();
        }

        void Update()
        {
            _units.RemoveAll(u => !u);
            if (!_heat.player) return;

            for (int i = _units.Count - 1; i >= 0; i--)
                if (Vector3.Distance(_units[i].transform.position, _heat.player.position) > despawnDistance)
                {
                    Destroy(_units[i].gameObject);
                    _units.RemoveAt(i);
                }

            if (!_heat.InPursuit)
            {
                foreach (var u in _units) u.Disengage();
                if (_heli) { Destroy(_heli.gameObject, 8f); _heli.target = null; _heli = null; }
                foreach (var o in _officers) if (o) Destroy(o.gameObject, 4f);
                _officers.Clear();
                return;
            }

            var tier = _heat.CurrentTier;
            UpdateExtras(tier);
            _timer += Time.deltaTime;
            if (_timer < tier.spawnInterval || _units.Count >= tier.maxActiveUnits) return;
            if (tier.unitPrefabs == null || tier.unitPrefabs.Length == 0) return;
            _timer = 0f;

            if (TryFindSpawn(out var pos, out var rot))
            {
                var prefab = tier.unitPrefabs[Random.Range(0, tier.unitPrefabs.Length)];
                var go = Instantiate(prefab, pos, rot);
                var ai = go.GetComponent<PursuitAI>();
                if (ai)
                {
                    ai.target = _heat.player;
                    ai.heat = _heat;
                    _units.Add(ai);
                }
            }
        }

        void UpdateExtras(HeatTier tier)
        {
            Transform p = _heat.player;
            if (tier.helicopter && !_heli) _heli = PoliceHelicopter.Create(p);
            if (_heli) _heli.target = p;

            var rb = p.GetComponentInParent<Rigidbody>();
            bool inCar = rb && p.GetComponent<Vehicle.CarController>();
            _roadblockTimer += Time.deltaTime;
            if (tier.roadblocks && inCar && _roadblockTimer > roadblockInterval && rb.linearVelocity.magnitude > 10f)
            {
                _roadblockTimer = 0f;
                SpawnRoadblock(p.position + rb.linearVelocity.normalized * roadblockDistance, rb.linearVelocity.normalized);
            }

            _officers.RemoveAll(o => !o);
            _footTimer += Time.deltaTime;
            bool officersAllowed = !inCar && (tier.agentsOnFoot || _heat.Tier >= 2);
            if (officersAllowed && _footTimer > footPoliceInterval && _officers.Count < 2 + _heat.Tier)
            {
                _footTimer = 0f;
                for (int i = 0; i < 2; i++) _officers.Add(SpawnOfficer(p));
            }
        }

        void SpawnRoadblock(Vector3 center, Vector3 dir)
        {
            if (!Physics.Raycast(center + Vector3.up * 40f, Vector3.down, out var hit, 80f, groundMask) || IsVisible(hit.point)) return;
            var tier = _heat.CurrentTier;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Quaternion side = Quaternion.LookRotation(right);
            if (tier.unitPrefabs != null && tier.unitPrefabs.Length > 0)
                foreach (float off in new[] { -3f, 3f })
                {
                    var go = Instantiate(tier.unitPrefabs[0], hit.point + right * off + Vector3.up * 0.6f, side);
                    go.name = "Roadblock Unit";
                    var ai = go.GetComponent<PursuitAI>();
                    if (ai) Destroy(ai);
                    var car = go.GetComponent<Vehicle.CarController>();
                    if (car) { car.playerControlled = false; car.aiInput = null; }
                    Destroy(go, 90f);
                }
            var spikes = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spikes.name = "Spike Strip";
            spikes.transform.position = hit.point - dir * 12f + Vector3.up * 0.05f;
            spikes.transform.rotation = side;
            spikes.transform.localScale = new Vector3(0.6f, 0.1f, 9f);
            spikes.GetComponent<Collider>().isTrigger = true;
            spikes.AddComponent<SpikeStrip>();
        }

        Combat.EnemyBrawler SpawnOfficer(Transform target)
        {
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(18f, 28f);
            Vector3 pos = target.position + new Vector3(d.x, 1.1f, d.y);
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = _heat.Tier >= 4 ? "Federal Agent" : "Police Officer";
            Destroy(go.GetComponent<CapsuleCollider>());
            go.transform.position = pos;
            if (officerMaterial) go.GetComponent<Renderer>().sharedMaterial = officerMaterial;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.85f; cc.radius = 0.35f;
            go.AddComponent<Combat.Health>().maxHealth = 70f + 20f * _heat.Tier;
            var e = go.AddComponent<Combat.EnemyBrawler>();
            go.AddComponent<Animation.ProceduralHumanoid>().pantsColor = new Color(0.04f, 0.05f, 0.12f);
            go.AddComponent<Animation.ProceduralAnimator>();
            e.target = target;
            e.moveSpeed = 4.5f + 0.3f * _heat.Tier;
            e.attackDamage = 9f + 2f * _heat.Tier;
            e.moneyOnKO = 0;
            return e;
        }

        bool TryFindSpawn(out Vector3 pos, out Quaternion rot)
        {
            if (!_cam) _cam = Camera.main;
            Vector3 p = _heat.player.position;

            if (roadSpawnPoints != null && roadSpawnPoints.Length > 0)
            {
                var candidates = roadSpawnPoints.Where(s =>
                {
                    float d = Vector3.Distance(s.position, p);
                    return d > spawnMinDistance && d < spawnMaxDistance && !IsVisible(s.position);
                }).ToArray();
                if (candidates.Length > 0)
                {
                    var s = candidates[Random.Range(0, candidates.Length)];
                    pos = s.position; rot = Quaternion.LookRotation(p - s.position);
                    return true;
                }
            }

            for (int i = 0; i < 10; i++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(spawnMinDistance, spawnMaxDistance);
                Vector3 c = p + new Vector3(r.x, 50f, r.y);
                if (Physics.Raycast(c, Vector3.down, out var hit, 120f, groundMask) && !IsVisible(hit.point))
                {
                    pos = hit.point + Vector3.up * 0.5f;
                    rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(p - pos, Vector3.up));
                    return true;
                }
            }
            pos = default; rot = default;
            return false;
        }

        bool IsVisible(Vector3 point)
        {
            if (!_cam) return false;
            Vector3 vp = _cam.WorldToViewportPoint(point);
            return vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
        }
    }
}
