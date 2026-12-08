"""Flight status (warp, cruise, orbit order, free camera), bottom centre of the HUD.
States and texts follow SystemViewMode.DescribeStatus / DescribeFlight; the bar is WarpController.SpoolUp or Ship.CruiseCharge."""
from kit import frame, row, col, fill_w, rect, screen, at, W, H, MISS
from ui2 import t, sym, hint, C, S, L
from hud import SHIP

PLANET = "Planet YVWD-493 2"
# --- flight status ---------------------------------------------------------------------------------
STATUS_W = 440


def status(name, title, verb=None, value=None, progress=None, hints=(), landing=None, color=None):
    """verb (muted) + title left, value right; the bar only while something fills; key hints below."""
    left = row("What", ([t(verb, L, 500, C["mute"])] if verb else []) + [t(title, L, 600, color)], 8)
    kids = [fill_w(row("Head", [left] + ([t(value, L, 600, color)] if value else []), 0, mainAlign="spaceBetween"))]
    if progress is not None:
        fill = [rect("Fill", round(STATUS_W * progress), 4, C["accent"])] if progress else []
        kids.append(frame("Bar", fill, "horizontal", w=STATUS_W, h=4, fill="#FFFFFF2E"))
    if landing is not None:
        kids.append(fill_w(row("Landing", [hint(str(i + 1), s, "Pressed" if i == landing else "Default")
                                           for i, s in enumerate(("0 m", "10 km", "50 km", "100 km"))], 0, mainAlign="spaceBetween")))
    if hints:
        kids.append(row("Hints", [hint(k, s) for k, s in hints], 20))
    return col(f"Status/{name}", kids, 10, w=STATUS_W)


def spooling():
    return status("Warp spool-up", PLANET, "Warp", "0.4 AU/s", 0.62, [("G", "Exit warp")])


STATES = [
    ("Target picked", lambda: status("Target", PLANET, landing=1, hints=[("G", "Warp")])),
    ("Aligning", lambda: status("Aligning", PLANET, "Aligning to", progress=0, hints=[("G", "Cancel warp")])),
    ("Spooling up", spooling),
    ("Peak speed, bar gone", lambda: status("Warp peak", PLANET, "Warp", "3.0 AU/s", hints=[("G", "Exit warp")])),
    ("Refused", lambda: status("Refused", "Too close to warp", value="min 150.0 km", color=MISS)),
    ("Cruise charging", lambda: status("Cruise charging", "Charging cruise", progress=0.5, hints=[("C", "Cancel")])),
    ("Cruise", lambda: status("Cruise", "Cruise", value="20.0 km/s", hints=[("C", "Exit cruise")])),
    ("Orbit order", lambda: status("Orbit order", PLANET, "Orbit", "50.0 km", hints=[("LMB", "Set"), ("Esc", "Cancel")])),
    ("Free camera", lambda: status("Free camera", "Free camera", hints=[("X", "Back to ship")])),
]


# --- screens ----------------------------------------------------------------------------------------
def states():
    kids = []
    for i, (name, fn) in enumerate(STATES):
        x, y = 180 + (i % 3) * 600, 140 + (i // 3) * 300
        kids += [at(t(name, S, 500, C["dim"]), x, y), at(fn(), x, y + 36)]
    return screen("HUD/Flight status, all states", kids)


def warping():
    ship = at(sym("ship", C["ink"], scale=2), *SHIP)
    return screen("HUD/11 Warping", [ship, at(spooling(), (W - STATUS_W) // 2, H - 130)])


SCREENS = [("03 HUD", f) for f in (states, warping)]
