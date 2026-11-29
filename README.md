# RACE REAPER

Dark night-city street racing and vigilante action game.
Engine: Unity 6 LTS (URP). Target platform: Windows (x64 .exe).

## Status
Pre-production. Repository scaffold only.

## Pillars
1. Night city, wet asphalt, long sunsets and dawns. Mood first.
2. Street racing with deep visual customization.
3. Step out of the car at any time: on-foot combo brawling with rewards.
4. Escalating pursuit: city police -> state units -> federal task force -> black-ops cleaners.
5. Original universe. Not a crime sandbox.

Visual target: mid-2000s racing aesthetic (stylized color grading, bloom, motion blur) rendered at up to 4K.
Technical ceiling: roughly the complexity of 2006-era open-world games. No photorealism goals.

## Repository layout
```
Assets/_Project/        all project-owned content (scripts, scenes, prefabs, settings)
Assets/ThirdParty/      imported store assets (kept separate from project code)
docs/                   design documents
```

## Setup
1. Install Unity Hub and the latest Unity 6 LTS with "Windows Build Support".
2. Install Git and Git LFS, then run `git lfs install` once.
3. Clone this repository and open the folder in Unity Hub (Add -> project from disk).
4. Use the Universal Render Pipeline (URP).

## Build
File -> Build Profiles -> Windows -> Build. Output goes to `Builds/` (ignored by git).

## License
All rights reserved unless stated otherwise. Third-party assets keep their own licenses
and must not be redistributed outside their license terms.
