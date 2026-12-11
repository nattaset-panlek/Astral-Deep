"""Superseded text pitch version (kept for its copy; the user wants the concept deck as a text-free album: build_concept.py).
Build the Astral Deep game concept deck (English): the idea of the game, no schedule or production status.

Layout is image-led (references: Behance concept-art presentations the user picked): pictures full-bleed, in
2.39:1 letterbox strips or gapless grids; text sits on its own black band, never on a picture (cover excepted).
Pictures: Unity stills shot in the game (ShowcaseStills.cs, unity/final/) and wireframe sheets of the low-poly models
(render_shots.py wire_*); gameplay captures from shots/ only for the map, nebula and rift.
Facts: Docs/Game_Direction_Pitch.md, ship names/roles Item.json, galaxy counts Galaxies.json.
Writes concept_cmds.txt for deckcraft-cli (build.ps1 turns it into .deckcraft + .pdf).
Run: python Docs/Showcase/deck/build_concept.py
"""
from deck_kit import *  # noqa: F403

FINAL = os.path.join(HERE, "unity", "final")
WIRE_BG = "#161617"  # the wireframe renders' own ground, so their edges disappear


def still(name):
    return os.path.join(FINAL, name + ".png")


def wire(name):
    return os.path.join(RENDERS, name + ".png")


def black():
    slide(BLACK)


def mark():
    """Small corner mark, like a studio stamp on a concept sheet."""
    text([M, 508, 300, 14], "ASTRAL DEEP", size=8, color=DIM, spacing=4, anim=False)


begin()
c("design.background", {"color": BLACK})

# ---------------------------------------------------------------- cover (the one slide with text on the picture)
pic(still("station_hero"), [0, 0, 960, 540], fx=0.5)
text([M, 392, 600, 50], "ASTRAL DEEP", size=36, bold=True, spacing=8)
text([M, 436, 520, 20], "Game concept  /  Space Sim, Trading, Exploration", size=13, color=DIM)
text([M, 480, 600, 16], "CONCEPT DECK. MOST SYSTEMS SHOWN ARE IN DESIGN.", size=8, color=DIM, spacing=3, anim=False)

# ---------------------------------------------------------------- fantasy
black()
text([M, 120, 440, 140], "A second-hand ship.\n40 credits.\nThe whole galaxy.", size=34, bold=True, line=1.15)
text([M, 290, 390, 100], "You are a small-time pilot for hire. Every cargo, route and risk is your call, and so is the profit or the ruin that follows.", size=14, color=DIM, line=1.4)
text([M, 420, 380, 60], "The thrill is not shooting. It is deciding how much risk is worth how much money.", size=15, color=ACCENT, line=1.35)
pic(still("ship_rings_b"), [470, 0, 490, 540], fx=0.36)
mark()

# ---------------------------------------------------------------- ships (wireframe sheet: the models as they are)
slide(WIRE_BG)
text([M, 40, 600, 26], "Three ways to start", size=18, bold=True)
text([M, 70, 700, 18], "In-game meshes, shown as wireframes. Final art is still to come.", size=11, color=DIM)
for i, (key, name, role) in enumerate((("sparrow", "SPARROW-7", "Survey Dart"), ("lantern", "LANTERN", "Utility Courier"), ("mule", "MULE-IV", "Salvage Skiff"))):
    x = 24 + i * 312
    pic(wire(f"wire_{key}_persp"), [x, 104, 288, 220])
    pic(wire(f"wire_{key}_side"), [x + 30, 326, 228, 110])
    text([x, 446, 288, 16], name, size=10, bold=True, spacing=3, align="center")
    text([x, 464, 288, 16], role, size=11, color=DIM, align="center")
mark()

# ---------------------------------------------------------------- world (band over a gapless grid)
black()
band([M, 30, 848, 80], "Vast, and never empty", "1,000 star systems, 2,367 stations, 3,903 planets, 5,638 moons. One seed, the same galaxy every time.")
grid([(still("planet_crescent"), 0.55), "nebula", (still("station_key"), 0.45), ("rift", 0.6)], [0, 124, 960, 416], 2, 2)

# ---------------------------------------------------------------- economy (letterbox map)
black()
top, bottom = letterbox("map_route")
text([M, top - 44, 600, 26], "Four zones, one economy", size=18, bold=True)
zones = [("HIGH-SEC", "Safe lanes, thin margins"), ("MID", "Fair prices, the odd pirate"),
         ("LOW", "Better markets, real danger"), ("NULL-SEC", "No law. The best prices")]
for i, (z, d) in enumerate(zones):
    x = M + i * 212
    text([x, bottom + 12, 200, 16], z, size=10, bold=True, spacing=3, color=ACCENT if i == 3 else INK)
    text([x, bottom + 30, 200, 16], d, size=11, color=DIM)

# ---------------------------------------------------------------- station parts (exploded wireframe)
slide(WIRE_BG)
pic(wire("wire_station_exploded"), [0, 96, 960, 402])
band([M, 30, 848, 60], "Built from parts", "16 modular parts snap together by their sockets. Recipes turn them into every one of the 2,367 stations.", size=18)
mark()

# ---------------------------------------------------------------- pillars
black()
text([M, 56, 848, 30], "Six promises every system keeps", size=22, bold=True)
pillars = [
    ("Every number matters", "Mass drives acceleration, turning, jump range and fuel. You see the cost first."),
    ("Money feels earned", "Every sale shows where the profit came from, like ARBITRAGE x4.33."),
    ("Off the board pays more", "Board jobs are safe and small. Trading through danger pays many times more."),
    ("Found, not told", "The best rewards hide in the rules of the world, not in quest markers."),
    ("One resource, many paths", "Sell it, haul it, refine its purity, or build it into a module."),
    ("An ending, then more", "Clear goals with real endings, and a galaxy that stays open after."),
]
for i, (h, b) in enumerate(pillars):
    x, y = M + (i % 3) * 288, 150 + (i // 3) * 160
    text([x, y, 40, 24], f"{i + 1:02d}", size=13, bold=True, color=DIM)
    text([x, y + 30, 260, 24], h, size=16, bold=True)
    text([x, y + 58, 250, 70], b, size=12.5, color=DIM, line=1.35)
mark()

# ---------------------------------------------------------------- overcap (picture above, text below)
black()
pic(still("ship_rings"), [0, 0, 960, 300], fx=0.4, fy=0.45)
band([M, 328, 400, 100], "Overcap: past 100%, and pay for it", "Stuff the hold, push the engines or overload power up to 150%. Every cost shows as a number first.", size=18)
costs = [("Heavier", "Slower, wider turns"), ("Hotter", "Heat builds"), ("Louder", "Easier to detect"), ("Shorter", "Jumps reach less")]
for i, (h, b) in enumerate(costs):
    x, y = 520 + (i % 2) * 200, 330 + (i // 2) * 56
    text([x, y, 180, 20], h, size=14, bold=True)
    text([x, y + 22, 180, 20], b, size=12, color=DIM)
text([520, 450, 384, 20], "Four safety nets: a bad gamble hurts, but never wipes the save.", size=11, color=DIM)

# ---------------------------------------------------------------- loop
black()
text([M, 56, 848, 30], "One flight, one decision", size=22, bold=True)
steps = [("Station", "Jobs, prices, gear", "dock"), ("Load out", "Pick a route", "parts"),
         ("Fly + jump", "Cross systems", "jump"), ("En route", "Salvage, scan", "wreck"),
         ("Dock", "Deliver, sell, build", "credit"), ("Upgrade", "Reach further", "ship")]
for i, (h, b, k) in enumerate(steps):
    x = M + i * 144
    icon(k, x, 150, 18, "accent" if i == 0 else "ink")
    text([x, 180, 130, 22], h, size=14, bold=True)
    text([x, 204, 130, 20], b, size=11, color=DIM)
loops = [("MICRO", "30 s to 3 min", "Line up, manage speed and heat, make the dock"),
         ("MESO", "10 to 25 min", "Plan a multi-jump run, load cargo, sell, craft"),
         ("MACRO", "2 to 12 hours", "Push from safe space into lawless space")]
for i, (k, t, d) in enumerate(loops):
    y = 300 + i * 56
    text([M, y, 90, 18], k, size=10, color=DIM, spacing=3)
    text([M + 100, y - 2, 160, 20], t, size=14, bold=True)
    text([M + 270, y - 2, 560, 20], d, size=13, color=DIM)
mark()

# ---------------------------------------------------------------- money curve
black()
text([M, 56, 848, 30], "Learn the rules, earn more", size=22, bold=True)
text([M, 96, 700, 20], "Profit per run against a safe delivery job. Design targets, not yet measured in play.", size=12, color=DIM)
ladder = [(1, "1x", "Hour one", "Safe delivery, 70 credits a run"),
          (2, "2x", "You notice", "A border station pays more, so you haul it yourself"),
          (6, "6x", "You get good", "A trade triangle across three systems"),
          (14, "14x", "You dare", "Overcap plus refined purity through danger")]
base_y, unit = 470, 22
for i, (v, n, h, b) in enumerate(ladder):
    x = M + i * 212
    hgt = v * unit
    box([x, base_y - hgt, 56, hgt], fill=ACCENT if i == 3 else None, line=None if i == 3 else DIM)
    text([x, base_y - hgt - 40, 120, 36], n, size=28, bold=True, color=ACCENT if i == 3 else INK)
    text([x + 68, base_y - 96, 140, 20], h, size=14, bold=True)
    text([x + 68, base_y - 72, 136, 80], b, size=11, color=DIM, line=1.25)
box([M, base_y, 848, 1], fill=LINE)

# ---------------------------------------------------------------- discovery
black()
pic("rift", [0, 0, 960, 260], fx=0.6, fy=0.45)
band([M, 288, 848, 60], "Six secrets the game never explains", None, size=18)
secrets = [("signal", "Drift silent past enemy radar to catch a hidden signal"),
           ("orbit", "Circle certain planets at the right moment to find a ghost station"),
           ("star", "Skim a star to refuel for free"),
           ("dock", "Keep a starving station supplied until it grows into your base")]
for i, (k, s) in enumerate(secrets):
    x, y = M + (i % 2) * 434, 334 + (i // 2) * 60
    icon(k, x, y + 2, 16)
    text([x + 28, y, 380, 40], s, size=13, line=1.3)
text([M, 470, 848, 16], "Four examples. The other two stay secret.", size=11, color=DIM)

# ---------------------------------------------------------------- charters
black()
pic(still("planet_crescent"), [0, 0, 960, 230], fx=0.5, fy=0.55)
band([M, 254, 848, 60], "Four goals. Real endings. Then keep playing.", None, size=18)
charters = [("relay", "THE RELAY ARCHITECT", "Wake a silent relay network and choose who controls the lanes"),
            ("credit", "THE MERIDIAN MOGUL", "Build a lasting trade network worth 50,000+ credits"),
            ("planet", "THE ABYSSAL CARTOGRAPHER", "Chart the anomalies that open new shortcuts"),
            ("parts", "THE SOVEREIGN OUTFITTER", "Build a reactor core that breaks every limit")]
for i, (k, n, e) in enumerate(charters):
    x = M + i * 212
    icon(k, x, 304, 16)
    text([x, 330, 196, 30], n, size=9.5, bold=True, spacing=2)
    text([x, 362, 190, 60], e, size=12, color=DIM, line=1.3)
text([M, 462, 848, 16], "Switch Charters without losing progress. What you earn carries into Open Cap.", size=11, color=DIM)

# ---------------------------------------------------------------- close
black()
top, bottom = letterbox(still("station_key"), fy=0.5)
text([M, bottom + 12, 600, 26], "A vast universe one player can own.", size=18, bold=True)
text([M, top - 30, 848, 16], "CONCEPT DECK  /  FLIGHT, GALAXY AND STATIONS ARE PLAYABLE; ECONOMY, OVERCAP AND CHARTERS ARE IN DESIGN",
     size=8, color=DIM, spacing=2, anim=False)
text([960 - M - 200, bottom + 18, 200, 16], "XEAR INTERACTIVE", size=9, color=DIM, spacing=5, align="right", anim=False)

save("concept_cmds.txt")
