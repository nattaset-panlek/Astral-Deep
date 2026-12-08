"""Window kit v2 (helpers return component instances; mains are built in symbols.py / components.py): app-like game windows (ref. the EVE Online window system, own identity). BRIEF.md "Window rules v2".

No side lines or underlines, no pills, no icon tiles, no hero numbers, no helper notes. Square corners. An input is a Key icon + verb (hint), never "[G] Verb" text.
Surfaces separate by tone only; the one accent marks selection and the primary action. A value with a unit has no label.
"""
from kit import frame, row, col, fill_w, rect, W, H, ACCENT, MISS
from emit import inst, ref

FONT = "Bai Jamjuree"
S, M, L, XL = 12, 13, 15, 18            # caption, body, window title / item name, info title
C = dict(
    win="#141417", head="#1A1A1E", side="#111114", field="#0C0C0E", row="#18181C", hover="#FFFFFF08",
    slot="#1D1D22", sel=ACCENT + "38", ink="#E9E9EC", mute="#9A9AA4", dim="#5E5E68", accent=ACCENT, btn="#26262C",
)


def t(s, size=M, weight=500, color=None, align=None, width=None, name=None):
    p = {"fontFamily": FONT, "fontSize": size, "fontWeight": weight, "fill": color or C["ink"], "lineHeight": "130%"}
    n = {"type": "text", "text": s, "props": p}
    if align:
        p["textAlign"] = align
    if width:
        n["width"], p["textAutoResize"] = width, "height"
    if name:
        n["name"] = name
    return n


# --- symbols: 16 grid (overview, tree, controls) and 32 grid (items) --------------------------
# Shape is the category: chevron = ship, circle = celestial, square = structure, diamond = object.
SYM = {
    # ships
    "ship": "M8 1.5 L12.5 14 L8 11 L3.5 14 Z",
    "shuttle": "M8 4.5 L11.5 12 L4.5 12 Z",
    "hauler": "M8 2 L13.5 13.5 L2.5 13.5 Z M5 10 L11 10",
    "scout": "M8 1 L11 14 L8 12 L5 14 Z",
    "salvager": "M8 2 L13.5 13.5 L2.5 13.5 Z M8 7 L8 13.5",
    # celestials
    "star": "M8 4.5 A3.5 3.5 0 1 0 8 11.5 A3.5 3.5 0 1 0 8 4.5 M8 0.5 L8 2.5 M8 13.5 L8 15.5 M0.5 8 L2.5 8 M13.5 8 L15.5 8",
    "planet": "M8 3.5 A4.5 4.5 0 1 0 8 12.5 A4.5 4.5 0 1 0 8 3.5 M1 10.5 L15 5.5",
    "moon": "M8 5 A3 3 0 1 0 8 11 A3 3 0 1 0 8 5",
    "belt": "M2 11.5 L2.01 11.5 M4.8 8.3 L4.81 8.3 M8 7 L8.01 7 M11.2 8.3 L11.21 8.3 M14 11.5 L14.01 11.5",
    # structures
    "dock": "M2.5 2.5 L13.5 2.5 L13.5 13.5 L2.5 13.5 Z M6.5 13.5 L6.5 9.5 L9.5 9.5 L9.5 13.5",
    "relay": "M4 7 L12 7 L12 14 L4 14 Z M8 7 L8 1.5 M5.5 3.5 L10.5 3.5",
    "outpost": "M2.5 2.5 L13.5 2.5 L13.5 13.5 L2.5 13.5 Z M6 6 L10 6 L10 10 L6 10 Z",
    # objects
    "signal": "M8 1.5 L14.5 8 L8 14.5 L1.5 8 Z M8 8 L8.01 8",
    "wreck": "M8 1.5 L10.5 4 M12 5.5 L14.5 8 L8 14.5 L1.5 8 L5.5 4",
    "container": "M8 1.5 L14.5 8 L8 14.5 L1.5 8 Z M1.5 8 L14.5 8",
    "waypoint": "M8 4.5 L11.5 8 L8 11.5 L4.5 8 Z",
    "jump": "M6 2.5 L1.5 8 L6 13.5 M10 2.5 L14.5 8 L10 13.5 M8 6.5 L9.5 8 L8 9.5 L6.5 8 Z",
    # interface
    "open": "M4 6 L12 6 L8 11 Z", "closed": "M6 4 L11 8 L6 12 Z",
    "folder": "M2 4 L6 4 L7.5 5.5 L14 5.5 L14 12.5 L2 12.5 Z",
    "search": "M7 3 A4 4 0 1 0 7 11 A4 4 0 1 0 7 3 M10 10 L13.5 13.5",
    "filter": "M2 3 L14 3 L9.5 8.5 L9.5 13 L6.5 11.5 L6.5 8.5 Z",
    "orbit": "M13 8 A5 5 0 1 1 10.5 3.7 M10.5 3.7 L13.2 3.4 M10.5 3.7 L11.2 6.3",
    "through": "M2 8 L14 8 M11 5 L14 8 L11 11 M6 5.5 L6 10.5",
    "restore": "M4 6.5 L10 6.5 L10 12 L4 12 Z M6.5 6.5 L6.5 4 L12 4 L12 9.5 L10 9.5",
    # currency marks (options; "credit" is the one in use)
    "credit": "M12 4 L6 4 L4 6 L4 10 L6 12 L12 12 M8 2 L8 4 M8 12 L8 14",
    "credit_b": "M12 4.5 A5.3 5.3 0 1 0 12 11.5 M8 2 L8 14",
    "credit_c": "M8 2.5 A5.5 5.5 0 1 0 8 13.5 A5.5 5.5 0 1 0 8 2.5 M5.5 8 L10.5 8",
    "min": "M4 8 L12 8", "close": "M4.5 4.5 L11.5 11.5 M11.5 4.5 L4.5 11.5",
    "sortdown": "M5 6 L11 6 L8 10 Z", "lock": "M4.5 7.5 L11.5 7.5 L11.5 13.5 L4.5 13.5 Z M6 7.5 L6 5 C6 2.5 10 2.5 10 5 L10 7.5",
    "grid": "M2.5 2.5 L6.5 2.5 L6.5 6.5 L2.5 6.5 Z M9.5 2.5 L13.5 2.5 L13.5 6.5 L9.5 6.5 Z M2.5 9.5 L6.5 9.5 L6.5 13.5 L2.5 13.5 Z M9.5 9.5 L13.5 9.5 L13.5 13.5 L9.5 13.5 Z",
    "list": "M2.5 4 L13.5 4 M2.5 8 L13.5 8 M2.5 12 L13.5 12",
}
FILLED = {"open", "closed", "sortdown", "waypoint"}
ITEM = {  # 32 grid
    "scrap": "M5 23 L11 10 L15 16 L20 7 L27 23 Z M9 27 L23 27",
    "core": "M16 4.5 L26 10.25 L26 21.75 L16 27.5 L6 21.75 L6 10.25 Z M16 12 A4 4 0 1 0 16 20 A4 4 0 1 0 16 12",
    "parts": "M5 11 L16 5 L27 11 L27 22 L16 28 L5 22 Z M5 11 L16 17 L27 11 M16 17 L16 28",
    "scanner": "M9 27 L23 27 M16 27 L16 20 M5 11 A11 9 0 0 0 27 11 Z M16 11 L22 5 M22 5 L22.01 5",
    "report": "M9 4 L20 4 L25 9 L25 28 L9 28 Z M20 4 L20 9 L25 9 M13 15 L21 15 M13 19 L21 19 M13 23 L18 23",
}


def native(kind):
    return 16 if kind in SYM else 32


def default_color(kind):
    return C["mute"] if kind in SYM else C["ink"]


def sym_main(kind):
    """The main component of a symbol: one vector named Glyph that scales with the instance (scale constraints)."""
    filled, color, s = kind in FILLED, default_color(kind), native(kind)
    v = {"type": "vector", "name": "Glyph", "path": SYM.get(kind) or ITEM[kind],
         "props": {"fill": color if filled else "none", "stroke": "none" if filled else color,
                   "strokeWeight": 1.25 if kind in SYM else 1.5, "strokeCap": "round", "strokeJoin": "round",
                   "constraints": {"horizontal": "scale", "vertical": "scale"}}}
    return {"type": "component", "name": f"Symbol/{kind}", "width": s, "height": s, "props": {"fill": "none"},
            "children": [v], "ref": f"sym_{kind}"}


def sym(kind, color=None, size=None, weight=None, scale=1):
    """An instance of the symbol. color overrides the glyph; size resizes (path scales, stroke stays); scale scales both.
    weight is ignored: the main's stroke is the one weight (kept in the signature for old call sites)."""
    over = []
    if color and color != default_color(kind):
        over = [("Glyph", {"fill" if kind in FILLED else "stroke": color})]
    props = {"width": size, "height": size} if scale == 1 and size and size != native(kind) else {}
    return inst(f"sym_{kind}", over=over, scale=scale if scale != 1 else None, **props)


def amount_text(n):
    """1,234 · 12K · 1.5M · 2M (from Aura Fishing's coins()): long balances stay short in tight rows."""
    if n >= 1_000_000:
        return f"{n / 1_000_000:.{0 if n % 1_000_000 == 0 else 1}f}M"
    if n >= 10_000:
        return f"{round(n / 1000)}K"
    return f"{n:,}"


assert [amount_text(n) for n in (70, 1234, 12_400, 1_500_000, 2_000_000)] == ["70", "1,234", "12K", "1.5M", "2M"]


def money(amount, size=M, weight=600, color=None):
    """Currency component: the credit mark then the number. Never a "cr" suffix or the word Credits next to it."""
    over = [("Glyph", {"stroke": color}), ("Amount", {"fill": color})] if color else []
    if weight != 600:
        over.append(("Amount", {"fontWeight": weight}))
    return inst("C_Currency", set={"Amount": amount_text(amount)}, over=over)


# --- input keys (user pick: B Tone) ----------------------------------------------------------
KEY = 20  # key height; one letter = square
MOUSE = {"LMB": "Left", "MMB": "Middle", "RMB": "Right"}


def key(k, state="Default"):
    """k: the key's name (G, Esc, 1) or LMB / MMB / RMB. Pressed = held or the active choice; Disabled = not available."""
    if k in MOUSE:
        return inst("C_Mouse", name=f"Key/{k}", set={"Button": MOUSE[k]})
    return inst("C_Key", name=f"Key/{k}", set={"State": state, "Label": k})


def hint(k, label, state="Default"):
    """The one way to show an input anywhere: key icon, 8 px, verb."""
    return row(f"Hint/{label}", [key(k, state), t(label, M, 500, C["dim"] if state == "Disabled" else C["ink"])], 8)


# --- controls -------------------------------------------------------------------------------
def button(s, primary=False, disabled=False, amount=None):
    if amount is None:
        return inst("C_Button", set={"State": "Disabled" if disabled else "Primary" if primary else "Secondary", "Label": s})
    dim = [("Label", {"fill": C["dim"]}), ("Glyph", {"stroke": C["dim"]}), ("Amount", {"fill": C["dim"]})] if disabled else []
    return inst("C_PriceButton", set={"Label": s, "Amount": amount_text(amount)}, over=dim)


def search(w=180):
    return inst("C_Search", width=w)


def tabs(items, active):
    return row("Tabs", [inst("C_Tab", set={"State": "Active" if s == active else "Default", "Label": s}) for s in items], 0)


def bar(used, total, w=160):
    fill_w_px = int(w * used / total)
    return frame("Capacity", [rect("Used", fill_w_px, 4, C["accent"])], "horizontal", w=w, h=4, fill=C["slot"])


def tree_row(label, depth=0, kind=None, expand=None, count=None, selected=False, muted=False):
    kids = [frame("Indent", [], w=4 + depth * 14, h=1)]
    kids.append(sym(expand, C["mute"], 12) if expand else frame("NoExpand", [], w=12, h=12))
    if kind:
        kids.append(sym(kind, C["accent"] if selected else C["mute"]))
    kids.append(t(label, M, 600 if selected else 500, C["dim"] if muted else C["ink"]))
    if count is not None:
        kids.append(t(f"({count})", M, 400, C["mute"]))
    return fill_w(row(f"Tree/{label}", kids, 6, pad=[5, 8, 5, 0], fill=C["sel"] if selected else "none"))


def table(cols, rows, sel=None, dim_rows=()):
    """cols: [(title, width or None for fill, align)]; rows: list of cell lists (str or node)."""
    def cell(v, w, align, color, weight=500):
        n = v if isinstance(v, dict) else t(v, M, weight, color, align=align)
        box = frame("Cell", [n], "horizontal", w=w, mainAlign="max" if align == "right" else "min", crossAlign="center")
        if w is None:
            fill_w(box)
        return box
    head = fill_w(row("Header", [cell(c[0], c[1], c[2], C["mute"]) for c in cols], 12, pad=[6, 10, 6, 10],
                      **{"fill": C["row"]}))
    body = []
    for i, r in enumerate(rows):
        color = C["dim"] if i in dim_rows else C["ink"]
        body.append(fill_w(row(f"Row{i + 1}", [cell(v, c[1], c[2], color) for v, c in zip(r, cols)], 12, pad=[6, 10, 6, 10],
                               fill=C["sel"] if i == sel else "none")))
    return fill_w(col("Table", [head] + body, 0))


def slot(kind, qty, name, selected=False):
    return inst("C_ItemSlot", set={"State": "Selected" if selected else "Default", "Qty": str(qty), "Name": name,
                                   "Icon": ref(f"sym_{kind}")})


def empty_slot():
    return col("Item/empty", [frame("Slot", [], w=72, h=72, fill=C["side"])], 4, w=72)


def menu(items):
    """Context menu instance. items: labels; '-' is a separator (a gap, not a line); a leading '*' is the hovered item."""
    kids = [inst("C_MenuSep", sizingH="fill") if s == "-" else
            inst("C_MenuItem", set={"State": "Hover" if s.startswith("*") else "Default", "Label": s.lstrip("*")}, sizingH="fill")
            for s in items]
    return inst("C_ContextMenu", slot=("Items", kids))


# --- window ---------------------------------------------------------------------------------
def window(title, body, w, h=None):
    """Window template instance: Title, size, and the body in its Content slot. No h = the height hugs the content."""
    b = fill_w(body)
    if h:
        b["props"]["sizingV"] = "fill"
        return inst("C_Window", name=f"Window/{title}", set={"Title": title}, slot=("Content", [b]), width=w, height=h)
    return inst("C_Window", name=f"Window/{title}", set={"Title": title}, slot=("Content", [b]),
                over=[("Content", {"sizingV": "hug"})], width=w, sizingV="hug")


def panel(title, body, w=360):
    """Docked panel (station pages): no title bar controls, it doesn't move. Title + body in the Content slot."""
    return inst("C_Panel", name=f"Panel/{title}", set={"Title": title}, slot=("Content", [fill_w(body)]), width=w)


# The Loading component's loop: every page that shows an instance needs this timeline
LOADING_LOOP = {"duration": 1600, "fps": 60, "loop": True}


def loading_icon(size=16):
    """The Signal symbol, pinging (16, 48 or 96). For waits with no known length; when progress is known, use the bar."""
    return inst("C_Loading", set={"Size": str(size)})


# --- before play ----------------------------------------------------------------------------
SLIDER = 240  # track width


def menu_entry(s, note="", hover=False):
    return inst("C_MenuEntry", name=f"Entry/{s}", set={"State": "Hover" if hover else "Default", "Label": s, "Note": note}, sizingH="fill")


def text_field(value, focused=False):
    return inst("C_TextField", set={"State": "Focused" if focused else "Default", "Value": value})


def dropdown(value):
    return inst("C_Dropdown", set={"Value": value})


def slider(v):
    """v: 0 to 100."""
    return inst("C_Slider", set={"Value": str(v)}, over=[("Level", {"width": max(1, min(round(SLIDER * v / 100), SLIDER - 6))})])


def ship_card(name, role, cruise, warp, picture, selected=False):
    return inst("C_ShipCard", name=f"Ship card/{name}", slot=("Picture", [picture]),
                set={"State": "Selected" if selected else "Default", "Name": name, "Role": role, "Cruise": cruise, "Warp": warp})
