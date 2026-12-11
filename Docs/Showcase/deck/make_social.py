"""1:1 images for a social post (one carousel): strong shots alone, related shots as a 2x2 set.
Crops each 16:9 picture to a square around its focus point (retouch.py LOOKS), adds the XEAR INTERACTIVE credit
(layout C: tiny, wide-tracked, bottom centre). Writes final_social/01_<name>.png ... at 2160x2160.
Run: python Docs/Showcase/deck/make_social.py
"""
import os
import shutil

from PIL import Image, ImageDraw, ImageFont

from retouch import DEFAULT_LOOK, LOOKS

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "final_social")
SIZE, GAP, GROUND = 2160, 10, (10, 10, 12)
FONT = os.path.join(os.environ.get("WINDIR", "C:/Windows"), "Fonts", "arial.ttf")
FOCUS = {  # square centre where the retouch focus would crop the planet limb or the station away
    "pl_earth_wide": (0.27, 0.5), "pl_desert_limb": (0.62, 0.5), "pl_ice_limb": (0.7, 0.5),
    "pl_gas_limb": (0.6, 0.5), "pl_moon_wide": (0.62, 0.5), "lit_outpost_flare": (0.62, 0.45),
}

# (output name, pictures): one picture = full square, four = 2x2
POSTS = [
    ("station", ["station_hero"]),
    ("station_lights", ["lit_lantern_flare"]),
    ("ships_full_thrust", ["thrust_lantern", "thrust_mule", "thrust_sparrow", "thrust_sparrow_b"]),
    ("warp", ["warp_c"]),
    ("earthlike", ["pl_earth_wide"]),
    ("planets", ["pl_desert_limb", "pl_ice_limb", "pl_gas_limb", "pl_moon_wide"]),
    ("ship_rings", ["ship_rings"]),
    ("nebulae", ["neb_s0_1", "neb_s2_0", "neb_s3_1", "neb_s3_2"]),
    ("stations_lit", ["lit_haven_flare", "lit_outpost_flare", "lit_foundry_flare", "lit_gen_flare"]),
    ("stations_wire", ["wire:tourism_lantern", "wire:habitat_haven", "wire:mining_foundry", "wire:gen_habitat_l"]),
]


def load(name):
    if name.startswith("wire:"):
        return Image.open(os.path.join(HERE, "renders", "wire_designs", name[5:] + ".png")).convert("RGB"), (0.5, 0.5)
    path = os.path.join(HERE, "unity", "retouched", name + ".png")
    look = LOOKS.get(name.replace("_flare", ""), LOOKS.get(name, DEFAULT_LOOK))
    return Image.open(path).convert("RGB"), FOCUS.get(name, look[:2])


def square(name, side):
    im, (fx, fy) = load(name)
    w, h = im.size
    s = min(w, h)
    x = min(max(int(fx * w - s / 2), 0), w - s)
    y = min(max(int(fy * h - s / 2), 0), h - s)
    return im.crop((x, y, x + s, y + s)).resize((side, side), Image.LANCZOS)


def credit(img):
    d = ImageDraw.Draw(img)
    font = ImageFont.truetype(FONT, 22)
    text = "XEAR INTERACTIVE"
    spacing = 10
    widths = [d.textlength(c, font=font) for c in text]
    x = (img.width - sum(widths) - spacing * (len(text) - 1)) / 2
    for c, cw in zip(text, widths):
        d.text((x, img.height - 64), c, font=font, fill=(190, 190, 196))
        x += cw + spacing


shutil.rmtree(OUT, ignore_errors=True)
os.makedirs(OUT)
for i, (out, names) in enumerate(POSTS, 1):
    if len(names) == 1:
        img = square(names[0], SIZE)
    else:
        assert len(names) == 4, out
        tile = (SIZE - GAP) // 2
        img = Image.new("RGB", (SIZE, SIZE), GROUND)
        for k, n in enumerate(names):
            img.paste(square(n, tile), ((k % 2) * (tile + GAP), (k // 2) * (tile + GAP)))
    credit(img)
    img.save(os.path.join(OUT, f"{i:02d}_{out}.png"))
print(len(POSTS), "images ->", OUT)
