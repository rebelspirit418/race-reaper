# Project notes for Claude

Race Reaper: night-city street racer with on-foot brawling and escalating pursuits. Unity 6 LTS, URP, Windows x64.
Read `docs/DESIGN.md` for the full design.

**`docs/REQUIREMENTS.md` (R1-R12) is binding for every change.** Rule constants: `Core/GameRules.cs`.

## Rules
- NO primitive-drawn visible geometry: never use `GameObject.CreatePrimitive`, cubes or spheres for buildings, cars, people or props. Everything visible comes from real models in `Assets/ThirdParty/` (MIT / CC0 / CC BY only, listed in `CREDITS.md`). CI fails if the count of `CreatePrimitive` uses grows; it may only go down.
- The pre-rebuild state is kept in the `old` branch.
- All code, comments, identifiers and in-repo text in English. No personal data anywhere in the repo.
- Project code lives in `Assets/_Project/`. Store assets go to `Assets/ThirdParty/` and are never edited in place.
- Namespace root: `RaceReaper.*`, folder = namespace segment (Core, Vehicle, Heat, Player, Combat, Weapons, Hacking, Phone, World, Audio, Customization, Economy, Races, UI, Animation).
- One MonoBehaviour / ScriptableObject per file, file name = class name (Unity requirement).
- Input goes through `Core/InputReader` (Input System package, device polling, no input asset).
- Systems communicate through `Core/GameEvents`; progress through `Core/PlayerProfile`.
- Target fidelity: 2006-era open world (NFS Carbon / GTA SA level gameplay), modern rendering at up to 4K. Do not over-engineer.
- Keep changes small and explain what the user must click in the Unity editor, step by step. The user is not a Unity expert.

## Scripts overview
| Area | Scripts |
|------|---------|
| Core | GameEvents, PlayerProfile (JSON save), InputReader, GameRules, RespawnSystem (bust/KO -> safehouse, starter car), PerkSystem |
| Vehicle | CarController (arcade WheelCollider physics, drift, nitro), ChaseCamera, TakedownDetector (civilian hit = heat), Wreckable, PerformanceTuning (7 categories x 3 levels), CarDamage |
| Heat | HeatSystem (5 tiers), PursuitManager (units, helicopter, roadblocks + spikes, foot police/agents), PursuitAI, HideSpot, SpikeStrip, FlatTires, PoliceHelicopter |
| Player | OnFootController, OrbitCamera, VehicleSwitcher (enter/exit car), Wardrobe |
| Combat | Health, ComboMeter (rewards), MeleeCombat (strings, grab, slow-mo finisher), EnemyBrawler (CharacterController, no NavMesh), StreetGangSpawner |
| World | TimeOfDay (long sunsets), WeatherController (rain, wet roads), CityGridGenerator (grid, facades, neon, highway, river, bridge, tunnel), TrafficDriver + TrafficSpawner |
| Economy | ShopCatalog, ShopSystem (buy anything, validates money/rep/boss tier), DefaultCatalog (built-in content) |
| Audio | RadioSystem (plays user music from a `Radio` folder) |
| Customization | CarDefinition, PartDefinition, CarCustomization (parts, paint finishes, underglow, tint), VinylSystem + VinylLibrary (layered decals), SavedLooks |
| Weapons | WeaponDefinition, WeaponHandler (hitscan guns, raise heat), WeaponInventory (X cycles) |
| Hacking | Hackable, PhoneHack (scan + hack: ATMs, cameras, police cars, traffic lights, barriers, steam pipes) |
| Phone | MessengerSystem (Nyx conversations from StreamingAssets/Messages, affection, romance) |
| Races | RaceManager, RaceCheckpoint, RivalAI, BossDefinition, BossProgression (5 bosses), RaceStarter (open-road start zone, vs 3, boss-locked), CareerManager (5 bosses, wins, prizes) |
| UI | DebugHud (temporary OnGUI), ScreenTransition (2000s flash/glitch/letterbox/static), UiState, ProximityMenu, GarageMenu, ClothingStore, MapMarker, Minimap, GameFlow (title/pause/settings/perks), CutscenePlayer, IntroCutscene |
| Animation | AnimEvents, ProceduralHumanoid + ProceduralAnimator (fallback), HumanoidLibrary, HumanoidVisuals (skinned Mixamo body or fallback), MixamoAnimator |

## Art pipeline
- Editor helpers: `RealAssets` (ambientCG textures, Poly Haven HDRI), `CarModels` (CC0 zuujis cars as OBJ parts, `tools/glb2obj.py`), `MixamoRig` (avatar, clips, controller, Human prefab), `CiBuild.BuildDistricts` (Docklands, Uptown, Southside + connectors).
- Third-party art in `Assets/ThirdParty/` is plain git (no LFS: uploads are blocked from the build agent). Mixamo FBX are re-exported by `tools/mixamo_strip.py` (Blender bpy).

## Status
Compiles and builds. Windows .exe is produced by GitHub Actions (`.github/workflows/build-windows.yml`, game-ci, Unity 6000.3.27f2).
The build method in `Assets/_Project/Editor/CiBuild.cs` generates the prototype scene from code. The user does not run Unity locally.
On build failure, the `report` job pushes the Unity log to the `ci-logs` branch (`errors.txt`, `build.log`): read it with
`git fetch origin +ci-logs:refs/remotes/origin/ci-logs && git show origin/ci-logs:errors.txt`.
Never change scripting defines or input handling inside the build method (causes "script class layout is incompatible").
