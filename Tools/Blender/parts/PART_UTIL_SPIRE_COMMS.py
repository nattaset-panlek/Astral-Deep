"""PART_UTIL_SPIRE_COMMS - tapered comms spire 20x70x20 m, pivot base collar, extends +Y. Spec §4 / JSON §7."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("Base", 12, (0, 0, 0), (0, -1, 0))]


def build(bm):
    mast = [
        (1.4, 9.0, 9.0, 2.5, 0.0, 0),
        (3.0, 10.0, 10.0, 2.8, 0.0, 1),
        (6.0, 10.0, 10.0, 2.8, 0.0, 1),
        (13.0, 4.6, 4.0, 1.6, -0.5, 0),
        (45.0, 2.9, 2.65, 1.0, -1.75, 0),
        (58.0, 1.7, 2.05, 0.65, -2.8, 0),
        (61.0, 1.35, 1.6, 0.5, -3.1, 0),
    ]
    kit.loft_outline(bm, 'y', [(y, kit.cham_rect(hx, hz, bevel, cx=x), mat)
                                for y, hx, hz, bevel, x, mat in mast])

    # The bottom of the flat relay array also forms its mount to the mast.
    edge = [(-2.2, 48.5), (4.6, 46.0), (8.0, 50.1), (8.0, 66.5), (5.4, 70.0),
            (2.1, 70.0), (1.15, 67.8), (1.15, 54.8), (-2.2, 52.2)]
    face = [(3.0 + (x - 3.0) * 0.9, 58.0 + (y - 58.0) * 0.96) for x, y in edge]
    kit.loft_outline(bm, 'z', [(-1.15, face, 0), (-0.65, edge, 1), (0.65, edge, 1), (1.15, face, 0)])

    for y in (54.5, 62.1):
        frame = kit.cham_rect(2.25, 3.45, 0.58, cx=4.95, cy=y)
        tile = kit.cham_rect(1.86, 3.06, 0.42, cx=4.95, cy=y)
        kit.loft_outline(bm, 'z', [(1.04, frame, 0), (1.26, frame, 0), (1.65, tile, 1)])
        kit.loft_outline(bm, 'z', [(-1.65, tile, 1), (-1.26, frame, 0), (-1.04, frame, 0)])


kit.build_part("PART_UTIL_SPIRE_COMMS", SOCKETS, build, size=(20, 70, 20), target=(0, 35, 0), distance=220)
