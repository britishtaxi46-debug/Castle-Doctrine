# Standalone release gates

Status is blocked. Do not distribute this prototype.

- [ ] Replace Human, Dresser, clothing, skeleton-dependent animations and temporary models.
- [ ] Verify rights and attribution for every item in ASSETS.md, including audio, fonts and map. Complete credits.
- [ ] Audit references included by publishing, especially runtime paths for the farmer prefab and rules. Exclude old examples. Confirm a clean installation with no mounted games.
- [ ] Validate solo, host, joining client, eight-player load, all difficulties, final boss, rewards, settings and at least twenty Endless waves. Address all gaps in PROGRESS.md.
- [ ] Verify standalone service behavior. FileSystem.Data stores local JSON in FarmProfile. Check export save paths, migration and recovery. No cloud stats are used. FarmMatch and FarmHud rely on Networking lobbies, Steam friendship and invitations. Confirm standalone App ID, discovery and reconnect behavior. Replace unsupported integrations behind adapters. Check Flatgrass availability offline.
- [ ] Owner prepares Steamworks, store page, App ID, privacy and support information.
- [ ] Owner obtains individual Valve approval and the Facepunch standalone license before distribution.
- [ ] Re-read [Facepunch export guidance](https://sbox.game/dev/doc/exporting.md) and complete an authorized standalone build review. No build was exported or distributed.

