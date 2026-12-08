# Handoff: Remaining Station Parts (3D models)

Status (updated 2026-12-09): all 16 FBX are in `Assets/Addressable/Stations/`. `PART_ORB_NADIR_PYLON` is accepted; `PART_FLEET_DRIVE_BLOCK` still waits for the user to review its render. Still open from "After both parts are built": the `MERIDIAN_FLEET_CARRIER` recipe. The text below is the original brief.

| Part | Spec | Status |
|---|---|---|
| `PART_ORB_NADIR_PYLON` | `Docs/Art/Station_Modular_Parts_Kit.md` section 5 | built, accepted |
| `PART_FLEET_DRIVE_BLOCK` | same, section 5 | built, awaiting review |

StationForge already lists both (catalog `mesh` = `PART_<NAME>.fbx`). Until the FBX exists they show as placeholder boxes with a "no mesh" badge. They appear automatically once the file is in `Assets/Addressable/Stations/`. No tool change is needed. Press F5 or "Reload meshes". The game is different: add the new FBX to the Addressables group `Stations` (address `Stations/PART_<NAME>.fbx`), or stations that use it fail to load. Also remap its `Station_Hull` / `Station_Trim` materials in the import settings to `Assets/Addressable/Stations/Materials/`.

## Rules (from the user)
- Deliver **mesh and shape only**. No textures. The user textures the parts. Keep the 2 material slots (`Station_Hull`, `Station_Trim`) and the placeholder auto UV.
- Low poly. Nobody zooms in. Under 1000 tris (3000 for big parts). Flat shading.
- Build one part at a time, then ask the user to review. Do not chain.

## How to build
1. Load the skill `blender-station-part` (`.claude/skills/blender-station-part/SKILL.md`). It has the paths, the Blender CLI call and the rules.
2. Copy an existing script from `Tools/Blender/parts/` as a template (for example `PART_UTIL_FUEL_SILO.py` for a vertical shaft, `PART_DOCK_HANGAR_L.py` for a big block). Use `kit.build_part(...)` and `kit.flange(across=24)`.
3. Run Blender headless. The exe is at `F:\SteamLibrary\steamapps\common\Blender\blender.exe`. The skill has the exact command and the build-all loop.
4. Verify in Unity: `unity command script eval --file Tools\Blender\check_part_in_unity.cs`. Check size, tris, socket position and forward.
5. Update the status list in the skill, add a row to the `tasks.md` Agent Timestamp Audit Log (UTC+7), and flip `[?]` / `[x]` as the CLAUDE.md protocol says.

## Part 1: PART_ORB_NADIR_PYLON
- Size `28 x 80 x 28 m` (W x H x D). Pivot (0,0,0) is the **top** mount collar. The body extends down to `Y = -80`.
- Socket: `Socket_TopMount`, `SOCK_CORE_24`, pos `(0,0,0)`, normal `(0,+1,0)`. It plugs under `CORE_HUB_S.Bottom` or `DOCK_HANGAR_L.Bottom`.
- Shape: a wide flat octagonal top mounting flange (`kit.flange(across=24)`), a tapered shaft with structural ring baffles, and a flared octagonal intake nozzle cone at the tip. Bronze trim on the intake goes to the `Station_Trim` slot.
- Catalog: size `[28,80,28]`. Check that `center` in `Tools/StationForge/data/catalog.json` matches (about `[0,-40,0]`).
- The prompt text in the spec is the visual reference. There is no image, so ask the user to check the first render.

## Part 2: PART_FLEET_DRIVE_BLOCK
- Size `80 x 50 x 60 m`. Pivot (0,0,0) is the **front bulkhead**. The body extends back to `Z = -60`.
- Socket: `Socket_FrontMount`, `SOCK_CORE_24`, pos `(0,0,0)`, normal `(0,0,+1)`. It plugs onto `DOCK_HANGAR_L.Rear`. This turns the stack into a Fleet Carrier (Recipe 5).
- Shape: an octagonal front bulkhead collar, a solid thick warp-coil ring framing the hull, and six oversized cylindrical **dead** thruster bells facing back. No flames and no emissive parts. Slate-violet accents go to the Trim slot.
- Budget: this is a big part, so up to 3000 tris. Six bells as low-sided cylinders (8 to 10 sides) keep it small.
- Catalog: size `[80,50,60]`. Check `center` (about `[0,0,-30]`).

## After both parts are built
- Run `npm test` in `Tools/StationForge` (27 tests, the catalog check validates mesh names).
- Open StationForge, generate a Fleet Carrier layout (hangar rear -> drive block) and check the joint and the size match. The `FLEET_DRIVE_BLOCK` entry in the generator `attach` list may need `rootWeight`/`weight` tuning once the part is real.
- Render a preview with `Tools/Blender/assemble_station.py`. Add a `MERIDIAN_FLEET_CARRIER` recipe from spec Recipe 5.

## Known notes
- Coordinates: kit helper `u(x,y,z) = Vector((-x,-z,y))` maps Unity space to Blender space. The FBX export uses `axis_forward='-Z'`, `axis_up='Y'`. Socket empties: local +Z is the normal.
- Never edit Thai files (this spec, the skill) with PowerShell 5.1 `Get-Content`/`Set-Content`. It corrupts UTF-8. Use the Edit tool.
- Known sample issue: in `Tools/StationForge/data/layouts/OUTPOST_Z10.station.json` (spec recipe), `PAD_M` n6 overlaps the right radiator n11. That is a spec-recipe problem, not a tool bug.
