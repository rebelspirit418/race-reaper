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
        public Material[] scannedFacades;        // photo-scanned facades mixed with the procedural window material
        [Range(0f, 1f)] public float scannedFacadeChance = 0.7f;
        public float facadeTileMeters = 10f;     // real-world size of one scanned facade texture
        public float groundTileMeters = 4f;      // asphalt / concrete texture size
        public bool addStreetLights = true;
        public float streetLightSpacing = 30f;
        public Color streetLightColor = new Color(1f, 0.72f, 0.4f);

        [Header("Dressing")]
        public Material sidewalkMaterial;
        public Material markingMaterial;
        public Material lampPoleMaterial;
        public Material lampHeadMaterial;
        public Mesh lampConeMesh;                // soft light cone under each street lamp
        public Material lampConeMaterial;
        public Material[] neonMaterials;
        public Material beaconMaterial;          // red aircraft lights on tall roofs
        public Material roofGearMaterial;        // AC units, stair huts, masts
        public Material[] shopfrontMaterials;    // lit ground-floor windows
        public GameObject[] parkedCarPrefabs;    // visual-only cars parked along the curbs
        [Range(0f, 1f)] public float parkingChance = 0.3f;
        [Range(0f, 1f)] public float neonChance = 0.35f;
        public float windowBayWidth = 4f;
        public float windowFloorHeight = 3.5f;
        public int windowsPerTexture = 8;

        [Header("Highway, river, bridge, tunnel (R3)")]
        public bool buildOutskirts = true;
        public float highwayHeight = 16f;
        public float bridgeHeight = 26f;
        public float deckWidth = 13f;
        public Material deckMaterial;
        public Material railMaterial;
        public Material waterMaterial;
        public Material groundMaterial;

        [Header("Street props (Kenney City Kit Roads, CC0) - optional")]
        public GameObject streetLampPrefab;      // replaces the cube lamp poles when set
        public GameObject trafficLightPrefab;    // one per intersection corner
        public GameObject[] clutterPrefabs;      // dumpsters, cones, barriers, signs along sidewalks
        public Material propMaterial;            // URP material using the kit colormap
        public float propScale = 12f;            // kit tile = 1 unit = one road width
        public float clutterScale = 7f;
        public int clutterPerBlock = 2;

        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        /// <summary>Window textures are tiled per building at runtime so every tower gets real-size floors.</summary>
        void Awake()
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                string n = r.gameObject.name;
                Vector3 sc = r.transform.lossyScale;
                float tx, ty;
                if (n == "Road Surface")
                {
                    tx = sc.x * 10f / groundTileMeters; ty = sc.z * 10f / groundTileMeters;   // Plane is 10 m
                }
                else if (n == "Sidewalk")
                {
                    tx = sc.x / groundTileMeters; ty = sc.z / groundTileMeters;
                }
                else if (n != "Building") continue;
                else if (r.sharedMaterial != buildingMaterial)
                {
                    tx = Mathf.Max(1f, Mathf.Round(sc.x / facadeTileMeters));
                    ty = Mathf.Max(1f, Mathf.Round(sc.y / facadeTileMeters));
                    r.GetPropertyBlock(mpb);
                    mpb.SetVector(BaseMapSt, new Vector4(tx, ty, 0f, 0f));   // whole tiles keep windows aligned
                    r.SetPropertyBlock(mpb);
                    continue;
                }
                else
                {
                    tx = Mathf.Max(1f, sc.x / (windowBayWidth * windowsPerTexture));
                    ty = Mathf.Max(1f, sc.y / (windowFloorHeight * windowsPerTexture));
                }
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
            BuildStreetProps(cell);
            BuildParking(cell);
            BuildMarkings(cell, width, depth);
            if (buildOutskirts) BuildOutskirts(cell, width, depth);
            if (!GetComponent<BeaconBlinker>()) gameObject.AddComponent<BeaconBlinker>();
        }

        // Ground floor: a lit shop window strip on each face, so streets glow at eye level.
        void AddShopfronts(Transform parent, Vector3 lotCenter, float size)
        {
            if (shopfrontMaterials == null || shopfrontMaterials.Length == 0) return;
            foreach (var dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                if (Random.value < 0.25f) continue;   // some blank walls
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "Shopfront";
                DestroyImmediateSafe(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false);
                g.transform.localPosition = lotCenter + dir * (size / 2f + 0.06f) + Vector3.up * 1.9f;
                g.transform.localRotation = Quaternion.LookRotation(dir);
                g.transform.localScale = new Vector3(size * Random.Range(0.45f, 0.85f), 2.6f, 0.08f);
                g.GetComponent<Renderer>().sharedMaterial = shopfrontMaterials[Random.Range(0, shopfrontMaterials.Length)];
                g.isStatic = true;
            }
        }

        // Parked cars along both curbs of every street, away from intersections.
        void BuildParking(float cell)
        {
            if (parkedCarPrefabs == null || parkedCarPrefabs.Length == 0) return;
            var root = new GameObject("Parked Cars").transform;
            root.SetParent(transform, false);
            float curb = roadWidth / 2f - 1.3f;
            for (int x = 0; x < blocksX; x++)
                for (int z = 0; z <= blocksZ; z++)
                    for (float t = roadWidth + 8f; t < cell - 8f; t += 7f)
                        foreach (float side in new[] { -1f, 1f })
                            if (Random.value < parkingChance)
                                Park(root, new Vector3(x * cell + t, 0f, z * cell + roadWidth / 2f + side * curb), side > 0 ? 90f : -90f);
            for (int z = 0; z < blocksZ; z++)
                for (int x = 0; x <= blocksX; x++)
                    for (float t = roadWidth + 8f; t < cell - 8f; t += 7f)
                        foreach (float side in new[] { -1f, 1f })
                            if (Random.value < parkingChance)
                                Park(root, new Vector3(x * cell + roadWidth / 2f + side * curb, 0f, z * cell + t), side > 0 ? 180f : 0f);
        }

        void Park(Transform root, Vector3 pos, float yaw)
        {
            var car = Instantiate(parkedCarPrefabs[Random.Range(0, parkedCarPrefabs.Length)], root);
            car.name = "Parked Car";
            car.transform.localPosition = pos;
            car.transform.localRotation = Quaternion.Euler(0f, yaw + Random.Range(-2f, 2f), 0f);
            car.isStatic = true;
        }

        // Skyline detail: roof gear, a stair hut, masts with blinking beacons, rooftop billboards.
        void AddRooftop(Transform parent, Vector3 lotCenter, float size, float height)
        {
            Vector3 roof = lotCenter + Vector3.up * height;
            GameObject Piece(string n, Vector3 local, Vector3 scale, Material m, bool collider = false)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = n;
                if (!collider) DestroyImmediateSafe(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false);
                g.transform.localPosition = roof + local;
                g.transform.localScale = scale;
                if (m) g.GetComponent<Renderer>().sharedMaterial = m;
                g.isStatic = true;
                return g;
            }
            float half = size / 2f;
            int units = Random.Range(1, 4);
            for (int i = 0; i < units; i++)
                Piece("Roof Unit", new Vector3(Random.Range(-half + 3f, half - 3f), 0.9f, Random.Range(-half + 3f, half - 3f)), new Vector3(Random.Range(2f, 4f), 1.8f, Random.Range(2f, 4f)), roofGearMaterial);
            if (height > 25f)
                Piece("Stair Hut", new Vector3(Random.Range(-half + 4f, half - 4f), 1.6f, Random.Range(-half + 4f, half - 4f)), new Vector3(4f, 3.2f, 3f), roofGearMaterial);
            if (height > 45f)
            {
                float mast = Random.Range(6f, 16f);
                var at = new Vector3(Random.Range(-half * 0.5f, half * 0.5f), 0f, Random.Range(-half * 0.5f, half * 0.5f));
                Piece("Mast", at + Vector3.up * mast / 2f, new Vector3(0.35f, mast, 0.35f), roofGearMaterial);
                if (beaconMaterial)
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    b.name = "Beacon";
                    DestroyImmediateSafe(b.GetComponent<Collider>());
                    b.transform.SetParent(parent, false);
                    b.transform.localPosition = roof + at + Vector3.up * (mast + 0.3f);
                    b.transform.localScale = Vector3.one * 0.7f;
                    b.GetComponent<Renderer>().sharedMaterial = beaconMaterial;
                }
            }
            if (height > 30f && neonMaterials != null && neonMaterials.Length > 0 && Random.value < 0.3f)
            {
                // Billboard on the roof edge facing the street.
                int side = Random.Range(0, 4);
                Vector3 dir = side switch { 0 => Vector3.forward, 1 => Vector3.back, 2 => Vector3.left, _ => Vector3.right };
                Vector3 edge = dir * (half - 1.5f);
                Vector3 across = Vector3.Cross(Vector3.up, dir);
                float bw = Mathf.Min(size * 0.7f, 18f), bh = bw * 0.45f;
                foreach (float s2 in new[] { -0.35f, 0.35f })
                    Piece("Billboard Leg", edge + across * bw * s2 + Vector3.up * 2f, new Vector3(0.4f, 4f, 0.4f), roofGearMaterial);
                var panel = Piece("Billboard", edge + Vector3.up * (4f + bh / 2f), Vector3.one, neonMaterials[Random.Range(0, neonMaterials.Length)]);
                panel.transform.localRotation = Quaternion.LookRotation(dir);
                panel.transform.localScale = new Vector3(bw, bh, 0.3f);
                Piece("Billboard Frame", edge - dir * 0.25f + Vector3.up * (4f + bh / 2f), Vector3.one, roofGearMaterial).transform.localScale =
                    side < 2 ? new Vector3(bw + 0.6f, bh + 0.6f, 0.2f) : new Vector3(0.2f, bh + 0.6f, bw + 0.6f);
            }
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
                        var mat = buildingMaterial;
                        if (scannedFacades != null && scannedFacades.Length > 0 && Random.value < scannedFacadeChance)
                            mat = scannedFacades[Random.Range(0, scannedFacades.Length)];
                        if (mat) b.GetComponent<Renderer>().sharedMaterial = mat;
                        if (neonMaterials != null && neonMaterials.Length > 0 && Random.value < neonChance)
                            AddNeonSign(parent, p, lot * 0.9f, h);
                        AddRooftop(parent, p, lot * 0.9f, h);
                        AddShopfronts(parent, p, lot * 0.9f);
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
                    AddLight(root, new Vector3(x, 7f, z * cell + roadWidth + 1f), 0f);
                }
            for (int x = 0; x < blocksX; x++)
                for (float z = 0; z < depth; z += streetLightSpacing)
                {
                    if (z % cell < roadWidth + 1f) continue;
                    AddLight(root, new Vector3(x * cell + roadWidth + 1f, 7f, z), 90f);
                }
        }

        void AddLight(Transform root, Vector3 pos, float yaw)
        {
            if (streetLampPrefab)
            {
                // The kit lamp arm reaches ~0.2 tiles over the road; the light sits under its head.
                var lamp = SpawnProp(streetLampPrefab, root, new Vector3(pos.x, 0f, pos.z), yaw, propScale);
                lamp.name = "Lamp Pole";
                pos = new Vector3(pos.x, 0.55f * propScale, pos.z) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -0.18f * propScale);
                AddLampLight(root, pos);
                return;
            }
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
            AddLampLight(root, pos);
        }

        void AddLampLight(Transform root, Vector3 pos)
        {
            if (lampConeMesh && lampConeMaterial)
            {
                var cone = new GameObject("Lamp Cone");
                cone.transform.SetParent(root, false);
                cone.transform.localPosition = pos - Vector3.up * 0.2f;
                cone.transform.localScale = new Vector3(3.2f, pos.y - 0.1f, 3.2f);
                cone.AddComponent<MeshFilter>().sharedMesh = lampConeMesh;
                var mr = cone.AddComponent<MeshRenderer>();
                mr.sharedMaterial = lampConeMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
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

        // ---------- Outskirts: west apron, elevated highway through portal towers, river, high bridge, far bank tunnel ----------

        void BuildOutskirts(float cell, float width, float depth)
        {
            var root = new GameObject("Outskirts").transform;
            root.SetParent(transform, false);
            float z = (blocksZ / 2) * cell + roadWidth / 2f;   // highway runs above the middle east-west road
            float riverStart = width + 30f, riverEnd = width + 150f;

            Ground(root, -170f, 0f, -170f, depth + 170f);
            Ground(root, width, riverStart, -170f, depth + 170f);
            Ground(root, riverEnd, width + 470f, -170f, depth + 170f);
            Ground(root, 0f, width, -170f, 0f);
            Ground(root, 0f, width, depth, depth + 170f);
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "River";
            water.transform.SetParent(root, false);
            water.transform.localPosition = new Vector3((riverStart + riverEnd) / 2f, -2.5f, depth / 2f);
            water.transform.localScale = new Vector3((riverEnd - riverStart) / 10f, 1f, (depth + 340f) / 10f);
            if (waterMaterial) water.GetComponent<Renderer>().sharedMaterial = waterMaterial;
            DestroyImmediateSafe(water.GetComponent<Collider>());

            Vector3[] path =
            {
                new Vector3(-150f, 0.05f, z),
                new Vector3(-55f, highwayHeight, z),
                new Vector3(width + 15f, highwayHeight, z),
                new Vector3(riverStart + 25f, bridgeHeight, z),
                new Vector3(riverEnd - 25f, bridgeHeight, z),
                new Vector3(riverEnd + 20f, highwayHeight * 0.6f, z),
                new Vector3(riverEnd + 110f, 0.05f, z),
            };
            var deck = new GameObject("Elevated Highway").transform;
            deck.SetParent(root, false);
            for (int i = 0; i < path.Length - 1; i++) DeckSegment(deck, path[i], path[i + 1]);

            // Portal towers: skyscrapers the highway drives straight through.
            foreach (float fx in new[] { 0.3f, 0.7f })
                PortalTower(root, new Vector3(Mathf.Round(width * fx), 0f, z));

            Tunnel(root, new Vector3(riverEnd + 130f, 0f, z), 140f);
        }

        void Ground(Transform root, float x0, float x1, float z0, float z1)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.name = "Ground";
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f);
            g.transform.localScale = new Vector3((x1 - x0) / 10f, 1f, (z1 - z0) / 10f);
            if (groundMaterial) g.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            g.isStatic = true;
        }

        void DeckSegment(Transform root, Vector3 a, Vector3 b)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Vector3 mid = (a + b) / 2f;

            var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
            d.name = "Deck";
            d.transform.SetParent(root, false);
            d.transform.localPosition = mid - rot * Vector3.up * 0.4f;
            d.transform.localRotation = rot;
            d.transform.localScale = new Vector3(deckWidth, 0.8f, len + 0.6f);
            if (deckMaterial) d.GetComponent<Renderer>().sharedMaterial = deckMaterial;
            d.isStatic = true;

            foreach (float side in new[] { -1f, 1f })
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = "Guard Rail";
                rail.transform.SetParent(root, false);
                rail.transform.localPosition = mid + rot * new Vector3(side * (deckWidth / 2f - 0.2f), 0.5f, 0f);
                rail.transform.localRotation = rot;
                rail.transform.localScale = new Vector3(0.3f, 1f, len + 0.6f);
                if (railMaterial) rail.GetComponent<Renderer>().sharedMaterial = railMaterial;
            }

            // Pillars and lamps along the segment.
            for (float t = 15f; t < len; t += 25f)
            {
                Vector3 p = a + dir.normalized * t;
                if (p.y > 3f)
                {
                    float bottom = p.y > 20f ? -12f : 0f;   // bridge pillars go into the river
                    var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pillar.name = "Pillar";
                    pillar.transform.SetParent(root, false);
                    float h = p.y - 0.8f - bottom;
                    pillar.transform.localPosition = new Vector3(p.x, bottom + h / 2f, p.z);
                    pillar.transform.localScale = new Vector3(2.2f, h, 2.2f);
                    if (railMaterial) pillar.GetComponent<Renderer>().sharedMaterial = railMaterial;
                    pillar.isStatic = true;
                }
                var lamp = new GameObject("Highway Lamp").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = p + Vector3.up * 6f;
                lamp.type = LightType.Point; lamp.range = 24f; lamp.intensity = 3f;
                lamp.color = streetLightColor; lamp.shadows = LightShadows.None;
            }
        }

        void PortalTower(Transform root, Vector3 basePos)
        {
            float clear = highwayHeight + 9f, top = clear + Random.Range(40f, 70f), span = deckWidth + 6f;
            var t = new GameObject("Portal Tower").transform;
            t.SetParent(root, false);
            foreach (float side in new[] { -1f, 1f })
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "Building";
                leg.transform.SetParent(t, false);
                leg.transform.localPosition = basePos + new Vector3(0f, clear / 2f, side * (span / 2f + 3f));
                leg.transform.localScale = new Vector3(26f, clear, 6f);
                if (buildingMaterial) leg.GetComponent<Renderer>().sharedMaterial = buildingMaterial;
            }
            var upper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            upper.name = "Building";
            upper.transform.SetParent(t, false);
            upper.transform.localPosition = basePos + new Vector3(0f, clear + (top - clear) / 2f, 0f);
            upper.transform.localScale = new Vector3(26f, top - clear, span + 12f);
            if (buildingMaterial) upper.GetComponent<Renderer>().sharedMaterial = buildingMaterial;
            for (int i = -1; i <= 1; i++)
            {
                var l = new GameObject("Portal Light").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.localPosition = basePos + new Vector3(i * 9f, clear - 1.5f, 0f);
                l.type = LightType.Point; l.range = 16f; l.intensity = 4f;
                l.color = new Color(0.7f, 0.4f, 1f); l.shadows = LightShadows.None;
            }
        }

        void Tunnel(Transform root, Vector3 entry, float length)
        {
            var t = new GameObject("Tunnel").transform;
            t.SetParent(root, false);
            float w = roadWidth + 2f, h = 7.5f;
            Vector3 c = entry + new Vector3(length / 2f, 0f, 0f);
            void Slab(string n, Vector3 pos, Vector3 size)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = n;
                s.transform.SetParent(t, false);
                s.transform.localPosition = pos;
                s.transform.localScale = size;
                if (railMaterial) s.GetComponent<Renderer>().sharedMaterial = railMaterial;
                s.isStatic = true;
            }
            Slab("Tunnel Roof", c + Vector3.up * (h + 1f), new Vector3(length, 2f, w + 4f));
            Slab("Tunnel Wall L", c + new Vector3(0f, h / 2f, -(w / 2f + 1f)), new Vector3(length, h, 2f));
            Slab("Tunnel Wall R", c + new Vector3(0f, h / 2f, w / 2f + 1f), new Vector3(length, h, 2f));
            Slab("Hill", c + new Vector3(0f, h + 9f, 0f), new Vector3(length - 10f, 14f, w + 60f));
            for (float x = 8f; x < length; x += 14f)
            {
                var l = new GameObject("Tunnel Light").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.localPosition = entry + new Vector3(x, h - 0.6f, 0f);
                l.type = LightType.Point; l.range = 12f; l.intensity = 3f;
                l.color = new Color(1f, 0.6f, 0.25f); l.shadows = LightShadows.None;
            }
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

        // ---------- Street props: traffic lights at intersections, clutter on sidewalks ----------

        void BuildStreetProps(float cell)
        {
            if (!trafficLightPrefab && (clutterPrefabs == null || clutterPrefabs.Length == 0)) return;
            var root = new GameObject("Street Props").transform;
            root.SetParent(transform, false);
            float off = roadWidth / 2f + 1.2f;
            if (trafficLightPrefab)
                for (int x = 1; x < blocksX; x++)
                    for (int z = 1; z < blocksZ; z++)
                    {
                        Vector3 n = new Vector3(x * cell + roadWidth / 2f, 0f, z * cell + roadWidth / 2f);
                        // Two diagonal corners per intersection keep it readable without clutter.
                        SpawnProp(trafficLightPrefab, root, n + new Vector3(off, 0f, off), 180f, propScale);
                        SpawnProp(trafficLightPrefab, root, n + new Vector3(-off, 0f, -off), 0f, propScale);
                    }
            if (clutterPrefabs == null || clutterPrefabs.Length == 0) return;
            for (int x = 0; x < blocksX; x++)
                for (int z = 0; z < blocksZ; z++)
                    for (int i = 0; i < clutterPerBlock; i++)
                    {
                        // Along the inner edge of the sidewalk, away from corners.
                        float t = Random.Range(0.15f, 0.85f) * blockSize;
                        float edge = roadWidth + 2.2f;
                        Vector3 p = Random.value < 0.5f
                            ? new Vector3(x * cell + roadWidth + t, 0f, z * cell + edge)
                            : new Vector3(x * cell + edge, 0f, z * cell + roadWidth + t);
                        var prefab = clutterPrefabs[Random.Range(0, clutterPrefabs.Length)];
                        if (prefab) SpawnProp(prefab, root, p, 90f * Random.Range(0, 4), clutterScale);
                    }
        }

        GameObject SpawnProp(GameObject prefab, Transform parent, Vector3 localPos, float yaw, float scale)
        {
            var go = Instantiate(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
            go.transform.localScale = go.transform.localScale * scale;
            go.isStatic = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (propMaterial)
                {
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++) mats[k] = propMaterial;
                    r.sharedMaterials = mats;
                }
                if (!r.GetComponent<Collider>() && r.GetComponent<MeshFilter>())
                    r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
            }
            return go;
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
