"""Galaxy map (GalaxyMapMode): marks on the stars and the Navigator window, over captures of the real map.
Names, security, stations, jumps and screen points are the game's own data (galaxy_sample.json). Visit times are placeholders."""
import json, os
from kit import screen, at, row, col, frame, fill_w, W
from ui2 import *
from emit import image
from hud import brackets
from windows2 import footer, setting

HERE = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HERE, "galaxy_sample.json"), encoding="utf-8") as f:
    DATA = json.load(f)
SYS, ROUTE, MARKED = DATA["systems"], DATA["route"], DATA["marked"]
HOME, DEST = ROUTE[0], ROUTE[-1]
DONE = 3                      # jumps made in frame 3
NAV = (40, 40)                # where the Navigator opens
NAV_W = 380


def one(i):
    return SYS[str(i)]


def security(i):
    v = one(i)["security"]
    return f"{v:.1f}".replace("-", "−")


def count(n, word):
    return f"{n} {word}" + ("" if n == 1 else "s")


# --- on the map -----------------------------------------------------------------------------------
def capture(n):
    """The game draws this; it is here only so the design is judged against the real map."""
    return at(image(os.path.join(os.path.dirname(HERE), "Renders", f"GalaxyMap_{n}.jpg"), 1920, 1080, name="Map (game render)"), 0, 0)


def star_name(n, i, color=None, weight=500, left=False):
    x, y = one(i)["at"][str(n)]
    text = t(one(i)["name"], S, weight, color or C["mute"], align="right" if left else None, width=70, name=f"Name/{one(i)['name']}")
    return at(text, x - 84 if left else x + 14, y - 8)


def you(n, i):
    """Where the pilot is: the ship symbol over the star."""
    x, y = one(i)["at"][str(n)]
    return [at(sym("ship", C["ink"]), x - 8, y - 28), at(t(one(i)["name"], M, 600, name=f"Here/{one(i)['name']}"), x + 14, y - 22)]


def marked(n):
    return [at(sym("waypoint", C["ink"], scale=1.5), one(i)["at"][str(n)][0] - 12, one(i)["at"][str(n)][1] - 30) for i in MARKED if one(i)["at"][str(n)]]


def on_map(n, here, names):
    """names: the route's systems (or the neighbours while there is none). A name sits on the side away from the pilot's lanes."""
    marks = [i for i in MARKED if one(i)["at"][str(n)]]
    left = lambda i: i in DATA["near"][str(HOME)] and one(i)["at"][str(n)][0] < one(HOME)["at"][str(n)][0] - 40
    return [capture(n)] + marked(n) + [star_name(n, i, C["ink"] if i in names else None, left=left(i))
                                       for i in dict.fromkeys(list(names) + marks) if i != here] + you(n, here)


def picked(n, i):
    """The clicked system: brackets, and what is there. The way to it is the Navigator's job."""
    s = one(i)
    x, y = s["at"][str(n)]
    has = [row(f"Has/{w}", [sym(k), t(count(c, w), M, 500)], 8, crossAlign="center")
           for k, c, w in (("planet", s["planets"], "planet"), ("dock", s["stations"], "station"), ("belt", s["mining"], "mining site")) if c]
    box = col(f"System/{s['name']}", [
        fill_w(row("Head", [t(s["name"], L, 600), t(f"{s['star']} star", M, 500, C["mute"])], 8, mainAlign="spaceBetween", crossAlign="baseline")),
        col("Has", has, 6),
        fill_w(row("Actions", [hint("F", "View system"), button("Mark")], 8, pad=[4, 0, 0, 0], mainAlign="spaceBetween", crossAlign="center")),
    ], 10, pad=[10, 12, 12, 12], w=250, fill=C["win"])
    return [brackets((s["name"], "", x, y), 36), at(box, x + 34, y - 18)]


def leave():
    return at(row("Keys", [hint("N", "Navigator"), hint("M", "Back to flight")], 24), W // 2 - 116, 1032)


# --- Navigator ------------------------------------------------------------------------------------
def navigator(tab, kids, foot=None):
    body = col("Body", [fill_w(row("Tabs", [tabs(["Route", "Marked", "Visited"], tab)], 0, pad=[6, 10, 0, 10])),
                        fill_w(row("Find", [search(NAV_W - 20)], 0, pad=[0, 10, 0, 10]))] + kids + ([foot] if foot else []), 10,
               pad=[0, 0, 0 if foot else 10, 0])
    return window("Navigator", body, NAV_W)


def stops(here=0):
    """One row per system, in flying order. here: how many jumps are behind the pilot."""
    rows = []
    for n, i in enumerate(ROUTE):
        c = C["dim"] if n < here else C["ink"]
        step = sym("ship", C["ink"]) if n == here else sym("waypoint", C["accent"]) if i == DEST else t(str(n), M, 500, C["dim"] if n < here else C["mute"])
        st = one(i)["stations"]
        rows.append([step, t(one(i)["name"], M, 600 if n == here or i == DEST else 500, c), t(security(i), M, 500, c),
                     t(str(st), M, 500, c if st else C["dim"])])
    return table([("", 16, "left"), ("System", None, "left"), ("Security", 64, "right"), ("Stations", 64, "right")], rows, sel=here)


def heading(jumps, extra=()):
    top = fill_w(row("Destination", [t(one(DEST)["name"], XL, 600), t(jumps, M, 600)], 8, mainAlign="spaceBetween", crossAlign="baseline"))
    return fill_w(col("Heading", [top, *extra], 6, pad=[0, 10, 0, 10]))


def prefer():
    return fill_w(row("Prefer", [setting("Prefer", ["Shortest", "Safer", "Less secure"], "Shortest")], 0, pad=[0, 10, 0, 10]))


# --- screens ----------------------------------------------------------------------------------------
def opened():
    none = fill_w(col("Empty", [t("No destination", L, 600), hint("LMB", "Pick a system")], 10, pad=[14, 10, 14, 10]))
    return screen("Galaxy/1 Map opened", on_map(1, HOME, DATA["near"][str(HOME)]) + [at(navigator("Route", [none]), *NAV), leave()])


def pick():
    nav = navigator("Route", [heading(count(len(ROUTE) - 1, "jump")), prefer(), stops()],
                    footer(None, [button("Set destination", primary=True)]))
    return screen("Galaxy/2 System picked", on_map(2, HOME, ROUTE[1:-1]) + picked(2, DEST) + [at(nav, *NAV), leave()])


def under_way():
    total = len(ROUTE) - 1
    nav = navigator("Route", [heading(f"{total - DONE} of {total} jumps left", [bar(DONE, total, NAV_W - 20)]), prefer(), stops(DONE)],
                    footer(None, [button("Clear route")]))
    return on_the_way("Galaxy/3 Under way", [at(nav, *NAV)])


def far(i):
    return str(one(i)["jumps"][str(ROUTE[DONE])])


def on_the_way(name, nodes):
    x, y = one(DEST)["at"]["3"]
    goal = [at(sym("waypoint", C["accent"], scale=1.5), x - 12, y - 34), star_name(3, DEST, C["ink"], 600)]
    return screen(name, on_map(3, ROUTE[DONE], ROUTE[DONE + 1:-1]) + goal + nodes + [leave()])


def marked_tab():
    nav = navigator("Marked", [table([("", 16, "left"), ("System", None, "left"), ("Security", 64, "right"), ("Jumps", 64, "right")],
                                     [[sym("waypoint", C["ink"]), one(i)["name"], security(i), far(i)] for i in MARKED], sel=1)])
    return on_the_way("Galaxy/4 Navigator, marked", [at(nav, *NAV), at(menu(["*Show route", "Set destination", "-", "View system", "Remove mark"]), 424, 222)])


def visited_tab():
    seen = [(ROUTE[DONE], "14:32"), (ROUTE[2], "14:20"), (ROUTE[1], "14:11"), (HOME, "13:40"), (MARKED[0], "6 Dec")]
    nav = navigator("Visited", [table([("System", None, "left"), ("Jumps", 64, "right"), ("Last visit", 80, "right")],
                                      [[one(i)["name"], "Here" if i == ROUTE[DONE] else far(i), when] for i, when in seen])])
    return on_the_way("Galaxy/5 Navigator, visited", [at(nav, *NAV)])


SCREENS = [("07 Galaxy map", f) for f in (opened, pick, under_way, marked_tab, visited_tab)]
