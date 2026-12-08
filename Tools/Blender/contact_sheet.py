"""Tile images into one labelled sheet (cheap to review in one look).
Usage: python Tools/Blender/contact_sheet.py <out.png> <cols> <img1> [img2 ...]
"""
import os
import sys

from PIL import Image, ImageDraw

out, cols, paths = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
W, H = 480, 270
rows = (len(paths) + cols - 1) // cols
sheet = Image.new("RGB", (cols * W, rows * H), "black")
draw = ImageDraw.Draw(sheet)
for i, p in enumerate(paths):
    img = Image.open(p).convert("RGB")
    img.thumbnail((W, H))
    x, y = (i % cols) * W, (i // cols) * H
    sheet.paste(img, (x + (W - img.width) // 2, y + (H - img.height) // 2))
    draw.text((x + 6, y + 4), os.path.splitext(os.path.basename(p))[0], fill="yellow")
sheet.save(out)
print(out)
