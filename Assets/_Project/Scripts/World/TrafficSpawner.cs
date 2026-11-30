using System.Collections.Generic;
using System.Linq;
using RaceReaper.Vehicle;
using UnityEngine;

namespace RaceReaper.World
{
    /// <summary>Keeps a number of civilian cars driving around the player on the road grid.</summary>
    public class TrafficSpawner : MonoBehaviour
    {
        public GameObject[] carPrefabs;
        public CityGridGenerator city;
        public CityGridGenerator[] districts;   // extra districts; their roads and the connectors get traffic too
        public Transform player;
        public int targetCount = 14;
        public float spawnMin = 60f, spawnMax = 220f, despawn = 300f;

        readonly List<TrafficDriver> _cars = new List<TrafficDriver>();
        List<Vector3> _nodes;
        float _timer;

        void Start()
        {
            var roots = new List<Transform>();
            if (city) roots.Add(city.transform);
            if (districts != null) roots.AddRange(districts.Where(d => d).Select(d => d.transform));
            var connectors = GameObject.Find("World Connectors");
            if (connectors) roots.Add(connectors.transform);
            _nodes = roots.SelectMany(r => r.GetComponentsInChildren<Transform>())
                .Where(t => t.name.StartsWith("Node_")).Select(t => t.position).ToList();
        }

        void Update()
        {
            if (_nodes == null || _nodes.Count < 2 || carPrefabs == null || carPrefabs.Length == 0) return;
            if (!player || !player.gameObject.activeInHierarchy)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p) player = p.transform; else return;
            }
            _cars.RemoveAll(c => !c);
            foreach (var c in _cars.ToArray())
                if (Vector3.Distance(c.transform.position, player.position) > despawn) { _cars.Remove(c); Destroy(c.gameObject); }

            _timer += Time.deltaTime;
            if (_timer < 0.5f || _cars.Count >= targetCount) return;
            _timer = 0f;

            var candidates = _nodes.Where(n => { float d = Vector3.Distance(n, player.position); return d > spawnMin && d < spawnMax; }).ToList();
            if (candidates.Count == 0) return;
            Vector3 from = candidates[Random.Range(0, candidates.Count)];
            var neighbours = _nodes.Where(n => { float d = Vector3.Distance(n, from); return d > 30f && d < 110f; }).ToList();
            if (neighbours.Count == 0) return;
            Vector3 to = neighbours[Random.Range(0, neighbours.Count)];
            Vector3 dir = (to - from).normalized;
            Vector3 pos = from + dir * 10f + Vector3.Cross(Vector3.up, dir) * 3.4f + Vector3.up * 0.8f;
            if (Physics.CheckSphere(pos + Vector3.up, 2.5f)) return;

            var go = Instantiate(carPrefabs[Random.Range(0, carPrefabs.Length)], pos, Quaternion.LookRotation(dir));
            go.name = "Traffic Car";
            var driver = go.GetComponent<TrafficDriver>() ?? go.AddComponent<TrafficDriver>();
            driver.nodes = _nodes;
            driver.Begin(from, to);
            _cars.Add(driver);
        }
    }
}
