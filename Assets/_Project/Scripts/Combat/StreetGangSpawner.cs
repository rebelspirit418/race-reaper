using System.Collections.Generic;
using UnityEngine;

namespace RaceReaper.Combat
{
    /// <summary>
    /// Spawns small street gangs near the player while on foot, so brawling and combos always have targets.
    /// Gangs are built from a prefab if set, otherwise from capsule placeholders.
    /// </summary>
    public class StreetGangSpawner : MonoBehaviour
    {
        public Transform player;
        public GameObject thugPrefab;
        public Material thugMaterial;
        public int maxAlive = 6;
        public Vector2Int gangSize = new Vector2Int(2, 4);
        public float spawnInterval = 25f;
        public float minDistance = 14f;
        public float maxDistance = 28f;
        public float despawnDistance = 90f;
        public LayerMask groundMask = ~0;

        readonly List<EnemyBrawler> _alive = new List<EnemyBrawler>();
        float _timer;

        void Update()
        {
            _alive.RemoveAll(e => !e);
            if (!player || !player.gameObject.activeInHierarchy) return;

            for (int i = _alive.Count - 1; i >= 0; i--)
                if (Vector3.Distance(_alive[i].transform.position, player.position) > despawnDistance)
                {
                    Destroy(_alive[i].gameObject);
                    _alive.RemoveAt(i);
                }

            _timer += Time.deltaTime;
            if (_timer < spawnInterval || _alive.Count >= maxAlive) return;
            _timer = 0f;
            SpawnGang();
        }

        public void SpawnGang()
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 center = player.position + new Vector3(dir.x, 0f, dir.y) * Random.Range(minDistance, maxDistance);
            int count = Random.Range(gangSize.x, gangSize.y + 1);
            for (int i = 0; i < count && _alive.Count < maxAlive; i++)
            {
                Vector3 p = center + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
                if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 60f, groundMask) && hit.point.y < player.position.y + 3f)
                    p = hit.point;
                _alive.Add(CreateThug(p + Vector3.up * 1.1f));
            }
        }

        EnemyBrawler CreateThug(Vector3 pos)
        {
            GameObject go;
            if (thugPrefab) go = Instantiate(thugPrefab, pos, Quaternion.identity);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(go.GetComponent<CapsuleCollider>());
                go.transform.position = pos;
                if (thugMaterial) go.GetComponent<Renderer>().sharedMaterial = thugMaterial;
                var cc = go.AddComponent<CharacterController>();
                cc.height = 1.85f; cc.radius = 0.35f;
                go.AddComponent<Health>().maxHealth = Random.Range(45f, 80f);
                go.AddComponent<EnemyBrawler>();
                go.AddComponent<Animation.ProceduralHumanoid>().skinColor = new Color(Random.Range(0.35f, 0.8f), Random.Range(0.25f, 0.6f), Random.Range(0.2f, 0.5f));
                go.AddComponent<Animation.ProceduralAnimator>();
            }
            go.name = "Street Thug";
            var e = go.GetComponent<EnemyBrawler>();
            e.target = player;
            return e;
        }
    }
}
