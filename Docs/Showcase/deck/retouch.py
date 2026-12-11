"""Retouch the album stills in PhotoCraft (headless photocraft-cli): grade, fog, dust and stars, bloom, depth of field,
then grain (Add Noise 6.5, the user's number) last. Source unity/final/<name>.png -> unity/retouched/<name>.png.

Per image: the focus point (where the subject is, 0..1 of the frame) and how much fog. Deterministic seeds.
Run: python Docs/Showcase/deck/retouch.py [name ...]   (no names: every still in LOOKS)
"""
import json
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
CLI = r"D:\Program Files\PhotoCraft\photocraft-cli.exe"
SRC = os.path.join(HERE, "unity", "final")
OUT = os.path.join(HERE, "unity", "retouched")
GRAIN = 7.5

# name: (focus x, focus y, focus radius x, radius y, fog opacity, fog tint)
LOOKS = {
    "station_hero": (0.64, 0.46, 0.16, 0.3, 0.22, "#3a2a1c"),
    "station_key": (0.47, 0.5, 0.24, 0.32, 0.16, "#1c2638"),
    "ship_rings": (0.34, 0.44, 0.22, 0.14, 0.14, "#1c2a38"),
    "ship_rings_b": (0.36, 0.48, 0.18, 0.12, 0.14, "#1c2a38"),
    "planet_crescent": (0.6, 0.5, 0.4, 0.45, 0.12, "#18202c"),
    "nebula": (0.5, 0.5, 0.35, 0.4, 0.2, "#1a2c44"),
    "nebula_b": (0.5, 0.5, 0.3, 0.35, 0.2, "#1a2c44"),
    "rift": (0.5, 0.45, 0.32, 0.36, 0.16, "#24183c"),
    "rift_b": (0.45, 0.45, 0.32, 0.36, 0.16, "#24183c"),
    "crop_ship_engines": (0.5, 0.5, 0.3, 0.3, 0.1, "#1c2a38"),
    "crop_ship_hull": (0.5, 0.5, 0.3, 0.3, 0.1, "#1c2a38"),
    "crop_ring_limb": (0.5, 0.5, 0.35, 0.35, 0.1, "#1c2a38"),
    "crop_station_dock": (0.4, 0.45, 0.3, 0.3, 0.12, "#3a2a1c"),
    "crop_station_ring": (0.6, 0.5, 0.3, 0.3, 0.1, "#1c2638"),
}
DEFAULT_LOOK = (0.5, 0.5, 0.34, 0.36, 0.12, "#1c2638")  # new stills: focus mid-frame, light cool haze
# Blender renders of assembled stations (render_shots.py station_designs), read from renders/
RENDERS = os.path.join(HERE, "renders")
for _n in ("fleet_meridian", "habitat_haven", "mining_foundry", "outpost_z10", "tourism_lantern"):
    LOOKS["design_" + _n] = (0.5, 0.5, 0.3, 0.36, 0.14, "#1c2638")
for _t in ("mixed", "mining", "habitat", "tourism"):
    for _s in "SML":
        LOOKS[f"gen_{_t}_{_s}"] = (0.5, 0.5, 0.34, 0.34, 0.12, "#1c2638")


# planets of dim stars come out near black: their white point pulled down first (levels inWhite)
LIFT = {"pl_rocky_wide": 120, "pl_rocky_limb": 120, "pl_lava_wide": 130, "pl_lava_limb": 130, "pl_moon_wide": 110,
        "pl_earth_limb": 190, "pl_earth_wide": 190}


def steps(fx, fy, rx, ry, fog, tint, seed, lift=255):
    """The edit as (command, params) pairs, in order."""
    return [("image.adjustments.levels", {"inWhite": lift})] * (lift < 255) + [
        # grade: lifted, soft blacks, a gentle S, teal shadows against warm highlights
        ("image.adjustments.curves", {"points": [[0, 2], [48, 36], [128, 134], [205, 224], [255, 253]]}),
        ("image.adjustments.colorBalance", {"shadows": [-8, 0, 12], "midtones": [0, 0, 3], "highlights": [7, 0, -9]}),
        ("image.adjustments.vibrance", {"vibrance": 22, "saturation": -2}),
        # fog: soft rendered clouds in screen over the frame
        ("layer.new.layer", {"name": "Fog", "mode": "Screen", "opacity": min(1.0, fog * 1.3)}),
        ("filter.render.clouds", {"seed": seed, "foreground": tint, "background": "#000000"}),
        ("filter.blur.gaussianBlur", {"radius": 60}),
        # dust and faint stars: sparse bright specks, slightly soft
        ("layer.new.layer", {"name": "Dust", "mode": "Screen", "opacity": 0.8}),
        ("edit.fill", {"contents": "black"}),
        ("filter.noise.addNoise", {"amount": 120, "distribution": "gaussian", "monochromatic": True, "seed": seed + 1}),
        ("image.adjustments.levels", {"inBlack": 222, "inWhite": 250}),
        ("filter.blur.gaussianBlur", {"radius": 1.0}),
        ("layer.flattenImage", {}),
        # bloom: a blurred copy screened back at low opacity
        ("layer.duplicate", {"name": "Bloom"}),
        ("filter.blur.gaussianBlur", {"radius": 28}),
        ("layer.setProps", {"blend": "Screen", "opacity": 0.22}),
        ("layer.flattenImage", {}),
        # depth of field: sharp round the subject, falling off to the edges
        # (the sharp zone comes out about half the radii given, with a hard rim: radii doubled, feather near max)
        ("filter.blurGallery.irisBlur", {"blur": 5, "centerX": fx, "centerY": fy, "radiusX": min(1.0, rx * 2.2),
                                         "radiusY": min(1.0, ry * 2.2), "roundness": 100, "feather": 0.95}),
        # grain last
        ("filter.noise.addNoise", {"amount": GRAIN, "distribution": "gaussian", "monochromatic": True, "seed": seed + 2}),
    ]


def retouch(name, seed):
    src = os.path.join(SRC, name + ".png")
    if not os.path.exists(src):
        src = os.path.join(RENDERS, name + ".png")
    out = os.path.join(OUT, name + ".png")
    args = [CLI, "run", src]
    for cmd, params in steps(*LOOKS.get(name, DEFAULT_LOOK), seed, LIFT.get(name, 255)):
        args += ["--cmd", cmd, "--params", json.dumps(params)]
    args += ["--out", out]
    done = subprocess.run(args, capture_output=True, text=True)
    if done.returncode != 0 or not os.path.exists(out):
        sys.exit(f"{name}: photocraft-cli failed\n{done.stdout[-2000:]}\n{done.stderr[-2000:]}")
    print("retouched", name)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    names = sys.argv[1:] or list(LOOKS)
    for i, n in enumerate(names):
        retouch(n, 100 + i * 7)
