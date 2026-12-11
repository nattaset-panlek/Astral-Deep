"""2x2 sheets of the album pages (user, 2026-12-11; ref: four 16:9 frames, thin black gaps and border).
1. Builds the 30 album pages again from final_v2_nonoise/clean (retouch2.py with Field Blur, no noise), with no credit.
2. Add Noise uniform 12%, colour, on each page at its final size (wireframe pages stay clean).
3. Pages of one kind go on one 2x2 sheet, uncropped; the leftovers share the last sheet. Credit once per sheet.
Writes final_sheets/NN_<sheet>.png. Run after
  RETOUCH_NOISE=0 RETOUCH_OUT=final_v2_nonoise RETOUCH_MAXW=1920 python retouch2.py
Run: python Docs/Showcase/deck/make_sheets.py
"""
import glob
import json
import os
import re
import shutil
import subprocess
import sys

from PIL import Image

from retouch import CLI

HERE = os.path.dirname(os.path.abspath(__file__))
DECKCRAFT = r"D:\Program Files\ArtCraft\DeckCraft\deckcraft-cli.exe"
PAGES = os.path.join(HERE, "final_sheets", "_pages")
OUT = os.path.join(HERE, "final_sheets")
NOISE = 12
BORDER, GAP, GROUND = 12, 12, (0, 0, 0)
WIRE_PAGES = {17, 18, 19, 20, 21}  # turnarounds, exploded station, station grid: no noise

# album page numbers (1-based), four of one kind per sheet; the leftovers last
SHEETS = [
    ("ships", [2, 3, 4, 5]),
    ("warp_rift", [6, 7, 15, 30]),
    ("planets", [8, 9, 10, 11]),
    ("space", [12, 13, 14, 29]),
    ("stations", [1, 26, 27, 28]),
    ("wireframes", [17, 18, 19, 21]),
    ("station_designs", [22, 23, 24, 25]),
    ("station_parts", [16, 20, 31, 32]),  # leftovers (close-ups, exploded wireframe) + 2 new pages of the 16 parts
]


def build_pages():
    env = dict(os.environ, ALBUM_SRC=os.path.join(HERE, "final_v2_nonoise", "clean"), ALBUM_NO_CREDIT="1")
    subprocess.run([sys.executable, os.path.join(HERE, "build_concept.py")], env=env, check=True)
    cmds = os.path.join(HERE, "concept_cmds.txt")
    tmp = os.path.join(OUT, "_cmds.txt")
    with open(cmds, encoding="utf-8") as f, open(tmp, "w", encoding="utf-8") as g:
        g.write(f.read())
        g.write('\nfile.export={"path":"' + os.path.join(PAGES, "slide.png").replace("\\", "/") + '","all":true,"scale":2}\n')
    subprocess.run([DECKCRAFT, "run", "--cmd-file", tmp, "--save", os.path.join(OUT, "_pages.deckcraft")], check=True)
    subprocess.run([sys.executable, os.path.join(HERE, "build_concept.py")], check=True)  # put the album's own cmds back
    for f in (tmp, os.path.join(OUT, "_pages.deckcraft")):
        os.remove(f)
    pages = sorted(glob.glob(os.path.join(PAGES, "slide*.png")), key=lambda f: int(re.findall(r"\d+", os.path.basename(f))[-1]))
    assert len(pages) == 30, len(pages)
    return pages


def parts_pages():
    """Two extra pages (31, 32): the 16 station parts, 8 a page in a 4x2 grid, each render whole."""
    parts = sorted(glob.glob(os.path.join(HERE, "renders", "parts_tile", "*.png")))
    assert len(parts) == 16, len(parts)
    out = []
    for k in range(2):
        page = Image.new("RGB", (1920, 1080), (8, 8, 10))
        cw, ch = (1920 - 3 * 6) // 4, (1080 - 6) // 2
        for j, f in enumerate(parts[k * 8:(k + 1) * 8]):
            im = Image.open(f).convert("RGB")
            s = min(cw / im.width, ch / im.height)
            im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
            x, y = (j % 4) * (cw + 6), (j // 4) * (ch + 6)
            page.paste(im, (x + (cw - im.width) // 2, y + (ch - im.height) // 2))
        path = os.path.join(PAGES, f"parts{k + 1}.png")
        page.save(path)
        out.append(path)
    return out


def add_noise(path, seed):
    args = [CLI, "run", path, "--cmd", "filter.noise.addNoise", "--params",
            json.dumps({"amount": NOISE, "distribution": "uniform", "monochromatic": False, "seed": seed}), "--out", path, "--in-place"]
    done = subprocess.run(args, capture_output=True, text=True)
    if done.returncode != 0:
        sys.exit(f"noise failed on {path}\n{done.stderr[-1500:]}")


if __name__ == "__main__":
    from retouch2 import credit

    shutil.rmtree(OUT, ignore_errors=True)
    os.makedirs(PAGES)
    pages = build_pages() + parts_pages()
    for i, p in enumerate(pages, 1):
        if i not in WIRE_PAGES:
            add_noise(p, 900 + i)
    used = [n for _, ns in SHEETS for n in ns]
    assert sorted(used) == list(range(1, len(pages) + 1)), "every page on exactly one sheet"
    pw, ph = Image.open(pages[0]).size
    for k, (name, nums) in enumerate(SHEETS, 1):
        cols, rows = 2, (len(nums) + 1) // 2
        sheet = Image.new("RGB", (BORDER * 2 + cols * pw + GAP, BORDER * 2 + rows * ph + GAP * (rows - 1)), GROUND)
        for j, n in enumerate(nums):
            sheet.paste(Image.open(pages[n - 1]).convert("RGB"),
                        (BORDER + (j % cols) * (pw + GAP), BORDER + (j // cols) * (ph + GAP)))
        path = os.path.join(OUT, f"{k:02d}_{name}.png")
        sheet.save(path)
        credit(path)
        print("sheet", name)
    shutil.rmtree(PAGES)
