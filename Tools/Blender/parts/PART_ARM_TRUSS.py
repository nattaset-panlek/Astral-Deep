"""PART_ARM_TRUSS - girder truss arm 12x12x40 m, pivot root flange, extends +Z. Spec §2 / JSON §7."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

L = 40.0
C = 3.85  # longeron offset from axis
SOCKETS = [("Root", 12, (0, 0, 0), (0, 0, -1)), ("Tip", 12, (0, 0, L), (0, 0, 1)),
           ("Side_L", 12, (-6, 0, 20), (-1, 0, 0)), ("Side_R", 12, (6, 0, 20), (1, 0, 0))]


def build(bm):
    kit.oct_prism(bm, 4.8, (0, 0, 2), (0, 0, L - 2))
    throat = kit.cham_rect(4.65, 4.65, 1.9)
    collar = kit.cham_rect(5.75, 5.75, 2.65)
    saddle = kit.cham_rect(4.75, 5.2, 1.45)
    for z, direction in ((0, 1), (L, -1)):
        kit.loft_outline(bm, 'z', [
            (z + 1.3 * direction, collar, 1), (z + 3.85 * direction, collar, 1),
            (z + 5.3 * direction, throat, 0),
        ])
    kit.loft_outline(bm, 'z', [
        (16.4, throat, 0), (17.3, saddle, 1), (22.7, saddle, 0), (23.6, throat, 1),
    ])

    corners = [(C, C), (-C, C), (-C, -C), (C, -C)]
    for x, y in corners:
        kit.beam(bm, (x, y, 3.5), (x, y, L - 3.5), 1.05, mat_index=1)
    for i in range(4):
        (x0, y0), (x1, y1) = corners[i], corners[(i + 1) % 4]
        for z0, z1 in ((4.6, 17.6), (L - 4.6, 22.4)):
            kit.beam(bm, (x0, y0, z0), (x1, y1, z1), 0.8)
            if i % 2:
                kit.beam(bm, (x1, y1, z0), (x0, y0, z1), 0.8)


kit.build_part("PART_ARM_TRUSS", SOCKETS, build, size=(12, 12, 40), target=(0, 0, 20), distance=110,
               recessed_sockets=("Root", "Tip"))
