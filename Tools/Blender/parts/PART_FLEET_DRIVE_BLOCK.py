"""Fleet Carrier warp-drive stern, 80 x 50 x 60 m, with a front bulkhead pivot. Spec sections 5 and 7."""

import os
import sys
from math import sqrt

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("FrontMount", 24, (0, 0, 0), (0, 0, 1))]


def ring(bm, z, width, height, corner, center=(0, 0)):
    outline = kit.cham_rect(width / 2, height / 2, corner, *center)
    return kit.loop(bm, [(x, y, z) for x, y in outline])


def build_warp_coil(bm):
    outer_profile = [
        (-26, 74, 44, 10), (-30, 80, 50, 12), (-36, 80, 50, 12),
        (-39, 78, 48, 11), (-42, 73, 43, 10),
    ]
    inner_profile = [(-26, 66, 38, 8), (-29, 64, 36, 8), (-39, 64, 36, 8), (-42, 66, 38, 8)]
    outer = [ring(bm, *row) for row in outer_profile]
    inner = [ring(bm, *row) for row in inner_profile]
    for front, rear in zip(outer, outer[1:]):
        kit.bridge(bm, front, rear, mat_index=1)
    for front, rear in zip(inner, inner[1:]):
        kit.bridge(bm, front, rear)
    kit.bridge(bm, outer[0], inner[0], mat_index=1)
    kit.bridge(bm, outer[-1], inner[-1], mat_index=1)

    for side in (-1, 1):
        kit.box(bm, (side * 31, 0, -34), (12, 9, 11))
        kit.box(bm, (0, side * 18, -34), (18, 8, 11))


def build_thruster(bm, center):
    profile = [(-47, 13), (-49, 14.8), (-51, 14.8), (-56.5, 18.3), (-58.3, 19.2), (-60, 18.6)]
    outer = [ring(bm, z, width, width, width * (1 - 1 / sqrt(2)), center) for z, width in profile]
    mouth = ring(bm, -60, 15.6, 15.6, 15.6 * (1 - 1 / sqrt(2)), center)
    throat = ring(bm, -53, 8, 8, 8 * (1 - 1 / sqrt(2)), center)

    kit.cap(bm, outer[0])
    for front, rear in zip(outer[:-2], outer[1:-1]):
        kit.bridge(bm, front, rear)
    kit.bridge(bm, outer[-2], outer[-1], mat_index=1)
    kit.bridge(bm, outer[-1], mouth, mat_index=1)
    kit.bridge(bm, mouth, throat)
    kit.cap(bm, throat)


def build(bm):
    bulkhead_profile = [
        (-2.85, 23.4, 23.4, 6.85), (-9, 39, 30, 8), (-17, 58, 37, 9),
        (-21, 58, 37, 9), (-26, 54, 32, 8), (-40, 54, 32, 8),
        (-46, 68, 43, 5.5), (-48.5, 65, 41, 5),
    ]
    hull = [ring(bm, *row) for row in bulkhead_profile]
    kit.cap(bm, hull[0])
    for front, rear in zip(hull, hull[1:]):
        kit.bridge(bm, front, rear)
    kit.cap(bm, hull[-1])
    build_warp_coil(bm)

    for x in (-21.4, 0, 21.4):
        for y in (-10.6, 10.6):
            build_thruster(bm, (x, y))


kit.build_part("PART_FLEET_DRIVE_BLOCK", SOCKETS, build, size=(80, 50, 60), max_tris=3000,
               target=(0, 0, -30), distance=235)
