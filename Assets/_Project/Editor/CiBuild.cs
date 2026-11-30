using System;
using System.IO;
using System.Linq;
using RaceReaper.Audio;
using RaceReaper.Combat;
using RaceReaper.Hacking;
using RaceReaper.Player;
using RaceReaper.Weapons;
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
        const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";

        [MenuItem("Race Reaper/Generate Prototype Scene")]
        public static void GenerateScene()
        {
            EnsureUrp();
            Directory.CreateDirectory("Assets/_Project/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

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
            city.blocksX = 6; city.blocksZ = 6;
            city.roadMaterial = MakeMat("Road", new Color(0.06f, 0.06f, 0.07f), 0.1f, 0.85f);
            city.buildingMaterial = MakeMat("Building", new Color(0.12f, 0.12f, 0.15f), 0.2f, 0.4f);
            city.Generate();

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
            footCamGo.AddComponent<Camera>().farClipPlane = 1500f;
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
            var radioGo = new GameObject("Radio");
            radioGo.AddComponent<AudioSource>();
            var radio = radioGo.AddComponent<RadioSystem>();
            var hudGo = new GameObject("HUD");
            var hud = hudGo.AddComponent<DebugHud>();
            hud.timeOfDay = tod; hud.radio = radio; hud.switcher = switcher; hud.combo = character.GetComponent<ComboMeter>();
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

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0, 0.55f, 0);
            body.transform.localScale = new Vector3(1.85f, 0.55f, 4.4f);
            body.GetComponent<Renderer>().sharedMaterial = MakeMat(isPlayer ? "CarPaint" : name.Replace(" ", "") + "Paint", paint ?? new Color(0.35f, 0.05f, 0.45f), 0.8f, 0.9f);
            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "Cabin";
            cabin.transform.SetParent(root.transform, false);
            cabin.transform.localPosition = new Vector3(0, 1.0f, -0.3f);
            cabin.transform.localScale = new Vector3(1.6f, 0.45f, 2.0f);
            UnityEngine.Object.DestroyImmediate(cabin.GetComponent<Collider>());

            var com = new GameObject("CenterOfMass").transform;
            com.SetParent(root.transform, false);
            com.localPosition = new Vector3(0, 0.25f, 0.1f);

            var c = root.AddComponent<CarController>();
            c.centerOfMass = com;
            Vector3[] p = { new Vector3(-0.85f, 0.35f, 1.4f), new Vector3(0.85f, 0.35f, 1.4f), new Vector3(-0.85f, 0.35f, -1.35f), new Vector3(0.85f, 0.35f, -1.35f) };
            c.wheels = new Wheel[4];
            var tireMat = MakeMat(isPlayer ? "Tire" : name.Replace(" ", "") + "Tire", new Color(0.02f, 0.02f, 0.02f), 0f, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                var wGo = new GameObject($"WheelCollider_{i}");
                wGo.transform.SetParent(root.transform, false);
                wGo.transform.localPosition = p[i];
                var wc = wGo.AddComponent<WheelCollider>();
                wc.radius = 0.36f;
                wc.mass = 20f;
                wc.suspensionDistance = 0.2f;
                var spring = wc.suspensionSpring; spring.spring = 35000f; spring.damper = 4500f; spring.targetPosition = 0.5f; wc.suspensionSpring = spring;
                var side = wc.sidewaysFriction; side.stiffness = 1.6f; wc.sidewaysFriction = side;
                var fwd = wc.forwardFriction; fwd.stiffness = 1.4f; wc.forwardFriction = fwd;

                var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                vis.name = $"Wheel_{i}";
                UnityEngine.Object.DestroyImmediate(vis.GetComponent<Collider>());
                vis.transform.SetParent(root.transform, false);
                vis.transform.localPosition = p[i];
                vis.transform.localScale = new Vector3(0.72f, 0.12f, 0.72f);
                vis.GetComponent<Renderer>().sharedMaterial = tireMat;
                // Inner pivot so GetWorldPose rotation keeps the cylinder sideways.
                var pivot = new GameObject($"WheelVisual_{i}").transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = p[i];
                vis.transform.SetParent(pivot, true);
                vis.transform.localRotation = Quaternion.Euler(0, 0, 90);

                c.wheels[i] = new Wheel { collider = wc, visual = pivot, steer = i < 2, drive = i >= 2, handbrake = i >= 2 };
            }
            if (isPlayer) root.AddComponent<TakedownDetector>();
            return c;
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

        static Material MakeMat(string name, Color color, float metallic, float smoothness)
        {
            Directory.CreateDirectory("Assets/_Project/Art/Materials");
            string path = $"Assets/_Project/Art/Materials/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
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
