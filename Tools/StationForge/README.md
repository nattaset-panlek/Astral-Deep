# StationForge

Standalone Electron + TypeScript tool (outside Unity) that assembles modular station parts from the catalog and the FBX meshes.
Layouts store data only (`{id, part, parent, parentSocket, socket, roll}`); meshes are always read from the FBX files.

## Run
```
npm install
node node_modules/electron/install.js   # once, if the Electron binary is missing
npm run build && npm start               # dev
npm run dist                             # -> release/win-unpacked/StationForge.exe
Or just double-click `build.bat` (install, test, build, package).
npm test                                 # vitest: snap, collide, generator, FBX socket check
```

## Three ways to get a station
- **Fixed**: Library > Fixed presets (`data/layouts/*.station.json`). Saving an edited preset makes a copy; the preset is never overwritten.
- **Seed random**: Seed + tier + theme (`mixed`, `mining`, `habitat`, `tourism`; weights in `data/catalog.json` > `themes`) + Generate.
- **Custom**: double-click a catalog part to start, then click green cones to attach (any socket). Save puts it under Library > My stations.

**Import**: "Import…" or drop `.json` files on the window. The file is validated, then copied to `%APPDATA%/station-forge/stations`.

**Export pool** (library for the game): "Export pool…" writes one file (the game reads `Assets/Addressable/Data/StationPool.json`, the default save target) with the catalog parts, the fixed presets and N random stations per theme and tier (default 20). The same catalog and N give the same file.

### Station file format
```json
{ "version": 1, "name": "My station", "description": "optional", "seed": 0,
  "settings": { "tier": "M", "allowAdapters": true, "theme": "mixed" },
  "nodes": [
    { "id": "n0", "part": "PART_CORE_HUB_S" },
    { "id": "n1", "part": "PART_ARM_TRUSS", "parent": "n0", "parentSocket": "North", "socket": "Root", "roll": 0 } ] }
```
The first node is the root; a parent must come before its children. Leave out `nodes` and the file is a seed spec: it is generated from `seed` + `settings`.

## Use
- Seed + tier S/M/L + Generate; "Variants x8" shows 8 seeds, click one to open it.
- Click a green cone (open socket) to attach a part; click a part to select, replace, delete, re-roll its subtree.
- "adapter joints" allows CORE_24 <-> ARM_12 joints (shown as yellow warnings).
- Parts folder defaults to `Assets/Addressable/Stations`. F5 reloads the catalog and meshes.
- Parts with no FBX yet are drawn as placeholder boxes ("no mesh" badge).

## Add or change a part
Edit `data/catalog.json` by hand: `mesh`, `size`, `center`, `category`, `gen` (weight, rootWeight, maxCount, tiers, attach), `sockets`, `anchors`, `collide` boxes.
Socket positions/normals are in Unity part space; the FBX `Socket_*` empties are checked against them (`fbxcheck.ts`).

## Dev flags
`--open <layout.json> --seed <n> --variants --screenshot <png> --script <js file>`

## Notes
- Three.js coordinates = (-x, y, z) of Unity space (FBX import X flip). Handled in `core/snap.ts`.
- No up/down constraint (space). Layouts are trees; no symmetry in v1.
- Landing zones: a part may declare `landing` keep-out boxes in the catalog (pads, clamp, hangar mouth). Nothing may overlap them. The generator tries 4 rolls so a pad deck always faces away; a blocked zone shows as a warning in hand-made layouts.
- Hangar rear attachment: `PART_DOCK_HANGAR_L` requires a connection at `Rear`. A compatible module or another hangar joined `Rear` to `Rear` satisfies the rule. StationForge warns about an open rear and fills it before growing a rerolled branch.
