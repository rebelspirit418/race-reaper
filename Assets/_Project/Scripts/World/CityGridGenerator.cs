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
                    if (Random.value < parkChance) continue;
                    BuildBlock(blocksRoot, c);
                }

            if (addStreetLights) BuildStreetLights(cell, width, depth);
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
                    }
                    b.name = "Building";
                    b.isStatic = true;
                }
        }

        void BuildStreetLights(float cell, float width, float depth)
        {
            var root = new GameObject("Street Lights").transform;
            root.SetParent(transform, false);
            for (int z = 0; z <= blocksZ; z++)
                for (float x = 0; x < width; x += streetLightSpacing)
                    AddLight(root, new Vector3(x, 7f, z * cell + 1f));
            for (int x = 0; x <= blocksX; x++)
                for (float z = 0; z < depth; z += streetLightSpacing)
                    AddLight(root, new Vector3(x * cell + 1f, 7f, z));
        }

        void AddLight(Transform root, Vector3 pos)
        {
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
