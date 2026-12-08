# Astral Deep RENEW: UI surface brief

**Scope:** flight HUD (SystemView) and the game-system windows (start, station job board, salvage, shop and workshop, cargo and sell, log and reports). **Mode:** Operate. The player is doing a task: pick a target, fly, decide what to carry, trade.
**Product truth:** `Docs/GameplayDesign.md` §1-6. Every number and string on a mockup comes from there (sample data table §6). Nothing invented.
**Platform:** PC 16:9, 1920×1080 base, mouse and keyboard, Unity uGUI Screen Space.
**Reference (current, 2026-12-06):** CentralFlow CRM (Behance gallery 208923943): dark SaaS look with tone-separated charcoal surfaces, big radii, pill controls, icon tiles, and one orange→violet featured card. It replaced the first reference, EVE Online (gallery 200518871), at the user's request; the "instrument bezel" structure below survives, but its chamfer/hairline styling does not.
**Use scene:** one player at a desk, usually in a dim room, a long session with eyes on a black star field. Dark is forced by the scene, not chosen by category.

## Window rules v2 (2026-12-06, latest: these override the rules below for window menus)

The user judged the SaaS windows and the Console/Tactical/Holo restyles "not game enough". The new reference is the EVE Online window UI: an app-like, dense, orderly window system, but with an identity of its own.
The HUD stays as it is; the user said it passes.

1. **No side lines or underlines** on windows or any UI element, until the user asks for them. That rules out accent trims, border strokes, underline tabs and left selection bars. Separate surfaces by tone.
2. **No "AI elements".** (Key icons are allowed since 2026-12-07: style B Tone, see DESIGN.md.) That means no pills, no icons in rounded tiles, no hero numbers, no helper footnotes, no badge or chip clutter, and no drag-grip dots.
3. **No emoji.** Colour must not look AI-made either. Keep the current single violet accent until the user changes it.
4. **Icons only where they are needed**, such as tree nodes, item slots, overview symbols and window controls.
5. **A value with a unit gets no label.** `70 cr` is enough; never write "Reward: 70 cr".
6. **No duplicated meaning.** Never show [credit icon] 70 Credits; it is `70 cr`.
7. **Make a game symbol set**: ship classes, celestials, structures and objects, as one shape language.
8. **Square corners** (confirmed by the user, 2026-12-06): no chamfer and no rounding.
9. **Workflow:** show the designs first; the user will then ask for components.
10. **No drop shadow** on windows, menus or HUD panels.
11. **Currency is the credit mark plus the amount**, never a `cr` suffix. The mark is A (confirmed by the user, 2026-12-06).
12. **Window is a component template:** an instance takes a title, a size and its content.
13. **The Context menu is a component.**

## User rules (2026-12-06, override everything below)

1. **The flight HUD is never cluttered.** By default nothing is fixed to the screen: only space and small markers on objects. UI appears only in context: a target you selected, a structure in range, or docking. That UI sits next to the object, not at the screen edges.
2. **Less text.** Every line has to earn its place: no explainer paragraphs, no sublines under every title, no label on every value, no rows of stats. Show only the numbers that drive the decision on that screen.
3. **One primary colour** (violet `#8B6CFF`). Everything else is neutral. Coral is used only for the short reason a control is blocked.
4. **In-game menus are floating windows**: drag them by the title bar (grip), resize them from the bottom-right grip, and close them with ×. Several can be open; the focused one sits on top with a stronger shadow and stroke.
5. **No background in the frames**: every screen is a transparent 1920×1080 overlay; the game renders the scene behind it. There is no scrim and no starfield.
6. **No icon in the window header**: the title bar holds only the grip, the dock name, tabs, cargo and credits, and close.

## Direction contract

**THESIS:** The UI is the ship's instrument bezel, not windows floating on space. Data sits on hairline rules at the screen edges, and the centre stays empty for flying. Refuses: the category default of glowing neon frames boxing every panel, and big translucent cards everywhere.

**OWN-WORLD:** Near-black ground, charcoal surfaces separated by tone instead of borders, radii 24 (panels) / 16 (cards) / 10 (icon tiles), and pills for every control. The one primary action is a white pill with black text. The selected or featured item is the orange→violet card, which ties the job (orange) to the signal (violet). Flight panels are translucent over space; dock windows are opaque over a warm lamp glow with a violet floor strip. Noto Sans Thai everywhere, tabular numerals, labels above values. Colour carries meaning only: orange = contract/job/money, violet = signal, coral = missing or locked (lock icon + reason), green = done or ready, yellow solid tag = the one status that matters on a row. In-scene selection is white.

**STORY:** In flight the player always knows which job they are on, where it goes, what is selected, how far it is, what the ship carries, and which commands work right now (disabled ones say why). At the dock they compare wage, price and materials in the same place on every window and see the balance after confirming.

**FIRST VIEWPORT:** HUD 1920×1080: top-left tracked job; top-right credits and cargo pips; right edge overview list of system objects; bottom-centre selected-target strip with the command row (primary action solid ice); bottom-left ship state (speed, arrival mode, equipment slot). Centre ~60% left empty except in-scene target brackets. Windows: a centred 1280-wide panel over a dimmed scene, header with dock name and credits at fixed positions, two-column body (list | detail), footer with the transaction result and the one primary action at bottom right.

**FORM:** Instrument edge HUD + dock ledger windows. seed: none (unavailable): impeccable launcher not run (skill flagged by the skills.sh audit), so there was no concept roll.

**FINISH:** unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance

## Unresolved

- Icon set is authored inline (box, wave, lock, wreck, dock) and still needs final art.
- Components are done (pages 01 Symbols and 02 Components) and every screen uses instances. Tree rows and tables are still plain frames because their columns and indents vary.
- The ship in 05 Station is a mock render of the old model (FrigateMock), untextured. Replace it when the new model arrives.
