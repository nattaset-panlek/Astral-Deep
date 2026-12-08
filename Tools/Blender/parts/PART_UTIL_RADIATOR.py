"""PART_UTIL_RADIATOR - thermal radiator wing, pivot root collar, extends +Z. Spec §4 / JSON §7.
Deviation: spec bounds 4x24x60, but the SOCK_CAP_12 collar is 12 m wide, so X bounds are 12 (wing itself is 4)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("Mount", 12, (0, 0, 0), (0, 0, -1))]


def build(bm):
    kit.oct_prism(bm, 10, (0, 0, 1.4), (0, 0, 5))                                   # neck
    for y in (-11, 11):
        kit.box(bm, (0, y, 32.5), (4, 2, 55))                                        # spine rails
    for z in (6, 59):
        kit.box(bm, (0, 0, z), (4, 24, 2))                                           # root / tip bars
    kit.box(bm, (0, 0, 32.5), (1, 20, 51), mat_index=1)                              # panel
    for i in range(10):
        kit.box(bm, (0, 0, 10 + i * 5), (3, 20, 0.8), mat_index=1)                   # louver ribs


kit.build_part("PART_UTIL_RADIATOR", SOCKETS, build, size=(12, 24, 60), target=(0, 0, 30), distance=180)
