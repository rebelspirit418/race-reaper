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

        readonly List<PursuitAI> _units = new List<PursuitAI>();
        HeatSystem _heat;
        float _timer;
        Camera _cam;

        void Awake()
        {
            _heat = GetComponent<HeatSystem>();
            _heat.getActivePursuers = () => _units.Where(u => u).Select(u => u.transform).ToArray();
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
                return;
            }

            var tier = _heat.CurrentTier;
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
