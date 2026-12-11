"""Procedural starfield skybox (equirect, 8192x4096) for showcase stills only; loaded at runtime by ShowcaseStills.cs.

Star counts follow a power law in brightness, colours a blackbody spread (most stars white-yellow, few blue or red),
plus a faint dust band. Deterministic (seed). Not a game asset: written to Docs/Showcase/deck/unity_sky/.
Run: python Docs/Showcase/deck/make_starfield.py
"""
import os

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "unity_sky", "starfield.png")
W, H = 8192, 4096
rng = np.random.default_rng(862)

# Colour by temperature bucket (approximate sRGB of blackbody), with weights like a field population.
TEMPS = np.array([[0.62, 0.72, 1.00], [0.80, 0.86, 1.00], [1.00, 0.98, 0.95], [1.00, 0.90, 0.75], [1.00, 0.75, 0.55]])
WEIGHTS = np.array([0.04, 0.16, 0.42, 0.28, 0.10])


def soft_noise(w, h, scale, octaves=5):
    """Sum of upsampled random grids: cheap value noise in [0, 1]."""
    acc = np.zeros((h, w), np.float32)
    amp, total = 1.0, 0.0
    for o in range(octaves):
        gw, gh = max(2, int(w / scale * 2 ** o)), max(2, int(h / scale * 2 ** o))
        grid = Image.fromarray((rng.random((gh, gw)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        acc += np.asarray(grid, np.float32) / 255 * amp
        total += amp
        amp *= 0.5
    return acc / total


img = np.zeros((H, W, 3), np.float32)

# Dust band: a tilted great circle, brighter core, broken by dark lanes.
ys = (np.arange(H) / H - 0.5) * np.pi
xs = (np.arange(W) / W) * 2 * np.pi
lat = ys[:, None] - 0.35 * np.sin(xs[None, :] + 0.8)
band = np.exp(-(lat / 0.22) ** 2)
lanes = soft_noise(W // 4, H // 4, 60)
lanes = np.asarray(Image.fromarray((lanes * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
glow = band * (0.35 + 0.65 * lanes) * np.clip(1.6 - 2.2 * (1 - lanes), 0, 1)
img += glow[..., None] * np.array([0.085, 0.074, 0.070])
img += (band ** 3 * lanes)[..., None] * np.array([0.045, 0.055, 0.090])

# Stars: denser near the band. Brightness ~ power law; the brightest few get a wider core.
n = 700_000
u, v = rng.random(n), rng.random(n)
keep = rng.random(n) < 0.35 + 0.65 * np.exp(-((np.arcsin(2 * v - 1) - 0.35 * np.sin(u * 2 * np.pi + 0.8)) / 0.35) ** 2)
u, v = u[keep], v[keep]
x = (u * W).astype(int)
y = ((np.arccos(1 - 2 * v) / np.pi) * H).astype(int).clip(0, H - 1)  # uniform on the sphere
mag = rng.pareto(2.0, len(x)) * 0.09
mag = np.clip(mag, 0, 6)
col = TEMPS[rng.choice(len(TEMPS), len(x), p=WEIGHTS)]
np.add.at(img, (y, x), col * mag[:, None])

# Bright stars: small gaussian halo so they read at 4K.
bright = np.argsort(mag)[-400:]
for i in bright:
    r = int(2 + mag[i] * 1.2)
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
    g = np.exp(-(xx ** 2 + yy ** 2) / (0.12 * r * r)) * mag[i] * 0.3
    y0, x0 = y[i], x[i]
    ys_, xs_ = slice(max(0, y0 - r), min(H, y0 + r + 1)), slice(max(0, x0 - r), min(W, x0 + r + 1))
    gy = slice(ys_.start - (y0 - r), ys_.stop - (y0 - r))
    gx = slice(xs_.start - (x0 - r), xs_.stop - (x0 - r))
    img[ys_, xs_] += g[gy, gx][..., None] * col[i]

img = 1 - np.exp(-img * 1.4)  # soft roll-off, no clipped blobs
os.makedirs(os.path.dirname(OUT), exist_ok=True)
Image.fromarray((np.clip(img, 0, 1) ** (1 / 1.1) * 255).astype(np.uint8)).save(OUT)
print("wrote", OUT, f"{len(x)} stars")
