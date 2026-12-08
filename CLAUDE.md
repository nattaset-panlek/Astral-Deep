# Astral Deep RENEW

Unity 6000.4 (URP, Input System). Space game with two modes: GalaxyMap (overview map) and SystemView (main gameplay, flying inside a star system). The player is always inside one star system; galaxy data is a per-save database loaded on entering the game (`Docs/Architecture.md` §1.1).

Before changing code, read:
- `Docs/Architecture.md`: modes, module boundaries, roadmap, open questions
- `Docs/CodingStandards.md`: naming, `#region` order, asmdef rules, input rules
- `tasks.md`: mandatory pull-based Core Data architecture (`PlayerRuntimeData` & `RuntimeWorldData`), 3-tier simulation rules, modular build order (`SYS-M` -> `SYS-0` -> pluggable `SYS-A..F`), and task checklist protocol

Key rules: one asmdef per module under `Assets/Scripts/<Module>/`; UI prefabs in `Assets/Resources/UI/`, JSON and loadable content in `Assets/Addressable/`, scenes and art in `Assets/AstralDeep/`; GalaxyMap and SystemView never reference each other; never mutate another gameplay script's state directly (pull snapshots & push commands through `AstralDeep.Data` + `AstralDeep.Core`); Input System only; no tags/`GameObject.Find`; deterministic `System.Random` for anything generated from galaxy data.

**UI rule (critical, `Docs/CodingStandards.md` §12):** UI layout lives in editable prefabs under a Canvas. Runtime code never creates or lays out UI elements (`new GameObject`, `AddComponent<Image/Button/...>`, code-side UI factories); it only fills data, wires events, and `Instantiate`s item prefabs. A scene's own screen (main menu, HUD) is placed on a Canvas in that scene's Hierarchy; shared windows/modals are not placed and open from prefabs through `UIRoot.Open<T>()`.

Mandatory task tracking (`tasks.md`):
- **Before starting any task:** mark its checklist item `[/]` with `StartedAt: YYYY-MM-DD HH:mm (UTC+7)` and your Agent/Model name.
- **When implementation is done:** mark `[?]` with `CompletedAt: YYYY-MM-DD HH:mm (UTC+7)` and list what was added/changed and which files were touched.
- **After passing verification** (`unity command script recompile`, `unity command test run`, and Play in `Scenes/Boot.unity` with zero Console errors): mark `[x]` with `VerifiedAt: YYYY-MM-DD HH:mm (UTC+7)` (or `[!]` with failure details).
- **Always append an entry** to the `Agent Timestamp Audit Log` table at the bottom of `tasks.md`.

The Unity Editor is usually open with the Pipeline package; drive it with the `unity` CLI (`unity command script recompile`, `unity command console get`, `unity command test run`). Scenes are hand-tuned: patch them, never rebuild (`Docs/CodingStandards.md` §11).
