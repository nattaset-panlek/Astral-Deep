"""Build the Astral Deep concept deck as a visual album: the game's look, pictures only.

No text, no cover, no data (the user's call: a portfolio of the game's visuals, like the Behance refs Machine Empire,
Liberty City, Star Atlas Pearce R1, eVTOL concept). Game facts live in the Vertical Slice deck (build_deck.py); the old
text pitch is build_concept_pitch.py.
Pictures: Unity stills (ShowcaseStills.cs -> unity/final/), detail crops (make_crops.py), retouched by retouch.py, wireframe renders of the
low-poly models (render_shots.py wire_*, make_wire_tiles.py).
Writes concept_cmds.txt for deckcraft-cli (build.ps1 turns it into .deckcraft + .pdf).
Run: python Docs/Showcase/deck/build_concept.py
"""
from deck_kit import *  # noqa: F403

FINAL = os.path.join(HERE, "unity", "final")
RETOUCHED = os.path.join(HERE, "unity", "retouched")  # retouch.py output (PhotoCraft grade, fog, dust, DOF, grain)
# make_sheets.py builds the pages again from retouch2 output, with no credit (it goes once per 2x2 sheet)
RETOUCHED = os.environ.get("ALBUM_SRC", RETOUCHED)
NO_CREDIT = os.environ.get("ALBUM_NO_CREDIT") == "1"
TILES = os.path.join(RENDERS, "wire_tiles")
WIRE_BG = "#161617"  # the wireframe renders' own ground, so their edges disappear
GAP = 6  # gutter between pictures on one page


_new_slide = slide  # deck_kit's
_save = save


def credit():
    """Studio credit, layout C (user's pick, 2026-12-11): tiny, wide-tracked, bottom centre, over the picture."""
    if NO_CREDIT:
        return
    text([0, 508, 960, 12], "XEAR INTERACTIVE", size=7, color="#BEBEC4", spacing=4.5, align="center", anim=False)


def slide(bg=BLACK):
    """Every page ends with the credit: it goes on the previous page as the next one starts (and before save)."""
    credit()
    _new_slide(bg)


def save(path):
    credit()
    _save(path)


def still(name):
    path = os.path.join(RETOUCHED, name + ".png")
    return path if os.path.exists(path) else os.path.join(FINAL, name + ".png")


def full(name, fx=0.5, fy=0.5, first=False):
    """One picture, the whole page."""
    if not first:
        slide(BLACK)
    pic(name, [0, 0, 960, 540], fx, fy)


def hero_row(top, row):
    """Hero picture on top, a row of detail crops under it (the product-sheet layout of the refs)."""
    slide(BLACK)
    hh = 360
    pic(top[0], [0, 0, 960, hh], fx=top[1], fy=top[2])
    w = (960 - GAP * (len(row) - 1)) / len(row)
    for i, n in enumerate(row):
        pic(n, [i * (w + GAP), hh + GAP, w, 540 - hh - GAP])


def strips(rows):
    """Wide cinematic strips stacked on black."""
    slide(BLACK)
    h = (540 - GAP * (len(rows) - 1)) / len(rows)
    for i, (n, fy) in enumerate(rows):
        pic(n, [0, i * (h + GAP), 960, h], fy=fy)


def grid(names, cols, rows):
    """Equal tiles edge to edge on black: the generated stations side by side."""
    slide(BLACK)
    w = (960 - GAP * (cols - 1)) / cols
    h = (540 - GAP * (rows - 1)) / rows
    for i, n in enumerate(names):
        pic(n, [(i % cols) * (w + GAP), (i // cols) * (h + GAP), w, h])


def turnaround(ship):
    """A ship's wireframe sheet: the 3/4 view large, side, front and top stacked beside it."""
    slide(WIRE_BG)
    pic(os.path.join(TILES, f"{ship}_persp.png"), [0, 0, 540, 540])
    for i, view in enumerate(("side", "front", "top")):
        pic(os.path.join(TILES, f"{ship}_{view}.png"), [560, 30 + i * 166, 360, 150])


begin()
c("design.background", {"color": BLACK})

full(still("station_hero"), first=True)
full(still("ship_rings"))
hero_row((still("ship_rings_b"), 0.5, 0.45), [still("crop_ship_engines"), still("crop_ship_hull"), still("crop_ring_limb")])
full(still("thrust_mule_b"))
grid([still("thrust_lantern"), still("thrust_mule"), still("thrust_sparrow"), still("thrust_sparrow_b")], 2, 2)
full(still("warp_c"))
strips([(still("warp_a"), 0.5), (still("warp_b"), 0.5), (still("warp_d"), 0.5)])
full(still("planet_crescent"))
full(still("pl_earth_limb"))
grid([still(f"pl_{k}_wide") for k in ("earth", "rocky", "desert", "ice", "lava", "gas")], 3, 2)
full(still("pl_gas_limb"))
strips([(still("pl_desert_limb"), 0.5), (still("pl_ice_limb"), 0.5), (still("pl_moon_wide"), 0.5)])
full(still("neb_s1_0"))
grid([still("neb_s0_1"), still("neb_s2_0"), still("neb_s3_1"), still("neb_s3_2")], 2, 2)
full(still("rift"))
hero_row((still("station_key"), 0.5, 0.5), [still("crop_station_dock"), still("crop_station_ring"), still("neb_s0_0")])
for ship in ("sparrow", "lantern", "mule"):
    turnaround(ship)
slide(WIRE_BG)
pic(os.path.join(RENDERS, "wire_station_exploded.png"), [0, 0, 960, 540])
slide(WIRE_BG)
pic(os.path.join(RENDERS, "wire_stations_grid.png"), [0, 0, 960, 540])
full(still("design_habitat_haven"))
full(still("design_tourism_lantern"))
grid([still("design_fleet_meridian"), still("design_mining_foundry"), still("design_outpost_z10"),
      still("gen_habitat_L")], 2, 2)
grid([still(f"gen_{t}_{z}") for z in "SML" for t in ("mixed", "mining", "habitat", "tourism")], 4, 3)
full(still("lit_lantern_flare"))
grid([still("lit_haven_flare"), still("lit_meridian_flare"), still("lit_foundry_flare"), still("lit_outpost_flare")], 2, 2)
full(still("lit_gen_flare"))
strips([(still("neb_s1_2"), 0.5), (still("ship_rings"), 0.5), (still("planet_crescent"), 0.55)])
full(still("rift_b"))

save("concept_cmds.txt")
