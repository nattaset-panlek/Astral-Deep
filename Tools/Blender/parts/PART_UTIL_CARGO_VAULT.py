"""PART_UTIL_CARGO_VAULT - container vault 40x30x50 m, pivot rear flange. Spec §4 / JSON §7.
Cross-shaped frame (spine + mid deck + end plates) with containers in the 4 quadrants per side (8 total)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("Rear", 12, (0, 0, 0), (0, 0, -1)), ("Front", 12, (0, 0, 50), (0, 0, 1)),
           ("Top", 12, (0, 15, 25), (0, 1, 0)), ("Bottom", 12, (0, -15, 25), (0, -1, 0))]


def build(bm):
    kit.box(bm, (0, 0, 25), (6, 27.2, 47.2))          # vertical spine (links all 4 flanges)
    kit.box(bm, (0, 0, 25), (40, 4, 47.2))            # mid deck
    for z in (2.4, 47.6):
        kit.box(bm, (0, 0, z), (40, 27.2, 2))         # end frames
    for x in (-11.5, 11.5):
        for y in (-8, 8):
            for z in (13.6, 36.4):
                kit.box(bm, (x, y, z), (15, 10.8, 20.6), mat_index=1)  # containers


kit.build_part("PART_UTIL_CARGO_VAULT", SOCKETS, build, size=(40, 30, 50), target=(0, 0, 25), distance=130)
