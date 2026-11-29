# RACE REAPER - Design Overview

## Setting
Fictional coastal megacity "Ashport". Permanent late evening to dawn cycle.
Tone: grim vigilante noir mixed with a feeling that the city is a system watching you.
The player is "the Reaper": a driver who races by night and hunts the people running the city.

## Core loop
1. Drive the city, find races, hunts and contracts.
2. Win races -> money, parts, reputation.
3. Step out of the car -> brawl, chain combos -> bonuses (cash multiplier, heat reduction, perks).
4. Crimes and hunts raise Heat -> escalating pursuers.
5. Spend rewards on cars, visual tuning, abilities. Repeat.

## Heat tiers
| Tier | Pursuers | Behaviour |
|------|----------|-----------|
| 1 | City patrol | Single cars, sirens, easy to lose |
| 2 | City units + helicopter | Roadblocks, spike strips |
| 3 | State interceptors | Fast cars, boxing manoeuvres |
| 4 | Federal task force | Unmarked SUVs, agents on foot, area lockdown |
| 5 | Black-ops cleaners | Armed squads, drones, no sirens |

Escape: break line of sight, hide spots, cooldown timer. On-foot escapes possible at tiers 4-5.

## Driving
- Arcade handling, drift, nitrous, slipstream.
- Takedowns on rivals and pursuers.
- Race types: circuit, sprint, drift, canyon duel, pursuit escape.

## On-foot combat
- Third-person melee: light / heavy / grab / dodge / counter.
- Combo meter. Higher combo -> bigger reward multiplier.
- Slow-motion finisher at max combo.
- Rewards: cash, heat reduction, perk points, rare parts.

## Customization (2000s style)
- Body kits, bumpers, spoilers, hoods, rims, ride height.
- Paint: base, metallic, pearl, matte, chrome.
- Vinyl layers, window tint, neon underglow.
- Performance tiers: engine, turbo, transmission, tires, nitrous.

## Atmosphere
- Time of day with long golden-hour sunsets and blue-hour dawns.
- Wet roads with reflections, fog, light rain.
- Color grading presets per district.
- Radio system with player-supplied music tracks (folder-based, user drops audio files).

## Districts (first draft)
1. Harbor - docks, cranes, industrial, sunset over water.
2. Downtown - towers, neon, tight grid.
3. Hills - canyon roads, city view.
4. Old Town - narrow streets, brick, bridges.

## Milestones
- M0: Repository + Unity project + folder structure.
- M1: One district greybox, one drivable car, camera, day/night cycle.
- M2: Exit car / enter car, basic melee, combo meter.
- M3: Heat system tiers 1-3, pursuit AI.
- M4: Garage + customization.
- M5: Races + progression, first playable build (.exe).
