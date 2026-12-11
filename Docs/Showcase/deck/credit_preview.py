"""Credit placement options for the album: the same picture with "Xear Interactive" set six ways.
Writes credit_preview/option_<x>.png (1920x1080) and credit_preview/sheet.png (all six, lettered).
Run: python Docs/Showcase/deck/credit_preview.py
"""
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "credit_preview")
FONTS = os.path.join(HERE, "..", "..", "..", "Assets", "AstralDeep", "UI", "Fonts")
PICTURE = os.path.join(HERE, "unity", "retouched", "thrust_mule_b.png")
W, H = 1920, 1080
CREDIT = "XEAR INTERACTIVE"
INK = (233, 233, 236)


def font(weight, size):
    return ImageFont.truetype(os.path.join(FONTS, f"BaiJamjuree-{weight}.ttf"), size)


def tracked(draw, xy, text, f, spacing, fill, anchor="l"):
    """Text with letter spacing; anchor l/r/c on x, xy = baseline-left reference point (top of caps)."""
    widths = [draw.textlength(ch, font=f) for ch in text]
    total = sum(widths) + spacing * (len(text) - 1)
    x, y = xy
    x -= {"l": 0, "r": total, "c": total / 2}[anchor]
    for ch, w in zip(text, widths):
        draw.text((x, y), ch, font=f, fill=fill)
        x += w + spacing
    return total


def base():
    im = Image.open(PICTURE).convert("RGB")
    s = max(W / im.width, H / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    x, y = (im.width - W) // 2, (im.height - H) // 2
    return im.crop((x, y, x + W, y + H))


def a_corner_right():
    """Small wordmark, bottom right, inside the picture."""
    im = base()
    d = ImageDraw.Draw(im, "RGBA")
    tracked(d, (W - 56, H - 70), CREDIT, font("Medium", 18), 5, INK + (200,), "r")
    return im


def b_corner_left_year():
    """Bottom left: studio name with the year, two weights."""
    im = base()
    d = ImageDraw.Draw(im, "RGBA")
    w = tracked(d, (56, H - 70), CREDIT, font("SemiBold", 18), 5, INK + (220,))
    tracked(d, (56 + w + 22, H - 70), "2026", font("Regular", 18), 5, INK + (120,))
    return im


def c_bottom_centre():
    """Tiny, wide-tracked, centred at the bottom edge."""
    im = base()
    d = ImageDraw.Draw(im, "RGBA")
    tracked(d, (W / 2, H - 58), CREDIT, font("Regular", 14), 9, INK + (170,), "c")
    return im


def d_vertical_edge():
    """Running up the right edge, like a print margin note."""
    im = base()
    f = font("Medium", 16)
    strip = Image.new("RGBA", (520, 40), (0, 0, 0, 0))
    tracked(ImageDraw.Draw(strip), (0, 8), CREDIT, f, 6, INK + (190,))
    strip = strip.rotate(90, expand=True)
    im.paste(strip, (W - 64, H - 56 - strip.height), strip)
    return im


def e_band_below():
    """The picture on a black page with a margin; credit in the band under it, outside the image."""
    im = Image.new("RGB", (W, H), (0, 0, 0))
    pic = base().resize((W - 2 * 72, round((W - 2 * 72) * 9 / 16)), Image.LANCZOS)
    pic = pic.crop((0, 0, pic.width, H - 72 - 96))
    im.paste(pic, (72, 72))
    d = ImageDraw.Draw(im)
    tracked(d, (72, H - 62), CREDIT, font("Medium", 17), 5, INK)
    tracked(d, (W - 72, H - 62), "ASTRAL DEEP", font("Regular", 17), 5, (120, 120, 128), "r")
    return im


def f_top_left():
    """Top left, small, as a maker's mark."""
    im = base()
    d = ImageDraw.Draw(im, "RGBA")
    tracked(d, (56, 50), CREDIT, font("SemiBold", 16), 5, INK + (200,))
    return im


OPTIONS = {"A": a_corner_right, "B": b_corner_left_year, "C": c_bottom_centre, "D": d_vertical_edge,
           "E": e_band_below, "F": f_top_left}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    sheet = Image.new("RGB", (1920, 3 * 540 + 2 * 12), (20, 20, 22))
    label = font("SemiBold", 34)
    for i, (key, make) in enumerate(OPTIONS.items()):
        im = make()
        im.save(os.path.join(OUT, f"option_{key}.png"))
        tile = im.resize((954, 537), Image.LANCZOS)
        x, y = (i % 2) * 966, (i // 2) * 552
        sheet.paste(tile, (x, y))
        ImageDraw.Draw(sheet).rectangle((x + 900, y, x + 954, y + 54), fill=(139, 108, 255))
        ImageDraw.Draw(sheet).text((x + 927, y + 27), key, font=label, fill="white", anchor="mm")
    sheet.save(os.path.join(OUT, "sheet.png"))
    print("wrote", OUT)
