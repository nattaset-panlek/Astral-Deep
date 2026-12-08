"""Crop the ship renders (Design/UI/Renders/*.png, from Unity menu Astral Deep/Render Ship Mock) to their alpha bounds.

    python Design/UI/build/crop_renders.py   # writes <name>_crop.png next to each render
"""
import glob, os
from PIL import Image

RENDERS = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Renders")
PAD = 16

for path in glob.glob(os.path.join(RENDERS, "*.png")):
    if path.endswith("_crop.png"):
        continue
    im = Image.open(path).convert("RGBA")
    box = im.getchannel("A").getbbox()
    assert box, f"empty render: {path}"
    l, t, r, b = box
    im.crop((max(l - PAD, 0), max(t - PAD, 0), min(r + PAD, im.width), min(b + PAD, im.height))).save(path[:-4] + "_crop.png")
    print(os.path.basename(path), "->", box)

# Starter ships for page 06 Start: the 3/4 view (top-left quarter) of the user's concept sheets, black background keyed out.
from PIL import ImageDraw, ImageFilter
REF = os.path.join(RENDERS, "..", "..", "..", "Assets", "AstralDeep", "Model", "Ship", "ImageRef")
for name, sheet in (("Lantern", "Lantern-Class Utility Courier"), ("Mule", "Mule-IV Salvage Skiff"), ("Sparrow", "Sparrow-7 Survey Dart")):
    im = Image.open(os.path.join(REF, sheet + ".jpg")).convert("RGB")
    im = im.crop((0, 0, im.width // 2, im.height // 2))
    solid = im.convert("L").point(lambda v: 255 if v > 14 else 0).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    ImageDraw.floodfill(solid, (0, 0), 128)  # only black connected to the border is background, dark panels stay
    alpha = solid.point(lambda v: 0 if v == 128 else 255).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    im.putalpha(alpha)
    im = im.crop(alpha.point(lambda v: 255 if v > 128 else 0).getbbox())
    im.save(os.path.join(RENDERS, f"Ship_{name}_crop.png"))
    print(name, im.size)
