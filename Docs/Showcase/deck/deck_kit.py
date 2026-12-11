"""Shared DeckCraft helpers for the Astral Deep decks (build_deck.py, build_concept.py).

Images: renders/ (render_shots.py, Blender renders of the game FBX with in-game textures and skybox) and shots/
(frames from the in-game Unity Recorder clips in Recordings/). Icons: icons/ (game symbols from AstralDeepUI.figcraft).
No generated art.
"""
import base64
import json
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SHOTS = os.path.join(HERE, "shots")
RENDERS = os.path.join(HERE, "renders")

# motion-explainer preset `mono`: ground + ink, one accent used at most once per slide, outline graphics
GROUND, INK, DIM, ACCENT, LINE = "#1A1A1A", "#F7F7F7", "#8C8C8C", "#8B6CFF", "#3A3A3A"
FONT = "Bai Jamjuree"
M = 56  # one margin for the whole deck

# Characters that read as machine-written on screen (motion-explainer ai-glyphs list).
BANNED = "—–…“”‘’−→←↔↳✓✗•·≈×  ​­"

cmds = []


def c(cmd, params=None):
    cmds.append(cmd if params is None else cmd + "=" + json.dumps(params, ensure_ascii=False))


def check(text):
    bad = [ch for ch in text if ch in BANNED or ord(ch) >= 0x1F000]
    assert not bad, f"AI glyph {bad!r} in: {text}"


def text(rect, s, size=15, color=INK, bold=False, spacing=0, align="left", line=None, anchor="top", anim=True):
    check(s)
    c("insert.textBox", {"rect": rect, "text": s})
    c("format.font", {"family": FONT, "complexScript": FONT})
    c("format.size", {"size": size})
    c("format.color", {"color": color})
    if bold:
        c("format.bold", {"on": True})
    if spacing:
        c("format.spacing", {"pt": spacing})
    if align != "left":
        c("format.align", {"align": align})
    if line:
        c("format.lineSpacing", {"lines": line})
    c("format.margins", {"left": 0, "top": 0, "right": 0, "bottom": 0})
    c("format.wrap", {"on": True})
    c("format.autofit", {"mode": "none"})
    if anchor != "top":
        c("format.anchor", {"anchor": anchor})
    if anim:
        c("animation.add", {"effect": "fade", "start": "withPrevious", "duration": 500})


def pic(name, rect, fx=0.5, fy=0.5):
    """Picture filling rect, cropped (not stretched) around focus fx, fy. name: renders/ or shots/ stem, or a path."""
    x, y, w, h = rect
    path = name if os.path.isabs(name) else os.path.join(RENDERS, name + ".png")
    if not os.path.exists(path):
        path = os.path.join(SHOTS, name + ".png")
    with Image.open(path) as im:
        src = im.width / im.height
    dst = w / h
    crop = {"left": 0, "right": 0, "top": 0, "bottom": 0}
    if dst > src:
        cut = 1 - src / dst
        crop["top"], crop["bottom"] = cut * fy, cut * (1 - fy)
    elif dst < src:
        cut = 1 - dst / src
        crop["left"], crop["right"] = cut * fx, cut * (1 - fx)
    c("insert.picture", {"path": path.replace("\\", "/"), "rect": rect})
    if any(crop.values()):
        c("picture.crop", crop)
    c("shape.setBounds", {"x": x, "y": y, "w": w, "h": h})


def icon(kind, x, y, size=16, tone="ink"):
    """Game symbol from Design/UI/AstralDeepUI.figcraft (01 Symbols), exported at 16x to icons/<kind>_<tone>.png."""
    c("insert.picture", {"path": os.path.join(HERE, "icons", f"{kind}_{tone}.png").replace("\\", "/"), "rect": [x, y, size, size]})


def box(rect, fill=None, line=None, transparency=0.0, gradient=None, preset="rect"):
    c("shape.insert", {"preset": preset, "rect": rect})
    if gradient:
        c("shape.fill", {"gradient": gradient})
    elif fill:
        c("shape.fill", {"color": fill, "transparency": transparency})
    else:
        c("shape.fill", {"none": True})
    c("shape.line", {"color": line, "width": 1} if line else {"none": True})


def shade_left(w=620, strength=0.92):
    """Ground-coloured fade from the left edge so text reads over a full-bleed frame."""
    box([0, 0, w, 540], gradient={"kind": "linear", "angle": 0,
                                  "stops": [[0, GROUND], [0.55, GROUND + "E0"], [1, GROUND + "00"]]})


def label(s):
    text([M, 40, 600, 16], s, size=10, color=ACCENT, spacing=4, anim=False)


def title(s, y=62, size=30, w=848):
    text([M, y, w, 50], s, size=size, bold=True)


def slide(bg=GROUND):
    c("slide.new", {"layout": "blank"})
    c("design.background", {"color": bg})
    c("transition.set", {"kind": "fade", "duration": 600})


def footer(n):
    text([M, 508, 300, 14], "ASTRAL DEEP", size=8, color=DIM, spacing=4, anim=False)
    text([960 - M - 60, 508, 60, 14], f"{n:02d}", size=8, color=DIM, align="right", anim=False)


def begin():
    """Fonts (session only; embedded on export) and slide size: the first commands of every deck."""
    for weight in ("Regular", "Medium", "SemiBold"):
        path = os.path.join(ROOT, "Assets", "AstralDeep", "UI", "Fonts", f"BaiJamjuree-{weight}.ttf")
        c("font.add", {"data": base64.b64encode(open(path, "rb").read()).decode()})
    c("design.slideSize", {"preset": "widescreen"})
    c("slide.layout", {"layout": "blank"})
    c("design.background", {"color": GROUND})


def save(name):
    with open(os.path.join(HERE, name), "w", encoding="utf-8") as fh:
        fh.write("\n".join(cmds))
    print(len(cmds), "commands ->", name)


# ---------------------------------------------------------------- concept-deck layouts (image-led, text never on a picture)
BLACK = "#000000"


def letterbox(name, fx=0.5, fy=0.5):
    """Cinematic 2.39:1 strip across the full width on black; returns (top, bottom) of the strip."""
    h = round(960 / 2.39)
    top = (540 - h) // 2
    pic(name, [0, top, 960, h], fx, fy)
    return top, top + h


def band(rect, title_s, body=None, size=22):
    """Title plus at most two lines of body, on whatever black the slide gives it."""
    x, y, w, _ = rect
    text([x, y, w, 30], title_s, size=size, bold=True)
    if body:
        text([x, y + size + 16, w, 60], body, size=13, color=DIM, line=1.35)


def grid(names, rect, cols, rows):
    """Gapless grid of pictures filling rect."""
    x, y, w, h = rect
    cw, ch = w / cols, h / rows
    for i, n in enumerate(names):
        f = n if isinstance(n, tuple) else (n, 0.5)
        pic(f[0], [x + (i % cols) * cw, y + (i // cols) * ch, cw, ch], fx=f[1])
