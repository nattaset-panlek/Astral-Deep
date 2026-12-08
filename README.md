# Astral Deep

Space flight and exploration game built with Unity 6 (`6000.4.8f1`, URP, Input System, Addressables).

## Overview & Game Modes

The player is always inside one star system, backed by a per-save galaxy database loaded on entering the game:

- **`SystemView`** — Primary gameplay mode inside a star system, supporting **Flight** (flying the player ship) and remote **Preview** (inspecting other star systems).
- **`GalaxyMap`** — Overview map for browsing star systems and selecting destinations.

```text
[SystemView: Flight] <-- M --> [GalaxyMap] <-- F / Esc --> [SystemView: Preview]
```

## Tech Stack

- **Engine:** Unity `6000.4.8f1`
- **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.4.0`)
- **Key Packages:**
  - Input System (`1.19.0`)
  - Addressables (`5.0.0`)
  - Newtonsoft JSON (`3.2.2`)
  - uGUI (`2.0.0`) / TextMeshPro
  - Unity Test Framework (`1.6.0`)
- **External Tools:**
  - `Tools/StationForge` — Standalone Electron + TypeScript + Three.js modular station assembler & pool exporter
  - `Tools/Blender` — Python scripts for generating modular station parts and ship meshes

## Project Structure

```text
Astral Deep RENEW/
├── Assets/
│   ├── Scripts/          # Module assemblies (Core, Data, UI, MainMenu, GalaxyMap, Ships, SystemView, Sandbox, Editor, Tests)
│   ├── AstralDeep/       # Scenes (Boot.unity, MainMenu.unity, Game.unity), prefabs, shaders, and art assets
│   ├── Addressable/      # Loadable JSON data (Galaxies.json, GalaxyLanes.json, Item.json, Ship.json, StationPool.json), models, skins, and stations
│   └── Resources/UI/     # Shared UI window and modal prefabs
├── Docs/                 # Architecture, coding standards, design documents, and implementation specs
├── Design/               # UI and visual design assets
└── Tools/
    ├── StationForge/     # Standalone modular station assembler & pool exporter
    └── Blender/          # Procedural Blender asset scripts
```

## Architecture Highlights

- **Strict Assembly Boundaries:** Each module under `Assets/Scripts/<Module>/` has its own `.asmdef`. `GalaxyMap` and `SystemView` never reference each other directly; they communicate through `AstralDeep.Core` (`GameModeManager`) and `AstralDeep.Data`.
- **Pull-Based Data & Determinism:** Core runtime state lives in `AstralDeep.Data` + `AstralDeep.Core`, and procedural star system generation uses deterministic `System.Random` seeded from galaxy data.
- **Prefab-First UI:** UI layouts are authored in scene Canvases and editable prefabs rather than constructed via code; shared windows and modals are opened through `UIRoot.Open<T>()`.

## Getting Started

1. Clone the repository:
   ```bash
   git clone https://github.com/nattaset-panlek/Astral-Deep.git
   ```
2. Open the project folder in **Unity `6000.4.8f1`**.
3. Open `Assets/AstralDeep/Scenes/Boot.unity` and press **Play**.
4. Run EditMode tests via **Window > General > Test Runner** (`AstralDeep.Tests.EditMode`).
5. *(Optional)* Run StationForge from `Tools/StationForge`:
   ```bash
   npm install
   npm run build && npm start
   ```
   See [Tools/StationForge/README.md](Tools/StationForge/README.md) for full tool usage.

## Documentation

- [Architecture](Docs/Architecture.md)
- [Coding Standards](Docs/CodingStandards.md)
- [Game Design Document](Docs/GameDesignDocument.md)
- [Gameplay Design](Docs/GameplayDesign.md)
- [StationForge Tool Guide](Tools/StationForge/README.md)
