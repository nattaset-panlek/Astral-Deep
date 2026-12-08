"""Window menus v2 (BRIEF "Window rules v2"): station services, inventory, overview + context menu, item info, shop.
Numbers from GameplayDesign.md §6; wreck and Lantern Dock distances on the overview are placeholders."""
from kit import screen, at, row, col, frame, fill_w, MISS, W, H
from ui2 import *
from emit import inst
from sample import *


def spacer():
    n = frame("Spacer", [], "vertical")
    n["props"]["sizingV"] = "fill"
    return fill_w(n)


def footer(left, buttons):
    return fill_w(row("Footer", [left or frame("Empty", [], w=1, h=1), row("Actions", buttons, 6)], 0, pad=[8, 10, 10, 10],
                      mainAlign="spaceBetween", crossAlign="center"))


def side(rows, w=190):
    n = col("Index", rows, 0, pad=[6, 0, 6, 0], w=w, fill=C["side"])
    n["props"]["sizingV"] = "fill"
    return n


def main(kids, pad=(10, 10, 0, 10)):
    n = col("Main", kids, 10, pad=list(pad))
    n["props"]["sizingV"] = "fill"
    return fill_w(n)


# --- 1. station services -----------------------------------------------------------------------
def station_window(w=820, h=420):
    index = side([tree_row("Jobs", count=2, selected=True), tree_row("Shop"), tree_row("Cargo hold"), tree_row("Log", count=1)])
    jobs = table([("Job", None, "left"), ("Destination", 170, "left"), ("Reward", 70, "right")],
                 [["Deliver parts", "Rimside Dock", money(REWARD)],
                  [row("Locked", [sym("lock", C["dim"], 14), t("Signal survey", M, 500, C["dim"])], 6), t("Needs scanner", M, 500, MISS), money(SURVEY_REWARD, color=C["dim"])]],
                 sel=0, dim_rows=(1,))
    body = row("Body", [index, main([jobs, spacer(), footer(None, [button("Undock"), button("Accept", primary=True)])])], 0)
    body["props"]["sizingV"] = "fill"
    return window("Lantern Dock", body, w, h)


def station():
    return screen("Windows/Station services", [at(station_window(), 550, 300)])


# --- 2. inventory + context menu -----------------------------------------------------------------
def inventory():
    index = side([tree_row("Ship", kind="ship", expand="open"), tree_row("Cargo hold", depth=1, selected=True),
                  tree_row("Mission parcel", depth=1, muted=True)])
    tools = fill_w(row("Toolbar", [row("Fill", [bar(CARGO_USED, CARGO_CAP, 140), t(f"{CARGO_USED} / {CARGO_CAP}", M, 600)], 10),
                                   row("Right", [search(150), sym("grid", C["ink"]), sym("list", C["dim"])], 8)], 0,
                       mainAlign="spaceBetween", crossAlign="center"))
    grid = row("Grid", [slot("scrap", CARGO["Scrap metal"], "Scrap metal"), slot("core", CARGO["Sensor core"], "Sensor core", selected=True)], 8, crossAlign="min")
    body = row("Body", [index, main([tools, grid, spacer(), footer(t("2 items", M, 500, C["mute"]), [money(CARGO_VALUE)])])], 0)
    body["props"]["sizingV"] = "fill"
    win = window("Inventory", body, 720, 400)
    return screen("Windows/Inventory", [at(win, 560, 300), at(menu(["Show info", "-", "*Sell", "Sell all"]), 960, 440)])


# --- 3. overview + context menu on a space object ------------------------------------------------
def overview():
    cols = [("", 16, "left"), ("Name", None, "left"), ("Distance", 80, "right")]
    rows = [[sym("signal", C["accent"]), "Faint signal", "230 m"],
            [sym("wreck"), "Open wreck", "310 m"],
            [sym("dock"), "Rimside Dock", "460 m"],
            [sym("dock"), "Lantern Dock", "1.8 km"],
            [sym("star"), "Sun", ""]]
    body = col("Body", [table(cols, rows, sel=0)], 0, pad=[0, 0, 8, 0])
    win = window("Overview", body, 380)
    return screen("Windows/Overview", [at(win, 1500, 80),
                                  at(menu(["*Approach", "Set destination", "-", "Show info"]), 1290, 150)])


# --- 4. item info ---------------------------------------------------------------------------------
def info():
    head = row("Head", [frame("Icon", [sym("core", C["ink"], 32, 1.5)], "horizontal", w=64, h=64, mainAlign="center",
                              crossAlign="center", fill=C["slot"]),
                        col("Name", [t("Sensor core", XL, 600), t("Salvage", M, 500, C["mute"])], 2)], 14, pad=[12, 12, 4, 12])
    attrs = table([("Attribute", None, "left"), ("Value", 90, "right")],
                  [["Cargo space", "1"], ["Sell price", money(SELL["Sensor core"], weight=500)], ["Scanner recipe", "1 of 1"]])
    body = col("Body", [head, fill_w(row("TabRow", [tabs(["Description", "Attributes", "Used in"], "Attributes")], 0, pad=[0, 12, 0, 12])),
                        fill_w(col("Attrs", [attrs], 0, pad=[0, 12, 12, 12]))], 10)
    win = window("Information", body, 420)
    return screen("Windows/Item info", [at(win, 750, 280)])


# --- 5. shop ----------------------------------------------------------------------------------------
def shop():
    index = side([tree_row("Modules", expand="open"), tree_row("Scanner", depth=1, selected=True)], 170)
    recipe = table([("Assemble", None, "left"), ("", 60, "right")],
                   [[k, f"{min(CARGO[k], n)} / {n}"] for k, n in RECIPE.items()] + [["Workshop fee", money(WORKSHOP_FEE, weight=500)]])
    detail = main([row("Head", [frame("Icon", [sym("scanner", C["ink"], 32, 1.5)], "horizontal", w=56, h=56, mainAlign="center",
                                      crossAlign="center", fill=C["slot"]),
                                col("Name", [t("Scanner", L, 600), t("Reads faint signals", M, 500, C["mute"])], 2)], 12),
                   recipe, spacer(),
                   footer(row("Short", [money(SHORT_TO_BUY, weight=500, color=MISS), t("short", M, 500, MISS)], 4),
                          [button("Buy", disabled=True, amount=SCANNER_PRICE), button("Assemble", primary=True)])])
    body = row("Body", [index, detail], 0)
    body["props"]["sizingV"] = "fill"
    win = window("Shop", body, 700, 380)
    return screen("Windows/Shop", [at(win, 610, 330)])



# --- 6. settings: Interface page (the ship readout pin lives here) ---------------------------------------
def setting(name, choices, active):
    """One setting: name left, choices right as a segmented row of Tab instances (square, no pill)."""
    segs = [inst("C_Tab", set={"State": "Active" if c == active else "Default", "Label": c},
                  **({"fill": C["sel"]} if c == active else {})) for c in choices]
    return fill_w(row(f"Setting/{name}", [t(name, M, 500), row("Choices", segs, 0, fill=C["field"])], 0, pad=[4, 0, 4, 0],
                      mainAlign="spaceBetween", crossAlign="center"))


def settings():
    index = side([tree_row("Display"), tree_row("Audio"), tree_row("Controls"), tree_row("Interface", selected=True)], 170)
    page = main([setting("Ship readout", ["On input", "Always"], "Always")], pad=(14, 16, 14, 16))
    body = row("Body", [index, page], 0)
    body["props"]["sizingV"] = "fill"
    return screen("Windows/Settings", [at(window("Settings", body, 560, 300), 680, 390)])


def game_menu(state="", active="Resume", saved="14:32"):
    """Esc with nothing left to close or cancel (user, 2026-12-07). Save game's note is when the last save was."""
    items = [("Resume", ""), ("Save game", saved), ("Settings", ""), ("Main menu", ""), ("Quit", "")]
    body = col("Body", [menu_entry(s, n, s == active) for s, n in items], 2, pad=[8, 8, 8, 8])
    return screen(f"Windows/Game menu{state}", [at(window("Menu", body, 320), 800, 400)])


P = "04 Windows"
SCREENS = [(P, f) for f in (station, inventory, overview, info, shop, settings, game_menu,
                            lambda: game_menu(", saved", "Save game", "Saved"))]
