"""PART_UTIL_FUEL_SILO - four upright pressure vessels in a roll cage, 32x32x36 m.

Rear flange pivot and connections follow spec §4 / JSON §7. Tank proportions and piping follow ImageRef.
"""
import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("Mount", 12, (0, 0, 0), (0, 0, -1)), ("EndCap", 12, (0, 0, 36), (0, 0, 1))]
TANK_PROFILE = [
    (-11.3, 2.15, 1), (-8.95, 5.6, 1), (-6.05, 7.0, 1), (-4.8, 7.47, 0),
    (4.8, 7.47, 1), (6.05, 7.0, 0), (8.95, 5.6, 1), (11.3, 2.15, 1),
]


def pressure_vessel(bm, x, z):
    angles = [i * math.pi / 4 for i in range(8)]
    rings = [kit.loop(bm, [(x + radius * math.cos(a), y, z + radius * math.sin(a)) for a in angles])
             for y, radius, _ in TANK_PROFILE]
    kit.cap(bm, rings[0], 0)
    for previous, current, (_, _, material) in zip(rings, rings[1:], TANK_PROFILE[1:]):
        kit.bridge(bm, previous, current, material)
    kit.cap(bm, rings[-1], 0)


def tank_feed(bm, x, z):
    toward_manifold = 1 if z < 18 else -1
    # The first section seats in the valve. The last one ends inside the common feed.
    sections = [
        (11.25, z, 0, 0.60),
        (12.65, z + 0.18 * toward_manifold, -0.42, 0.42),
        (13.3, z + 1.38 * toward_manifold, -0.60, 0),
        (13.3, 18 + 0.43 * toward_manifold, -0.60, 0),
    ]
    rings = [kit.loop(bm, [(x + dx * 0.60, y + side * dy, at + side * dz * toward_manifold)
                          for dx, side in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
             for y, at, dy, dz in sections]
    for previous, current in zip(rings, rings[1:]):
        kit.bridge(bm, previous, current)


def build(bm):
    for x in (-7.7, 7.7):
        for z in (9.9, 26.1):
            pressure_vessel(bm, x, z)
            tank_feed(bm, x, z)
    kit.box(bm, (0, 13.3, 18), (16.65, 1.36, 1.48))

    outer = kit.cham_rect(16, 16, 4.6)
    inner = kit.cham_rect(14.8, 14.8, 4.1)
    for mid in (6.4, 29.6):
        rings = [kit.loop(bm, [(x, y, z) for x, y in outline]) for outline, z in (
            (outer, mid - 0.8), (outer, mid + 0.8), (inner, mid + 0.8), (inner, mid - 0.8),
        )]
        for start, end in zip(rings, rings[1:] + rings[:1]):
            kit.bridge(bm, start, end, 1)
    for end, inward in ((0, 1), (36, -1)):
        near, far = end + 2.6 * inward, end + 6.9 * inward
        crossmember = [(-5.5, near), (5.5, near), (15.8, far), (-15.8, far)]
        kit.extrude_outline(bm, crossmember, 'y', -0.925, 0.925)

    # Longitudinal rails close into the two hoops, with a belt running around the tank middles.
    for side in (-1, 1):
        for x, y in ((side * 15.25, 11.1), (side * 11.1, 15.25),
                     (side * 11.1, -15.25), (side * 15.25, 0)):
            rail = [(x + dx, y + dy) for dx, dy in ((-0.62, -0.62), (0.62, -0.62), (0.62, 0.62), (-0.62, 0.62))]
            kit.extrude_outline(bm, rail, 'z', 6.4, 29.6, caps=False)


kit.build_part("PART_UTIL_FUEL_SILO", SOCKETS, build, size=(32, 32, 36), target=(0, 0, 18), distance=110)
