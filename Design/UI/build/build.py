"""Build every screen into build/out/AstralDeepUI.figcraft, then export one PNG per screen.
The design file the user edits, Design/UI/AstralDeepUI.figcraft, is never written here: `live.py add` puts frames in it.
The runner is shared (figcraft_kit, see emit.py); this file holds Astral Deep's names.

    python Design/UI/build/build.py            # build + export
    python Design/UI/build/build.py --script   # only write build/out/script.json (for MCP `batch`)
    python Design/UI/build/build.py --only <module>
"""
import os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import emit  # noqa: E402,F401  (puts figcraft_kit on sys.path)
from figcraft_kit.project import Project  # noqa: E402
from kit import W  # noqa: E402

# component refs of the build -> names in the file's library (symbols: sym_<kind> -> Symbol/<kind>)
COMPONENTS = {"C_Window": "Window", "C_MenuItem": "Menu item", "C_MenuSep": "Menu separator", "C_ContextMenu": "Context menu",
              "C_Button": "Button", "C_PriceButton": "Price button", "C_Currency": "Currency", "C_Tab": "Tab", "C_Search": "Search",
              "C_ItemSlot": "Item slot", "C_Panel": "Panel", "C_Key": "Key", "C_Mouse": "Mouse", "C_Loading": "Loading", "C_ShipCard": "Ship card",
              "C_MenuEntry": "Menu entry", "C_TextField": "Text field", "C_Dropdown": "Dropdown", "C_Slider": "Slider"}


def _make(fn):
    return lambda lib, steps: getattr(__import__("components"), fn)(lib, steps)


PROJECT = Project(
    HERE, os.path.join(HERE, "..", "AstralDeepUI.figcraft"), width=W,
    # SCREENS = [(page, fn)] and/or COMMANDS (raw steps)
    modules=["symbols", "components", "hud", "status", "windows2", "station", "start", "galaxy"],
    base=["symbols", "components"],
    # mains first: later pages use instances of the symbols (01) and components (02) by ref
    pages=["01 Symbols", "02 Components", "03 HUD", "04 Windows", "05 Station", "06 Start", "07 Galaxy map"],
    libraries=[("01 Symbols", "Symbols/Game symbols"), ("02 Components", "Components/Library")],
    components=COMPONENTS, prefixes={"Symbol/": "sym_"},
    missing=[("Key", _make("key_set")), ("Loading", _make("loading_set")), ("Ship card", _make("start_set"))])

if __name__ == "__main__":
    PROJECT.build()
