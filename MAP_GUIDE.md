# Moving the farm

1. Duplicate harvest.scene in the editor. Retain the camera with ScreenPanel and FarmHud, Harvest with FarmMatch, the directional and ambient lights, and the farmer prefab reference.
2. Change the Flatgrass Map reference. Remove FarmSky if the new map requires its own sun. Keep one solid field surface and clear the space above all ship paths.
3. Move FarmMarker objects. Index starts at zero. Keep eight each of Spawn, Ground, Entry, Hover, Drop and Plan. Indices pair each approach with a hover and landing site. Keep all ground markers level with House, with spawns slightly above the surface.
4. Keep Boundary centered on the field. Its Size X and Y are half extents. Keep Field, House, Camera, Boss, Flak, Generator, Med and Ammo at index zero. Place three Pod markers. Place multiple Loot and Trap markers clear of walls. Flood is optional.
5. Give Wall, Window and Door positive dimensions in Size. They are axis aligned. Window and Door mark gaps. Their sill or lintel needs separate scenery. Wall children display before a match. Keep decorative props separate from physical obstacles.
6. In a development session use farm_markers in the console for missing indices and invalid sizes. The command cannot establish that paths are traversable. Inspect approaches and boundary clearance separately.
7. Change Metadata.StartupScene in sharedproject.sbproj when ready to switch.
