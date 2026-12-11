"""Detail crops for the visual album: 16:9 windows cut from the 4K Unity stills (no upscaling past 2x).

Each crop: source still, centre (fraction of width, height), width as a fraction of the still. Writes unity/final/crop_*.png.
Run: python Docs/Showcase/deck/make_crops.py
"""
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
UNITY = os.path.join(HERE, "unity")
OUT = os.path.join(UNITY, "final")

CROPS = {
    "crop_ship_engines": ("S_ship_rings_a100_d6_f100.png", 0.24, 0.52, 0.26),
    "crop_ship_hull": ("S_ship_rings_a100_d6_f100.png", 0.44, 0.55, 0.24),
    "crop_ring_limb": ("S_ship_rings_a100_d6_f100.png", 0.72, 0.62, 0.34),
    "crop_station_dock": ("S_station_hero_s-12.png", 0.62, 0.58, 0.18),
    "crop_station_ring": ("S_station_key_a45.png", 0.34, 0.6, 0.2),
    # the focused nebula sits small in its frame: these are the album's nebula pictures
    "nebula": ("S_nebula_b.png", 0.5, 0.5, 0.52),
    # the real jump, framed by the game's jump camera: the hole open with the ship going in, then closing
    "rift": ("S_rift_t00.png", 0.5, 0.42, 0.86),
    "rift_b": ("S_rift_t02.png", 0.42, 0.42, 0.8),
    "nebula_b": ("S_nebula_a.png", 0.48, 0.5, 0.4),
}
# every hull at full thrust (S_ships): a = ringed planet above, b = side on
for _id, _tag in (("SHIP_S01", "lantern"), ("SHIP_S02", "mule"), ("SHIP_S03", "sparrow")):
    CROPS[f"thrust_{_tag}"] = (f"S_thrust_{_id}_a.png", 0.4, 0.5, 0.55)
    CROPS[f"thrust_{_tag}_b"] = (f"S_thrust_{_id}_b.png", 0.58, 0.47, 0.4)
# warp, blue rays (frames picked by eye)
for _key, _src in (("warp_a", "S_warp_SHIP_S01_t2"), ("warp_b", "S_warp_SHIP_S02_t1"), ("warp_c", "S_warp_SHIP_S02_t2"),
                   ("warp_d", "S_warp_SHIP_S03_t0")):
    CROPS[_key] = (_src + ".png", 0.47, 0.5, 0.62)
# nebulae of each colour style, already close (S_nebulae)
for _key in ("s0_0", "s0_1", "s1_0", "s1_2", "s2_0", "s3_1", "s3_2"):
    CROPS["neb_" + _key] = (f"S_neb_{_key}.png", 0.5, 0.5, 1.0)
# one planet of every kind (S_planets)
for _kind in ("earth", "rocky", "desert", "ice", "lava", "gas"):
    for _v in ("wide", "limb"):
        # wide frames put the planet on the right third: centre the crop on it for grid tiles
        CROPS[f"pl_{_kind}_{_v}"] = (f"S_pl_{_kind}_{_v}.png", *((0.6, 0.5, 0.8) if _v == "wide" else (0.5, 0.5, 1.0)))
CROPS["pl_moon_wide"] = ("S_pl_moon_wide.png", 0.5, 0.5, 1.0)


def find(name):
    """Newest shoot first: the scout folders keep older stills under the same names."""
    for folder in (UNITY, os.path.join(UNITY, "keep"), os.path.join(UNITY, "scout4"), os.path.join(UNITY, "scout3")):
        path = os.path.join(folder, name)
        if os.path.exists(path):
            return path
    raise FileNotFoundError(name)


os.makedirs(OUT, exist_ok=True)
for key, (src, cx, cy, fw) in CROPS.items():
    im = Image.open(find(src)).convert("RGB")
    w = int(im.width * fw)
    h = w * 9 // 16
    x0 = min(max(0, int(im.width * cx - w / 2)), im.width - w)
    y0 = min(max(0, int(im.height * cy - h / 2)), im.height - h)
    tile = im.crop((x0, y0, x0 + w, y0 + h))
    tile = tile.resize((min(1600, w * 2), min(900, h * 2)), Image.LANCZOS)
    tile.save(os.path.join(OUT, key + ".png"))
    print(key, (x0, y0, w, h))
