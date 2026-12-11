"""Six wireframe stations (render_shots.py wire_designs) in one 3 x 2 sheet on the renders' own ground.
Run: python Docs/Showcase/deck/compose_wire_grid.py  ->  renders/wire_stations_grid.png
"""
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "renders", "wire_designs")
ORDER = ["tourism_lantern", "habitat_haven", "fleet_meridian", "mining_foundry", "outpost_z10", "gen_habitat_l"]
W, H, COLS, ROWS = 2400, 1350, 3, 2

import sys

SUFFIX = "_noshadow" if "--noshadow" in sys.argv else ""
tiles = [Image.open(os.path.join(SRC, n + SUFFIX + ".png")).convert("RGB") for n in ORDER]
sheet = Image.new("RGB", (W, H), tiles[0].getpixel((2, 2)))  # the render's own background
cw, ch = W // COLS, H // ROWS
for i, t in enumerate(tiles):
    s = min(cw / t.width, ch / t.height)
    t = t.resize((round(t.width * s), round(t.height * s)), Image.LANCZOS)
    sheet.paste(t, ((i % COLS) * cw + (cw - t.width) // 2, (i // COLS) * ch + (ch - t.height) // 2))
sheet.save(os.path.join(HERE, "renders", f"wire_stations_grid{SUFFIX}.png"))
print("wire_stations_grid.png", sheet.size)
