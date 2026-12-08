"""PART_UTIL_REFINERY - smelter drum 36x36x50 m, pivot rear flange. Spec §4 / JSON §7."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

L = 50.0
SOCKETS = [("Mount", 12, (0, 0, 0), (0, 0, -1)), ("EndCap", 12, (0, 0, L), (0, 0, 1))]


def build(bm):
    kit.oct_prism(bm, 12, (0, 0, 1.4), (0, 0, 6), caps=False, across_end=30)       # rear cone
    kit.oct_prism(bm, 30, (0, 0, 6), (0, 0, 44), caps=False)                         # drum
    kit.oct_prism(bm, 30, (0, 0, 44), (0, 0, L - 1.4), caps=False, across_end=12)    # front cone
    for z in (6, 23.5, 41):                                                          # truss collars
        kit.oct_prism(bm, 36, (0, 0, z), (0, 0, z + 3), mat_index=1)
    for s in (1, -1):                                                                # coolant pipes top/bottom
        kit.oct_sweep(bm, 2.4, [(0, 9 * s, 3), (0, 16 * s, 6.5), (0, 16 * s, 43.5), (0, 9 * s, 47)],
                      mat_index=1)


kit.build_part("PART_UTIL_REFINERY", SOCKETS, build, size=(36, 36, 50), target=(0, 0, 25), distance=140)
