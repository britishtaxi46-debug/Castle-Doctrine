# Design decisions

The owner directed replacement without a backup or tests. Retain local.sharedproject, editor collaboration, project input bindings and the separate tutorial scenes. Castle-Doctrine was empty and public at inspection. It is the local origin only. No upload or visibility change.

## Map selection

The editor catalog supplied these leads. Descriptions alone do not establish frame rate, navigation quality or commercial rights.

| Candidate | Decision |
|---|---|
| throwupproducs.redhousefarm by Stary Dobry Corp., credited to skate6788 | Farm setting and an existing house. Third-party provenance, interior access and sky clearance unresolved. |
| dimmadomus.nickhouse by TTT - Nick's House publisher dimmadomus | House and rural setting. Dense forest suggests sightline and ship approach constraints. |
| fatcisdev.grass by MECIS Dev | Open field lead with little documentation about geometry or permissions. |
| facepunch.flatgrass by Facepunch | Existing project reference with open space. Selected for development. Added a flat raised field, separate wall sections, rural dressing and eight approach lanes. |

The editor view showed an additional sunlight source from Flatgrass. FarmSky suppresses it and adjusts sky tint. Static props are editable scene objects. Play replaces the preview siding with host-owned walls. Keep all ground markers coplanar.

## Scope of the first pass

One delivery per farmer, 12 shared planning points. Inventory is local between games. The host controls run state and publishes cumulative payout totals on cleared nights. Lobby departure on host loss uses DestroyWhenHostLeaves. No custom migration. Current class branches use numeric ranks while the full named perk design remains outstanding.

Edit Assets/farm/harvest.farm in the resource inspector. Title, Guns, Aliens, Difficulties, Plans, Rewards, Prep, Nights, Income, Cap and health fields live there. Preserve list order because IDs are array indices. Some cooldowns, effects and rank bonuses are still in C#.

References consulted include https://sbox.game/llms.txt and https://sbox.game/dev/doc/exporting.md plus the installed engine documentation and Facepunch source.
