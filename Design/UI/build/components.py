"""Component library (page 02). Every window, menu and HUD panel is built from instances of these (ui2 helpers), so a change
to a main here reaches every screen. Refs (C_*) are global in the build script; symbols (sym_*) come from page 01.

Window: Title, any size, its body in the Content slot; State=Minimized collapses it to the title bar.
Context menu: Menu item / Menu separator instances in its Items slot. Item slot: Qty, Name, Icon (instance swap)."""
from kit import frame, row, col, fill_w, rect, W, H
from ui2 import *
from emit import emit, ref, inst

GAP = 160
LAYER = {"text": "text", "instanceSwap": "instance"}  # node.find matches names by substring: filter by type


def label(s, parent, x, y, steps):
    steps += emit(dict(t(s, S, 600, C["dim"]), x=x, y=y), parent)


def main(node, name, r, parent, x, y, steps, props=()):
    """Emit one main component and add its properties: props = [(layer, property, type)]."""
    node.update(type="component", name=name, ref=r, x=x, y=y)
    steps += emit(node, parent)
    for layer, prop, kind in props:
        f = f"{r}_{layer}"
        steps.append({"command": "node.find", "params": {"root": ref(r), "name": layer, "type": LAYER[kind]}, "as": f})
        steps.append({"command": "component.addProperty", "params": {"id": ref(r), "name": prop, "type": kind, "layer": ref(f, "ids/0")}})


def variant_set(name, r, variants, parent, x, y, dx, dy, steps, props=(), axis="State"):
    """variants: [(state, node)]. Mains named <axis>=<state>, combined into set `r`; props bound in every variant."""
    vrefs = []
    for i, (state, node) in enumerate(variants):
        vr = f"{r}_{state}"
        node.update(type="component", name=f"{axis}={state}", ref=vr, x=x + i * dx, y=y + i * dy)
        steps += emit(node, parent)
        vrefs.append(vr)
    steps.append({"command": "component.combineVariants", "params": {"ids": [ref(v) for v in vrefs]}, "as": r})
    steps.append({"command": "node.set", "params": {"ids": [ref(r)], "name": name}})
    for layer, prop, kind in props:
        for i, vr in enumerate(vrefs):
            f = f"{vr}_{layer}"
            steps.append({"command": "node.find", "params": {"root": ref(vr), "name": layer, "type": LAYER[kind]}, "as": f})
            if i == 0:
                steps.append({"command": "component.addProperty", "params": {"id": ref(r), "name": prop, "type": kind, "layer": ref(f, "ids/0")}})
            else:
                steps.append({"command": "component.bindProperty", "params": {"layer": ref(f, "ids/0"), "property": prop}})


# --- mains ---------------------------------------------------------------------------------------------
def title_bar(controls):
    return fill_w(row("TitleBar", [t("Window", M, 600, name="Title"), row("Controls", [sym(k) for k in controls], 10)],
                      0, pad=[0, 10, 0, 12], h=30, mainAlign="spaceBetween", crossAlign="center", fill=C["head"]))


def window_focused():
    content = fill_w(col("Content", [], 0))
    content["props"]["sizingV"] = "fill"
    return col("w", [title_bar(["min", "close"]), content], 0, w=640, h=400, fill=C["win"], clip=True)  # no shadow: user call


def window_minimized():
    return col("w", [title_bar(["restore", "close"])], 0, w=320, h=30, fill=C["win"])


def menu_item(state):
    color = C["dim"] if state == "Disabled" else C["ink"]
    return row("m", [t("Menu item", M, 500, color, name="Label")], 0, pad=[5, 14, 5, 14], w=200,
               fill=C["sel"] if state == "Hover" else "none")


def button_main(state):
    fg = {"Primary": "#FFFFFF", "Secondary": C["ink"], "Disabled": C["dim"]}[state]
    return row("b", [t("Button", M, 600, fg, name="Label")], 0, pad=[7, 16, 7, 16], mainAlign="center",
               fill=C["accent"] if state == "Primary" else C["btn"])


def currency_row(name="Amount"):
    return row("Money", [sym("credit", size=14), t("70", M, 600, name=name)], 3)


def tab_main(state):
    on = state == "Active"
    return row("tab", [t("Tab", M, 600 if on else 500, C["ink"] if on else C["mute"], name="Label")], 0, pad=[7, 12, 7, 12],
               fill=C["row"] if on else "none")


def item_slot(state):
    qty = t("2", S, 600, C["ink"], name="Qty")
    qty.update(x=52, y=50, width=14)
    qty["props"].update(absolute=True, textAlign="right")
    tile = frame("Slot", [inst("sym_scrap", name="Icon"), qty], "horizontal", w=72, h=72, mainAlign="center",
                 crossAlign="center", fill=C["sel"] if state == "Selected" else C["slot"])
    return col("slot", [tile, t("Scrap metal", S, 500, C["ink"], align="center", width=72, name="Name")], 4, w=72)


def key_main(state):
    face, ink = {"Default": ("#FFFFFF2E", C["ink"]), "Pressed": (C["accent"], "#FFFFFF"), "Disabled": ("#FFFFFF12", C["dim"])}[state]
    return row("k", [t("G", S, 700, ink, name="Label")], 0, pad=[0, 5, 0, 5], h=KEY, mainAlign="center", fill=face, minWidth=KEY)


def mouse_main(button):
    """14x20: the button to press is solid, the rest is the key tone."""
    a, b = (4, 10) if button == "Middle" else (6.5, 7.5)
    parts = [("Left", f"M2 0 L{a} 0 L{a} 8 L0 8 L0 2 Z"), ("Right", f"M{b} 0 L12 0 L14 2 L14 8 L{b} 8 Z"),
             ("Body", "M0 9 L14 9 L14 18 L12 20 L2 20 L0 18 Z")]
    if button == "Middle":
        parts.append(("Middle", "M5 0 L9 0 L9 8 L5 8 Z"))
    return frame("m", [{"type": "vector", "name": n, "path": p, "x": 0, "y": 0,
                        "props": {"fill": C["ink"] if n == button else "#FFFFFF2E"}} for n, p in parts], w=14, h=KEY)


def key_set(lib, steps):
    """Its own function so it can be added to the live library without rebuilding the rest."""
    label("Key  ·  Label, width hugs", lib, 1400, 240, steps)
    variant_set("Key", "C_Key", [(s, key_main(s)) for s in ("Default", "Pressed", "Disabled")], lib, 1400, 290, 50, 0, steps,
                [("Label", "Label", "text")])
    label("Mouse", lib, 1600, 240, steps)
    variant_set("Mouse", "C_Mouse", [(s, mouse_main(s)) for s in ("Left", "Middle", "Right")], lib, 1600, 290, 40, 0, steps,
                axis="Button")


def loading_main(size):
    """Symbol/signal in two parts: the outline and dot stay, the ping grows out of the dot and fades at the outline."""
    k, end = size / 16, LOADING_LOOP["duration"]

    def diamond(name, r, color, filled=False):
        pts = ((8, 8 - r), (8 + r, 8), (8, 8 + r), (8 - r, 8))
        return {"type": "vector", "name": name, "path": "M" + " L".join(f"{x * k:g} {y * k:g}" for x, y in pts) + " Z",
                "props": {"fill": color if filled else "none", "stroke": "none" if filled else color,
                          "strokeWeight": round(1.25 * k ** .7, 2), "strokeCap": "round", "strokeJoin": "round"}}

    def track(prop, kind, start, stop, easing):
        v = lambda x: {kind: {"x": x, "y": x} if kind == "Vec2" else x}
        return {"property": prop, "keys": [{"time_ms": 0, "value": v(start), "easing": easing}, {"time_ms": 1200, "value": v(stop), "easing": "Hold"},
                                           {"time_ms": end, "value": v(stop), "easing": "Hold"}]}
    ping = diamond("Ping", 3.25, C["accent"])
    ping["motion"] = ({"tracks": [track("Scale", "Vec2", .3, 2, "EaseOut"), track("Opacity", "Scalar", 1, 0, "Linear")]}, LOADING_LOOP)
    return frame("l", [diamond("Outline", 6.5, C["ink"]), diamond("Dot", 1, C["accent"], True), ping], w=size, h=size)


def loading_set(lib, steps):
    label("Loading", lib, 1400, 350, steps)
    variant_set("Loading", "C_Loading", [(str(s), loading_main(s)) for s in (16, 48, 96)], lib, 1400, 400, 110, 0, steps, axis="Size")


# before play (page 06)
def menu_entry_main(state):
    on = state == "Hover"
    return row("e", [t("Menu entry", XL, 600 if on else 500, name="Label"), t("Note", M, 500, C["mute"], name="Note")], 0,
               pad=[10, 16, 10, 16], w=320, mainAlign="spaceBetween", fill=C["sel"] if on else "none")


def text_field_main(state):
    caret = [rect("Caret", 1, 18, C["accent"])] if state == "Focused" else []
    return row("f", [t("Text", L, 500, name="Value")] + caret, 2, pad=[8, 10, 8, 10], w=332, fill=C["field"])


def slider_main():
    """The handle and the rest of the track follow Level's width, so an instance sets only that and Value."""
    rest = fill_w(rect("Rest", 114, 4, C["slot"]))
    track = row("Track", [rect("Level", 120, 4, C["accent"]), rect("Handle", 6, 16, C["ink"]), rest], 0, w=SLIDER, h=16)
    return row("s", [track, t("50", M, 600, align="right", width=28, name="Value")], 12)


def ship_card_main(state):
    pic = frame("Picture", [], "horizontal", w=332, h=200, mainAlign="center", crossAlign="center")
    text = col("Text", [t("Ship", L, 600, name="Name"), t("Role", M, 500, C["mute"], name="Role"),
                        row("Speeds", [t("300 m/s", M, 600, name="Cruise"), t("3.0 AU/s", M, 600, name="Warp")], 16, pad=[6, 0, 0, 0])],
               2, pad=[0, 16, 16, 16])
    return col("c", [pic, text], 0, w=332, fill=C["sel"] if state == "Selected" else C["slot"])


def start_set(lib, steps):
    text = lambda *names: [(n, n, "text") for n in names]
    label("Ship card  ·  Name, Role, Cruise, Warp, Picture slot", lib, 60, 680, steps)
    variant_set("Ship card", "C_ShipCard", [(s, ship_card_main(s)) for s in ("Default", "Selected")], lib, 60, 730, 352, 0, steps,
                text("Name", "Role", "Cruise", "Warp"))
    for s in ("Default", "Selected"):
        f = f"ship_picture_{s}"
        steps.append({"command": "node.find", "params": {"root": ref(f"C_ShipCard_{s}"), "name": "Picture"}, "as": f})
        steps.append({"command": "component.makeSlot", "params": {"id": ref(f, "ids/0"), "name": "Picture"}} if s == "Default" else
                     {"command": "component.bindProperty", "params": {"layer": ref(f, "ids/0"), "property": "Picture"}})
    label("Menu entry  ·  Label, Note", lib, 800, 680, steps)
    variant_set("Menu entry", "C_MenuEntry", [(s, menu_entry_main(s)) for s in ("Default", "Hover")], lib, 800, 730, 0, 60, steps,
                text("Label", "Note"))
    label("Text field  ·  Value", lib, 1200, 680, steps)
    variant_set("Text field", "C_TextField", [(s, text_field_main(s)) for s in ("Default", "Focused")], lib, 1200, 730, 0, 56, steps,
                text("Value"))
    label("Dropdown  ·  Value", lib, 1600, 680, steps)
    main(row("d", [t("Option", M, 500, name="Value"), sym("open", C["mute"], 12)], 10, pad=[7, 10, 7, 12], fill=C["field"]),
         "Dropdown", "C_Dropdown", lib, 1600, 710, steps, text("Value"))
    label("Slider  ·  Value, width of Level", lib, 1600, 770, steps)
    main(slider_main(), "Slider", "C_Slider", lib, 1600, 800, steps, text("Value"))


# --- page ---------------------------------------------------------------------------------------------
def library():
    steps = []
    steps += emit(dict(frame("Components/Library", [], w=W, h=H), ref="lib", x=0, y=0))
    lib = ref("lib")

    label("Window  ·  Title, any size, Content slot", lib, 60, 20, steps)
    variant_set("Window", "C_Window", [("Focused", window_focused()), ("Minimized", window_minimized())], lib, 60, 80, 0, 440,
                steps, [("Title", "Title", "text")])
    steps.append({"command": "node.find", "params": {"root": ref("C_Window_Focused"), "name": "Content"}, "as": "win_content"})
    steps.append({"command": "component.makeSlot", "params": {"id": ref("win_content", "ids/0"), "name": "Content"}})

    label("Menu item", lib, 800, 20, steps)
    variant_set("Menu item", "C_MenuItem", [(s, menu_item(s)) for s in ("Default", "Hover", "Disabled")], lib, 800, 80, 0, 40,
                steps, [("Label", "Label", "text")])
    label("Menu separator", lib, 800, 230, steps)
    main(frame("sep", [], w=200, h=6), "Menu separator", "C_MenuSep", lib, 800, 256, steps)
    label("Context menu  ·  Items slot", lib, 800, 300, steps)
    main(col("cm", [fill_w(col("Items", [], 0))], 0, pad=[4, 0, 4, 0], w=200, fill=C["head"]), "Context menu", "C_ContextMenu",
         lib, 800, 330, steps)
    steps.append({"command": "node.find", "params": {"root": ref("C_ContextMenu"), "name": "Items"}, "as": "cm_items"})
    steps.append({"command": "component.makeSlot", "params": {"id": ref("cm_items", "ids/0"), "name": "Items"}})

    label("Button", lib, 1100, 20, steps)
    variant_set("Button", "C_Button", [(s, button_main(s)) for s in ("Primary", "Secondary", "Disabled")], lib, 1100, 80, 110, 0,
                steps, [("Label", "Label", "text")])
    label("Price button", lib, 1100, 140, steps)
    main(row("pb", [t("Buy", M, 600, name="Label"), currency_row()], 8, pad=[7, 16, 7, 16], mainAlign="center", fill=C["btn"]),
         "Price button", "C_PriceButton", lib, 1100, 166, steps, [("Label", "Label", "text"), ("Amount", "Amount", "text")])
    label("Currency  ·  mark + amount, no suffix", lib, 1100, 226, steps)
    main(currency_row(), "Currency", "C_Currency", lib, 1100, 252, steps, [("Amount", "Amount", "text")])
    label("Tab", lib, 1100, 300, steps)
    variant_set("Tab", "C_Tab", [(s, tab_main(s)) for s in ("Active", "Default")], lib, 1100, 350, 100, 0, steps,
                [("Label", "Label", "text")])
    label("Search", lib, 1100, 410, steps)
    main(row("se", [sym("search", C["dim"], 14), t("Search", M, 400, C["dim"])], 6, pad=[5, 8, 5, 8], fill=C["field"], w=180),
         "Search", "C_Search", lib, 1100, 436, steps)
    label("Item slot  ·  Qty, Name, Icon", lib, 1100, 490, steps)
    variant_set("Item slot", "C_ItemSlot", [(s, item_slot(s)) for s in ("Default", "Selected")], lib, 1100, 540, 90, 0, steps,
                [("Qty", "Qty", "text"), ("Name", "Name", "text"), ("Icon", "Icon", "instanceSwap")])

    label("Panel  ·  Title, Content slot (docked: station pages)", lib, 1400, 20, steps)
    content = fill_w(col("Content", [], 0))
    main(col("pn", [fill_w(row("Head", [t("Panel", L, 600, name="Title")], 0, pad=[12, 14, 8, 14])), content], 0, w=360,
             fill=C["win"]), "Panel", "C_Panel", lib, 1400, 50, steps, [("Title", "Title", "text")])
    steps.append({"command": "node.find", "params": {"root": ref("C_Panel"), "name": "Content"}, "as": "pn_content"})
    steps.append({"command": "component.makeSlot", "params": {"id": ref("pn_content", "ids/0"), "name": "Content"}})

    key_set(lib, steps)
    loading_set(lib, steps)
    start_set(lib, steps)

    # --- usage: what the mains look like as instances ---------------------------------------------------
    steps += emit(dict(frame("Components/Usage", [], w=W, h=H), ref="use", x=W + GAP, y=0))
    use = ref("use")
    for node in (
        dict(menu(["*Approach", "Set destination", "-", "Show info"]), x=120, y=120),
        dict(inst("C_Window", set={"State": "Minimized", "Title": "Lantern Dock"}), x=120, y=320),
        dict(row("Buttons", [button("Accept", primary=True), button("Undock"), button("Buy", disabled=True, amount=180)], 8), x=120, y=400),
        dict(row("Slots", [slot("scrap", 2, "Scrap metal"), slot("core", 1, "Sensor core", selected=True)], 8), x=120, y=460),
    ):
        steps += emit(node, use)
    return steps


COMMANDS = [("02 Components", library)]
