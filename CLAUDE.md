# Project notes for Claude

Race Reaper: night-city street racer in an open world. Godot 4.7, GDScript, Windows x64.
The project is based on open-theft-auto (MIT, https://github.com/dgm55/open-theft-auto); see `docs/UPSTREAM_README.md`.
The old Unity version is kept in the `old` branch only. Unity is not used any more.

**`docs/REQUIREMENTS.md` (R1-R12) is binding for every change.** `docs/DESIGN.md` describes the target game.

## Rules
- NO primitive-drawn visible geometry (BoxMesh/SphereMesh/CSG boxes for buildings, cars, people or props). Everything visible comes from real models (MIT / CC0 / CC BY only, listed in `CREDITS.md`).
- No real car brands or real company names in the final game (the inherited McLaren and Black Hawk models are to be replaced).
- All code, comments, identifiers and in-repo text in English. No personal data anywhere in the repo.
- Keep `LICENSE` (MIT notice of open-theft-auto) and every asset licence file.
- Target fidelity: 2005-2007 era graphics (NFS Carbon / GTA SA), running up to 4K. Do not over-engineer.

## Build
GitHub Actions (`.github/workflows/build-windows.yml`) imports the project with Godot 4.7.2 headless, exports
ONE file `RaceReaper.exe` (pck embedded) and uploads it to the `latest` release:
https://github.com/rebelspirit418/race-reaper/releases/latest/download/RaceReaper.exe
The user does not run Godot locally.
