# Project notes for Claude

Race Reaper: night-city street racer with on-foot brawling and escalating pursuits. Unity 6 LTS, URP, Windows x64.
Read `docs/DESIGN.md` for the full design.

## Rules
- All code, comments, identifiers and in-repo text in English. No personal data anywhere in the repo.
- Project code lives in `Assets/_Project/`. Store assets go to `Assets/ThirdParty/` and are never edited in place.
- Namespace root: `RaceReaper.*`, folder = namespace segment (Core, Vehicle, Heat, Player, Combat, World, Audio, Customization, Races, UI).
- One MonoBehaviour / ScriptableObject per file, file name = class name (Unity requirement).
- Input goes through `Core/InputReader` (Input System package, device polling, no input asset).
- Systems communicate through `Core/GameEvents`; progress through `Core/PlayerProfile`.
- Target fidelity: 2006-era open world (NFS Carbon / GTA SA level gameplay), modern rendering at up to 4K. Do not over-engineer.
- Keep changes small and explain what the user must click in the Unity editor, step by step. The user is not a Unity expert.

## Scripts overview
| Area | Scripts |
|------|---------|
| Core | GameEvents, PlayerProfile (JSON save), InputReader |
| Vehicle | CarController (arcade WheelCollider physics, drift, nitro), ChaseCamera, TakedownDetector, Wreckable |
| Heat | HeatSystem (5 tiers up to federal task force and cleaners), PursuitManager, PursuitAI, HideSpot |
| Player | OnFootController, OrbitCamera, VehicleSwitcher (enter/exit car) |
| Combat | Health, ComboMeter (rewards), MeleeCombat (strings, grab, slow-mo finisher), EnemyBrawler |
| World | TimeOfDay (long sunsets), WeatherController (rain, wet roads), CityGridGenerator (greybox) |
| Audio | RadioSystem (plays user music from a `Radio` folder) |
| Customization | CarDefinition, PartDefinition, CarCustomization (parts, paint finishes, underglow, tint) |
| Races | RaceManager, RaceCheckpoint, RivalAI |
| UI | DebugHud (temporary OnGUI) |

## Status
Code written without compiling (no Unity available at the time). First open in Unity may need small fixes.
