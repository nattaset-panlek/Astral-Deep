"""Build every screen into build/out/AstralDeepUI.figcraft, then export one PNG per screen.
The design file the user edits, Design/UI/AstralDeepUI.figcraft, is never written here: `live.py add` puts frames in it.

    python Design/UI/build/build.py            # build + export
    python Design/UI/build/build.py --script   # only write build/out/script.json (for MCP `batch`)
"""
import importlib, json, os, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
UI = os.path.dirname(HERE)
CLI = r"D:\Program Files\ArtCraft\FigCraft\figcraft-cli.exe"
OUT = os.path.join(HERE, "out", "AstralDeepUI.figcraft")
MODULES = ["symbols", "components", "hud", "status", "windows2", "station", "start", "galaxy"]  # SCREENS = [(page, fn)] and/or COMMANDS (raw steps)
# mains first: later pages use instances of the symbols (01) and components (02) by ref
PAGES = ["01 Symbols", "02 Components", "03 HUD", "04 Windows", "05 Station", "06 Start", "07 Galaxy map"]
GAP = 160

sys.path.insert(0, HERE)
from kit import W, H  # noqa: E402
from emit import emit  # noqa: E402


def arg(flag):
    return sys.argv[sys.argv.index(flag) + 1] if flag in sys.argv else None


def collect():
    screens = {p: [] for p in PAGES}
    only = arg("--only")  # the module, plus the symbol and component pages its instances need
    for m in dict.fromkeys(["symbols", "components", only]) if only else MODULES:
        if not os.path.exists(os.path.join(HERE, m + ".py")):
            continue  # a module still being written
        mod = importlib.import_module(m)
        for page, fn in getattr(mod, "SCREENS", []):
            screens[page].append(fn())
        for page, fn in getattr(mod, "COMMANDS", []):  # raw steps (components): placed by the module itself
            screens[page].append({"raw": fn()})
    return screens


def script(screens):
    cmds = [{"command": "page.rename", "params": {"id": 1, "name": PAGES[0]}}]
    for pi, page in enumerate(PAGES):
        if pi:
            cmds += [{"command": "page.add", "params": {"name": page}, "as": f"page{pi}"},
                     {"command": "page.select", "params": {"id": {"$ref": f"page{pi}", "field": "id"}}}]
        cmds.append({"command": "page.setBackground", "params": {"color": "#1E1E1E"}})
        for i, node in enumerate(screens[page]):
            if "raw" in node:
                cmds += node["raw"]
                continue
            cmds += emit(dict(node, x=i * (W + GAP), y=0))
    return cmds


def main():
    """--only <module> builds one module into build/out/<module>.figcraft and its PNGs into build/out/<module>/ (safe in parallel)."""
    only = arg("--only")
    out_file = os.path.join(HERE, "out", f"{only}.figcraft") if only else OUT
    exports = os.path.join(HERE, "out", only) if only else os.path.join(UI, "Exports")
    screens = collect()
    cmds = script(screens)
    os.makedirs(os.path.join(HERE, "out"), exist_ok=True)
    path = os.path.join(HERE, "out", f"{only or 'script'}.json")
    with open(path, "w", encoding="utf-8") as f:  # no BOM: figcraft-cli rejects one
        json.dump(cmds, f, ensure_ascii=False)
    if "--script" in sys.argv:
        return print(path)
    r = subprocess.run([CLI, "run", path, "--out", out_file], capture_output=True, text=True, encoding="utf-8")
    bad = [l for l in r.stdout.splitlines() if '"ok":false' in l]
    if r.returncode or bad:
        sys.exit("\n".join(bad) or r.stderr)
    for page in (p for p in PAGES if screens[p]):
        d = os.path.join(exports, page.split(" ", 1)[1])
        os.makedirs(d, exist_ok=True)
        subprocess.run([CLI, "export", out_file, "-o", d, "--format", "png", "--page", page], check=True)
    print(out_file)


if __name__ == "__main__":
    main()
