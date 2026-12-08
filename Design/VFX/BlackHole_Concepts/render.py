"""Render the six black hole looks to stills:  python render.py <game screenshot for the sky>"""
import base64, io, os, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
NAMES = ["1  Void", "2  Wormhole window", "3  Facets", "4  Poster", "5  Ink abyss", "6  Gravity grid"]

html = os.path.join(HERE, "concepts.html")
if len(sys.argv) > 1:  # a clean patch of the game's sky, no ship or HUD in it
    sky = Image.open(sys.argv[1]).convert("RGB").crop((1120, 440, 1920, 890))
    data = io.BytesIO()
    sky.save(data, "PNG")
    page = open(os.path.join(HERE, "concepts.template.html"), encoding="utf-8").read()
    open(html, "w", encoding="utf-8").write(page.replace("__SKY__", base64.b64encode(data.getvalue()).decode()))

ship = Image.open(os.path.join(HERE, "..", "..", "UI", "Renders", "Ship_Lantern_crop.png")).convert("RGBA")
ship.thumbnail((150, 150))
font = ImageFont.truetype("arial.ttf", 22)
tiles = []
for i, name in enumerate(NAMES, 1):
    out = os.path.join(HERE, "look%d.png" % i)
    with tempfile.TemporaryDirectory() as profile:
        # the window is taller than the canvas: headless Chrome keeps part of it for itself
        subprocess.run([CHROME, "--headless=new", "--hide-scrollbars", "--user-data-dir=" + profile, "--use-angle=d3d11",
                        "--window-size=960,640", "--virtual-time-budget=8000", "--screenshot=" + out,
                        "file:///" + html.replace("\\", "/") + "#%d" % i], check=True, capture_output=True, timeout=120)
    tile = Image.open(out).convert("RGB").crop((0, 0, 960, 540))
    tile.paste(ship, (110, 330), ship)  # for scale
    ImageDraw.Draw(tile).text((22, 18), name, font=font, fill=(233, 233, 236))
    tile.save(out)
    tiles.append(tile)

sheet = Image.new("RGB", (1926, 1632), (60, 60, 68))
for i, tile in enumerate(tiles):
    sheet.paste(tile, ((i % 2) * 966, (i // 2) * 546))
sheet.save(os.path.join(HERE, "sheet.png"))
print("ok")
