"""Flight HUD (SystemView), in the window v2 style (ui2): square, tone-only, Bai Jamjuree, the game symbol set.
Nothing is fixed to the screen. Only symbols on objects; UI shows up next to an object when it is selected or in range.
Distances follow DistanceUnits (1 unit = 1 m)."""
from kit import screen, at, row, col, frame, fill_w, rect, W, H, MISS
from ui2 import *
from sample import CARGO_USED, CARGO_CAP

SHIP = (W // 2 - 16, 700)  # the camera orbits the ship, so it sits near the centre

# scene objects: (name, symbol, x, y)
STATION_B = ("Rimside Dock", "dock", 1340, 300)
WRECK = ("Open wreck", "wreck", 760, 470)
SIGNAL_PT = ("Faint signal", "signal", 860, 400)
STATION_A = ("Lantern Dock", "dock", 520, 760)


# --- markers ------------------------------------------------------------------------------
def marker(obj, color=None):
    name, kind, x, y = obj
    return at(sym(kind, color or C["mute"]), x - 8, y - 8)


def tracked(obj, dist):
    """The job's destination: the only marker that names itself while flying."""
    name, _, x, y = obj
    return [marker(obj, C["accent"]), at(row(f"Tracked/{name}", [t(name, M, 600), t(dist, M, 500, C["mute"])], 8), x + 14, y - 10)]


def brackets(obj, s=40, color=None):
    name, _, x, y = obj
    color, L, w, kids = color or C["ink"], 9, 1.5, []
    for cx, cy in ((0, 0), (s - L, 0), (0, s - w), (s - L, s - w)):
        kids.append(rect("H", L, w, color, cx, cy))
    for cx, cy in ((0, 0), (s - w, 0), (0, s - L), (s - w, s - L)):
        kids.append(rect("V", w, L, color, cx, cy))
    return frame(f"Selected/{name}", kids, x=x - s // 2, y=y - s // 2, w=s, h=s)


def panel_at(obj, kids, w=240, dy=-20):
    """The selected-object panel: a small square window without a title bar, beside the object."""
    name, _, x, y = obj
    return at(col(f"Context/{name}", kids, 8, pad=[10, 12, 12, 12], w=w, fill=C["win"]), x + 30, y + dy)


def head(name, dist=None):
    kids = [t(name, L, 600)] + ([t(dist, M, 500, C["mute"])] if dist else [])
    return fill_w(row("Head", kids, 8, mainAlign="spaceBetween", crossAlign="baseline"))


def prompt(obj, key, verb):
    """In-range prompt beside the object."""
    _, _, x, y = obj
    return at(hint(key, verb), x + 30, y - 10)


def scene(extra, tracked_dist="460 m", quiet=()):
    """Ship + resting symbols. `quiet` names objects whose resting symbol is covered by `extra`."""
    nodes = [at(sym("ship", C["ink"], 32, 2, scale=2), *SHIP)]
    for obj in (WRECK, SIGNAL_PT, STATION_A):
        if obj[0] not in quiet:
            nodes.append(marker(obj))
    if STATION_B[0] not in quiet:
        nodes += tracked(STATION_B, tracked_dist)
    return nodes + list(extra)


# --- screens --------------------------------------------------------------------------------
def flying():
    target = {"type": "group", "name": "Target position", "children": [
        {"type": "ellipse", "name": "Marker", "x": 1010, "y": 493, "width": 16, "height": 16,
         "props": {"fills": [], "stroke": C["mute"], "strokeWeight": 1.25, "strokeAlign": "inside"}},
        at(t("500 m  60°", M, 600, name="Distance and angle"), 1034, 493)]}
    return screen("HUD/1 Flying — nothing on screen", scene([target]))


def signal_selected():
    ctx = panel_at(SIGNAL_PT, [
        head(SIGNAL_PT[0], "230 m"),
        row("Why", [sym("lock", MISS, 14), t("Needs a scanner", M, 500, MISS)], 6),
        fill_w(row("Actions", [fill_w(button("Approach")), fill_w(button("Cancel"))], 6)),
    ])
    return screen("HUD/2 Faint signal selected", scene([marker(SIGNAL_PT, C["ink"]), brackets(SIGNAL_PT), ctx], quiet=(SIGNAL_PT[0],)))


def wreck_in_range():
    return screen("HUD/3 In wreck range", scene([marker(WRECK, C["accent"]), brackets(WRECK, color=C["accent"]), prompt(WRECK, "F", "Salvage")],
                                             tracked_dist="250 m", quiet=(WRECK[0],)))


def salvage():
    def item(n, q):
        return fill_w(row(f"Item/{n}", [t(n, M, 500), t(f"×{q}", M, 600)], 8, mainAlign="spaceBetween", pad=[4, 0, 4, 0]))

    ctx = panel_at(WRECK, [
        head(WRECK[0]),
        item("Scrap metal", 2), item("Sensor core", 1),
        fill_w(row("Space", [bar(CARGO_USED, CARGO_CAP, 150), t(f"{CARGO_USED} / {CARGO_CAP}", M, 600)], 10, mainAlign="spaceBetween", pad=[4, 0, 6, 0])),
        fill_w(button("Take all", primary=True)),
    ], w=260, dy=-40)
    return screen("HUD/4 Wreck panel", scene([marker(WRECK, C["accent"]), brackets(WRECK, color=C["accent"]), ctx],
                                          tracked_dist="250 m", quiet=(WRECK[0],)))


def dock_in_range():
    return screen("HUD/5 Arrived at Rimside", scene([marker(STATION_B, C["accent"]), brackets(STATION_B, color=C["accent"]),
                                                    prompt(STATION_B, "F", "Dock")], quiet=(STATION_B[0],)))


# --- control indicators: appear on input beside the ship, fade out, or stay when pinned --------------------
# Timing (DESIGN.md): show on input, hold 2 s after the last change, fade 0.4 s. Pinned keeps the readout up.
CX, CY = SHIP[0] + 16, SHIP[1] + 16  # ship centre on screen
MAX_SPEED = 15  # ShipStats.MaxSpeed, m/s


def throttle_bar(target, current, h=48):
    """Vertical: fill = throttle (target speed), tick = speed now."""
    fill_h = round(h * target / MAX_SPEED)
    tick_y = h - round(h * current / MAX_SPEED) - 1
    return frame("Throttle", [rect("Track", 4, h, C["slot"], 3, 0), rect("Set", 4, fill_h, C["accent"], 3, h - fill_h),
                              rect("Now", 10, 2, C["ink"], 0, tick_y)], w=10, h=h)


def readout(target, current, mode=None):
    speed = row("Speed", [t(f"{current} m/s", L, 600)] + ([t(f"→ {target}", M, 500, C["mute"])] if target != current else []), 6,
                crossAlign="baseline")
    kids = [speed] + ([row("Mode", [sym(mode), t(MODES[mode], M, 500, C["mute"])], 6, crossAlign="center")] if mode else [])
    return at(row("Readout", [throttle_bar(target, current), col("Values", kids, 4)], 10, crossAlign="center"), CX + 30, CY - 24)


MODES = {"orbit": "Orbit", "through": "Fly through"}


def ring(r, ratio=0.42):
    """The order plane around the ship (in-scene gizmo, drawn here only so the mock reads)."""
    return {"type": "ellipse", "name": "Gizmo/Ring", "x": CX - r, "y": CY - round(r * ratio), "width": 2 * r,
            "height": round(2 * r * ratio), "props": {"fill": "none", "stroke": C["accent"] + "66", "strokeWeight": 1}}


def dashed(name, x1, y1, x2, y2):
    x0, y0 = min(x1, x2), min(y1, y2)
    return {"type": "vector", "name": name, "x": x0, "y": y0, "path": f"M{x1 - x0} {y1 - y0} L{x2 - x0} {y2 - y0}",
            "props": {"stroke": C["accent"] + "AA", "strokeWeight": 1, "dashes": [4, 4], "fill": "none"}}


def throttle_up():
    return screen("HUD/6 W held — speeding up", scene([readout(12, 9)]))


def order_distance():
    px, py = CX + 170, CY + 52
    return screen("HUD/7 A — set distance", scene([
        ring(220), dashed("Gizmo/Path", CX, CY, px, py), at(sym("waypoint", C["accent"]), px - 8, py - 8),
        at(t("64 m", M, 600), px + 16, py - 9), at(hint("LMB", "Lock"), px + 16, py + 16),
    ]))


def order_height():
    px, py, hy = CX + 170, CY + 52, CY - 60
    return screen("HUD/8 A — set height, then fly", scene([
        ring(220), dashed("Gizmo/Height", px, py, px, hy), dashed("Gizmo/Path", CX, CY, px, hy),
        at(sym("waypoint", C["accent"]), px - 8, hy - 8),
        at(row("Tag", [t("68 m", M, 600), t("+20°", M, 500, C["mute"])], 8), px + 16, hy - 9),
        at(hint("LMB", "Fly"), px + 16, hy + 16),
    ]))


def arrival_mode():
    toast = row("Toast", [sym("orbit", C["ink"]), t("Orbit", L, 600)], 8, crossAlign="center")
    return screen("HUD/9 Tab — arrival mode", scene([at(toast, CX + 30, CY - 12)]))


def pinned():
    return screen("HUD/10 Readout pinned", scene([readout(12, 12, "orbit")]))


SCREENS = [("03 HUD", f) for f in (flying, signal_selected, wreck_in_range, salvage, dock_in_range,
                                   throttle_up, order_distance, order_height, arrival_mode, pinned)]
