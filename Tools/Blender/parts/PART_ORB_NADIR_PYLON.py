"""Orbital gas-intake pylon, 28 x 80 x 28 m, hanging from its top mount. Spec sections 5 and 7."""

import os
import sys
from math import sqrt

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("TopMount", 24, (0, 0, 0), (0, 1, 0))]


def octagonal_ring(bm, y, across):
    half = across / 2
    outline = kit.cham_rect(half, half, half * (2 - sqrt(2)))
    return kit.loop(bm, [(x, y, z) for x, z in outline])


def build(bm):
    profile = [
        # Mount shoulder, tapered shaft, and three structural baffles.
        (-2.85, 23.4), (-4, 25.6), (-8, 25.6), (-13, 19.6),
        (-19, 17.6), (-20, 21.8), (-22, 21.8), (-23, 16.7),
        (-33.5, 15.3), (-34.5, 19.8), (-37, 19.8), (-38, 14.8),
        (-47.5, 13.7), (-48.5, 17.8), (-51, 17.8), (-52, 13.3),
        # Flared intake shell ends at the trim collar.
        (-58, 12.8), (-62, 17), (-71, 24.8), (-76.5, 28),
    ]
    rings = [octagonal_ring(bm, y, across) for y, across in profile]
    kit.cap(bm, rings[0])
    for upper, lower in zip(rings, rings[1:]):
        kit.bridge(bm, upper, lower)

    rim = octagonal_ring(bm, -78.5, 28)
    lip = octagonal_ring(bm, -80, 26.4)
    mouth = octagonal_ring(bm, -80, 22)
    throat = octagonal_ring(bm, -65, 9)
    kit.bridge(bm, rings[-1], rim, mat_index=1)
    kit.bridge(bm, rim, lip, mat_index=1)
    kit.bridge(bm, lip, mouth, mat_index=1)
    kit.bridge(bm, mouth, throat)
    kit.cap(bm, throat)


kit.build_part("PART_ORB_NADIR_PYLON", SOCKETS, build, size=(28, 80, 28), max_tris=1000,
               target=(0, -40, 0), distance=240)
