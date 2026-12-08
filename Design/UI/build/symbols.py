"""Game symbol set (page 01): every symbol here is a main component (ref sym_<kind>); everything else uses instances,
so a change to a path or colour here reaches every window and the HUD. Shape is the category: chevron ship,
circle celestial, square structure, diamond object."""
from kit import screen, at, row, col, frame
from ui2 import *

GROUPS = [
    ("Ships", ["ship", "shuttle", "hauler", "scout", "salvager"]),
    ("Celestials", ["star", "planet", "moon", "belt"]),
    ("Structures", ["dock", "relay", "outpost"]),
    ("Objects", ["signal", "wreck", "container", "waypoint", "jump"]),
    ("Items", ["scrap", "core", "parts", "scanner", "report"]),
    ("Interface", ["open", "closed", "folder", "search", "filter", "sortdown", "grid", "list", "lock", "min", "close", "restore", "orbit", "through"]),
    ("Currency", ["credit", "credit_b", "credit_c"]),
]
NAMES = {"ship": "Your ship", "belt": "Asteroid belt", "scrap": "Scrap metal", "core": "Sensor core", "parts": "Parts crate",
         "report": "Signal report", "open": "Expanded", "closed": "Collapsed", "sortdown": "Sort", "min": "Minimize",
         "through": "Fly through", "jump": "Jump point", "credit": "Credit A", "credit_b": "Credit B", "credit_c": "Credit C"}


def cell(kind):
    tile = frame("Tile", [sym_main(kind)], "horizontal", w=48, h=48, mainAlign="center", crossAlign="center", fill=C["slot"])
    return col(f"Symbol cell/{kind}", [tile, t(NAMES.get(kind, kind.capitalize()), S, 500, C["mute"], align="center", width=80)],
               6, w=80, crossAlign="center")


def sheet():
    groups = [col(f"Group/{g}", [t(g, L, 600), row("Cells", [cell(k) for k in ks], 12, crossAlign="min")], 12) for g, ks in GROUPS]
    board = col("Symbols", groups, 20, pad=32, fill=C["win"], w=1360)
    return screen("Symbols/Game symbols", [at(board, 280, 40)])


SCREENS = [("01 Symbols", sheet)]
