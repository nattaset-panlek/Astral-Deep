"""Retouch v2 (user, 2026-12-11): from the raw files, a light grade, Field Blur that keeps the subject sharp and softens
the background a little, then Add Noise uniform colour (not monochromatic) 12%, then the XEAR INTERACTIVE credit.
No dust layer and no gaussian mono grain (they read as old, white-speckled photos).
Sources: unity/final/<name>.png (Unity crops), else renders/<name>.png (Blender). Writes final_v2/<name>.png.
Run: python Docs/Showcase/deck/retouch2.py [names]   (no names = every picture the album uses)
"""
import json
import os
import shutil
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

from retouch import CLI, DEFAULT_LOOK, LIFT, LOOKS

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, os.environ.get("RETOUCH_OUT", "final_v2"))  # final_v2_nonoise for the page sheets
CLEAN = os.path.join(OUT, "clean")
MAXW = int(os.environ.get("RETOUCH_MAXW", 0))  # >0: work on a copy this wide (the page sheets need 1920; saves memory)
NOISE = float(os.environ.get("RETOUCH_NOISE", 12))  # percent, uniform, colour; 0 = leave it to a later pass
FONT = os.path.join(os.environ.get("WINDIR", "C:/Windows"), "Fonts", "arial.ttf")


def source(name):
    for d in (os.path.join(HERE, "unity", "final"), os.path.join(HERE, "renders"),
              os.path.join(HERE, "renders", "wire_tiles"), os.path.join(HERE, "renders", "wire_designs")):
        if os.path.exists(os.path.join(d, name + ".png")):
            return os.path.join(d, name + ".png")
    sys.exit(f"{name}: no raw file in unity/final or renders/")


def pins(fx, fy, rx, ry, width):
    """Sharp on the subject, a light blur growing towards the edges and corners (blur in px, scaled to the width)."""
    far, mid = width * 0.0032, width * 0.0016  # about 12 / 6 px at 3840
    p = [{"x": fx, "y": fy, "blur": 0}]
    p += [{"x": min(max(fx + dx * rx * 0.8, 0), 1), "y": min(max(fy + dy * ry * 0.8, 0), 1), "blur": 0}
          for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
    p += [{"x": x, "y": y, "blur": far} for x in (0.0, 1.0) for y in (0.0, 1.0)]
    p += [{"x": x, "y": y, "blur": mid} for x, y in ((0.5, 0.0), (0.5, 1.0), (0.0, 0.5), (1.0, 0.5))]
    return p


def steps(name, width, seed):
    fx, fy, rx, ry, fog, tint = LOOKS.get(name.replace("_flare", ""), LOOKS.get(name, DEFAULT_LOOK))
    lift = LIFT.get(name, 255)
    return [("image.adjustments.levels", {"inWhite": lift})] * (lift < 255) + [
        # grade: deep blacks kept, gentle S, teal shadows against warm highlights
        ("image.adjustments.curves", {"points": [[0, 0], [52, 44], [128, 132], [205, 222], [255, 255]]}),
        ("image.adjustments.colorBalance", {"shadows": [-6, 0, 9], "midtones": [0, 0, 2], "highlights": [6, 0, -7]}),
        ("image.adjustments.vibrance", {"vibrance": 20, "saturation": 0}),
        # a thin haze for depth, much lighter than v1
        ("layer.new.layer", {"name": "Haze", "mode": "Screen", "opacity": min(0.5, fog * 0.6)}),
        ("filter.render.clouds", {"seed": seed, "foreground": tint, "background": "#000000"}),
        ("filter.blur.gaussianBlur", {"radius": 60 * width / 3840}),
        ("layer.flattenImage", {}),
        # soft glow on the bright parts
        ("layer.duplicate", {"name": "Bloom"}),
        ("filter.blur.gaussianBlur", {"radius": 24 * width / 3840}),
        ("layer.setProps", {"blend": "Screen", "opacity": 0.15}),
        ("layer.flattenImage", {}),
    ] + [("filter.blurGallery.fieldBlur", {"pins": pins(fx, fy, rx, ry, width), "pinSpace": "canvas"})] * (
        not name.startswith(("design_", "gen_"))  # the station design set stays sharp (studio renders)
    ) + [
    ] + [("filter.noise.addNoise", {"amount": NOISE, "distribution": "uniform", "monochromatic": False, "seed": seed + 2})] * (
        NOISE > 0)


def credit(path):
    img = Image.open(path).convert("RGB")
    d = ImageDraw.Draw(img)
    size = max(12, img.width // 130)
    font = ImageFont.truetype(FONT, size)
    text, spacing = "XEAR INTERACTIVE", size * 0.45
    widths = [d.textlength(c, font=font) for c in text]
    x = (img.width - sum(widths) - spacing * (len(text) - 1)) / 2
    for c, cw in zip(text, widths):
        d.text((x, img.height - size * 3), c, font=font, fill=(190, 190, 196))
        x += cw + spacing
    img.save(path)


def run_steps(src, todo, out):
    args = [CLI, "run", src]
    for cmd, params in todo:
        args += ["--cmd", cmd, "--params", json.dumps(params)]
    return subprocess.run(args + ["--out", out], capture_output=True, text=True)


def retouch(name, seed):
    src = source(name)
    wire = "wire" in src.replace("\\", "/") or name.startswith("wire_")
    if MAXW and Image.open(src).width > MAXW:
        small = os.path.join(OUT, "_src_" + name + ".png")
        im = Image.open(src).convert("RGB")
        im.resize((MAXW, round(im.height * MAXW / im.width)), Image.LANCZOS).save(small)
        src = small
    out = os.path.join(OUT, name + ".png")
    if wire:  # wireframes stay clean: credit only
        Image.open(src).convert("RGB").save(out)
    else:
        todo = steps(name, Image.open(src).width, seed)
        done = run_steps(src, todo, out)
        if done.returncode != 0 or not os.path.exists(out):
            # one long chain can run out of working memory (seen on lit_gen_flare): run it in two halves instead
            half = next(i for i, (c, _) in enumerate(todo) if c == "layer.duplicate")
            done = run_steps(src, todo[:half], out)
            if done.returncode == 0:
                done = run_steps(out, todo[half:], out)
        if done.returncode != 0 or not os.path.exists(out):
            sys.exit(f"{name}: photocraft-cli failed\n{done.stdout[-2000:]}\n{done.stderr[-2000:]}")
    os.makedirs(CLEAN, exist_ok=True)
    shutil.copy(out, os.path.join(CLEAN, name + ".png"))  # no credit: make_groups.py tiles these
    credit(out)
    if os.path.basename(src).startswith("_src_"):
        os.remove(src)
    print("done", name)


def album_names():
    names = []
    for line in open(os.path.join(HERE, "concept_cmds.txt"), encoding="utf-8"):
        if line.startswith("insert.picture="):
            n = os.path.splitext(os.path.basename(json.loads(line.split("=", 1)[1])["path"]))[0]
            if n not in names:
                names.append(n)
    return names


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for i, n in enumerate(sys.argv[1:] or album_names()):
        retouch(n, 400 + i)
