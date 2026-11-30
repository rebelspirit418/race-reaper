using System.Collections.Generic;
using UnityEngine;

namespace RaceReaper.World
{
    /// <summary>
    /// Greybox city generator. Builds a road grid and building blocks for a district so driving and
    /// pursuits can be tested before real art arrives. Later, swap block prefabs for asset-store buildings.
    /// Use the context menu "Generate" in the inspector.
    /// </summary>
    public class CityGridGenerator : MonoBehaviour
    {
        public int seed = 1337;
        public int blocksX = 8;
        public int blocksZ = 8;
        public float blockSize = 60f;
        public float roadWidth = 14f;
        public Vector2 buildingHeight = new Vector2(12f, 90f);
        [Range(0f, 1f)] public float parkChance = 0.08f;
        public GameObject[] buildingPrefabs;     // optional; cubes are used when empty
        public Material roadMaterial;
        public Material buildingMaterial;
        public bool addStreetLights = true;
        public float streetLightSpacing = 30f;
        public Color streetLightColor = new Color(1f, 0.72f, 0.4f);

        [Header("Dressing")]
        public Material sidewalkMaterial;
        public Material markingMaterial;
        public Material lampPoleMaterial;
        public Material lampHeadMaterial;
        public Material[] neonMaterials;
        [Range(0f, 1f)] public float neonChance = 0.35f;
        public float windowBayWidth = 4f;
        public float windowFloorHeight = 3.5f;
        public int windowsPerTexture = 8;

        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        /// <summary>Window textures are tiled per building at runtime so every tower gets real-size floors.</summary>
        void Awake()
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r.gameObject.name != "Building") continue;
                Vector3 sc = r.transform.lossyScale;
                float tx = Mathf.Max(1f, sc.x / (windowBayWidth * windowsPerTexture));
                float ty = Mathf.Max(1f, sc.y / (windowFloorHeight * windowsPerTexture));
                r.GetPropertyBlock(mpb);
                mpb.SetVector(BaseMapSt, new Vector4(tx, ty, Random.value, Random.value));
                r.SetPropertyBlock(mpb);
            }
        }

        public List<Transform> RoadNodes { get; } = new List<Transform>();

        [ContextMenu("Generate")]
        public void Generate()
        {
            Clear();
            Random.InitState(seed);
            float cell = blockSize + roadWidth;
            float width = blocksX * cell + roadWidth;
            float depth = blocksZ * cell + roadWidth;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Road Surface";
            ground.transform.SetParent(transform, false);
            ground.transform.localPosition = new Vector3(width / 2f, 0f, depth / 2f);
            ground.transform.localScale = new Vector3(width / 10f, 1f, depth / 10f);
            if (roadMaterial) ground.GetComponent<Renderer>().sharedMaterial = roadMaterial;

            var nodesRoot = new GameObject("Road Nodes").transform;
            nodesRoot.SetParent(transform, false);
            for (int x = 0; x <= blocksX; x++)
                for (int z = 0; z <= blocksZ; z++)
                {
                    var n = new GameObject($"Node_{x}_{z}").transform;
                    n.SetParent(nodesRoot, false);
                    n.localPosition = new Vector3(x * cell + roadWidth / 2f, 0.5f, z * cell + roadWidth / 2f);
                    RoadNodes.Add(n);
                }

            var blocksRoot = new GameObject("Blocks").transform;
            blocksRoot.SetParent(transform, false);
            for (int x = 0; x < blocksX; x++)
                for (int z = 0; z < blocksZ; z++)
                {
                    Vector3 c = new Vector3(x * cell + roadWidth + blockSize / 2f, 0f, z * cell + roadWidth + blockSize / 2f);
                    BuildSidewalk(blocksRoot, c);
                    if (Random.value < parkChance) continue;
                    BuildBlock(blocksRoot, c);
                }

            if (addStreetLights) BuildStreetLights(cell, width, depth);
            BuildMarkings(cell, width, depth);
        }

        void BuildBlock(Transform parent, Vector3 center)
        {
            // Split each block into 1-4 lots for a less uniform skyline.
            int split = Random.Range(1, 3);
            float lot = blockSize / split;
            for (int i = 0; i < split; i++)
                for (int j = 0; j < split; j++)
                {
                    Vector3 p = center + new Vector3((i + 0.5f) * lot - blockSize / 2f, 0f, (j + 0.5f) * lot - blockSize / 2f);
                    float h = Mathf.Lerp(buildingHeight.x, buildingHeight.y, Mathf.Pow(Random.value, 2.2f));
                    GameObject b;
                    if (buildingPrefabs != null && buildingPrefabs.Length > 0)
                    {
                        b = Instantiate(buildingPrefabs[Random.Range(0, buildingPrefabs.Length)], parent);
                        b.transform.localPosition = p;
                        b.transform.localRotation = Quaternion.Euler(0f, 90f * Random.Range(0, 4), 0f);
                    }
                    else
                    {
                        b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        b.transform.SetParent(parent, false);
                        b.transform.localPosition = p + Vector3.up * h / 2f;
                        b.transform.localScale = new Vector3(lot * 0.9f, h, lot * 0.9f);
                        if (buildingMaterial) b.GetComponent<Renderer>().sharedMaterial = buildingMaterial;
                        if (neonMaterials != null && neonMaterials.Length > 0 && Random.value < neonChance)
                            AddNeonSign(parent, p, lot * 0.9f, h);
                    }
                    b.name = "Building";
                    b.isStatic = true;
                }
        }

        void BuildStreetLights(float cell, float width, float depth)
        {
            var root = new GameObject("Street Lights").transform;
            root.SetParent(transform, false);
            // Poles stand on the sidewalk 1 m from the curb, never inside a road or intersection.
            for (int z = 0; z < blocksZ; z++)
                for (float x = 0; x < width; x += streetLightSpacing)
                {
                    if (x % cell < roadWidth + 1f) continue;
                    AddLight(root, new Vector3(x, 7f, z * cell + roadWidth + 1f));
                }
            for (int x = 0; x < blocksX; x++)
                for (float z = 0; z < depth; z += streetLightSpacing)
                {
                    if (z % cell < roadWidth + 1f) continue;
                    AddLight(root, new Vector3(x * cell + roadWidth + 1f, 7f, z));
                }
        }

        void AddLight(Transform root, Vector3 pos)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pole.name = "Lamp Pole";
            pole.transform.SetParent(root, false);
            pole.transform.localPosition = new Vector3(pos.x, pos.y / 2f, pos.z);
            pole.transform.localScale = new Vector3(0.2f, pos.y, 0.2f);
            if (lampPoleMaterial) pole.GetComponent<Renderer>().sharedMaterial = lampPoleMaterial;
            pole.isStatic = true;
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Lamp Head";
            DestroyImmediateSafe(head.GetComponent<Collider>());
            head.transform.SetParent(root, false);
            head.transform.localPosition = pos + Vector3.up * 0.1f;
            head.transform.localScale = new Vector3(0.6f, 0.15f, 0.6f);
            if (lampHeadMaterial) head.GetComponent<Renderer>().sharedMaterial = lampHeadMaterial;
            var go = new GameObject("Lamp");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 22f;
            l.intensity = 2.5f;
            l.color = streetLightColor;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
        }

        void BuildSidewalk(Transform parent, Vector3 center)
        {
            var sw = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sw.name = "Sidewalk";
            sw.transform.SetParent(parent, false);
            sw.transform.localPosition = center + Vector3.up * 0.075f;
            sw.transform.localScale = new Vector3(blockSize, 0.15f, blockSize);
            if (sidewalkMaterial) sw.GetComponent<Renderer>().sharedMaterial = sidewalkMaterial;
            sw.isStatic = true;
        }

        void AddNeonSign(Transform parent, Vector3 lotCenter, float size, float height)
        {
            var mat = neonMaterials[Random.Range(0, neonMaterials.Length)];
            var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "Neon Sign";
            DestroyImmediateSafe(sign.GetComponent<Collider>());
            sign.transform.SetParent(parent, false);
            int side = Random.Range(0, 4);
            Vector3 dir = side switch { 0 => Vector3.forward, 1 => Vector3.back, 2 => Vector3.left, _ => Vector3.right };
            bool vertical = Random.value < 0.5f;
            float y = Random.Range(6f, Mathf.Min(height - 2f, 30f));
            sign.transform.localPosition = lotCenter + dir * (size / 2f + 0.3f) + Vector3.up * y;
            sign.transform.localRotation = Quaternion.LookRotation(dir);
            sign.transform.localScale = vertical ? new Vector3(1.2f, Random.Range(5f, 10f), 0.3f) : new Vector3(Random.Range(5f, 12f), 1.4f, 0.3f);
            sign.GetComponent<Renderer>().sharedMaterial = mat;
            var l = new GameObject("Neon Glow").AddComponent<Light>();
            l.transform.SetParent(sign.transform, false);
            l.transform.localPosition = new Vector3(0, 0, 2f);
            l.type = LightType.Point;
            l.range = 14f; l.intensity = 2f;
            l.color = mat.GetColor("_BaseColor");
            l.shadows = LightShadows.None;
        }

        void BuildMarkings(float cell, float width, float depth)
        {
            if (!markingMaterial) return;
            var root = new GameObject("Road Markings").transform;
            root.SetParent(transform, false);
            const float dash = 3f, gap = 6f;
            for (int z = 0; z <= blocksZ; z++)
                for (float x = 0; x < width; x += dash + gap)
                    Mark(root, new Vector3(x + dash / 2f, 0.02f, z * cell + roadWidth / 2f), new Vector3(dash, 0.02f, 0.18f));
            for (int x = 0; x <= blocksX; x++)
                for (float z = 0; z < depth; z += dash + gap)
                    Mark(root, new Vector3(x * cell + roadWidth / 2f, 0.02f, z + dash / 2f), new Vector3(0.18f, 0.02f, dash));
        }

        void Mark(Transform root, Vector3 pos, Vector3 size)
        {
            var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
            m.name = "Marking";
            DestroyImmediateSafe(m.GetComponent<Collider>());
            m.transform.SetParent(root, false);
            m.transform.localPosition = pos;
            m.transform.localScale = size;
            m.GetComponent<Renderer>().sharedMaterial = markingMaterial;
            m.isStatic = true;
        }

        static void DestroyImmediateSafe(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        [ContextMenu("Clear")]
        public void Clear()
        {
            RoadNodes.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
        }
    }
}
