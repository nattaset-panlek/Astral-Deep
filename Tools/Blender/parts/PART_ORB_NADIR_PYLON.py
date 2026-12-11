"""Orbital gas-intake pylon, 28 x 80 x 28 m, hanging from its top mount. Spec sections 5 and 7."""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("TopMount", 24, (0, 0, 0), (0, 1, 0))]


def ring(bm, y, half_x, half_z, bevel):
    return kit.loop(bm, [(x, y, z) for x, z in kit.cham_rect(half_x, half_z, bevel)])


def build(bm):
    profile = [(-2.8, 12.0, 12.0, 3.4), (-5.0, 14.0, 14.0, 3.9),
               (-9.5, 14.0, 14.0, 3.9), (-18.0, 7.3, 9.1, 2.3),
               (-51.0, 5.3, 6.2, 1.7), (-66.0, 12.7, 8.4, 2.8),
               (-77.5, 12.7, 8.4, 2.8)]
    rings = [ring(bm, *section) for section in profile]
    kit.cap(bm, rings[0])
    for upper, lower in zip(rings, rings[1:]):
        kit.bridge(bm, upper, lower)

    lip = ring(bm, -80.0, 11.5, 7.4, 2.4)
    mouth = ring(bm, -80.0, 9.6, 5.5, 1.8)
    throat = ring(bm, -67.0, 4.8, 4.1, 1.3)
    kit.bridge(bm, rings[-1], lip, mat_index=1)
    kit.bridge(bm, lip, mouth, mat_index=1)
    kit.bridge(bm, mouth, throat)
    kit.cap(bm, throat)

    for side in (-1, 1):
        profiles = []
        for y, half_width, relief in [(-25.0, 0.65, 0.2), (-29.0, 1.8, 0.83),
                                      (-46.0, 1.8, 0.83), (-50.0, 0.65, 0.2)]:
            shaft_face = 9.1 + (y + 18.0) * (9.1 - 6.2) / 33.0
            outline = [(x, side * (shaft_face + offset)) for x, offset in
                       [(-half_width, -0.25), (half_width, -0.25),
                        (half_width * 0.76, relief), (-half_width * 0.76, relief)]]
            profiles.append((y, outline, 1))
        kit.loft_outline(bm, 'y', profiles)

    # The recessed splitter straightens the flow through the wide intake.
    kit.extrude_outline(bm, [(-5.6, -78.6), (5.6, -78.6), (4.55, -72.2), (-4.55, -72.2)],
                        'x', -0.65, 0.65, mat_index=1)


kit.build_part("PART_ORB_NADIR_PYLON", SOCKETS, build, size=(28, 80, 28), max_tris=1000,
               target=(0, -40, 0), distance=240)
