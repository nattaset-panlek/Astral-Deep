"""Put build frames into the design file, Design/UI/AstralDeepUI.figcraft, without touching anything else in it.

    python live.py open                        # show the file in a FigCraft window this script can reach
    python live.py inspect                     # pages and their frames
    python live.py snapshot                    # remember every layer; later `diff` lists what changed by hand
    python live.py diff
    python live.py add "Start/" "HUD/11" [--replace]   # only the frames whose names start with these, then save and check

Edits go to the open window when `open` started it (or the ArtCraft Launcher's AI agents switch is on), else to the file on
disk. On disk the file must not be open in the app: pass --not-open once that is checked.
With FIGCRAFT_JOIN_CODE (a secret: environment only, never in a file) and FIGCRAFT_HOST (host:port of the join link) set they go to that live session, and the user saves.
"""
import sys

from build import PROJECT

if __name__ == "__main__":
    sys.stdout.reconfigure(errors="replace")
    PROJECT.live()
