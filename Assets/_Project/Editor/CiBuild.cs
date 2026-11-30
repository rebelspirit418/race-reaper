using System;
using System.IO;
using System.Linq;
using RaceReaper.Audio;
using RaceReaper.Combat;
using RaceReaper.Hacking;
using RaceReaper.Player;
using RaceReaper.Weapons;
using RaceReaper.Core;
using RaceReaper.Races;
using RaceReaper.Customization;
using RaceReaper.Heat;
using RaceReaper.UI;
using RaceReaper.Vehicle;
using RaceReaper.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RaceReaper.EditorTools
{
    /// <summary>
    /// Cloud build entry point (GitHub Actions / game-ci). Builds the prototype scene from code,
    /// so no one has to open the editor: greybox city, drivable car, chase camera, sky, rain, heat, HUD.
    /// Also usable locally: menu Race Reaper > Build Windows.
    /// </summary>
    public static class CiBuild
    {
        static GameObject HumanPrefab;

        const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";

        [MenuItem("Race Reaper/Generate Prototype Scene")]
        public static void GenerateScene()
        {
            EnsureUrp();
            MatCache.Clear();
            MeshCache.Clear();
            Directory.CreateDirectory("Assets/_Project/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Skinned Mixamo human (or null -> procedural humanoids) shared by every character in the scene.
            HumanPrefab = MixamoRig.Setup();
            var library = new GameObject("Humanoid Library").AddComponent<RaceReaper.Animation.HumanoidLibrary>();
            library.humanPrefab = HumanPrefab;
            library.fighterController = MixamoRig.FighterController;

            // Sky, light, weather
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            var moonGo = new GameObject("Moon");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 0.9f);
            var env = new GameObject("Environment");
            var tod = env.AddComponent<TimeOfDay>();
            tod.sun = sun; tod.moon = moon; tod.hour = 19.2f;
            var weather = env.AddComponent<WeatherController>();
            weather.targetRain = 0.4f;

            // City
            var cityGo = new GameObject("City");
            var city = cityGo.AddComponent<CityGridGenerator>();
            city.blocksX = 8; city.blocksZ = 8;
            city.buildingHeight = new Vector2(25f, 190f);   // downtown skyline
            city.deckMaterial = MakeMat("Road", new Color(0.035f, 0.035f, 0.04f), 0.3f, 0.78f);
            city.railMaterial = MakeMat("Concrete", new Color(0.14f, 0.14f, 0.16f), 0.1f, 0.35f);
            city.waterMaterial = MakeMat("Water", new Color(0.02f, 0.03f, 0.06f), 0.7f, 0.97f);
            city.groundMaterial = MakeMat("Ground", new Color(0.05f, 0.05f, 0.06f), 0.1f, 0.6f);
            city.roadMaterial = MakeMat("Road", new Color(0.035f, 0.035f, 0.04f), 0.3f, 0.78f);
            city.buildingMaterial = MakeWindowMaterial();
            city.sidewalkMaterial = MakeMat("Sidewalk", new Color(0.16f, 0.16f, 0.18f), 0f, 0.45f);
            city.markingMaterial = MakeMat("Marking", new Color(0.85f, 0.85f, 0.8f), 0f, 0.5f, new Color(0.25f, 0.25f, 0.22f));
            city.lampPoleMaterial = MakeMat("LampPole", new Color(0.05f, 0.05f, 0.06f), 0.8f, 0.5f);
            city.beaconMaterial = MakeMat("RoofBeacon", new Color(1f, 0.05f, 0.05f), 0f, 0.5f, new Color(1f, 0.05f, 0.05f) * 12f);
            city.roofGearMaterial = MakeMat("RoofGear", new Color(0.09f, 0.09f, 0.1f), 0.4f, 0.4f);
            city.shopfrontMaterials = new[]
            {
                MakeMat("ShopWarm", new Color(1f, 0.85f, 0.6f), 0.2f, 0.9f, new Color(1f, 0.78f, 0.5f) * 2.2f),
                MakeMat("ShopCold", new Color(0.7f, 0.85f, 1f), 0.2f, 0.9f, new Color(0.6f, 0.8f, 1f) * 2.0f),
                MakeMat("ShopMagenta", new Color(1f, 0.4f, 0.8f), 0.2f, 0.9f, new Color(1f, 0.3f, 0.75f) * 2.2f),
                MakeMat("ShopDim", new Color(0.3f, 0.28f, 0.25f), 0.2f, 0.9f, new Color(0.35f, 0.3f, 0.22f) * 1.2f),
            };
            city.parkedCarPrefabs = BuildParkedCars();
            city.parkingChance = 0.18f;
            city.lampConeMesh = ConeMesh();
            city.lampConeMaterial = Additive("LampCone", new Color(0.5f, 0.36f, 0.2f, 0.28f));
            city.lampHeadMaterial = MakeMat("LampHead", new Color(1f, 0.8f, 0.5f), 0f, 0.5f, new Color(1f, 0.72f, 0.4f) * 6f);
            city.neonMaterials = new[]
            {
                MakeMat("NeonPink", new Color(1f, 0.2f, 0.7f), 0f, 0.5f, new Color(1f, 0.2f, 0.7f) * 5f),
                MakeMat("NeonCyan", new Color(0.2f, 0.9f, 1f), 0f, 0.5f, new Color(0.2f, 0.9f, 1f) * 5f),
                MakeMat("NeonPurple", new Color(0.6f, 0.25f, 1f), 0f, 0.5f, new Color(0.6f, 0.25f, 1f) * 5f),
                MakeMat("NeonRed", new Color(1f, 0.15f, 0.15f), 0f, 0.5f, new Color(1f, 0.15f, 0.15f) * 5f),
            };
            AssignScannedMaterials(city);
            AssignKenneyRoadProps(city);
            city.Generate();
            var districts = BuildDistricts(city);

            // Car
            var car = BuildCar(new Vector3(7f, 1f, 7f));

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 1500f;
            camGo.AddComponent<AudioListener>();
            var chase = camGo.AddComponent<ChaseCamera>();
            chase.target = car;
            camGo.transform.position = car.transform.position + new Vector3(0, 3, -7);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            BuildPostFx();

            // Systems
            var systems = new GameObject("Systems");
            var heat = systems.AddComponent<HeatSystem>();
            heat.player = car.transform;
            var pursuit = systems.AddComponent<PursuitManager>();
            pursuit.roadSpawnPoints = city.RoadNodes.ToArray();
            var police = BuildPolicePrefab();
            foreach (var t in heat.tiers) t.unitPrefabs = new[] { police };

            // On-foot character (starts hidden, F next to the car to get out / in).
            var character = BuildCharacter(car.transform.position + new Vector3(-2.5f, 0.2f, 0f));
            var footCamGo = new GameObject("Foot Camera");
            footCamGo.tag = "MainCamera";
            var footCam = footCamGo.AddComponent<Camera>();
            footCam.farClipPlane = 1500f;
            footCam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            footCamGo.AddComponent<AudioListener>();
            var orbit = footCamGo.AddComponent<OrbitCamera>();
            orbit.target = character.transform;
            character.GetComponent<OnFootController>().cameraTransform = footCamGo.transform;
            footCamGo.SetActive(false);

            var switcher = systems.AddComponent<VehicleSwitcher>();
            switcher.character = character.GetComponent<OnFootController>();
            switcher.currentCar = car;
            switcher.carCamera = chase;
            switcher.footCamera = orbit;

            // Hackable ATMs near the start (Tab to scan, E to hack: money + heat).
            var atmMat = MakeMat("AtmScreen", new Color(0.1f, 0.8f, 0.9f), 0f, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                var atm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                atm.name = "ATM";
                atm.transform.position = new Vector3(15.5f, 1f, 12f + i * 14f);
                atm.transform.localScale = new Vector3(0.6f, 2f, 1f);
                atm.GetComponent<Renderer>().sharedMaterial = atmMat;
                var h = atm.AddComponent<Hackable>();
                h.type = HackType.Atm; h.displayName = "ATM"; h.moneyReward = 500; h.pointsReward = 15;
                h.highlightRenderer = atm.GetComponent<Renderer>();
            }

            // Street gangs to brawl with while on foot.
            var gangs = systems.AddComponent<StreetGangSpawner>();
            gangs.player = character.transform;
            gangs.thugMaterial = MakeMat("ThugJacket", new Color(0.25f, 0.06f, 0.06f), 0f, 0.4f);

            // Civilian traffic.
            var trafficPrefab = BuildTrafficPrefab();
            var traffic = systems.AddComponent<TrafficSpawner>();
            traffic.city = city;
            traffic.districts = districts;
            traffic.carPrefabs = new[] { trafficPrefab };
            traffic.player = car.transform;

            // Respawn after busted / knocked out.
            var safehouse = new GameObject("Safehouse Spawn").transform;
            safehouse.SetPositionAndRotation(car.transform.position, car.transform.rotation);
            var respawn = systems.AddComponent<RespawnSystem>();
            respawn.safehouse = safehouse;
            respawn.switcher = switcher;
            respawn.onFootHealth = character.GetComponent<Health>();

            // One open-road sprint vs 3 rivals on the second east-west street.
            var race = BuildSprintRace(city, car);
            BuildSprintRace(city, car, "boss_wraith_race", "Wraith", 5, 0.97f, 3);
            BuildBossRaces(city, car);
            var career = systems.AddComponent<CareerManager>();
            systems.AddComponent<StoryDirector>();
            systems.AddComponent<Pedestrians>();
            systems.AddComponent<RaceResults>();
            systems.AddComponent<CityMap>();

            // Character extras: outfit, weapon inventory.
            character.AddComponent<Wardrobe>().bodyRenderers = new[] { character.GetComponent<Renderer>() };
            character.AddComponent<WeaponInventory>();
            pursuit.officerMaterial = MakeMat("PoliceUniform", new Color(0.05f, 0.08f, 0.2f), 0.1f, 0.4f);

            // Garage (drive in, E) and street store (walk in, F).
            var garage = new GameObject("Garage");
            garage.transform.position = new Vector3(7f, 1.5f, 52f);
            var gCol = garage.AddComponent<BoxCollider>(); gCol.isTrigger = true; gCol.size = new Vector3(10f, 4f, 12f);
            garage.AddComponent<GarageMenu>().displayName = "Garage - tuning shop";
            garage.AddComponent<MapMarker>().kind = MarkerKind.Garage;
            var gLight = garage.AddComponent<Light>(); gLight.type = LightType.Point; gLight.range = 16f; gLight.intensity = 6f; gLight.color = new Color(0.3f, 0.9f, 1f);
            var store = GameObject.CreatePrimitive(PrimitiveType.Cube);
            store.name = "Street Store";
            store.transform.position = new Vector3(15.5f, 1.2f, 8f);
            store.transform.localScale = new Vector3(1f, 2.4f, 3f);
            store.GetComponent<Renderer>().sharedMaterial = MakeMat("StoreSign", new Color(1f, 0.8f, 0.2f), 0f, 0.5f, new Color(1f, 0.7f, 0.1f) * 2f);
            var sZone = store.AddComponent<SphereCollider>(); sZone.isTrigger = true; sZone.radius = 1.6f;
            store.AddComponent<ClothingStore>().displayName = "Street store - clothes, weapons, phone kits";
            store.AddComponent<MapMarker>().kind = MarkerKind.Store;
            safehouse.gameObject.AddComponent<MapMarker>().kind = MarkerKind.Safehouse;

            // Hackable street props near the start.
            Prop("Traffic Light", new Vector3(13.5f, 3f, 74f), new Vector3(0.3f, 6f, 0.3f), HackType.TrafficLight, MakeMat("SignalRed", Color.red, 0f, 0.5f, Color.red * 2f));
            Prop("Security Camera", new Vector3(15.5f, 5f, 30f), new Vector3(0.4f, 0.4f, 0.8f), HackType.Camera, MakeMat("CameraBody", new Color(0.2f, 0.2f, 0.22f), 0.6f, 0.6f));
            Prop("Barrier", new Vector3(7f, 1f, 140f), new Vector3(12f, 1.2f, 0.4f), HackType.Barrier, MakeMat("BarrierStripes", new Color(0.9f, 0.6f, 0.1f), 0f, 0.4f));
            Prop("Steam Pipe", new Vector3(-1f, 0.6f, 40f), new Vector3(0.8f, 1.2f, 0.8f), HackType.SteamPipe, MakeMat("Pipe", new Color(0.3f, 0.3f, 0.3f), 0.8f, 0.5f));

            var perks = systems.AddComponent<PerkSystem>();
            perks.car = car; perks.combo = character.GetComponent<ComboMeter>(); perks.melee = character.GetComponent<MeleeCombat>();
            perks.footHealth = character.GetComponent<Health>(); perks.phone = character.GetComponent<PhoneHack>();
            systems.AddComponent<Minimap>();
            var cutscenes = systems.AddComponent<CutscenePlayer>();
            var flow = systems.AddComponent<GameFlow>();
            var radioGo = new GameObject("Radio");
            radioGo.AddComponent<AudioSource>();
            var radio = radioGo.AddComponent<RadioSystem>();
            var hudGo = new GameObject("HUD");
            var hud = hudGo.AddComponent<DebugHud>();
            hud.timeOfDay = tod; hud.radio = radio;
            flow.radio = radio;
            var intro = systems.AddComponent<IntroCutscene>();
            intro.flow = flow; intro.player = car.transform; hud.switcher = switcher; hud.combo = character.GetComponent<ComboMeter>(); hud.activeRace = race;
            new GameObject("Transitions").AddComponent<ScreenTransition>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static CarController BuildCar(Vector3 pos, string name = "Player Car", bool isPlayer = true, Color? paint = null)
        {
            var root = new GameObject(name);
            if (isPlayer) root.tag = "Player";
            root.transform.position = pos;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1350f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var paintMat = MakeMat(isPlayer ? "CarPaint" : name.Replace(" ", "") + "Paint", paint ?? new Color(0.35f, 0.05f, 0.45f), 0.85f, 0.92f);
            var glassMat = MakeMat("CarGlass", new Color(0.02f, 0.025f, 0.035f), 0.9f, 0.97f);
            var trimMat = MakeMat("CarTrim", new Color(0.015f, 0.015f, 0.018f), 0.2f, 0.5f);

            // Real CC0 car models when present (zuujis cars); otherwise the lofted procedural body.
            bool coupe = isPlayer || name.Contains("Rival");
            var shape = coupe ? CarBodyMesh.Coupe : CarBodyMesh.Sedan;
            string modelId = ModelFor(name, isPlayer);
            CarModels.Result model = null;
            if (CarModels.Exists(modelId))
            {
                var mats = new System.Collections.Generic.Dictionary<string, Material>
                {
                    ["paint"] = paintMat, ["glass"] = glassMat, ["trim"] = trimMat, ["interior"] = trimMat,
                    ["chrome"] = MakeMat("CarChrome", new Color(0.55f, 0.58f, 0.62f), 1f, 0.9f),
                    ["headlight"] = MakeMat("Headlight", Color.white, 0f, 0.9f, new Color(1f, 0.95f, 0.85f) * 8f),
                    ["taillight"] = MakeMat("Taillight", new Color(0.6f, 0f, 0f), 0f, 0.9f, new Color(1f, 0.05f, 0.05f) * 6f),
                    ["signal"] = MakeMat("CarSignal", new Color(1f, 0.4f, 0.05f), 0f, 0.8f, new Color(1f, 0.35f, 0.02f) * 2f),
                    ["tyre"] = MakeMat("Tire", new Color(0.02f, 0.02f, 0.022f), 0f, 0.3f),
                    ["rim"] = MakeMat("Rim", new Color(0.7f, 0.72f, 0.76f), 1f, 0.85f),
                };
                model = CarModels.Build(modelId, root.transform, mats);
                var col = root.transform.Find("Body").gameObject.AddComponent<BoxCollider>();
                // Collider sits above the wheels so the WheelColliders carry the car.
                var bb = model.bounds;
                float bottom = Mathf.Max(bb.min.y, 0.3f);
                col.center = new Vector3(bb.center.x, (bottom + bb.max.y) / 2f, bb.center.z);
                col.size = new Vector3(bb.size.x, bb.max.y - bottom, bb.size.z);
            }
            if (model == null)
            {
                // Smooth lofted body (paint + glass submeshes) with wheel arches; a box collider keeps physics simple.
                var body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = CarMesh(coupe ? "Coupe" : "Sedan", shape);
                body.AddComponent<MeshRenderer>().sharedMaterials = new[] { paintMat, glassMat };
                var box = body.AddComponent<BoxCollider>();
                box.center = new Vector3(0, 0.55f, 0);
                box.size = new Vector3(shape.halfWidth * 2f, 0.6f, shape.length);
                Part(root.transform, "Skirt L", new Vector3(-shape.halfWidth - 0.02f, shape.sill + 0.06f, 0.02f), new Vector3(0.08f, 0.14f, 1.8f), Vector3.zero, trimMat);
                Part(root.transform, "Skirt R", new Vector3(shape.halfWidth + 0.02f, shape.sill + 0.06f, 0.02f), new Vector3(0.08f, 0.14f, 1.8f), Vector3.zero, trimMat);
                Part(root.transform, "Front Splitter", new Vector3(0, shape.sill + 0.02f, shape.length / 2f - 0.08f), new Vector3(1.4f, 0.05f, 0.22f), Vector3.zero, trimMat);
                Part(root.transform, "Grille", new Vector3(0, shape.noseHeight - 0.2f, shape.length / 2f - 0.02f), new Vector3(0.55f, 0.12f, 0.05f), Vector3.zero, trimMat);
                Part(root.transform, "Diffuser", new Vector3(0, shape.sill + 0.06f, -shape.length / 2f + 0.06f), new Vector3(1.2f, 0.1f, 0.18f), Vector3.zero, trimMat);
                if (coupe) Part(root.transform, "Spoiler Strut L", new Vector3(-0.6f, 0.92f, -2.0f), new Vector3(0.06f, 0.22f, 0.12f), Vector3.zero, trimMat);
                if (coupe) Part(root.transform, "Spoiler Strut R", new Vector3(0.6f, 0.92f, -2.0f), new Vector3(0.06f, 0.22f, 0.12f), Vector3.zero, trimMat);
                if (coupe) Part(root.transform, "Spoiler Wing", new Vector3(0, 1.05f, -2.05f), new Vector3(1.75f, 0.04f, 0.32f), new Vector3(-6f, 0, 0), paintMat);
                Part(root.transform, "Mirror L", new Vector3(-shape.cabinHalfWidth - 0.16f, shape.hoodHeight + 0.12f, shape.windshieldBase - 0.6f), new Vector3(0.14f, 0.08f, 0.12f), Vector3.zero, paintMat);
                Part(root.transform, "Mirror R", new Vector3(shape.cabinHalfWidth + 0.16f, shape.hoodHeight + 0.12f, shape.windshieldBase - 0.6f), new Vector3(0.14f, 0.08f, 0.12f), Vector3.zero, paintMat);
            }

            var com = new GameObject("CenterOfMass").transform;
            com.SetParent(root.transform, false);
            com.localPosition = new Vector3(0, 0.25f, 0.1f);

            var c = root.AddComponent<CarController>();
            c.centerOfMass = com;
            Vector3[] p = model != null ? model.wheelPositions
                : new[] { new Vector3(-0.85f, 0.35f, 1.4f), new Vector3(0.85f, 0.35f, 1.4f), new Vector3(-0.85f, 0.35f, -1.35f), new Vector3(0.85f, 0.35f, -1.35f) };
            c.wheels = new Wheel[4];
            var tireMat = MakeMat(isPlayer ? "Tire" : name.Replace(" ", "") + "Tire", new Color(0.02f, 0.02f, 0.02f), 0f, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                var wGo = new GameObject($"WheelCollider_{i}");
                wGo.transform.SetParent(root.transform, false);
                wGo.transform.localPosition = p[i];
                var wc = wGo.AddComponent<WheelCollider>();
                wc.radius = model != null ? p[i].y : 0.36f;   // hub height = tyre radius on the model
                wc.mass = 20f;
                wc.suspensionDistance = 0.2f;
                var spring = wc.suspensionSpring; spring.spring = 35000f; spring.damper = 4500f; spring.targetPosition = 0.5f; wc.suspensionSpring = spring;
                var side = wc.sidewaysFriction; side.stiffness = 1.6f; wc.sidewaysFriction = side;
                var fwd = wc.forwardFriction; fwd.stiffness = 1.4f; wc.forwardFriction = fwd;

                Transform pivot;
                if (model != null) pivot = model.wheelVisualParents[i];
                else
                {
                    var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    vis.name = $"Wheel_{i}";
                    UnityEngine.Object.DestroyImmediate(vis.GetComponent<Collider>());
                    vis.transform.SetParent(root.transform, false);
                    vis.transform.localPosition = p[i];
                    vis.transform.localScale = new Vector3(0.72f, 0.12f, 0.72f);
                    vis.GetComponent<Renderer>().sharedMaterial = tireMat;
                    // Inner pivot so GetWorldPose rotation keeps the cylinder sideways.
                    pivot = new GameObject($"WheelVisual_{i}").transform;
                    pivot.SetParent(root.transform, false);
                    pivot.localPosition = p[i];
                    vis.transform.SetParent(pivot, true);
                    vis.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    rim.name = "Rim";
                    UnityEngine.Object.DestroyImmediate(rim.GetComponent<Collider>());
                    rim.transform.SetParent(pivot, false);
                    rim.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    rim.transform.localScale = new Vector3(0.5f, 0.125f, 0.5f);
                    rim.GetComponent<Renderer>().sharedMaterial = MakeMat("Rim", new Color(0.75f, 0.75f, 0.8f), 1f, 0.85f);
                }

                c.wheels[i] = new Wheel { collider = wc, visual = pivot, steer = i < 2, drive = i >= 2, handbrake = i >= 2 };
            }
            AddCarLights(root.transform, isPlayer, shape, model == null);
            AddCarGlow(root.transform, model != null ? model.bounds : new Bounds(new Vector3(0f, 0.6f, 0f), new Vector3(1.86f, 1.2f, shape.length)), isPlayer);
            if (isPlayer)
            {
                root.AddComponent<TakedownDetector>(); root.AddComponent<PerformanceTuning>(); root.AddComponent<CarDamage>();
                var custom = root.AddComponent<CarCustomization>();
                custom.bodyRenderers = root.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial == paintMat).ToArray();
                var ug = root.transform.Find("Underglow");
                if (ug) custom.underglowLight = ug.GetComponent<Light>();
                root.AddComponent<SavedLooks>();
            }
            return c;
        }

        static void Prop(string name, Vector3 pos, Vector3 size, HackType type, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var h = go.AddComponent<Hackable>();
            h.type = type; h.displayName = name; h.pointsReward = 10;
            h.highlightRenderer = go.GetComponent<Renderer>();
        }

        static GameObject BuildTrafficPrefab()
        {
            var car = BuildCar(new Vector3(0, -120, 0), "Civilian Sedan", false, new Color(0.35f, 0.36f, 0.4f));
            car.motorTorque = 1100f; car.maxSpeedKmh = 160f;
            car.gameObject.AddComponent<Wreckable>();
            car.gameObject.AddComponent<TrafficDriver>();
            const string path = "Assets/_Project/Prefabs/CivilianSedan.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(car.gameObject, path);
            UnityEngine.Object.DestroyImmediate(car.gameObject);
            return prefab;
        }

        static RaceManager BuildSprintRace(CityGridGenerator city, CarController player, string raceId = "neon_sprint_01", string title = "Neon Sprint", int zIndex = 1, float skillBase = 0.85f, int rewardScale = 1)
        {
            float cell = city.blockSize + city.roadWidth;
            float z = zIndex * cell + city.roadWidth / 2f;
            var pts = city.RoadNodes.Where(n => Mathf.Abs(n.position.z - z) < 1f).OrderBy(n => n.position.x)
                .Select(n => new Vector3(n.position.x, 0f, n.position.z)).ToArray();
            return BuildRouteRace(player, raceId, title, pts, skillBase, rewardScale);
        }

        /// <summary>
        /// Open-road race along a polyline (ground or elevated): checkpoints every ~55 m so rivals follow ramps
        /// and bridges, a 2x2 grid behind the first point, a start zone with a beacon and a map marker.
        /// </summary>
        static RaceManager BuildRouteRace(CarController player, string raceId, string title, Vector3[] points, float skillBase, int rewardScale)
        {
            var root = new GameObject($"Race - {title}");
            var race = root.AddComponent<RaceManager>();
            race.raceId = raceId;
            race.moneyByPosition = new[] { 3000 * rewardScale, 1500 * rewardScale, 750 * rewardScale };
            race.type = RaceType.Sprint;

            // Resample the route.
            var path = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 a = points[i], b = points[i + 1];
                int steps = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 55f));
                for (int s2 = (i == 0 ? 1 : 0); s2 < steps; s2++) path.Add(Vector3.Lerp(a, b, s2 / (float)steps));
            }
            path.Add(points[points.Length - 1]);
            if (path.Count > 1 && Vector3.Distance(path[0], points[0]) < 20f) path.RemoveAt(0);

            var cps = new System.Collections.Generic.List<RaceCheckpoint>();
            for (int i = 0; i < path.Count; i++)
            {
                var cp = new GameObject($"Checkpoint {i + 1}");
                cp.transform.SetParent(root.transform);
                cp.transform.position = path[i] + Vector3.up * 2f;
                Vector3 dir = (i + 1 < path.Count ? path[i + 1] : path[i] + (path[i] - (i > 0 ? path[i - 1] : points[0]))) - path[i];
                dir.y = 0f;
                cp.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward);
                var box = cp.AddComponent<BoxCollider>();
                box.isTrigger = true; box.size = new Vector3(16f, 7f, 3f);
                cps.Add(cp.AddComponent<RaceCheckpoint>());
            }
            race.checkpoints = cps.ToArray();

            Vector3 fwd = points[1] - points[0]; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 start = points[0] + fwd * 12f;
            race.gridSlots = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = new GameObject($"Grid {i}").transform;
                slot.SetParent(root.transform);
                slot.position = start - fwd * ((i / 2) * 9f) + right * (i % 2 == 0 ? -3.2f : 3.2f) + Vector3.up * 0.6f;
                slot.rotation = Quaternion.LookRotation(fwd);
                race.gridSlots[i] = slot;
            }

            Color[] rivalPaint = { new Color(0.8f, 0.4f, 0f), new Color(0f, 0.5f, 0.6f), new Color(0.6f, 0f, 0.1f) };
            race.rivals = new CarController[GameRules.OpponentsPerRace];
            for (int i = 0; i < race.rivals.Length; i++)
            {
                var rc = BuildCar(race.gridSlots[i + 1].position + Vector3.up * 0.4f, $"{title} Rival {i + 1}", false, rivalPaint[i % rivalPaint.Length]);
                rc.transform.rotation = race.gridSlots[i + 1].rotation;
                var ai = rc.gameObject.AddComponent<RivalAI>();
                ai.skill = skillBase + 0.05f * i;
                ai.player = player.transform;
                race.rivals[i] = rc;
            }

            var zone = new GameObject("Race Start Zone");
            zone.transform.SetParent(root.transform);
            zone.transform.position = start - fwd * 30f + Vector3.up * 1.5f;
            zone.transform.rotation = Quaternion.LookRotation(fwd);
            var trig = zone.AddComponent<BoxCollider>();
            trig.isTrigger = true; trig.size = new Vector3(14f, 4f, 12f);
            var starter = zone.AddComponent<RaceStarter>();
            starter.race = race;
            starter.title = title;
            zone.AddComponent<MapMarker>().kind = raceId.StartsWith("boss_") ? MarkerKind.Boss : MarkerKind.Race;
            var beacon = new GameObject("Start Beacon").AddComponent<Light>();
            beacon.transform.SetParent(root.transform);
            beacon.transform.position = zone.transform.position + Vector3.up * 3f;
            beacon.type = LightType.Point; beacon.range = 18f; beacon.intensity = 6f;
            beacon.color = raceId.StartsWith("boss_") ? new Color(1f, 0.15f, 0.2f) : new Color(1f, 0.3f, 0.8f);
            return race;
        }

        /// <summary>Boss races 2-5 across the wider map: harbor, elevated highway and tunnel, Uptown loop, cross-town final.</summary>
        static void BuildBossRaces(CityGridGenerator city, CarController player)
        {
            float rw = city.roadWidth, cell = city.blockSize + rw, h = rw / 2f;
            float W = city.blocksX * cell + rw, D = city.blocksZ * cell + rw;
            float rs = W + 30f, re = W + 150f, docks = W + 470f, docksEnd = docks + 6 * cell;
            float mid = (city.blocksZ / 2) * cell + h, row1 = cell + h, row7 = (city.blocksZ - 1) * cell + h;
            float hw = city.highwayHeight, bh = city.bridgeHeight;
            float uptown = D + 170f, upRow = uptown + 2 * cell + h;
            float south = -170f - (5 * cell + rw), southRow = south + 2 * cell + h;
            float col4 = 4 * cell + h, colEast = city.blocksX * cell + h;

            BuildRouteRace(player, "boss_vandal_race", "Vandal", new[]
            {
                new Vector3(60f, 0f, row1), new Vector3(W - h, 0f, row1), new Vector3(rs, 0f, row1), new Vector3(re, 0f, row1),
                new Vector3(docks + h, 0f, row1), new Vector3(docks + 3 * cell + h, 0f, row1), new Vector3(docksEnd - 10f, 0f, row1),
            }, 1.0f, 5);
            BuildRouteRace(player, "boss_mirage_race", "Mirage", new[]
            {
                new Vector3(-140f, 0f, mid), new Vector3(-55f, hw, mid), new Vector3(W * 0.5f, hw, mid), new Vector3(W + 15f, hw, mid),
                new Vector3(rs + 25f, bh, mid), new Vector3(re - 25f, bh, mid), new Vector3(re + 20f, hw * 0.6f, mid),
                new Vector3(re + 110f, 0f, mid), new Vector3(re + 200f, 0f, mid), new Vector3(docks + h, 0f, mid), new Vector3(docks + 5 * cell, 0f, mid),
            }, 1.03f, 7);
            BuildRouteRace(player, "boss_hex_race", "Hex", new[]
            {
                new Vector3(h, 0f, D - 70f), new Vector3(h, 0f, uptown + h), new Vector3(h, 0f, upRow), new Vector3(col4, 0f, upRow),
                new Vector3(colEast, 0f, upRow), new Vector3(colEast, 0f, uptown + h), new Vector3(colEast, 0f, D - h), new Vector3(colEast, 0f, D - 160f),
            }, 1.06f, 9);
            BuildRouteRace(player, "boss_sovereign_race", "Sovereign", new[]
            {
                new Vector3(120f, 0f, southRow), new Vector3(col4, 0f, southRow), new Vector3(col4, 0f, -170f), new Vector3(col4, 0f, h),
                new Vector3(col4, 0f, mid), new Vector3(col4, 0f, row7), new Vector3(W - h, 0f, row7), new Vector3(rs, 0f, row7),
                new Vector3(re, 0f, row7), new Vector3(docks + h, 0f, row7), new Vector3(docksEnd - 10f, 0f, row7),
            }, 1.1f, 14);
        }

        static GameObject BuildPolicePrefab()
        {
            Directory.CreateDirectory("Assets/_Project/Prefabs");
            var car = BuildCar(new Vector3(0, -100, 0), "Police Interceptor", false, new Color(0.03f, 0.03f, 0.05f));
            car.motorTorque = 2000f;
            car.maxSpeedKmh = 245f;
            var go = car.gameObject;
            go.AddComponent<Wreckable>().isPolice = true;
            go.AddComponent<Heat.PursuitAI>();
            var red = new GameObject("Light Red").AddComponent<Light>();
            red.transform.SetParent(go.transform, false);
            red.transform.localPosition = new Vector3(-0.4f, 1.4f, -0.3f);
            red.color = Color.red; red.range = 12f; red.intensity = 4f;
            var blue = new GameObject("Light Blue").AddComponent<Light>();
            blue.transform.SetParent(go.transform, false);
            blue.transform.localPosition = new Vector3(0.4f, 1.4f, -0.3f);
            blue.color = new Color(0.2f, 0.4f, 1f); blue.range = 12f; blue.intensity = 4f;
            const string path = "Assets/_Project/Prefabs/PoliceInterceptor.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildCharacter(Vector3 pos)
        {
            var ch = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ch.name = "Driver On Foot";
            UnityEngine.Object.DestroyImmediate(ch.GetComponent<CapsuleCollider>());
            ch.transform.position = pos + Vector3.up;
            var cc = ch.AddComponent<CharacterController>();
            cc.height = 1.85f; cc.radius = 0.35f; cc.center = Vector3.zero;
            ch.GetComponent<Renderer>().sharedMaterial = MakeMat("Hoodie", new Color(0.08f, 0.08f, 0.1f), 0f, 0.3f);
            ch.AddComponent<Health>().isPlayer = true;
            ch.AddComponent<OnFootController>();
            var combo = ch.AddComponent<ComboMeter>();
            var melee = ch.AddComponent<MeleeCombat>();
            melee.combo = combo;
            ch.AddComponent<PhoneHack>();
            RaceReaper.Animation.HumanoidVisuals.Attach(ch, HumanPrefab);

            Directory.CreateDirectory("Assets/_Project/Data/Weapons");
            const string wPath = "Assets/_Project/Data/Weapons/Pistol.asset";
            AssetDatabase.DeleteAsset(wPath);
            var pistol = ScriptableObject.CreateInstance<WeaponDefinition>();
            pistol.weaponId = "pistol_9mm"; pistol.displayName = "9mm Pistol"; pistol.weaponClass = WeaponClass.Pistol;
            AssetDatabase.CreateAsset(pistol, wPath);
            var weapons = ch.AddComponent<WeaponHandler>();
            weapons.equipped = pistol;
            weapons.melee = melee;
            return ch;
        }

        /// <summary>Which CC0 model each car uses: player tuner with a GT wing, rivals, police and traffic.</summary>
        static string ModelFor(string name, bool isPlayer)
        {
            if (isPlayer) return "windshift";
            if (name.Contains("Police")) return "broadside";
            if (name.Contains("Rival"))
            {
                string[] rivals = { "bluehour", "longnote", "quickstep" };
                int n = name.Length > 0 ? name[name.Length - 1] - '0' : 0;
                return rivals[Mathf.Abs(n) % rivals.Length];
            }
            return "skipjack";
        }

        static Mesh CarMesh(string style, CarBodyMesh.Shape shape)
        {
            string path = $"Assets/_Project/Art/Meshes/CarBody_{style}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing && MeshCache.Contains(path)) return existing;
            Directory.CreateDirectory("Assets/_Project/Art/Meshes");
            AssetDatabase.DeleteAsset(path);
            var mesh = CarBodyMesh.Build(shape, "CarBody_" + style);
            AssetDatabase.CreateAsset(mesh, path);
            MeshCache.Add(path);
            return mesh;
        }

        static readonly System.Collections.Generic.HashSet<string> MeshCache = new System.Collections.Generic.HashSet<string>();

        static void AddCarLights(Transform car, bool underglow, CarBodyMesh.Shape shape, bool lampBoxes = true)
        {
            var head = MakeMat("Headlight", Color.white, 0f, 0.9f, new Color(1f, 0.95f, 0.85f) * 8f);
            var tail = MakeMat("Taillight", new Color(0.6f, 0f, 0f), 0f, 0.9f, new Color(1f, 0.05f, 0.05f) * 6f);
            float half = shape.length / 2f;
            if (lampBoxes) foreach (float x in new[] { -0.5f, 0.5f })
            {
                // Set just inside the tapered nose and tail so the lamps sit flush with the body.
                Box(car, $"Headlight", new Vector3(x, shape.noseHeight - 0.1f, half - 0.03f), new Vector3(0.34f, 0.1f, 0.06f), head);
                Box(car, $"Taillight", new Vector3(x, shape.tailHeight - 0.14f, -half + 0.03f), new Vector3(0.38f, 0.09f, 0.06f), tail);
            }
            var spot = new GameObject("Headlight Beam").AddComponent<Light>();
            spot.transform.SetParent(car, false);
            spot.transform.localPosition = new Vector3(0, 0.7f, 2.3f);
            spot.transform.localRotation = Quaternion.Euler(8f, 0, 0);
            spot.type = LightType.Spot; spot.range = 45f; spot.spotAngle = 70f; spot.intensity = 6f;
            spot.color = new Color(1f, 0.95f, 0.85f);
            var rear = new GameObject("Tail Glow").AddComponent<Light>();
            rear.transform.SetParent(car, false);
            rear.transform.localPosition = new Vector3(0, 0.6f, -2.6f);
            rear.type = LightType.Point; rear.range = 5f; rear.intensity = 2f; rear.color = Color.red;
            if (underglow)
            {
                var ug = new GameObject("Underglow").AddComponent<Light>();
                ug.transform.SetParent(car, false);
                ug.transform.localPosition = new Vector3(0, 0.15f, 0);
                ug.type = LightType.Point; ug.range = 5f; ug.intensity = 4f; ug.color = new Color(0.6f, 0.2f, 1f);
            }
        }

        static void Part(Transform parent, string name, Vector3 pos, Vector3 size, Vector3 euler, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            UnityEngine.Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            b.transform.localPosition = pos;
            b.transform.localRotation = Quaternion.Euler(euler);
            b.transform.localScale = size;
            b.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            UnityEngine.Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            b.transform.localPosition = pos;
            b.transform.localScale = size;
            b.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>2000s grading: strong bloom on lights, ACES, crushed contrast, slight desaturation, vignette, fringe.</summary>
        static void BuildPostFx()
        {
            const string path = "Assets/_Project/Settings/PostFx.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.9f); bloom.threshold.Override(0.9f); bloom.scatter.Override(0.8f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.85f));
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.35f); ca.contrast.Override(24f); ca.saturation.Override(-6f);
            ca.colorFilter.Override(new Color(0.95f, 0.92f, 1f));
            // Mid-2000s night grade: teal-blue shadows, warm sodium/neon highlights.
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.22f, 0.42f, 0.62f)); split.highlights.Override(new Color(1f, 0.58f, 0.36f)); split.balance.Override(-15f);
            var lgg = profile.Add<LiftGammaGain>(true);
            lgg.lift.Override(new Vector4(0.96f, 0.98f, 1.06f, -0.02f)); lgg.gain.Override(new Vector4(1.04f, 1f, 0.96f, 0.05f));
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.36f); vig.smoothness.Override(0.45f);
            var chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.12f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium2); grain.intensity.Override(0.22f); grain.response.Override(0.85f);
            var blur = profile.Add<MotionBlur>(true);
            blur.quality.Override(MotionBlurQuality.High); blur.intensity.Override(0f); blur.clamp.Override(0.06f);
            var lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(0f);
            foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
            AssetDatabase.SaveAssets();
            var vol = new GameObject("Post FX").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            new GameObject("Wet Reflections").AddComponent<RaceReaper.World.WetReflections>();
            vol.gameObject.AddComponent<RaceReaper.Vehicle.SpeedEffects>().volume = vol;
        }

        /// <summary>Procedural skyscraper facade: dark wall, glass windows, about a third lit warm or cool.</summary>
        static Material MakeWindowMaterial()
        {
            const int cells = 8, cellPx = 32, size = cells * cellPx;
            var baseTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var emiTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(1234);
            Color wall = new Color(0.07f, 0.075f, 0.09f), glass = new Color(0.03f, 0.04f, 0.06f);
            Color[] litColors = { new Color(1f, 0.75f, 0.45f), new Color(0.65f, 0.8f, 1f), new Color(1f, 0.9f, 0.7f), new Color(0.8f, 0.5f, 1f) };
            for (int cy = 0; cy < cells; cy++)
                for (int cx = 0; cx < cells; cx++)
                {
                    bool lit = rng.NextDouble() < 0.35;
                    Color lc = litColors[rng.Next(litColors.Length)] * (float)(0.5 + rng.NextDouble() * 0.5);
                    for (int y = 0; y < cellPx; y++)
                        for (int x = 0; x < cellPx; x++)
                        {
                            bool isWindow = x >= 5 && x < cellPx - 5 && y >= 7 && y < cellPx - 4;
                            int px = cx * cellPx + x, py = cy * cellPx + y;
                            baseTex.SetPixel(px, py, isWindow ? (lit ? lc : glass) : wall);
                            emiTex.SetPixel(px, py, isWindow && lit ? lc : Color.black);
                        }
                }
            var baseT = SaveTexture(baseTex, "FacadeBase");
            var emiT = SaveTexture(emiTex, "FacadeEmission");
            var m = MakeMat("Building", Color.white, 0.4f, 0.75f, Color.white * 2.2f);
            m.SetTexture("_BaseMap", baseT);
            m.SetTexture("_EmissionMap", emiT);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D SaveTexture(Texture2D tex, string name)
        {
            Directory.CreateDirectory("Assets/_Project/Art/Textures");
            string path = $"Assets/_Project/Art/Textures/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> MatCache = new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary>Photo-scanned asphalt, concrete and facades (ambientCG) plus a night HDRI sky (Poly Haven).</summary>
        static void AssignScannedMaterials(CityGridGenerator city)
        {
            var asphalt = RealAssets.Pbr("Asphalt031", 0.78f, 0f, 0.8f);   // high smoothness = wet look in rain
            if (asphalt) { city.roadMaterial = asphalt; city.deckMaterial = asphalt; }
            var concrete = RealAssets.Pbr("Concrete049", 0.45f);
            if (concrete) city.sidewalkMaterial = concrete;
            city.scannedFacades = new[]
            {
                RealAssets.Pbr("Facade009", 0.6f, 3f), RealAssets.Pbr("Facade017", 0.6f, 3f),
                RealAssets.Pbr("Facade018A", 0.6f, 3f), RealAssets.Pbr("Facade001", 0.5f),
                RealAssets.Pbr("Facade006", 0.5f),
            }.Where(m => m).ToArray();
            var sky = RealAssets.Sky("modern_buildings_night", 0.55f);
            if (sky) RenderSettings.skybox = sky;
        }


        // ---------- Wider map: districts around downtown, joined by roads and river bridges ----------

        static CityGridGenerator[] BuildDistricts(CityGridGenerator city)
        {
            float rw = city.roadWidth, cell = city.blockSize + rw;
            float width = city.blocksX * cell + rw, depth = city.blocksZ * cell + rw;
            float riverStart = width + 30f, riverEnd = width + 150f;
            var list = new System.Collections.Generic.List<CityGridGenerator>();

            CityGridGenerator District(string name, Vector3 origin, int bx, int bz, Vector2 heights, float park, float neon, float scanChance, int seed)
            {
                var go = new GameObject(name);
                go.transform.position = origin;
                var d = go.AddComponent<CityGridGenerator>();
                EditorUtility.CopySerialized(city, d);
                d.blocksX = bx; d.blocksZ = bz; d.buildingHeight = heights;
                d.parkChance = park; d.neonChance = neon; d.scannedFacadeChance = scanChance;
                d.seed = seed; d.buildOutskirts = false; d.streetLightSpacing = 42f;
                d.Generate();
                list.Add(d);
                return d;
            }

            // Docklands past the tunnel: low warehouses, rows line up with downtown so the highway road continues.
            var docks = District("District - Docklands", new Vector3(width + 470f, 0f, 0f), 6, city.blocksZ, new Vector2(8f, 28f), 0.15f, 0.15f, 0.45f, 7001);
            // Uptown to the north: mid-rise, more neon.
            float uptownZ = depth + 170f;
            var uptown = District("District - Uptown", new Vector3(0f, 0f, uptownZ), city.blocksX, 5, new Vector2(15f, 85f), 0.1f, 0.45f, 0.75f, 7002);
            // Southside: low blocks and empty lots.
            float southDepth = 5 * cell + rw;
            var south = District("District - Southside", new Vector3(0f, 0f, -170f - southDepth), city.blocksX, 5, new Vector2(6f, 24f), 0.22f, 0.2f, 0.6f, 7003);

            var roads = new GameObject("World Connectors").transform;
            var roadMat = city.roadMaterial;
            int n = 0;
            void Road(Vector3 a, Vector3 b, bool bridge = false)
            {
                Vector3 dir = b - a; float len = dir.magnitude;
                var r = GameObject.CreatePrimitive(PrimitiveType.Cube);
                r.name = bridge ? "Bridge Deck" : "Road Surface";
                r.transform.SetParent(roads, false);
                r.transform.position = (a + b) / 2f + Vector3.down * (bridge ? 0.4f : 0.03f);
                r.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                r.transform.localScale = new Vector3(rw, bridge ? 0.8f : 0.1f, len);
                if (roadMat) r.GetComponent<Renderer>().sharedMaterial = roadMat;
                r.isStatic = true;
                if (bridge)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        rail.name = "Guard Rail";
                        rail.transform.SetParent(r.transform.parent, false);
                        rail.transform.position = r.transform.position + r.transform.right * side * (rw / 2f - 0.2f) + Vector3.up * 0.9f;
                        rail.transform.rotation = r.transform.rotation;
                        rail.transform.localScale = new Vector3(0.3f, 1f, len);
                        if (city.railMaterial) rail.GetComponent<Renderer>().sharedMaterial = city.railMaterial;
                    }
                // Nodes every ~60 m so traffic can use the connectors.
                for (float t = 0f; t <= len; t += 60f)
                {
                    var node = new GameObject($"Node_c{n++}").transform;
                    node.SetParent(roads, false);
                    node.position = a + dir.normalized * t + Vector3.up * 0.5f;
                }
            }

            for (int k = 0; k <= city.blocksX; k += 2)
            {
                float x = k * cell + rw / 2f;
                Road(new Vector3(x, 0f, depth - rw / 2f), new Vector3(x, 0f, uptownZ + rw / 2f));
                Road(new Vector3(x, 0f, rw / 2f), new Vector3(x, 0f, -170f - rw / 2f));
            }
            float midZ = (city.blocksZ / 2) * cell + rw / 2f;
            Road(new Vector3(riverEnd + 270f, 0f, midZ), new Vector3(width + 470f + rw / 2f, 0f, midZ));   // tunnel exit to docks
            // Two low bridges over the river on other rows.
            foreach (int row in new[] { 1, city.blocksZ - 1 })
            {
                float z = row * cell + rw / 2f;
                Road(new Vector3(width - rw / 2f, 0f, z), new Vector3(riverStart, 0f, z));
                Road(new Vector3(riverStart, 0f, z), new Vector3(riverEnd, 0f, z), true);
                Road(new Vector3(riverEnd, 0f, z), new Vector3(width + 470f + rw / 2f, 0f, z));
            }

            // Far ground under everything (below road level, split around the river) and a longer river.
            float zMin = -170f - southDepth - 200f, zMax = uptownZ + 5 * cell + rw + 200f;
            float xMin = -400f, xMax = width + 470f + 6 * cell + rw + 300f;
            void Far(float x0, float x1)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
                g.name = "Far Ground";
                g.transform.position = new Vector3((x0 + x1) / 2f, -0.06f, (zMin + zMax) / 2f);
                g.transform.localScale = new Vector3((x1 - x0) / 10f, 1f, (zMax - zMin) / 10f);
                if (city.groundMaterial) g.GetComponent<Renderer>().sharedMaterial = city.groundMaterial;
                g.isStatic = true;
            }
            Far(xMin, riverStart);
            Far(riverEnd, xMax);
            var river = city.transform.Find("Outskirts/River");
            if (river)
            {
                river.position = new Vector3(river.position.x, river.position.y, (zMin + zMax) / 2f);
                river.localScale = new Vector3(river.localScale.x, 1f, (zMax - zMin) / 10f);
            }
            return list.ToArray();
        }


        /// <summary>Visual-only parked cars: each CC0 model merged into one mesh (one renderer, a submesh per material).</summary>
        static GameObject[] BuildParkedCars()
        {
            string[] ids = { "skipjack", "broadside", "longnote", "quickstep", "bluehour" };
            Color[] paints = { new Color(0.08f, 0.08f, 0.09f), new Color(0.5f, 0.5f, 0.52f), new Color(0.35f, 0.04f, 0.05f), new Color(0.05f, 0.1f, 0.25f), new Color(0.85f, 0.85f, 0.82f) };
            var list = new System.Collections.Generic.List<GameObject>();
            Directory.CreateDirectory("Assets/_Project/Art/Meshes");
            Directory.CreateDirectory("Assets/_Project/Prefabs");
            for (int i = 0; i < ids.Length; i++)
            {
                if (!CarModels.Exists(ids[i])) continue;
                var temp = new GameObject("temp");
                var mats = new System.Collections.Generic.Dictionary<string, Material>
                {
                    ["paint"] = MakeMat("ParkedPaint" + i, paints[i], 0.8f, 0.88f),
                    ["glass"] = MakeMat("CarGlass", new Color(0.02f, 0.025f, 0.035f), 0.9f, 0.97f),
                    ["trim"] = MakeMat("CarTrim", new Color(0.015f, 0.015f, 0.018f), 0.2f, 0.5f),
                    ["interior"] = MakeMat("CarTrim", new Color(0.015f, 0.015f, 0.018f), 0.2f, 0.5f),
                    ["chrome"] = MakeMat("CarChrome", new Color(0.55f, 0.58f, 0.62f), 1f, 0.9f),
                    ["headlight"] = MakeMat("ParkedLamp", new Color(0.7f, 0.72f, 0.75f), 0.5f, 0.95f),
                    ["taillight"] = MakeMat("ParkedTail", new Color(0.35f, 0.02f, 0.03f), 0.3f, 0.9f),
                    ["signal"] = MakeMat("ParkedSignal", new Color(0.5f, 0.25f, 0.05f), 0.3f, 0.9f),
                    ["tyre"] = MakeMat("Tire", new Color(0.02f, 0.02f, 0.022f), 0f, 0.3f),
                    ["rim"] = MakeMat("Rim", new Color(0.7f, 0.72f, 0.76f), 1f, 0.85f),
                };
                var model = CarModels.Build(ids[i], temp.transform, mats);
                var byMat = new System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<CombineInstance>>();
                foreach (var mf in temp.GetComponentsInChildren<MeshFilter>())
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (!mf.sharedMesh || !mr) continue;
                    if (!byMat.TryGetValue(mr.sharedMaterial, out var l)) byMat[mr.sharedMaterial] = l = new System.Collections.Generic.List<CombineInstance>();
                    l.Add(new CombineInstance { mesh = mf.sharedMesh, transform = temp.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix });
                }
                var parts = new System.Collections.Generic.List<CombineInstance>();
                var partMats = new System.Collections.Generic.List<Material>();
                foreach (var kv in byMat)
                {
                    var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    m.CombineMeshes(kv.Value.ToArray(), true, true);
                    parts.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
                    partMats.Add(kv.Key);
                }
                var merged = new Mesh { name = "Parked_" + ids[i], indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                merged.CombineMeshes(parts.ToArray(), false, false);
                merged.RecalculateBounds();
                string meshPath = $"Assets/_Project/Art/Meshes/Parked_{ids[i]}.asset";
                AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(merged, meshPath);
                UnityEngine.Object.DestroyImmediate(temp);

                var go = new GameObject("Parked " + ids[i]);
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                go.AddComponent<MeshRenderer>().sharedMaterials = partMats.ToArray();
                var col = go.AddComponent<BoxCollider>();
                col.center = merged.bounds.center + Vector3.up * 0.15f;
                col.size = merged.bounds.size - Vector3.up * 0.3f;
                string path = $"Assets/_Project/Prefabs/Parked_{ids[i]}.prefab";
                AssetDatabase.DeleteAsset(path);
                list.Add(PrefabUtility.SaveAsPrefabAsset(go, path));
                UnityEngine.Object.DestroyImmediate(go);
            }
            return list.ToArray();
        }


        // ---------- light volumes and trails ----------

        static Mesh _cone;
        /// <summary>Open cone, apex at the origin, opening along -Y with radius 1 at depth 1.</summary>
        static Mesh ConeMesh()
        {
            if (_cone) return _cone;
            const string path = "Assets/_Project/Art/Meshes/LightCone.asset";
            AssetDatabase.DeleteAsset(path);
            const int seg = 24;
            var v = new System.Collections.Generic.List<Vector3> { Vector3.zero };
            var uv = new System.Collections.Generic.List<Vector2> { new Vector2(0.5f, 1f) };
            var tri = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a), -1f, Mathf.Sin(a)));
                uv.Add(new Vector2(i / (float)seg, 0f));
            }
            for (int i = 1; i <= seg; i++) { tri.Add(0); tri.Add(i + 1); tri.Add(i); tri.Add(0); tri.Add(i); tri.Add(i + 1); }
            var m = new Mesh { name = "LightCone" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            // Vertex alpha: bright at the lamp, fading out at the far end.
            var cols = new Color[v.Count];
            cols[0] = Color.white;
            for (int i = 1; i < v.Count; i++) cols[i] = new Color(0f, 0f, 0f, 0f);   // additive: black = invisible
            m.colors = cols;
            m.RecalculateBounds();
            Directory.CreateDirectory("Assets/_Project/Art/Meshes");
            AssetDatabase.CreateAsset(m, path);
            return _cone = m;
        }

        /// <summary>Additive unlit material (light cones, trails, underglow strips).</summary>
        static Material Additive(string name, Color color)
        {
            if (MatCache.TryGetValue(name, out var cached) && cached) return cached;
            string path = $"Assets/_Project/Art/Materials/{name}.mat";
            AssetDatabase.DeleteAsset(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(shader) { name = name };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);                // additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_ColorMode", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
            MatCache[name] = m;
            return m;
        }

        static GameObject Cone(Transform parent, Vector3 localPos, Quaternion localRot, float radius, float length, Material mat)
        {
            var go = new GameObject("Light Cone");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = new Vector3(radius, length, radius);
            go.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>Headlight beams, tail-light trails and a glowing underglow strip on a car.</summary>
        static void AddCarGlow(Transform car, Bounds body, bool underglow)
        {
            float front = body.max.z - 0.05f, back = body.min.z + 0.05f;
            var beam = Additive("HeadBeam", new Color(0.55f, 0.52f, 0.45f, 0.35f));
            foreach (float x in new[] { -0.55f, 0.55f })
                Cone(car, new Vector3(x, 0.62f, front), Quaternion.Euler(-82f, 0f, 0f), 1.6f, 9f, beam);

            var trailMat = Additive("TailTrail", new Color(1f, 0.06f, 0.08f, 0.9f));
            var trails = new System.Collections.Generic.List<TrailRenderer>();
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                var t = new GameObject("Tail Trail").AddComponent<TrailRenderer>();
                t.transform.SetParent(car, false);
                t.transform.localPosition = new Vector3(x, 0.72f, back);
                t.time = 0.22f; t.minVertexDistance = 0.3f;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.16f), new Keyframe(1f, 0f));
                t.sharedMaterial = trailMat;
                t.emitting = false;
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trails.Add(t);
            }
            var tt = car.gameObject.AddComponent<TailTrails>();
            tt.car = car.GetComponent<CarController>();
            tt.trails = trails.ToArray();

            if (underglow)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Quad);
                strip.name = "Underglow Strip";
                UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(car, false);
                strip.transform.localPosition = new Vector3(0f, 0.05f, body.center.z);
                strip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                strip.transform.localScale = new Vector3(body.size.x * 1.15f, body.size.z * 1.05f, 1f);
                strip.GetComponent<Renderer>().sharedMaterial = Additive("UnderglowStrip", new Color(0.55f, 0.2f, 1f, 0.55f));
            }
        }

        const string KenneyRoads = "Assets/ThirdParty/Kenney/CityKitRoads/";

        /// <summary>Kenney City Kit Roads (CC0): lamps, traffic lights and sidewalk clutter. Skipped if the kit is missing.</summary>
        static void AssignKenneyRoadProps(CityGridGenerator city)
        {
            GameObject Load(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(KenneyRoads + n + ".fbx");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyRoads + "Textures/colormap.png");
            if (!tex) { Debug.LogWarning("Kenney City Kit Roads not found, using greybox props."); return; }
            var m = MakeMat("KenneyRoadsProps", Color.white, 0.2f, 0.35f);
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            EditorUtility.SetDirty(m);
            city.propMaterial = m;
            city.streetLampPrefab = Load("light-square");
            city.trafficLightPrefab = Load("traffic-light");
            city.clutterPrefabs = new[]
            {
                Load("dumpster"), Load("dumpster"), Load("construction-cone"), Load("construction-barrier"),
                Load("road-sign-stop"), Load("road-sign-warning"), Load("electricity-pole"),
            }.Where(p => p).ToArray();
        }

        static Material MakeMat(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            if (MatCache.TryGetValue(name, out var cached) && cached) return cached;
            Directory.CreateDirectory("Assets/_Project/Art/Materials");
            string path = $"Assets/_Project/Art/Materials/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", emission.Value);
            }
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            MatCache[name] = m;
            return m;
        }

        static void EnableInputSystem()
        {
            // activeInputHandler: 0 = old, 1 = new Input System, 2 = both.
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null) { prop.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        /// <summary>Creates and assigns a URP pipeline asset so URP materials render (otherwise they show pink).</summary>
        public static void EnsureUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            Directory.CreateDirectory("Assets/_Project/Settings");
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, "Assets/_Project/Settings/URP_Renderer.asset");
            var asset = UniversalRenderPipelineAsset.Create(data);
            asset.supportsHDR = true;
            asset.msaaSampleCount = 4;
            asset.shadowDistance = 150f;
            AssetDatabase.CreateAsset(asset, "Assets/_Project/Settings/URP_Pipeline.asset");
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Race Reaper/Build Windows")]
        public static void BuildWindows()
        {
            PlayerSettings.companyName = "RaceReaper";
            PlayerSettings.productName = "Race Reaper";
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            EnsureUrp();
            GenerateScene();

            string path = GetArg("-customBuildPath") ?? "Builds/Windows/RaceReaper.exe";
            if (!path.EndsWith(".exe")) path = Path.Combine(path, "RaceReaper.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Debug.Log($"Build result: {report.summary.result}, size {report.summary.totalSize / (1024 * 1024)} MB, path {path}");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
