"""PART_UTIL_SPIRE_COMMS - tapered comms spire 20x70x20 m, pivot base collar, extends +Y. Spec §4 / JSON §7."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("Base", 12, (0, 0, 0), (0, -1, 0))]


def build(bm):
    kit.oct_prism(bm, 20, (0, 1.4, 0), (0, 5, 0), across_end=16, mat_index=1)       # base plinth
    kit.oct_prism(bm, 12, (0, 5, 0), (0, 56, 0), across_end=6)                       # tapered mast
    kit.oct_prism(bm, 14, (0, 20, 0), (0, 24, 0), mat_index=1)                       # observation rings
    kit.oct_prism(bm, 12, (0, 36, 0), (0, 40, 0), mat_index=1)
    kit.oct_prism(bm, 3, (0, 56, 0), (0, 58, 0))                                     # dish stem
    kit.oct_prism(bm, 2, (0, 58, 0), (0, 62, 0), across_end=12, mat_index=1)         # relay dish
    kit.beam(bm, (0, 62, 0), (0, 70, 0), 0.6)                                        # antenna


kit.build_part("PART_UTIL_SPIRE_COMMS", SOCKETS, build, size=(20, 70, 20), target=(0, 35, 0), distance=220)
