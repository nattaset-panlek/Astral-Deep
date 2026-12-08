"""Before play (page 06): main menu, new game, load game, settings, loading.
Saves are automatic (tasks.md 0.4.3: dock, transaction, jump, charter), one per pilot, plus Save game in the game menu (windows2.py), so no
overwrite prompt. Starter ships: Docs/Art/Ship_Concept_Prompts.md §1; speeds from the Ship_S0x prefabs.
Pilot names, play times and dates are placeholders. The ship behind the menu is the one in the latest save."""
import os
from kit import screen, at, row, col, frame, fill_w, rect, W, H, MISS
from ui2 import *
from emit import image
from sample import BALANCE
from windows2 import spacer, footer, side, main, setting

RENDERS = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Renders")
SHIPS = [("Lantern", "Lantern", "Balanced", "300 m/s", "3.0 AU/s", (1152, 588)),
         ("Mule", "Mule-IV", "Salvage and cargo", "240 m/s", "2.5 AU/s", (1156, 640)),
         ("Sparrow", "Sparrow-7", "Survey and stealth", "360 m/s", "3.5 AU/s", (1159, 659))]
MENU_X, MENU_W = 160, 320
WIN_X = 700


def ship_image(i, w):
    key, *_, (iw, ih) = SHIPS[i]
    return image(os.path.join(RENDERS, f"Ship_{key}_crop.png"), w, round(w * ih / iw), name=f"Ship/{key}")


def fill_v(n):
    n["props"]["sizingV"] = "fill"
    return n


# --- main menu -------------------------------------------------------------------------------------
def wordmark():
    """ASTRAL DEEP, with the game's ship chevron standing in for each A."""
    def a():
        return {"type": "vector", "name": "A", "path": "M17 0 L34 42 L17 32 L0 42 Z", "props": {"fill": C["ink"]}}

    def part(s):
        n = t(s, 60, 600)
        n["props"].update(lineHeight="100%", letterSpacing=4)
        return n
    return row("Wordmark", [a(), part("STR"), a(), part("L"), frame("Space", [], w=14, h=1), part("DEEP")], 6)


def menu_layers(active, saved=True):
    items = ([("Continue", "Rimside Dock")] if saved else []) + [("New game", "")] + ([("Load game", "")] if saved else []) \
        + [("Settings", ""), ("Quit", "")]
    entries = col("Menu", [menu_entry(s, n, s == active) for s, n in items], 2, w=MENU_W)
    return [at(wordmark(), MENU_X, 320), at(entries, MENU_X - 16, 430), at(t("0.1.0", S, 500, C["dim"]), MENU_X, H - 60)]


def main_menu():
    return screen("Start/1 Main menu", [at(ship_image(0, 1060), 760, 270)] + menu_layers("Continue"))


def first_launch():
    return screen("Start/2 Main menu, no save yet", menu_layers("New game", saved=False))


def over_menu(name, active, win, y=320, saved=True):
    return screen(f"Start/{name}", menu_layers(active, saved) + [at(win, WIN_X, y)])


# --- new game ----------------------------------------------------------------------------------------
def new_game():
    cards = [ship_card(*SHIPS[i][1:5], ship_image(i, 300), i == 0) for i in range(3)]
    body = col("Body", [
        col("Pilot", [t("Pilot name", M, 500, C["mute"]), text_field("Nara", focused=True)], 6),
        col("Ship", [t("Ship", M, 500, C["mute"]), row("Ships", cards, 8, crossAlign="min")], 6),
        fill_w(row("Footer", [row("Start", [t("Lantern Dock", M, 500), money(40)], 12), button("Start", primary=True)], 0,
                   mainAlign="spaceBetween")),
    ], 20, pad=[18, 20, 18, 20])
    return over_menu("3 New game", "New game", window("New game", body, 1052))


# --- load game ---------------------------------------------------------------------------------------
def load_window():
    saves = table([("Pilot", 130, "left"), ("Location", None, "left"), ("Ship", 110, "left"), ("", 70, "right"), ("Played", 100, "right"),
                   ("Saved", 120, "right")],
                  [["Nara", "Rimside Dock", "Lantern", money(BALANCE), "1 h 12 min", "Today 14:32"],
                   ["Juno", "TNWZ-441", "Sparrow-7", money(2450), "9 h 40 min", "5 Dec 21:08"],
                   ["Tam", "Lantern Dock", "Mule-IV", money(40), "4 min", "2 Dec 19:15"]], sel=0)
    body = fill_v(main([saves, spacer(), footer(button("Delete"), [button("Load", primary=True)])], pad=(0, 0, 0, 0)))
    return window("Load game", body, 860, 360)


def load_game():
    return over_menu("4 Load game", "Load game", load_window())


def delete_save():
    keep = button("Keep")
    keep["props"]["fill"] = "#FFFFFF1F"
    ask = panel("Delete Nara?", col("Body", [
        t("This can't be undone.", M, 500, C["mute"]),
        fill_w(row("Actions", [keep, button("Delete", primary=True)], 6, mainAlign="max")),
    ], 18, pad=[0, 14, 14, 14]), 320)
    s = over_menu("5 Delete a save", "Load game", load_window())
    ask["props"]["fill"] = C["btn"]  # no scrim (user rule): the modal stands out by tone
    s["children"].append(at(ask, WIN_X + 270, 450))
    return s


# --- settings ----------------------------------------------------------------------------------------
PAGES = ["Display", "Audio", "Controls", "Interface"]


def option(name, control):
    return fill_w(row(f"Setting/{name}", [t(name, M, 500), control], 0, pad=[4, 0, 4, 0], mainAlign="spaceBetween"))


def level(name, v):
    n = option(name, slider(v))
    n["props"]["padding"] = [8, 0, 8, 0]
    return n


def binding(action, keys, editing=False):
    """Click a row, it says "Press a key"; the pressed key then shows here (G, already used, in screen 9)."""
    right = [key("G", "Pressed")] if editing else [key(k) for k in keys]
    return fill_w(row(f"Binding/{action}", [t(action, M, 500), row("Keys", right, 4)], 0, pad=[5, 8, 5, 8], h=30,
                      mainAlign="spaceBetween", fill=C["sel"] if editing else "none"))


# SystemViewInput, in its own words
FLIGHT = [("Throttle up", "W"), ("Throttle down", "S"), ("Move order", "A"), ("Arrival mode", "Tab"), ("Cruise", "C"), ("Warp", "G"),
          ("Orbit", "O"), ("Interact", "F")]
VIEW = [("Previous target", "["), ("Next target", "]"), ("Landing distance", "1234"), ("Command menu", "RMB"), ("Pan camera", "MMB"),
        ("Back to ship", "X"), ("Map", "M"), ("Cancel", "Esc")]


def controls(editing=None, note=None):
    def group(title, items):
        return fill_w(col(title, [row("Title", [t(title, M, 500, C["mute"])], 0, pad=[0, 8, 4, 8])] +
                          [binding(a, list(k) if k == "1234" else [k], a == editing) for a, k in items], 0))
    return [fill_w(row("Bindings", [group("Flight", FLIGHT), group("Targets and view", VIEW)], 24, crossAlign="min")), spacer(),
            footer(note, [button("Reset to default")])]


CONTENT = {
    "Display": lambda: [setting("Window", ["Fullscreen", "Borderless", "Windowed"], "Borderless"), option("Resolution", dropdown("1920 × 1080")),
                        setting("Quality", ["Low", "Medium", "High"], "High"), setting("VSync", ["Off", "On"], "On"),
                        setting("Frame limit", ["60", "120", "Off"], "Off")],
    "Audio": lambda: [level("Master", 80), level("Music", 60), level("Effects", 100), level("Interface", 70)],
    "Controls": controls,
    "Interface": lambda: [setting("Ship readout", ["On input", "Always"], "On input"), setting("Size", ["90%", "100%", "125%", "150%"], "100%")],
}


def settings_screen(n, page, content=None, suffix=""):
    index = side([tree_row(p, selected=p == page) for p in PAGES], 170)
    body = fill_v(row("Body", [index, main(content or CONTENT[page](), pad=(14, 16, 4, 16))], 0))
    return over_menu(f"{n} Settings, {page.lower()}{suffix}", "Settings", window("Settings", body, 820, 400))


def key_taken():
    note = row("Taken", [key("G"), t("is already Warp", M, 500, MISS)], 8)
    c = controls("Cruise")
    c[-1] = footer(note, [button("Cancel"), button("Swap keys", primary=True)])
    return settings_screen(9, "Controls", c, ", key already used")


# --- loading -----------------------------------------------------------------------------------------
def booting():
    """Game start, before the menu: length unknown, so the icon alone. The wordmark is already where the menu has it."""
    return screen("Start/0 Game starting", [at(wordmark(), MENU_X, 320), at(loading_icon(48), MENU_X, 430)])


def loading():
    """Into play: the moving symbol, where you will wake up, and how far along. No ship picture (user, 2026-12-07)."""
    w, s = 360, 96
    bar_ = frame("Bar", [rect("Fill", round(w * .62), 4, C["accent"])], "horizontal", w=w, h=4, fill="#FFFFFF2E")
    head = fill_w(row("Head", [t("Rimside Dock", L, 600), t("GBZB-575", L, 500, C["mute"])], 0, mainAlign="spaceBetween"))
    return screen("Start/11 Loading screen", [at(loading_icon(s), (W - s) // 2, 440), at(col("Loading", [head, bar_], 10, w=w), (W - w) // 2, 600)])


def icon_sheet():
    def cap(s, x, y):
        return at(t(s, S, 500, C["dim"]), x, y)
    busy = row("Button", [loading_icon(16), t("Loading", M, 600, C["mute"])], 8, pad=[7, 16, 7, 12], fill=C["btn"])
    empty = frame("Window body", [loading_icon(48)], "horizontal", w=360, h=200, mainAlign="center", crossAlign="center", fill=C["win"])
    kids = [cap("Sizes 96, 48, 16", 160, 180)] + [at(loading_icon(s), x, 268 - s // 2) for s, x in ((96, 160), (48, 296), (16, 384))]
    kids += [cap("Autosave", 160, 400), at(row("Saving", [loading_icon(16), t("Saving", M, 500)], 8), 160, 440),
             cap("Button pressed", 400, 400), at(busy, 400, 432), cap("Window waiting for data", 640, 400), at(empty, 640, 432)]
    return screen("Start/12 Loading icon", kids)


SCREENS = [("06 Start", f) for f in (
    booting, main_menu, first_launch, new_game, load_game, delete_save,
    lambda: settings_screen(6, "Display"), lambda: settings_screen(7, "Audio"), lambda: settings_screen(8, "Controls"), key_taken,
    lambda: settings_screen(10, "Interface"), loading, icon_sheet)]
# the Loading instances on this page loop on the page's own timeline
COMMANDS = [("06 Start", lambda: [{"command": "motion.timeline", "params": LOADING_LOOP}])]
