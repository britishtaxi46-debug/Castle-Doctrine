# Harvest development log

## First playable prototype in development

Open Assets/scenes/harvest.scene and press Play. Select Solo or Host friends. Everyone selects Ready. The host chooses Plan defense. Skip purchases or select a plot and a delivery. Everyone selects Ready again, then the host selects Start run. For a second player use the same local build and a Steam invitation or Friends in Play. Lobby discovery for unpublished builds is unverified.

Hold E near crates, openings, machines or downed teammates. Press 0 to vote for night. C changes camera, F swaps shoulders, Q opens the radio and Tab shows the Director. Use 1 through 3 to switch weapons, 4 for the class ability, 5 at a trap site, 6 for a ping, G for dynamite and R to reload.

## Implementation status

No play mode, test executions, multiplayer runs, performance measurements or exports. The user requested no tests and no backup. The editor recompiles on save. No milestone has playtest signoff.

| Milestone | Implemented in source | Open work |
|---|---|---|
| 1 | Existing project and tooling, scene, prefab, rules asset, markers, documentation | Standalone asset clearance and preview pass |
| 2 | Human controller, camera modes, stamina, recoil, traced fire and melee | Proper hands, weapon models, animations and gun feel |
| 3 | Lobby controls, owner requests, host damage and revives, crawl speed, bleedout, spectator and dawn logic | Host exit handling, joining and authority review, downed pose, chat, voice and vote kick |
| 4 | Timed prep, early vote, planks, breaches, Grubs and Troopers | Route finding and wave balance. AI currently steers with traces on a flat field |
| 5 | Direction warning, approaches and drops, two engines, hull, wreck damage, stress and budget overlay | Heavy and scout variants, damage effects, fairness and scaling |
| 6 | Stations, repairs, harvester, turret, flak, explosive traps | Other traps, carryable walls, power effects, accurate flak mount and turret arcs |
| 7 | Ten alien stat entries and first behaviors, blackout, storm, flood slowdown and twister | Full special counters, visible floodwater, weather combinations, fog, rain, animal rescue, crash events and alien guns |
| 8 | Five classes and abilities, 3 presets per class, 12 guns, 3 melee, 15 rank tracks, local progression, prestige reset and planning | Distinct 75 perks, class gear, cosmetics, complete attachment sets, more throwables and trusted saves |
| 9 | Three Nights, pods, hull, core, endless scaling, five tiers, results | Cinematics, final assault and economy tuning |
| 10 | Razor menu, lobby, planning, HUD, controls guide, basic settings | Full settings, accessibility, onboarding and invites |
| 11–12 | Initial scenery and lighting, licensing inventory | Final art, music, animation, profiling, all acceptance checks and standalone preparation |

## Risks

Local profiles supply the host with equipment, balance and skill data. Only use trusted groups. Reward deduplication covers the current run locally. Reconnects, host departure, save corruption and cross-version migration need work. Some farm details are decorative and lack collision. Marker previews and physical obstructions may diverge. Driven movement and camera aim need manual review. No claims of performance, reliable networking or commercial readiness.

## Priorities

1. Review the first solo night and a host plus client run for spawning, input, weapon traces, downs and late joins.
2. Refine movement, enemy navigation through breaches and feedback before tuning higher nights.
3. Replace prototype models, finish events and perks, and secure progression before opening public sessions.
