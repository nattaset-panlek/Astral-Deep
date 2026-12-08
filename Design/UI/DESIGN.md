# Astral Deep RENEW: UI design system

Sources of truth:
- `build/kit.py`: the HUD and shared primitives.
- `build/ui2.py`: windows and symbols.

When this file and the code differ, the code wins. Rules come from `BRIEF.md` ("Window rules v2").

## Pages (in build order: later pages use instances of the mains on 01 and 02)
- **01 Symbols:** every game symbol is a main component (`Symbol/<kind>`). Change a path or colour here and every window and the HUD follows.
- **02 Components:** Window, Context menu, Menu item, Menu separator, Button, Price button, Currency, Tab, Search, Item slot, Panel, Key, Mouse, plus a Usage frame.
- **03 HUD:** contextual only, and in the same style as the windows.
  - While flying, only the game symbols appear on objects, plus one tracked marker in the accent with its name and distance.
  - A selected object gets corner brackets and a small square panel beside it.
  - When in range, a key hint appears beside it: the `F` key icon, then "Salvage".
- **03 HUD, control indicators (screens 6–10):** these appear next to the ship only when you press a control, then fade. Nothing is pinned to the screen edges.
  - **W/S throttle:** a vertical bar beside the ship. The accent fill is the throttle (target speed) and the ink tick is the speed now, plus `9 m/s → 12`; the `→ 12` drops out once the speed reaches the target.
  - **A move order:** the distance shows at the cursor (`64 m`), then distance plus angle (`68 m +20°`), each with a key hint for the next click (left-mouse icon, then `Lock` / `Fly`). The ring and dashed lines are the existing 3D gizmo (`MoveOrderGizmo`), drawn only so the mock reads.
  - **Tab arrival mode:** a toast with a symbol (`orbit` / `through`) and the mode name.
  - **Timing:** shows on input, holds 2 s after the last change, fades over 0.4 s.
  - **Pinned:** keeps the readout (speed, bar, arrival mode) next to the ship. Pinning is an option in Settings, not a hotkey (user's choice, 2026-12-06). See `Windows/Settings` › Interface › Ship readout: `On input` / `Always`.
- **03 HUD, flight status (`HUD/Flight status, all states`, `HUD/11 Warping`):** 440 px wide (real target names are long), bottom centre, as in Unity. Action (muted) and target left, speed right, a 4 px bar, then key hints. The bar shows only while aligning, spooling up or charging cruise (`WarpController.SpoolUp`, `Ship.CruiseCharge`). With a target picked, keys 1-4 show the landing distances and the chosen one is `Pressed`.
- **04 Windows:** station services, inventory, overview with a context menu, item info, shop, and settings. Built entirely from instances.
  - **Settings:** a side index (Display, Audio, Controls, Interface). Only Interface has content so far: the Ship readout choice. A choice is a row of Tab instances on a field background, with the chosen one in the selection tint. Settings apply at once, so there is no Apply button.
  - **Game menu (`Windows/Game menu`):** Esc closes one thing at a time; with nothing left it opens this: Resume, Save game, Settings, Main menu, Quit. The game is paused. Save game writes over the pilot's own save; its note is the time of the last save, then `Saved`. Main menu and Quit save first, so they don't ask.
- **06 Start (`start.py`):** everything before play.
  - **Main menu:** wordmark (the ship chevron stands in for each A), then text entries, not a window. The ship from the latest save is behind it and hides while a window is open. `Continue` names where you wake up. With no save, Continue and Load game are absent. Quit closes at once, because saves are automatic.
  - **New game:** pilot name and one of three starter ships. **Load game:** one automatic save per pilot, plus Save game in the game menu, so there is no overwrite prompt. Deleting asks first; the modal stands out by tone, with no scrim.
  - **Settings:** Display, Audio, Controls, Interface, the same window in play. Click a binding, it says `Press a key`; a key already in use offers `Swap keys`.
  - **Loading:** the bar when progress is known (`Start/11`), the loading icon when it isn't (`Start/0`, autosave, a busy button, a window waiting for data). No ship picture on the loading screen (user, 2026-12-07).
  - **Loading icon:** the `Loading` component (Size 16, 48, 96; `loading_icon(size)`), chosen by the user 2026-12-07. It is `Symbol/signal`: outline and dot stay, an accent ping grows out of the dot (scale 0.3 to 2, ease out) and fades (opacity 1 to 0, linear) over 1.2 s, then rests 0.4 s. Never a ring spinner or a 3D render.
  - **Components (page 02):** `Menu entry` (Label, Note; State Default, Hover), `Text field` (Value; Default, Focused), `Dropdown` (Value), `Slider` (Value; set the width of Level, 0 to 234 px, and the handle follows), `Ship card` (Name, Role, Cruise, Warp, Picture slot; Default, Selected). Helpers of the same names in `ui2.py`.
- **05 Station:** the docked station page, with features that only work while docked. The ship floats in the bay at the centre (mock render of `FrigateMock.fbx`). A station bar on top holds the dock name, tabs (Fitting, Jobs, Market, Workshop), the balance and Undock. Panels (`Panel` component: Title plus a Content slot) are docked left and right and don't move. Fitting puts the equipment, cargo and mission slots under the ship; Jobs is the board plus job detail and Accept; Market sells with a quantity, the amount received, the balance after, and what the recipe will be short of; Workshop buys or assembles the scanner.

- **07 Galaxy map (`galaxy.py`, approved 2026-12-08, built in Unity as `Resources/UI/Hud/GalaxyMapHud` and `Windows/NavigatorWindow`):** over captures of the real map (`Renders/GalaxyMap_<n>.jpg`, reference only: the game draws it). Data and screen points are the game's own (`galaxy_sample.json`); visit times are placeholders.
  - **On the map:** the ship symbol over the pilot's system, a diamond over marked systems and the destination. Only the route's systems, the marked ones and, with no route, the neighbours have names.
  - **Click a system:** brackets, a small panel (what is there, `F` View system, Mark), and the Navigator lists the way to it at once. Nothing is stored until Set destination. With a route already set, the new way is a preview; Esc goes back to the set one.
  - **Navigator:** Route (one row per system in flying order, Prefer Shortest / Safer / Less secure), Marked, Visited. A click on a row moves the map to that system; right click opens the menu. `N` opens and closes it.

## Colour
- **Accent (the only primary): `#8B6CFF`.** It marks the selection tint (`#8B6CFF38`) and the primary button. It changes later, on the user's call.
- **Window tones:**

  | Token | Value |
  | --- | --- |
  | win | `#141417` |
  | title bar | `#1A1A1E` |
  | side index | `#111114` |
  | field | `#0C0C0E` |
  | table header | `#18181C` |
  | slot | `#1D1D22` |
  | button | `#26262C` |

- **Text colours:** ink `#E9E9EC`, mute `#9A9AA4`, dim `#5E5E68`.
- **Coral `#E07A6A`:** only for the reason something is blocked.

## Type
- **Windows and HUD:** Bai Jamjuree at 12 caption, 13 body, 15 name, 18 info title.

## Window rules
- **Square corners.**
- **No strokes, underlines or side bars.** Surfaces separate by tone only.
- **No pills, icon tiles, hero numbers, helper notes or emoji.** Inputs use the Key component (user's choice, 2026-12-07), never `[G] Verb` text.
- **Values with a unit carry no label:** `70 cr`, `230 m`.
- **Title bar:** 30 px, title on the left, − and × on the right. Drag by the title bar and resize from the edges. Minimise collapses the window to its title bar.
- **Building blocks:**
  - a side index tree with ▸/▾ and `(count)`;
  - tables with a tone header row and the selected row tinted;
  - 72 px item slots with the quantity bottom-right and the name below;
  - a context menu where gaps, not lines, separate the groups;
  - buttons that are flat rectangles, with the primary in the accent.

## No shadows
Windows, menus and HUD panels have no drop shadow. A floating surface sits apart from what's behind it by its tone alone.

## Currency
- **Format:** the credit mark, then the amount: `money(70)`, or the `Currency` component with its `Amount` property.
- **Long amounts:** `money()` and the Price button format through `ui2.amount_text()`: `1,234`, `12K` from 10,000, `1.5M` from a million.
- **Sample numbers:** every mockup value comes from `build/sample.py` (taken from GameplayDesign §2-6). Screens import it and never type a number themselves.
- **Never:** a `cr` suffix, or the word "Credits" next to a value.
- **Mark A (decided):** a squared C with ticks above and below. The rejected options B and C are still on the Symbols page for reference.

## Components (page 02)
Every screen is built from instances (`ui2.py` helpers return instances), so editing a main updates everything.
- **Window:** the template every window menu is built from.
  - Set the `Title` property.
  - Resize it freely.
  - Put its content in the `Content` slot.
  - `State=Minimized` collapses it to the title bar.
- **Context menu:** an `Items` slot that takes **Menu item** instances (`State=Default/Hover/Disabled`, `Label`) and **Menu separator** instances, where a separator is a 6 px gap.
- **Button:** `State=Primary/Secondary/Disabled`, with a `Label` property.
- **Price button:** `Label` and `Amount` properties. The disabled look is an override.
- **Currency:** an `Amount` property.
- **Tab:** `State=Active/Default`, with a `Label` property.
- **Search:** set its width.
- **Key** (`State=Default / Pressed / Disabled`): `Label`. 20 px high, white at 18%, width hugs (one letter is square). Pressed means held, or the active choice.
- **Mouse** (`Button=Left / Middle / Right`): the button to press is solid.
- **Key hint:** Key or Mouse, 8 px, then the verb (`hint()` in ui2.py). Use it for every input in the game.
- **Panel:** `Title`, plus a `Content` slot. Docked panels on the station page (no controls, they don't move).
- **Item slot:** `State=Default/Selected`, with `Qty`, `Name` and `Icon` properties. `Icon` is an instance swap that takes a symbol main.
- **Symbol instances:** the colour is a `Glyph` override. Resizing scales the path but not the stroke; `transform.scale` scales both.

## Symbols
- **Shape is the category:**
  - chevron = ship
  - circle = celestial
  - square = structure
  - diamond = object
- **Grids:** symbols are drawn on a 16 grid with a 1.25 stroke. Item icons use a 32 grid with a 1.5 stroke.
- **Colour:** neutral by default, accent when selected or tracked.
