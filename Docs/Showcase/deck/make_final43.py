"""Every picture the album uses, each as its own 4:3 image with the credit (layout C), in album order.
Photos are cropped to 4:3 around their focus point; wireframe renders (flat ground) are padded instead so nothing is cut.
Writes final_43/NN_<name>.png. Run after build.ps1: python Docs/Showcase/deck/make_final43.py
"""
import json
import os
import shutil

from PIL import Image, ImageDraw, ImageFont

from retouch import DEFAULT_LOOK, LOOKS

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "final_43")
RATIO = 4 / 3
FONT = os.path.join(os.environ.get("WINDIR", "C:/Windows"), "Fonts", "arial.ttf")
FOCUS = {  # crop centre where the retouch focus would cut the subject away
    "pl_earth_wide": (0.3, 0.5), "pl_desert_limb": (0.6, 0.5), "pl_ice_limb": (0.65, 0.5),
    "pl_gas_limb": (0.6, 0.5), "pl_moon_wide": (0.6, 0.5),
}


def album_pictures():
    seen = []
    for line in open(os.path.join(HERE, "concept_cmds.txt"), encoding="utf-8"):
        if line.startswith("insert.picture="):
            path = json.loads(line.split("=", 1)[1])["path"]
            if path not in seen:
                seen.append(path)
    return seen


def to_43(im, name, path):
    w, h = im.size
    if "wire" in path.replace("\\", "/"):  # flat ground: pad to 4:3 with the render's own ground colour
        tw, th = max(w, round(h * RATIO)), max(h, round(w / RATIO))
        out = Image.new("RGB", (tw, th), im.getpixel((2, 2)))
        out.paste(im, ((tw - w) // 2, (th - h) // 2))
        return out
    fx, fy = FOCUS.get(name, LOOKS.get(name.replace("_flare", ""), LOOKS.get(name, DEFAULT_LOOK))[:2])
    if w / h > RATIO:
        cw, ch = round(h * RATIO), h
    else:
        cw, ch = w, round(w / RATIO)
    x = min(max(round(fx * w - cw / 2), 0), w - cw)
    y = min(max(round(fy * h - ch / 2), 0), h - ch)
    return im.crop((x, y, x + cw, y + ch))


def credit(img):
    d = ImageDraw.Draw(img)
    size = max(12, img.width // 130)
    font = ImageFont.truetype(FONT, size)
    text, spacing = "XEAR INTERACTIVE", size * 0.45
    widths = [d.textlength(c, font=font) for c in text]
    x = (img.width - sum(widths) - spacing * (len(text) - 1)) / 2
    for c, cw in zip(text, widths):
        d.text((x, img.height - size * 3), c, font=font, fill=(190, 190, 196))
        x += cw + spacing


if __name__ == "__main__":
    shutil.rmtree(OUT, ignore_errors=True)
    os.makedirs(OUT)
    pics = album_pictures()
    for i, path in enumerate(pics, 1):
        name = os.path.splitext(os.path.basename(path))[0]
        img = to_43(Image.open(path).convert("RGB"), name, path)
        assert abs(img.width / img.height - RATIO) < 0.01, name
        img = img.resize((2880, 2160), Image.LANCZOS)  # one size for the whole set, so the credit matches everywhere
        credit(img)
        img.save(os.path.join(OUT, f"{i:02d}_{name}.png"))
    print(len(pics), "images ->", OUT)
