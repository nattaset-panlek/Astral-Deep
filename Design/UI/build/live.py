"""Put build frames into the design file, Design/UI/AstralDeepUI.figcraft, without touching anything else in it.

    python live.py open                        # show the file in a FigCraft window this script can reach
    python live.py inspect                     # pages and their frames
    python live.py add "Start/" "HUD/11" [--replace]   # only the frames whose names start with these, then save and check

Edits go to the open window when `open` started it (or the ArtCraft Launcher's AI agents switch is on), else to the file on
disk. On disk the file must not be open in the app: pass --not-open once that is checked.
With FIGCRAFT_JOIN_CODE (a secret: environment only, never in a file) and FIGCRAFT_HOST (host:port of the join link) set they go to that live session, and the user saves.
"""
import json, os, shutil, socket, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
UI = os.path.dirname(HERE)
APP = "D:/Program Files/ArtCraft/FigCraft/figcraft.exe"
CLI = "D:/Program Files/ArtCraft/FigCraft/figcraft-cli.exe"
FILE = os.path.abspath(os.environ.get("FIGCRAFT_FILE") or os.path.join(UI, "AstralDeepUI.figcraft"))
PORT = int(os.environ.get("FIGCRAFT_PORT", 47955))
LIVE = os.environ.get("FIGCRAFT_JOIN_CODE")
ROOTS = ["--automation-read-root", UI, "--automation-write-root", os.path.dirname(FILE)]
if LIVE:  # the host:port of the join link; the only server the session may reach
    ROOTS += ["--automation-allow-server", f"ws://{os.environ['FIGCRAFT_HOST']}/"]


def window_open():
    with socket.socket() as s:
        s.settimeout(1)
        return s.connect_ex(("127.0.0.1", PORT)) == 0


def app_running():
    return "figcraft.exe" in subprocess.run(["tasklist", "/fi", "imagename eq figcraft.exe"], capture_output=True, text=True, errors="replace").stdout


class Mcp:
    doc = None  # the open file every call names, so a tab switch in the window can't redirect an edit

    def __init__(self, headless=False):
        how = ["--headless", *ROOTS] if headless else ["--attach", str(PORT)] if window_open() else ROOTS
        self.p = subprocess.Popen([CLI, "mcp", *how], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                                  text=True, encoding="utf-8")
        self.n = 0
        hello = self.call_raw("initialize", {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "astral-ui", "version": "1"}})
        self.headless = "Backend: headless" in hello.get("instructions", "")
        self.p.stdin.write(json.dumps({"jsonrpc": "2.0", "method": "notifications/initialized"}) + "\n")
        self.p.stdin.flush()

    def call_raw(self, method, params):
        self.n += 1
        self.p.stdin.write(json.dumps({"jsonrpc": "2.0", "id": self.n, "method": method, "params": params}, ensure_ascii=False) + "\n")
        self.p.stdin.flush()
        while True:
            line = self.p.stdout.readline()
            if not line:
                sys.exit("mcp closed: " + self.p.stderr.read()[-2000:])
            msg = json.loads(line)
            if msg.get("id") == self.n:
                if "error" in msg:
                    raise RuntimeError(msg["error"])
                return msg["result"]

    def tool(self, name, args):
        if self.doc is not None:
            args = {"document": self.doc, **args}
        r = self.call_raw("tools/call", {"name": name, "arguments": args})
        txt = "".join(c.get("text", "") for c in r.get("content", []))
        if r.get("isError"):
            raise RuntimeError(txt)
        try:
            return json.loads(txt)
        except ValueError:
            return txt

    def cmd(self, command, params):
        return self.tool("run_command", {"command": command, "params": params})

    def open(self):
        if LIVE:
            self.cmd("collab.join", {"code": LIVE})
            for _ in range(30):  # the first sync
                if self.cmd("collab.peers", {}).get("status") in ("live", "connected", "joined"):
                    return
                time.sleep(1)
            sys.exit("could not join the live session")
        d = self.tool("open_file", {"path": FILE})
        if d["opened"].get("stale"):
            d = self.tool("open_file", {"path": FILE, "reload": True})  # refused while the tab has unsaved changes
        self.doc = d["document"]["id"]

    def pages(self):
        """{page name: (page id, {frame name: frame})}"""
        out = {}
        for p in self.tool("inspect_document", {"depth": 0})["pages"]:
            kids = self.tool("get_node", {"id": p["id"], "depth": 1, "fields": ["name", "x", "y", "width"]}).get("children", [])
            out[p["name"]] = p["id"], {c["name"]: c for c in kids}
        return out


def resolve(v, results):
    """Replace {"$ref": name, "field": "a/0"} with the value from an earlier step's result."""
    if isinstance(v, dict):
        if "$ref" in v:
            out = results[v["$ref"]]
            for k in v.get("field", "id").split("/"):
                out = out[int(k)] if isinstance(out, list) else out[k]
            return out
        return {k: resolve(x, results) for k, x in v.items()}
    if isinstance(v, list):
        return [resolve(x, results) for x in v]
    return v


# component refs of the build -> names in the file's library (symbols: sym_<kind> -> Symbol/<kind>)
COMPONENTS = {"C_Window": "Window", "C_MenuItem": "Menu item", "C_MenuSep": "Menu separator", "C_ContextMenu": "Context menu",
              "C_Button": "Button", "C_PriceButton": "Price button", "C_Currency": "Currency", "C_Tab": "Tab", "C_Search": "Search",
              "C_ItemSlot": "Item slot", "C_Panel": "Panel", "C_Key": "Key", "C_Mouse": "Mouse", "C_Loading": "Loading", "C_ShipCard": "Ship card",
              "C_MenuEntry": "Menu entry", "C_TextField": "Text field", "C_Dropdown": "Dropdown", "C_Slider": "Slider"}


def mains(node, out):
    """{name: id} of every main component / variant set under node (variants themselves are left out)."""
    if node["type"] in ("COMPONENT", "COMPONENT_SET"):
        assert node["name"] not in out, f"two mains named {node['name']}"
        out[node["name"]] = node["id"]
        return out
    for c in node.get("children", []):
        mains(c, out)
    return out


def add(m, prefixes, replace):
    """Put only the matching build frames on their pages, as instances of the mains already in the file. Everything else, the
    user's hand edits included, stays. --replace swaps a frame that exists (new one first, then the old one is deleted)."""
    import build, components
    from emit import emit
    screens = build.collect()
    frames = [(p, n) for p in build.PAGES for n in screens[p] if "raw" not in n and n["name"].startswith(tuple(prefixes))]
    assert frames, "no build frame matches"
    pages = m.pages()
    before = {(p, f) for p, (_, kids) in pages.items() for f in kids}
    clash = [n["name"] for p, n in frames if p in pages and n["name"] in pages[p][1]]
    assert replace or not clash, f"already there (use --replace): {clash}"
    lib_page, lib = pages["02 Components"][0], pages["02 Components"][1]["Components/Library"]["id"]
    symbols = pages["01 Symbols"][1]["Symbols/Game symbols"]["id"]
    deep = lambda i: m.tool("get_node", {"id": i, "depth": 6, "fields": ["name", "type"]})
    have = mains(deep(lib), mains(deep(symbols), {}))
    res = {}

    def run(page, steps):
        m.cmd("page.select", {"id": page})  # motion.timeline belongs to the page in front
        first = None
        for s in steps:
            x = m.cmd(s["command"], resolve(s["params"], res))
            x = x.get("result", x) if isinstance(x, dict) and "ok" in x else x
            if "as" in s:
                res[s["as"]] = x
            first = first or x
        return first["id"]

    res.update({"sym_" + n[7:]: {"id": i} for n, i in have.items() if n.startswith("Symbol/")})
    for name, make in (("Key", components.key_set), ("Loading", components.loading_set), ("Ship card", components.start_set)):
        if name not in have:
            steps = []
            make(lib, steps)
            run(lib_page, steps)
            print("added to the library:", name)
    have = mains(deep(lib), mains(deep(symbols), {}))
    res.update({r: {"id": have[n]} for r, n in COMPONENTS.items() if n in have})
    ids, gone = [lib], []
    for p, n in frames:
        if p not in pages:
            r = m.cmd("page.add", {"name": p})
            pages[p] = r.get("result", r)["id"], {}
            m.cmd("page.select", {"id": pages[p][0]})
            m.cmd("page.setBackground", {"color": "#1E1E1E"})
        page, kids = pages[p]
        was = kids.get(n["name"])
        if was:
            x, y = was["x"], was["y"]
            gone.append(was["id"])
        else:
            x, y = max([c["x"] + c["width"] for c in kids.values()], default=-build.GAP) + build.GAP, 0
            kids[n["name"]] = {"x": x, "y": y, "width": n["width"]}
        ids.append(run(page, emit(dict(n, x=x, y=y), page)))
        print(p, "|", n["name"], ids[-1])
    if gone:
        m.cmd("edit.delete", {"ids": gone})
    state = lambda s: json.dumps([s.tool("get_node", {"id": i, "depth": 12, "outline": True}) for i in ids], sort_keys=True)
    want = state(m)
    if LIVE:
        same = False
        for _ in range(24):  # leaving too early drops what hasn't reached the host: compare with a fresh session first
            time.sleep(5)
            host = Mcp(headless=True)
            host.open()
            try:
                same, after = state(host) == want, {(p, f) for p, (_, kids) in host.pages().items() for f in kids}
            except RuntimeError:
                pass  # a frame isn't there yet
            host.cmd("collab.leave", {})
            host.p.stdin.close()
            if same:
                break
        m.cmd("collab.leave", {})
        if not (same and before <= after):
            sys.exit("the live session doesn't match yet")
        return print("live session matches: True | other frames kept: True | frames:", len(after), "| the user still has to save (Ctrl+S)")
    os.makedirs(os.path.join(HERE, "out"), exist_ok=True)
    shutil.copy2(FILE, os.path.join(HERE, "out", "before_add.figcraft"))
    m.tool("save_file", {})
    disk = Mcp(headless=True)  # what is really saved
    disk.open()
    after = {(p, f) for p, (_, kids) in disk.pages().items() for f in kids}
    same, kept = state(disk) == want, before <= after
    disk.p.stdin.close()
    print("saved file matches:", same, "| other frames kept:", kept, "| frames:", len(after))
    if not (same and kept):
        sys.exit("the saved file is wrong: restore build/out/before_add.figcraft")


def main():
    what = sys.argv[1] if len(sys.argv) > 1 else sys.exit(__doc__)
    if what == "open":
        if window_open():
            m = Mcp()
            m.open()
            return print("already open, reachable")
        if app_running():
            sys.exit("FigCraft is running without the control port: the user saves and closes it first, then run this again")
        subprocess.Popen([APP, "--control", str(PORT), *ROOTS, FILE], creationflags=subprocess.DETACHED_PROCESS)
        return print("opened", FILE)
    m = Mcp(headless=bool(LIVE) or what == "inspect" and not window_open())
    if what == "add" and not LIVE and m.headless and app_running() and "--not-open" not in sys.argv:
        sys.exit("FigCraft is running and this script can't reach its window. The user saves and closes it, then `live.py open`; "
                 "or pass --not-open once no tab has the file open.")
    m.open()
    print("live session" if LIVE else FILE, "" if LIVE else "on disk" if m.headless else "in the open window")
    if what == "add":
        add(m, [a for a in sys.argv[2:] if not a.startswith("--")], "--replace" in sys.argv)
    else:
        for p, (i, kids) in m.pages().items():
            print(i, p, *(f"\n    {c['id']} {n}" for n, c in kids.items()))
    m.p.stdin.close()


if __name__ == "__main__":
    main()
