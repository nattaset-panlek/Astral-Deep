---
name: astral-deep-deck
description: Astral Deep RENEW slide decks (game concept deck, Vertical Slice deck, pitch slides) built with DeckCraft CLI from real game renders. Use for any "slide", "deck", "สไลด์", "concept deck", "pitch", "presentation" work in this project, adding a slide, re-rendering deck images (Blender), or exporting deck PDFs. Load motion-explainer too for the no-AI-glyph rules.
---

# Astral Deep: decks

Everything lives in `Docs/Showcase/deck/`. Code is the source of truth; never hand-edit the `.deckcraft`.

| File | What |
|---|---|
| `deck_kit.py` | shared helpers + palette: `text` `pic` `icon` `box` `label` `title` `slide` `footer` `begin` `save`, concept layouts `letterbox` `band` `grid` |
| `build_deck.py` | Vertical Slice deck (Thai, tech terms English) -> `deck_cmds.txt` |
| `build_concept.py` | Game concept deck (English) -> `concept_cmds.txt` |
| `render_shots.py` | Blender renders of the game FBX -> `renders/` |
| `build.ps1` | runs both builders, saves `.deckcraft` + `.pdf`, previews in `preview/<deck>/slideN.png` |
| `shots/` | frames pulled from `Recordings/*.mp4` with ffmpeg (never from `_rejected/`) |
| `icons/` | game symbols exported from FigCraft |

## Build and check

```powershell
powershell -File Docs\Showcase\deck\build.ps1
node C:\Users\User\.claude\skills\motion-explainer\design\tools\slop-lint.mjs Docs\Showcase\deck\concept_cmds.txt
```

Then contact-sheet every preview PNG with PIL and look at it before sending. Check that no text runs into other text or into the subject of a picture. Send the PDF with SendUserFile.

## Assets: real only (user rule)

- **Never** use `Model/*/ImageRef/*`, `MainMenu/Textures/Ship_*.png`, `infographic/shots/Ship_*_crop.png` or the A2 ship-select frames: they are AI images.
- Pictures come from two places only:
  - Blender renders of the game's own FBX with in-game textures.
  - Frames from the Unity Recorder clips.
- Do not drive the Unity Editor for deck work.
- Render: `blender -b --factory-startup --python Docs/Showcase/deck/render_shots.py -- <shot...>`
  - Blender is `F:\SteamLibrary\steamapps\common\Blender\blender.exe`.
  - The "HIP init failed" warning is harmless.
- Shots:
  - Ships: `ship_lantern` `ship_mule` `ship_sparrow`. The subject sits right, so text can go left.
  - Stations and planets: `station_hero`, `station_cover`, `planet_gas`.
  - `ship_lineup`: 2.39:1. Ships placed side by side; the camera distance is fitted to the width of the row.
  - `parts`: each `PART_*.fbx` on transparent film, 800x800. `build_concept.part_tiles()` puts each one on a grey radial gradient.
- Skybox: `NBL_00.png`. Never `Sky_0.png`, which is an earth sky. If the background renders black, change `sky_rot`.
- Materials rebuild `ShipSurface`/`StationSurface` in nodes. Read-only on `Assets/`; never write `.mat` files.
- Icons: export from `Design/UI/AstralDeepUI.figcraft`, page 01 Symbols, at 16x. Recolour with PIL into `<kind>_ink|dim|accent.png`:
  `figcraft-cli export --page "01 Symbols" --node "Symbol/<kind>" --scale 16 -o icons/raw/<kind>.png Design/UI/AstralDeepUI.figcraft`
  Icons sit bare next to a label, never inside a rounded box.

## Look

- Palette is motion-explainer `mono`: ground `#1A1A1A` (concept deck uses `#000000`), ink `#F7F7F7`, dim `#8C8C8C`, line `#3A3A3A`. Accent `#8B6CFF` at most once per slide.
- Font: Bai Jamjuree, loaded with `font.add` from `Assets/AstralDeep/UI/Fonts/`. It lasts for the session only, so the user needs the font installed to edit the deck.
- **Concept deck grammar.** It comes from the user's references: Behance concept-art presentations, Lost Village, Machine Empire, TextSpaced Vol. 2, Exodus, Another Prototype and Mobile game concept map. Use them for layout only; never download or copy from them.
  - The picture is the slide: full-bleed, a `letterbox` 2.39:1 strip on black, a gapless `grid`, or a picture on top with text below.
  - Text sits on its own black band: a title plus at most 2 lines. It never sits on a picture, except on the cover.
  - Use breakdown sheets: the parts grid, the ship lineup.
  - Sparse text-only slides carry the design content: pillars, loop, money curve.
  - No `shade_left` gradients over pictures in this deck.
- Vertical Slice deck: full-bleed render with `shade_left`, `label` + `title` + `footer`.

## Copy

- No AI glyphs. `deck_kit.check` asserts this. Also never write the words "purple" or "violet": slop-lint fails on them.
- Facts and where they come from:
  - Galaxy counts, from `Galaxies.json`: 1,000 systems, **2,367 stations** (not the 2,358 in old docs), 3,903 planets, 5,638 moons.
  - Ships, from `Item.json`: Lantern (Utility Courier), Mule-IV (Salvage Skiff), Sparrow-7 (Survey Dart).
  - Design facts: `Docs/Game_Direction_Pitch.md`.
- Never imply trade, combat or docking already work. Keep three things apart:
  - Playable: flight, warp, jump, galaxy map, stations.
  - In design: economy, Overcap, Charters, secrets.
  - Design target: the money ladder.
  The concept deck carries one "in design" line on the cover and on the closing slide.

## Gotchas

- **Windows PowerShell 5.1 mangles quoted JSON passed to a native exe.** Put `file.export` into a command file; `build.ps1` does this. Never pass it with `--cmd`.
- **Picture crops.** `pic()` reads the real image ratio, so square tiles and 2.39 strips crop correctly. Give `fx`/`fy` to keep the subject in frame.
- **DeckCraft units.** A slide is 960x540 pt. `file.export {all, scale: 2}` writes `slideN.png`.

## Unity stills (preferred over Blender composites; user called the Blender composites very bad)

- Code: `Assets/Scripts/Showcase/ShowcaseStills.cs` (partial `ShowcaseDirector`). Menu `Astral Deep/Showcase/Shoot Deck Stills`,
  or `unity command script eval --code 'AstralDeep.Showcase.ShowcaseDirector.Run("S_station_hero,S_ship_rings");'`
  (Editor idle and Boot.unity open first; the run enters Play itself). 3840x2160 PNG to `Docs/Showcase/deck/unity/`.
- Each still is a `Frame` spec: view axis, pitch, lens mm (36x24 back), `Fill` (subject bounding sphere share of frame height),
  `At` (viewport point for the subject centre), `Rim` (9000 K light at 160 deg, local layer only).
- Framing is measured, not trusted: after `JumpTo` it reads the subject's screen height and corrects distance (3 passes), then
  a lens shift on BOTH the local and scaled-space camera places it (shifting one camera unregisters planets from ships).
- Subject bounds: MeshRenderers on the local camera's culling mask only. Scaled-space planets sit near the local origin and
  wreck station bounds otherwise.
- Look: runtime global Volume (ACES, bloom, contrast 14, sat -6, vignette 0.3, thin grain) and a showcase-only starfield
  skybox `Docs/Showcase/deck/unity_sky/starfield.png` from `make_starfield.py`. All runtime: never saved to a scene or asset.
- Taste learned: ship 3/4 nose toward the lens in front of the ringed planet reads best; crescent planets need >= 5R distance or
  the ring is cut; a station needs its parent planet behind it (swing toward the planet, not away).

## Wireframe sheets (for low-poly models, instead of hiding them)

`render_shots.py` keys `wire_station`, `wire_lantern|mule|sparrow`: Freestyle lines (crease 179.9) on dark clay, persp plus
side/front/top ortho, exploded station view. Output `renders/wire_*.png`.

## Concept deck = visual album (user, 2026-12-10)

`build_concept.py` builds pictures only: no text, no cover, no data (old text pitch kept in `build_concept_pitch.py`).
Page types: `full` (one still), `hero_row` (hero on top, three 16:9 detail crops below, 6 pt gutters), `turnaround`
(wire 3/4 view square + side/front/top strips on the wire ground #161617), exploded station wire, `strips` (three wide
bands). Inputs: `unity/final/*.png` (stills downscaled to 2400), `make_crops.py` (detail crops, nebula and rift crops from
`unity/keep/`), `make_wire_tiles.py` (trims wire renders, top view turned to match the side view).
- Nebula: JumpTo near it is clamped inside the cloud; shoot it as the player sees it (Focus, then mouse-turn) and crop the 4K.
- Rift: a spawned prefab next to the ship did not work (bounds, drift, culling); shoot a timed series through a real jump
  (`S_rift`, J1 route + J) and pick the frames with the hole open (t00 open with the ship, t02 closing).
