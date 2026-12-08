"""PART_DOCK_HANGAR_L - large hangar block 120x60x140 m, pivot rear bulkhead, mouth at +Z 140 (100x44, 120 deep).
Spec §3 / JSON §7. Interior floor at Y=-22 matches DockPoint_Touchdown_L."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

D = 140.0
OUT = kit.cham_rect(58.6, 27.2, 11)
MOUTH = kit.cham_rect(50, 22, 6)  # 100 x 44 opening
SOCKETS = [("Rear", 24, (0, 0, 0), (0, 0, -1)),
           ("Top", 24, (0, 30, 70), (0, 1, 0)), ("Bottom", 24, (0, -30, 70), (0, -1, 0)),
           ("Left", 12, (-60, 0, 70), (-1, 0, 0)), ("Right", 12, (60, 0, 70), (1, 0, 0)),
           ("DockPoint_EntryGate", None, (0, 0, 145), (0, 0, 1)),
           ("DockPoint_Touchdown_L", None, (0, -22, 70), (0, 1, 0))]


def ring(pts, z):
    return [(x, y, z) for x, y in pts]


def build(bm):
    groove = kit.cham_rect(57.85, 26.45, 10.7)
    lip = kit.cham_rect(59.35, 28.15, 11.05)
    face = kit.cham_rect(57.2, 26.75, 10)
    entry = kit.cham_rect(52.3, 23.6, 7)
    profiles = [
        (2.8, kit.cham_rect(53, 24, 9), 0), (10, OUT, 1), (42, OUT, 0),
        (43.4, groove, 1), (45.3, OUT, 1), (95, OUT, 0), (96.5, groove, 1),
        (98.5, OUT, 1), (132, OUT, 0), (135, lip, 1), (138, lip, 0),
        (D, face, 1), (D, entry, 0), (D - 3.2, MOUTH, 1), (D - 120, MOUTH, 0),
    ]
    # One continuous shell from rear bulkhead through the lip to the bay back wall.
    previous = kit.loop(bm, ring(profiles[0][1], profiles[0][0]))
    kit.cap(bm, previous)
    for z, outline, material in profiles[1:]:
        current = kit.loop(bm, ring(outline, z))
        kit.bridge(bm, previous, current, material)
        previous = current
    kit.cap(bm, previous)


kit.build_part("PART_DOCK_HANGAR_L", SOCKETS, build, size=(120, 60, 140), max_tris=3000,
               target=(0, 0, 70), distance=380)
