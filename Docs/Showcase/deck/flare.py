"""Light-line flares on the station warning lights (render_shots.py station_lit writes renders/<name>_lights.json):
a soft glow and a long thin horizontal streak per visible light, like an anamorphic lens; the white beacon also gets faint
star rays. Added (screen) over the render. renders/lit_*.png -> renders/lit_*_flare.png
Run: python Docs/Showcase/deck/flare.py
"""
import glob
import json
import os

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RENDERS = os.path.join(HERE, "renders")
TINT = {"red": np.array([1.0, 0.18, 0.12]), "white": np.array([0.75, 0.86, 1.0])}
STREAK_TINT = {"red": np.array([1.0, 0.3, 0.35]), "white": np.array([0.45, 0.68, 1.0])}  # the line runs cooler, as in the refs


def add_light(acc, x, y, kind, w):
    h_, w_ = acc.shape[:2]
    big = kind == "white"
    ys, xs = np.mgrid[0:h_, 0:w_]
    # glow: tight core plus a wide soft halo, kept to a window around the light
    r = int(w * (0.06 if big else 0.035))
    y0, y1, x0, x1 = max(0, int(y) - r), min(h_, int(y) + r), max(0, int(x) - r), min(w_, int(x) + r)
    dy, dx = ys[y0:y1, x0:x1] - y, xs[y0:y1, x0:x1] - x
    d2 = dx * dx + dy * dy
    s_core, s_halo = w * 0.0012, w * (0.012 if big else 0.007)
    glow = 1.6 * np.exp(-d2 / (2 * s_core ** 2)) + (0.35 if big else 0.25) * np.exp(-d2 / (2 * s_halo ** 2))
    acc[y0:y1, x0:x1] += glow[..., None] * TINT[kind]
    acc[y0:y1, x0:x1] += (1.2 * np.exp(-d2 / (2 * (s_core * 0.6) ** 2)))[..., None]  # white-hot centre
    # streak: the whole row band, thin line plus a softer sheath, fading with distance from the light
    band = int(w * 0.006) + 2
    y0, y1 = max(0, int(y) - band), min(h_, int(y) + band + 1)
    dy = ys[y0:y1, :] - y
    dx = np.abs(xs[y0:y1, :] - x)
    length = w * (0.22 if big else 0.09)
    along = np.exp(-dx / length)
    across = np.exp(-dy * dy / (2 * (w * 0.00045) ** 2)) + 0.25 * np.exp(-dy * dy / (2 * (w * 0.002) ** 2))
    acc[y0:y1, :] += ((0.9 if big else 0.55) * along * across)[..., None] * STREAK_TINT[kind]
    if big:  # faint star rays at +-35 deg
        y0, y1, x0, x1 = max(0, int(y) - r), min(h_, int(y) + r), max(0, int(x) - r), min(w_, int(x) + r)
        dy, dx = ys[y0:y1, x0:x1] - y, xs[y0:y1, x0:x1] - x
        dist = np.sqrt(dx * dx + dy * dy) + 1e-3
        for a in (np.radians(35), np.radians(-35)):
            off = np.abs(dx * np.sin(a) - dy * np.cos(a))
            ray = np.exp(-off * off / 2.0) * np.exp(-dist / (w * 0.025))
            acc[y0:y1, x0:x1] += (0.35 * ray)[..., None] * TINT[kind]


def flare(path):
    name = os.path.splitext(os.path.basename(path))[0]
    marks = json.load(open(os.path.join(RENDERS, name + "_lights.json")))
    im = np.asarray(Image.open(path).convert("RGB")).astype(np.float32) / 255.0
    h, w = im.shape[:2]
    acc = np.zeros_like(im)
    for m in marks:
        if m["visible"]:
            add_light(acc, m["x"] * w, m["y"] * h, m["kind"], w)
    out = 1.0 - (1.0 - im) * (1.0 - np.clip(acc, 0, 1))  # screen
    Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(os.path.join(RENDERS, name + "_flare.png"))
    print(name, sum(m["visible"] for m in marks), "lights")


if __name__ == "__main__":
    for p in sorted(glob.glob(os.path.join(RENDERS, "lit_*.png"))):
        if not p.endswith("_flare.png"):
            flare(p)
