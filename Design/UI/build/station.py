"""Docked station (page 05): the station UI page. After docking the ship floats in the bay at the centre; a station bar on
top switches the station-only features: Fitting, Jobs, Market, Workshop. Panels are docked (they don't move) and sit
left and right of the ship. Data from GameplayDesign.md: state = docked at Rimside Dock after the first delivery,
110 credits, cargo 3 / 3 (scrap metal 2, sensor core 1), equipment slot empty.
The ship is a mock render of Assets/AstralDeep/Ships/Models/FrigateMock.fbx (Astral Deep/Render Ship Mock + crop_renders.py)."""
import os
from kit import screen, at, row, col, frame, fill_w, W, H, MISS
from ui2 import *
from emit import image, inst
from sample import *

SHIP_PNG = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Renders", "FrigateMock_ThreeQuarter_crop.png")
SHIP_W, SHIP_H = 1000, 623  # the crop is 1415×882
DOCK = "Rimside Dock"
TABS = ["Fitting", "Jobs", "Market", "Workshop"]
SIDE_X, SIDE_W, TOP = 32, 380, 88


def ship(y=None):
    return at(image(SHIP_PNG, SHIP_W, SHIP_H, name="Ship (mock render)"), (W - SHIP_W) // 2, y if y is not None else 170)


def station_bar(active):
    left = row("Left", [t(DOCK, L, 600), tabs(TABS, active)], 24, crossAlign="center")
    right = row("Right", [money(BALANCE, size=L), button("Undock")], 16, crossAlign="center")
    return row("StationBar", [left, right], 0, pad=[8, 12, 8, 20], w=W, mainAlign="spaceBetween", crossAlign="center", fill=C["win"])


def spacer(h=1):
    return frame("Gap", [], w=1, h=h)


def kv(k, v, color=None):
    """One line: name left, value right (value is a string or a node)."""
    val = v if isinstance(v, dict) else t(v, M, 600, color)
    return fill_w(row(f"Line/{k}", [t(k, M, 500, color or C["mute"]), val], 0, mainAlign="spaceBetween", crossAlign="center"))


def body(kids, gap=10):
    return col("Body", kids, gap, pad=[4, 14, 14, 14])


def page(name, active, kids):
    return screen(f"Station/{name}", [ship(), at(station_bar(active), 0, 0)] + kids)


def left(p):
    return at(p, SIDE_X, TOP)


def right(p):
    return at(p, W - SIDE_X - SIDE_W, TOP)


# --- Fitting: the ship and what is in it --------------------------------------------------------------
def fitting():
    slots = row("Slots", [
        col("Equipment", [t("Equipment", S, 600, C["mute"]), empty_slot()], 8),
        col("Cargo", [t(f"Cargo hold  {CARGO_USED} / {CARGO_CAP}", S, 600, C["mute"]),
                      row("Grid", [slot("scrap", CARGO["Scrap metal"], "Scrap metal"), slot("core", CARGO["Sensor core"], "Sensor core")], 8, crossAlign="min")], 8),
        col("Mission", [t("Mission parcel", S, 600, C["mute"]), empty_slot()], 8),
    ], 40, pad=[14, 20, 14, 20], fill=C["win"], crossAlign="min")
    modules = panel("Modules", body([
        fill_w(row("Scanner", [row("Name", [sym("scanner", C["dim"], 16), t("Scanner", M, 500, C["dim"])], 8),
                               t("Not owned", M, 500, MISS)], 0, mainAlign="spaceBetween", crossAlign="center")),
        fill_w(row("Go", [button("Workshop")], 0, mainAlign="max")),
    ]), SIDE_W)
    return page("Fitting", "Fitting", [left(modules), at(slots, (W - 428) // 2, 830)])


# --- Jobs: the dock's job board ------------------------------------------------------------------------
def jobs():
    board = panel("Job board", body([
        table([("Job", None, "left"), ("Reward", 60, "right")],
              [["Deliver parts", money(REWARD)],
               [row("Locked", [sym("lock", C["dim"], 14), t("Signal survey", M, 500, C["dim"])], 6), money(SURVEY_REWARD, color=C["dim"])]],
              sel=0, dim_rows=(1,)),
    ]), SIDE_W)
    detail = panel("Deliver parts", body([
        kv("Destination", "Lantern Dock"),
        kv("Reward", money(REWARD)),
        kv("Parcel", "Mission slot"),
        spacer(6),
        fill_w(row("Act", [button("Accept", primary=True)], 0, mainAlign="max")),
    ]), SIDE_W)
    return page("Jobs", "Jobs", [left(board), right(detail)])


# --- Market: sell cargo ----------------------------------------------------------------------------------
def stepper(n, of):
    return row("Qty", [button("-"), t(f"{n} / {of}", M, 600), button("+")], 8, crossAlign="center")


def market():
    cargo = panel("Cargo hold", body([
        table([("Item", None, "left"), ("Each", 50, "right")],
              [[f"{k}  {n}", money(SELL[k])] for k, n in CARGO.items()], sel=1),
    ]), SIDE_W)
    sale = panel("Sell sensor core", body([
        fill_w(row("Count", [stepper(1, 1)], 0, mainAlign="max")),
        kv("Receive", money(SELL["Sensor core"])),
        kv("Balance after", money(BALANCE + SELL["Sensor core"])),
        row("Warn", [sym("lock", MISS, 14), t("Scanner recipe 1 core short", M, 500, MISS)], 6),
        spacer(6),
        fill_w(row("Act", [button("Sell", primary=True)], 0, mainAlign="max")),
    ]), SIDE_W)
    return page("Market", "Market", [left(cargo), right(sale)])


# --- Workshop: buy or assemble, then install -------------------------------------------------------------
def workshop():
    catalog = panel("Modules", body([tree_row("Scanner", kind="scanner", selected=True)]), SIDE_W)
    recipe = table([("Assemble", None, "left"), ("", 60, "right")],
                   [[k, f"{min(CARGO[k], n)} / {n}"] for k, n in RECIPE.items()] + [["Workshop fee", money(WORKSHOP_FEE, weight=500)]])
    detail = panel("Scanner", body([
        t("Reads faint signals. Fits the equipment slot.", M, 500, C["mute"], width=SIDE_W - 28),
        recipe,
        kv("Balance after", money(BALANCE - WORKSHOP_FEE)),
        spacer(6),
        fill_w(row("Act", [row("Buy", [button("Buy", disabled=True, amount=SCANNER_PRICE)], 0),
                           button("Assemble and install", primary=True)], 8, mainAlign="max")),
        fill_w(row("Short", [money(SHORT_TO_BUY, weight=500, color=MISS), t("short to buy", M, 500, MISS)], 4, mainAlign="max")),
    ]), SIDE_W)
    return page("Workshop", "Workshop", [left(catalog), right(detail)])


SCREENS = [("05 Station", f) for f in (fitting, jobs, market, workshop)]
