# Farm Defense

Co-op farm survival for s&box. Hold a farmhouse for three nights against an alien invasion, then bring down the mothership. Play solo or with up to 8 players.

## Play it

You need **s&box** installed through Steam.

1. Get the project:
   - **Git:** `git clone https://github.com/britishtaxi46-debug/Castle-Doctrine.git`
   - **No git:** on GitHub, click **Code → Download ZIP** and unzip it.
2. Open s&box. In the launcher, choose **Open Project** and select `sharedproject.sbproj` from the folder.
3. Wait for the editor to finish compiling. The first time, it also downloads the free cloud packages the game uses (music and ambience), so it can take a few minutes.
4. Press **Play** in the editor toolbar. The game starts on `scenes/harvest.scene`, at the main menu.

### Playing together

Everyone needs their own copy opened in the s&box editor as above.

- One player picks **Play Co-op → Friends / Public / Invite only** to host.
- The others pick **Play Co-op → Quick join / Browse / Friends**, or join through the Steam overlay invite.

## Controls

| Key | Action | Key | Action |
|---|---|---|---|
| WASD | Move | Shift | Sprint |
| Mouse 1 | Fire | Mouse 2 | Aim |
| 1 2 3 | Weapons | R | Reload |
| E | Use / build / revive | G | Dynamite |
| 4 | Class ability | 5 | Place trap |
| 6 | Ping | 0 | Vote to start the night |
| C | Camera | Q | Radio menu |

## Project layout

- `Code/Farm/` — game code (match flow, farmers, aliens, HUD)
- `Assets/farm/harvest.farm` — balance data: weapons, aliens, difficulties, maps
- `Assets/scenes/harvest.scene` — the Harvest Hollow map
- `Tools/make_sounds.py` — regenerates the game's synthesized sound effects

### Adding a map

Duplicate `scenes/harvest.scene`, rearrange it while keeping the `FarmMatch` object and a full set of `FarmMarker`s (the console lists missing markers on start), then add an entry to `Maps` in `harvest.farm`.
