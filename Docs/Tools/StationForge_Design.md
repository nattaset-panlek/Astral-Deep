# StationForge: standalone station generator (design)

Status: draft for approval · 2026-12-06 · Claude Code (Opus 5.5)

## 1. Intent

The station layout must be separate from the part meshes.
- A station design stores only which part goes on which socket of which part.
- Meshes are always read from the part FBX files at their path.
- When a part mesh is reworked later (more detail, fixes), every saved station that uses it picks up the change automatically, without being rebuilt.

The user wants a separate tool, outside the Unity project. It should:
- generate stations from a seed;
- show several variants to pick from;
- let them hand-edit the result;
- prepare data for parts that have no mesh yet.

## 2. Goals / non-goals / anti-goals

**Goals**
- A part catalog that is the single source of truth for every part:
  - id, mesh path, size, pivot
  - connectors: socket type, local position, normal
  - gameplay anchor points (`DockPoint_*`)
  - generation hints
- Parts without a mesh appear as placeholder boxes of their catalog size, so they can be used in layouts now.
- A seeded generator: the same seed + catalog + settings always gives the same layout.
- A variant grid: generate N seeds and pick one.
- Hand editing, socket-based only:
  - attach a compatible part to an open socket
  - replace a part
  - delete a subtree
  - re-roll a subtree
  - change roll around the socket axis
  - undo / redo
- Save and load layout JSON files. A layout references parts by id only.
- Ships as a Windows `.exe`.

**Non-goals (for now)**
- Exporting a merged mesh (FBX/GLB) of a whole station.
- The Unity-side loader that turns a layout into a prefab. That is a later, separate task: it reads the same JSON and uses the Socket_ empties already in the FBXs.
- Runtime generation inside the game. If wanted later, the generator must be ported to C#. Keep the algorithm small and documented to allow that.
- Editing meshes or textures.

**Anti-goals (a failure even if it works)**
- Free-transform dragging of parts. It breaks the socket graph, and then layouts no longer survive mesh changes.
- Mesh data, or absolute world transforms as the source of truth, stored inside layout files.
- Any dependency on the Unity project being open, or files written into `Assets/`.

## 3. Constraints

- Lives in `Tools/StationForge/`, fully separate from the Unity project. It only reads FBX files from a configurable parts folder (default `Assets/Addressable/Stations`).
- Units are metres, in Unity coordinates: +X right, +Y up, +Z forward. The catalog, layouts and UI all speak Unity coordinates.
- Mating rule (from `Docs/Art/Station_Modular_Parts_Kit.md` §0.1):
  - child socket position = parent socket position;
  - child normal = −parent normal;
  - socket types must be compatible.
- Low token / low maintenance: no framework beyond what is needed.
- Machine: Node 22, npm 11, Windows 11.

## 4. Approaches considered

| Approach | Trade-off | Decision |
|---|---|---|
| Blender add-on | Reuses existing snap code; no new deps; manual moves can break the graph | Rejected: the user wants a separate tool |
| Python CLI + contact-sheet renders | Cheapest; no interactive editing | Rejected: hand editing is required |
| **Electron + TypeScript + three.js desktop app, packaged to .exe** | Real 3D editor UX; FBX loaded by three.js `FBXLoader`; needs npm deps and a new snap implementation in TS | **Picked by the user** |

Next.js is not used. A static Vite renderer inside Electron covers the UI without a server. (Builder's call: the user listed TS / Node / Next / Electron as acceptable.)

## 5. Design

### 5.1 Stack
- Electron (main + preload)
- Vite + TypeScript renderer
- three.js: `FBXLoader`, `OrbitControls`, raycasting
- Packaging: `electron-builder`, portable Windows target
- Tests: `vitest` for the pure modules (catalog validation, generator, snap math, layout IO)
- No UI framework. Plain TS + DOM is enough for a few panels. (Builder's call: Preact is acceptable if the DOM code grows.)

### 5.2 Data files (all JSON, all in `Tools/StationForge/data/` unless the user picks another folder)

**`catalog.json`**: seeded from spec §7 (all 16 parts).

```json
{
  "version": 1,
  "unit": "metre",
  "socketTypes": {
    "SOCK_CORE_24": { "mates": ["SOCK_CORE_24"] },
    "SOCK_ARM_12":  { "mates": ["SOCK_ARM_12", "SOCK_CAP_12"] },
    "SOCK_CAP_12":  { "mates": ["SOCK_ARM_12"] }
  },
  "parts": {
    "PART_ARM_TRUSS": {
      "mesh": "PART_ARM_TRUSS.fbx",
      "size": [12, 12, 40],
      "category": "connector",
      "gen": { "weight": 3, "maxCount": 8, "leaf": false },
      "sockets": [
        { "name": "Root", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] }
      ],
      "anchors": [
        { "name": "DockPoint_…", "type": "PAD_S", "pos": [0, 6, 20], "normal": [0, 1, 0] }
      ]
    }
  }
}
```

- `mesh` is relative to the configured parts folder. A missing file shows a placeholder.
- `gen.leaf: true` marks end pieces (pads, radiator, spire, clamp). The generator only places them on open sockets.
- `category` (core / connector / dock / utility) drives generator budgets.
- The CORE_24 ↔ ARM_12 mismatches in the spec recipes are not allowed by default. A per-socket `"adapterOk": true` flag can allow them.

**`<name>.station.json`**: a layout.

```json
{
  "version": 1,
  "name": "Outpost A",
  "seed": 12345,
  "settings": { "maxParts": 14, "maxDepth": 4, "symmetry": "none" },
  "nodes": [
    { "id": "n0", "part": "PART_CORE_HUB_S" },
    { "id": "n1", "part": "PART_ARM_TRUSS", "parent": "n0", "parentSocket": "North", "socket": "Root", "roll": 0 }
  ]
}
```

- `roll` is in degrees around the mating axis, in 90° steps.
- World transforms are always recomputed from the graph and never stored.

### 5.3 Snap math (pure TS module, unit-tested)

A socket's local frame:
- forward = normal
- up = Unity +Y, projected onto the plane of the normal; if the normal is vertical, up = Unity +Z

The child's world matrix:
`parentSocketWorld · RotY(180°) · RotZ(roll) · inverse(childSocketLocal)`

This is the same rule as the verified Blender `assemble_station.py`. Tests:
- every catalog socket pair produces matching positions and opposite normals;
- recomputing a saved layout is stable.

**Unity → three.js:** three.js is right-handed with Y up. Map a Unity point (x, y, z) to three (x, y, −z) everywhere it crosses into rendering. The FBX import orientation is validated at load: the `Socket_*` empties found inside each FBX must match the catalog within 0.01 m, otherwise a visible warning is shown. This catches axis mistakes and stale meshes.

### 5.4 Generator (pure TS, seeded, unit-tested)
- PRNG: mulberry32 from the seed. Documented, so it can be ported to C#.
- Start from a root part, either chosen or picked by weight from `category: core`.
- Keep an open-socket queue.
- For each open socket, in a deterministic order:
  - leave it empty with probability `pEmpty`;
  - otherwise pick, by weight, a compatible part and socket that obey the budgets (maxParts, maxDepth, per-part maxCount);
  - reject a candidate if its bounding box overlaps already-placed parts (OBB test, small tolerance);
  - try the next candidate, up to K tries.
- Optional symmetry (mirror / 4-way) clones choices onto opposite sockets of the root.
- Re-roll a subtree = rerun from that node with `seed + nodeIndex` while the rest of the layout stays fixed.

### 5.5 UI

```
┌ toolbar: [Seed ____] [Generate] [Variants ×8] [Undo][Redo] [Open][Save][Save As] [Parts folder…] ┐
├ left: Catalog list (search; badge "no mesh"; drag source)  ┤ center: 3D viewport  ┤ right: Inspector ┤
│                                                            │ orbit / zoom          │ selected node: part, │
│                                                            │ sockets as small      │ socket, roll ±90,    │
│                                                            │ cones (open = green,  │ [Replace] [Delete]   │
│                                                            │ used = grey, bad      │ [Re-roll subtree]    │
│                                                            │ = red)                │ generator settings   │
└ status bar: part count, tri count, bounds (m), warnings (missing mesh, socket mismatch) ┘
```

- **Variants:** an 8-tile grid of thumbnails for seeds `seed … seed+7`. Clicking one loads it.
- **Click an open socket:** a popup lists compatible parts. Choosing one attaches it.
- **Click a part:** it becomes selected for the Inspector.
- **Reload meshes:** a watch or a button rereads the FBXs after a part is rebuilt in Blender.

### 5.6 Folder layout

```
Tools/StationForge/
  package.json, tsconfig.json, vite.config.ts, electron-builder.yml
  electron/main.ts, preload.ts         (file dialogs, read FBX bytes, read/write JSON)
  src/core/catalog.ts, snap.ts, generator.ts, layout.ts, rng.ts   (pure, tested)
  src/view/viewport.ts, panels.ts      (three.js + DOM)
  data/catalog.json                     (from spec §7)
  data/layouts/*.station.json           (OUTPOST_Z10, MINING_FOUNDRY as samples)
  test/*.test.ts
  README.md                             (how to run, build exe, add a part)
```

- `node_modules/` and `dist/` stay local.
- `Tools/` lives outside `Assets/`, so Unity never imports anything from it.

## 6. Decided by the user
- A separate standalone tool, not inside Unity or Blender.
- TypeScript / Node / Electron, packaged as an `.exe`.
- Reads meshes from a path. Mapping (catalog) plus generation. Hand editing in the tool.
- Data for parts that have no mesh yet is prepared now.

## 7. Left to the builder
- Exact UI styling. Thumbnail rendering method (offscreen renderer).
- OBB overlap tolerance and the default generator constants.
- Whether to watch the parts folder or offer a manual Reload button.

---

## Final decisions (as built)
- Adapter joints (CORE_24 <-> ARM_12): off by default, toolbar option, yellow warning when used.
- No up/down constraints (space). Layouts are trees only. No symmetry in v1.
- Collision: OBB SAT with boxes from the catalog (ring uses 3), 0.5 m shrink.
- Catalog is hand-edited JSON. Three.js coords are (-x, y, z) of Unity space.
- Sizes of sockets mate by `socketTypes.mates`; CAP_12 mates ARM_12 and CAP_12.
- Remaining meshes: see `Docs/Art/Handoff_Remaining_Station_Parts.md`.
