"""Astral Deep UI kit: tokens + node builders that emit FigCraft node.create trees.

Style: dark SaaS (ref. CentralFlow CRM). Near-black ground, charcoal surfaces separated by tone (no hairlines),
big rounded corners, pill controls, icons in rounded tiles, the one selected/featured thing as an orange→violet card.
Every screen module builds from these helpers only, so the look stays in one place.
A node is a dict in node.create's shape: {type, name?, x?, y?, width?, height?, text?, path?, props, children?}.
"""
import random

FONT = "Noto Sans Thai"
W, H = 1920, 1080

# --- tokens -----------------------------------------------------------------
# Same keys in both themes; flight is cooler and translucent over space, dock is opaque and a touch warmer.
# One primary colour (user rule). Everything else is a neutral; MISS only for the short "why blocked" text.
ACCENT = "#8B6CFF"
FLIGHT = dict(
    bg="#060608", panel="#131316", panel2="#1C1C20", card="#1C1C20", tile="#26262B", rule="#26262B", rule2="#34343A",
    ink="#F4F4F5", mute="#9C9CA6", dim="#5C5C66", accent=ACCENT, accent_ink="#FFFFFF", accent_tint=ACCENT + "29",
)
DOCK = FLIGHT  # one look for flight and dock
JOB = SIGNAL = OK = TAG = ACCENT  # legacy names: meaning comes from icon and wording, not hue
MISS = "#E07A6A"
HILITE = [ACCENT, ACCENT]
PRIMARY_BG, PRIMARY_FG = ACCENT, "#FFFFFF"
R_PANEL, R_CARD, R_TILE, PILL = 24, 16, 10, 999
CUT = R_PANEL  # kept for old call sites

# type scale (Thai needs taller line height)
LABEL, BODY, VALUE, TITLE, BIG = 13, 16, 20, 26, 34


# --- primitives -------------------------------------------------------------
def text(s, size=BODY, weight=400, color=None, t=FLIGHT, name=None, width=None, num=False, align=None, track=None):
    p = {"fontFamily": FONT, "fontSize": size, "fontWeight": weight, "fill": color or t["ink"],
         "lineHeight": "140%" if size < TITLE else "120%"}
    if num:
        p["features"] = {"tnum": True}
    if align:
        p["textAlign"] = align
    if track:
        p["letterSpacing"] = track
    n = {"type": "text", "text": s, "props": p}
    if width:
        n["width"] = width
        p["textAutoResize"] = "height"
    if name:
        n["name"] = name
    return n


def label(s, t=FLIGHT, color=None):
    return text(s, LABEL, 500, color or t["mute"], t)


def frame(name, children=(), layout=None, gap=0, pad=0, x=None, y=None, w=None, h=None, **props):
    p = {"fill": "none", **props}
    if layout:
        p.update(layout=layout, gap=gap, padding=pad)
        p.setdefault("sizingH", "fixed" if w else "hug")
        p.setdefault("sizingV", "fixed" if h else "hug")
    n = {"type": "frame", "name": name, "props": p, "children": list(children)}
    for k, v in (("x", x), ("y", y), ("width", w), ("height", h)):
        if v is not None:
            n[k] = v
    return n


def row(name, children, gap=8, **kw):
    kw.setdefault("crossAlign", "center")
    return frame(name, children, "horizontal", gap, **kw)


def col(name, children, gap=8, **kw):
    return frame(name, children, "vertical", gap, **kw)


def fill_w(n):
    n["props"]["sizingH"] = "fill"
    return n


def rule(t=FLIGHT, w=None, color=None, name="Divider"):
    n = {"type": "rectangle", "name": name, "height": 1, "props": {"fill": color or t["rule"], "sizingH": "fill" if w is None else "fixed"}}
    if w:
        n["width"] = w
    return n


def rect(name, w, h, fill, x=None, y=None, **props):
    n = {"type": "rectangle", "name": name, "width": w, "height": h, "props": {"fill": fill, **props}}
    if x is not None:
        n["x"], n["y"] = x, y
    return n


def gradient(stops=HILITE):
    return [{"type": "linearGradient", "stops": stops, "from": [0, 0], "to": [1, 1]}]


def panel(name, children, t=FLIGHT, gap=12, pad=(20, 20, 20, 20), cut=None, fill=None, radius=R_PANEL, **kw):
    """A surface: tone, not a border. `cut` is accepted for old call sites and means the radius."""
    return col(name, children, gap, pad=list(pad), fill=fill or t["panel"], cornerRadius=cut or radius, **kw)


def card(name, children, t=FLIGHT, selected=False, gap=8, pad=(14, 16, 14, 16), tint=None, **kw):
    """Inner card. selected=True → the orange→violet featured card (white text on it is the caller's job: use ink_on())."""
    style = dict(fill=t["accent_tint"]) if selected else dict(fill=tint or t["card"])
    return fill_w(col(name, children, gap, pad=list(pad), cornerRadius=R_CARD, **style, **kw))


ON_HILITE = FLIGHT["ink"]
ON_HILITE_MUTE = FLIGHT["mute"]


# --- icons: 16px line icons, one stroke weight ---------------------------------
ICONS = {
    "box": "M2 5 L8 2 L14 5 L14 11 L8 14 L2 11 Z M2 5 L8 8 L14 5 M8 8 L8 14",           # job / cargo
    "wave": "M1 8 C3 3 5 3 6 8 C7 13 9 13 10 8 C11 3 13 3 15 8",                       # signal
    "lock": "M4 7 L12 7 L12 14 L4 14 Z M5.5 7 L5.5 4.5 C5.5 1.5 10.5 1.5 10.5 4.5 L10.5 7",  # locked / missing
    "dock": "M8 1 L8 4 M3 6 L13 6 L11 14 L5 14 Z M1 6 L15 6",                             # station
    "wreck": "M2 12 L6 4 L9 9 L11 6 L14 12 M4 14 L12 14",                                 # wreck
    "ship": "M8 1 L13 14 L8 11 L3 14 Z",                                                  # player ship
    "scan": "M8 8 L14 3 M8 2 A6 6 0 1 0 14 8 M8 5 A3 3 0 1 0 11 8",                       # scanner
    "check": "M3 8 L7 12 L13 4",
    "arrow": "M2 8 L14 8 M10 4 L14 8 L10 12",
    "cross": "M4 4 L12 12 M12 4 L4 12",
    "pin": "M8 15 L8 9 M8 9 A4 4 0 1 0 8 1 A4 4 0 1 0 8 9",
    "credit": "M8 2 L14 8 L8 14 L2 8 Z M8 5.5 L10.5 8 L8 10.5 L5.5 8 Z",
    "plus": "M8 3 L8 13 M3 8 L13 8",
    "grip": "M6 4 L6 4.01 M10 4 L10 4.01 M6 8 L6 8.01 M10 8 L10 8.01 M6 12 L6 12.01 M10 12 L10 12.01",  # drag handle
    "resize": "M14 7 L7 14 M14 11 L11 14",                                                         # resize corner
    "minus": "M3 8 L13 8",
    "restore": "M3.5 6 L10 6 L10 12.5 L3.5 12.5 Z M6 6 L6 3.5 L12.5 3.5 L12.5 10 L10 10",            # restore down
}


def icon(kind, color, size=16, weight=1.5):
    n = {"type": "vector", "name": f"Icon/{kind}", "path": ICONS[kind],
         "props": {"stroke": color, "strokeWeight": weight, "fill": "none", "strokeCap": "round", "strokeJoin": "round"}}
    # paths are drawn on a 16 grid at natural size; the box only centres them (scaling the bbox would distort them)
    return frame(f"Icon/{kind}", [n], "horizontal", w=size, h=size, mainAlign="center", crossAlign="center")


def icon_tile(kind, color, t=FLIGHT, size=36, fill=None):
    """Icon in a rounded square tile, like the reference's sidebar."""
    return frame(f"Tile/{kind}", [icon(kind, color)], "horizontal", w=size, h=size, mainAlign="center", crossAlign="center",
                 fill=fill or t["tile"], cornerRadius=R_TILE)


# --- controls ---------------------------------------------------------------
def button(s, kind="primary", t=FLIGHT, ic=None, reason=None, name=None, hotkey=None, wide=False, reason_color=None):
    """kind: primary (white pill) | accent (theme colour) | secondary | ghost | disabled. A disabled button carries its reason."""
    fg = {"primary": PRIMARY_FG, "accent": t["accent_ink"], "secondary": t["ink"], "ghost": t["mute"], "disabled": t["dim"]}[kind]
    style = {"primary": dict(fill=PRIMARY_BG), "accent": dict(fill=t["accent"]), "secondary": dict(fill=t["tile"]),
             "ghost": dict(stroke=t["rule2"], strokeWeight=1, strokeAlign="inside"), "disabled": dict(fill=t["tile"] + "99")}[kind]
    kids = ([icon(ic, fg)] if ic else []) + [text(s, BODY, 600, fg, t)]
    if hotkey:
        kids.insert(0, keycap(hotkey, t, on_accent=kind in ("primary", "accent")))
    b = row(name or f"Button/{s}", kids, 8, pad=[11, 20, 11, 20], cornerRadius=PILL, mainAlign="center", **style)
    if wide:
        fill_w(b)
    if reason is None:
        return b
    rc = reason_color or (MISS if kind == "disabled" else t["mute"])
    return col(f"Action/{s}", [b, text(reason, LABEL, 500, rc, t)], 6, crossAlign="center")


def keycap(k, t=FLIGHT, on_accent=False):
    """The key that does it, for in-scene prompts."""
    return row(f"Key/{k}", [text(k, LABEL, 700, t["ink"], t)], 0, pad=[2, 8, 2, 8], cornerRadius=6,
               fill="#FFFFFF2E" if on_accent else t["tile"])


def chip(s, color=None, t=FLIGHT, ic=None, solid=False):
    """Quiet pill: neutral unless it is THE state that matters (accent)."""
    color = color or t["mute"]
    fg = "#FFFFFF" if solid else color
    kids = ([icon(ic, fg, 14, 1.4)] if ic else []) + [text(s, LABEL, 600, fg, t)]
    return row(f"Chip/{s}", kids, 6, pad=[4, 10, 4, 10], fill=color if solid else t["tile"], cornerRadius=PILL)


def badge(n, t=FLIGHT):
    """Small circled counter, like the reference's inbox counts."""
    return row(f"Badge/{n}", [text(str(n), 11, 600, t["mute"], t, num=True)], 0, w=22, h=22, mainAlign="center",
               stroke=t["rule2"], strokeWeight=1, strokeAlign="inside", cornerRadius=PILL)


def stat(lbl, value, t=FLIGHT, color=None, size=VALUE, unit=None, name=None):
    """Label set above a tabular value."""
    v = [text(value, size, 600, color or t["ink"], t, num=True)]
    if unit:
        v.append(text(unit, BODY, 500, t["mute"], t))
    return col(name or f"Stat/{lbl}", [label(lbl, t), row("Value", v, 6, crossAlign="baseline")], 2)


def pips(used, total, t=FLIGHT, color=None, size=14):
    color = color or t["accent"]
    cells = [rect(f"Pip{i + 1}", size, size, color if i < used else t["tile"], cornerRadius=4) for i in range(total)]
    return row("Pips", cells, 4)


def kv(k, v, t=FLIGHT, vcolor=None, w=None, bold=False):
    """A ledger line: key left, tabular value right."""
    r = row(f"Line/{k}", [text(k, BODY, 400, t["mute"], t), text(v, BODY, 600 if bold else 500, vcolor or t["ink"], t, num=True)],
            12, mainAlign="spaceBetween")
    return fill_w(r) if w is None else dict(r, width=w, props=dict(r["props"], sizingH="fixed"))


def tab(s, active, t=DOCK):
    """Segment of a pill tab bar: the active one is the white pill."""
    return row(f"Tab/{s}", [text(s, BODY, 600 if active else 500, t["ink"] if active else t["mute"], t)], 0,
               pad=[8, 18, 8, 18], fill=t["rule2"] if active else "none", cornerRadius=PILL)


def tabs_bar(items, active, t=DOCK):
    return row("Tabs", [tab(s, s == active, t) for s in items], 4, pad=4, fill=t["panel2"], cornerRadius=PILL)


# --- backgrounds ----------------------------------------------------------------
def starfield(seed=575, n=140, name="Scene/Starfield"):
    """Deterministic star field so every render matches (seed = the GBZB-575 system)."""
    r = random.Random(seed)
    kids = [rect("Space", W, H, "#040406", 0, 0),
            {"type": "ellipse", "name": "Nebula", "x": -300, "y": -500, "width": 1500, "height": 1100,
             "props": {"fills": [{"type": "radialGradient", "stops": ["#2A1A4A55", "#04040600"]}]}},
            {"type": "ellipse", "name": "Planet", "x": 1180, "y": -760, "width": 1100, "height": 1100,
             "props": {"fills": [{"type": "radialGradient", "stops": ["#221E2A", "#0A090D"]}]}}]
    for i in range(n):
        s = r.choice((1, 1, 1, 2, 2, 3))
        a = r.choice(("66", "99", "CC", "FF"))
        kids.append({"type": "ellipse", "name": f"Star{i}", "x": r.randrange(W), "y": r.randrange(H), "width": s, "height": s,
                     "props": {"fill": "#ECE8F5" + a}})
    return frame(name, kids, x=0, y=0, w=W, h=H, clip=True)


def dock_scene(name="Scene/DockInterior"):
    """Dock interior behind station windows: near-black hall, warm lamp from above, violet light strip at floor level."""
    return frame(name, [
        rect("Hall", W, H, DOCK["bg"], 0, 0),
        {"type": "ellipse", "name": "LampGlow", "x": 360, "y": -640, "width": 1200, "height": 1000,
         "props": {"fills": [{"type": "radialGradient", "stops": ["#FFFFFF10", "#06060800"]}]}},
        {"type": "ellipse", "name": "FloorStrip", "x": 160, "y": 900, "width": 1600, "height": 260,
         "props": {"fills": [{"type": "radialGradient", "stops": [ACCENT + "26", "#06060800"]}]}},
    ], x=0, y=0, w=W, h=H, clip=True)


def scrim(alpha="B3"):
    return rect("Scrim", W, H, "#000000" + alpha, 0, 0)


def screen(name, children, bg=None):
    """A transparent 1920×1080 overlay frame (user rule: no background; the game renders the scene).
    `bg` is accepted for old call sites and ignored; a scrim is dropped too."""
    kids = [c for c in children if c.get("name") != "Scrim"]
    return frame(name, kids, w=W, h=H, clip=True, fill="none")


def at(node, x, y):
    node = dict(node)
    node["x"], node["y"] = x, y
    return node


# --- window shell (dock) -----------------------------------------------------------
def win_btn(name, kind, t):
    return frame(name, [icon(kind, t["mute"])], "horizontal", w=32, h=32, mainAlign="center", crossAlign="center",
                 fill=t["tile"], cornerRadius=PILL)


def win_controls(t, state="normal"):
    """Minimize (restore while minimized) · close. No maximize: user call, too much work per window."""
    first = win_btn("Restore", "restore", t) if state == "min" else win_btn("Minimize", "minus", t)
    return row("WindowControls", [first, win_btn("Close", "cross", t)], 6)


def window(title, dock_name, credits, body, footer, t=DOCK, ic="dock", w=1280, tabs=None, active=None, cargo=None, focused=True,
           state="normal"):
    """state: normal | min (collapsed to its title bar, no tabs or wallet)."""
    if state == "min":
        name = text(f"{dock_name.split(' · ')[0]} · {active}" if tabs else title, BODY, 600, t["ink"], t)
        bar = row("TitleBar", [row("DragHandle", [icon("grip", t["dim"]), name], 10), win_controls(t, "min")], 24,
                  mainAlign="spaceBetween", crossAlign="center")
        return panel(f"Window/{title} (minimized)", [fill_w(bar)], t, 0, (8, 8, 8, 16), radius=PILL, w=420,
                     effects=[{"type": "dropShadow", "color": "#00000080", "offset": [0, 10], "radius": 32}],
                     stroke=t["rule2"], strokeWeight=1, strokeAlign="inside")
    """Floating window: drag by the title bar (grip), close top-right, resize from the bottom-right grip.
    One header line: grip · dock name · tabs · wallet (icons, no labels) · close. Footer: result left, the one primary right.
    `title` is used only when there are no tabs (the active tab already names the screen).
    focused=False: the window behind keeps its content but its chrome and shadow go quiet (no colour change)."""
    dock = dock_name.split(" · ")[0]
    ink = t["ink"] if focused else t["mute"]
    left = row("DragHandle", [icon("grip", t["dim"]), text(dock if tabs else title, VALUE, 600, ink, t)], 10)
    right = row("Right", [wallet_line(credits, cargo, t), win_controls(t, state)], 20)
    head_kids = [left] + ([tabs_bar(tabs, active, t)] if tabs else []) + [right]
    head = row("TitleBar", head_kids, 24, mainAlign="spaceBetween", crossAlign="center")
    foot = fill_w(row("FooterBar", [fill_w(footer)], 0, pad=[14, 16, 14, 20], fill=t["panel2"], cornerRadius=R_CARD))
    grip = fill_w(row("ResizeGrip", [icon("resize", t["dim"])], 0, mainAlign="max", h=16))
    kids = [fill_w(head), fill_w(body), foot, grip]
    shadow = {"type": "dropShadow", "color": "#000000B0" if focused else "#00000060", "offset": [0, 24 if focused else 10], "radius": 64 if focused else 32}
    return panel(f"Window/{title}", kids, t, 20, (20, 24, 10, 24), radius=24, w=w, effects=[shadow],
                 stroke=t["rule2"] if focused else t["rule"], strokeWeight=1, strokeAlign="inside", minWidth=720)


def wallet_line(credits, cargo=None, t=FLIGHT):
    """Credits and cargo as two icon+number pairs; the icons say what they are."""
    kids = []
    if cargo:
        kids.append(row("Cargo", [icon("box", t["mute"]), text(f"{cargo[0]}/{cargo[1]}", BODY, 600, t["ink"], t, num=True)], 6))
    kids.append(row("Credits", [icon("credit", t["mute"]), text(f"{credits} cr", BODY, 600, t["ink"], t, num=True)], 6))
    return row("Wallet", kids, 20)


def center(node, w, approx_h):
    return at(node, (W - w) // 2, max(40, (H - approx_h) // 2))
