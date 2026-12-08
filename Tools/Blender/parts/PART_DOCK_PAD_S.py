"""PART_DOCK_PAD_S - small landing pad 40x12x40 m, pivot rear flange, deck top at Y=+6. Spec §3 / JSON §7."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

CZ = 20.7  # deck center Z (deck spans Z 1.4..40 behind the 1.4 m flange)
SOCKETS = [("Mount", 12, (0, 0, 0), (0, 0, -1)),
           ("DockPoint_ShipTouchdown_S", None, (0, 6, 20), (0, 1, 0))]


def build(bm):
    edge = kit.cham_rect(20, 19.3, 7.2, cy=CZ)
    surface = kit.cham_rect(19.1, 18.4, 6.7, cy=CZ)
    kit.loft_outline(bm, 'y', [
        (2.5, surface, 0), (3.6, edge, 0), (5.1, edge, 1), (6, surface, 0),
    ])
    kit.extrude_outline(bm, kit.cham_rect(9, 11, 3.5, cy=CZ), 'y', -4.5, 3,
                        pts2d_end=kit.cham_rect(13.8, 14.5, 4.5, cy=CZ))
    kit.box(bm, (0, -1.35, 15.5), (9.8, 9.3, 28.5))
    for side in (-1, 1):
        for end in (-1, 1):
            arm = (side * 13.2, -3.5, CZ + end * 9.2)
            tip = (side * 17.2, 3.35, CZ + end * 10.8)
            kit.beam(bm, (side * 8, -4.1, CZ + end * 9.2), arm, 1.25, mat_index=1)
            kit.beam(bm, arm, tip, 1.25, mat_index=1)
            kit.beam(bm, (side * 10.1, -3.9, CZ + end * 2), tip, 1.0)
        kit.beam(bm, (side * 13.2, -3.5, CZ - 9.6), (side * 13.2, -3.5, CZ + 9.6), 1.2, mat_index=1)
        kit.beam(bm, (side * 13.2, -3.5, CZ - 9.2), (side * 17.6, 3.35, CZ), 1.15)
        kit.beam(bm, (side * 13.2, -3.5, CZ + 9.2), (side * 17.6, 3.35, CZ), 1.15)


kit.build_part("PART_DOCK_PAD_S", SOCKETS, build, size=(40, 12, 40), target=(0, 0, 20), distance=120)
