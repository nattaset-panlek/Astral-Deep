"""PART_UTIL_CARGO_VAULT - container vault 40x30x50 m, pivot rear flange. Spec §4 / JSON §7.
Cross-shaped frame (spine + mid deck + end plates) with containers in the 4 quadrants per side (8 total)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("Rear", 12, (0, 0, 0), (0, 0, -1)), ("Front", 12, (0, 0, 50), (0, 0, 1)),
           ("Top", 12, (0, 15, 25), (0, 1, 0)), ("Bottom", 12, (0, -15, 25), (0, -1, 0))]


def container(bm, x, y, z):
    side = 1 if x > 0 else -1
    inner, outer = x - side * 7.5, x + side * 7.5
    floor, roof = y - 5.4, y + 5.4
    # A rolled sheet profile, with wide flats, sloped flanks and solid end frames.
    folds = [(-10.3, 0.0)]
    for base in (-8.9, -5.3, -1.7, 1.9, 5.5):
        folds.extend((base + offset, depth) for offset, depth in
                     ((0.0, 0.0), (0.75, 0.9), (2.65, 0.9), (3.4, 0.0)))
    folds.append((10.3, 0.0))

    def outline(depth):
        # Both ends of the corner bevel follow the same fold, keeping its faces planar.
        wall = outer - side * depth
        top = roof - depth
        return [(inner, floor), (wall, floor), (wall, top - 0.65),
                (wall - side * 0.65, top), (inner, top)]

    kit.loft_outline(bm, 'z', [(z + length, outline(depth), 1) for length, depth in folds])


def build(bm):
    kit.box(bm, (0, 0, 25), (6, 27.2, 47.2))          # vertical spine (links all 4 flanges)
    kit.box(bm, (0, 0, 25), (40, 4, 47.2))            # mid deck
    for z in (2.4, 47.6):
        kit.box(bm, (0, 0, z), (40, 27.2, 2))         # end frames
    for x in (-11.5, 11.5):
        for y in (-8, 8):
            for z in (13.6, 36.4):
                container(bm, x, y, z)


kit.build_part("PART_UTIL_CARGO_VAULT", SOCKETS, build, size=(40, 30, 50), max_tris=3000,
               target=(0, 0, 25), distance=155)
