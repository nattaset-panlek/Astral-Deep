"""Ortho wireframe tiles for the album turnaround pages: trim each render to its lines, lay the top view on its side,
pad to 2:1 on the render's own ground. Writes renders/wire_tiles/<ship>_<view>.png.
Run: python Docs/Showcase/deck/make_wire_tiles.py   (after render_shots.py wire_lantern wire_mule wire_sparrow)
"""
import os

from PIL import Image, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
RENDERS = os.path.join(HERE, "renders")
OUT = os.path.join(RENDERS, "wire_tiles")
GROUND = (22, 22, 23)

import sys

SUFFIX = "_noshadow" if "--noshadow" in sys.argv else ""  # tiles from the shadowless renders
os.makedirs(OUT, exist_ok=True)
for ship in ("lantern", "mule", "sparrow"):
    for view in ("persp", "side", "front", "top"):
        im = Image.open(os.path.join(RENDERS, f"wire_{ship}_{view}{SUFFIX}.png")).convert("RGB")
        if view == "top":
            im = im.rotate(-90, expand=True)  # nose the same way as the side view
        box = ImageChops.difference(im, Image.new("RGB", im.size, GROUND)).point(lambda v: 255 if v > 12 else 0).getbbox()
        assert box, f"{ship} {view}: empty render"
        im = im.crop(box)
        w, h = im.size
        aspect = 1 if view == "persp" else 2  # the 3/4 view fills a square page panel, the orthos a 2:1 strip
        tw, th = max(w, aspect * h), max(h, w // aspect)
        tw, th = int(tw * 1.18), int(th * 1.18)  # margin
        tile = Image.new("RGB", (tw, th), GROUND)
        tile.paste(im, ((tw - w) // 2, (th - h) // 2))
        tile.save(os.path.join(OUT, f"{ship}_{view}{SUFFIX}.png"))
print("tiles ->", OUT)
