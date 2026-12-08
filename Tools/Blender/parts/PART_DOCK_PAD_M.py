"""PART_DOCK_PAD_M - medium landing deck 72x16x72 m, pivot rear flange, deck top at Y=+8. Spec §3 / JSON §7."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

CZ = 36.7  # deck center Z (deck spans Z 1.4..72)
SOCKETS = [("Mount", 12, (0, 0, 0), (0, 0, -1)),
           ("DockPoint_ShipTouchdown_M", None, (0, 8, 36), (0, 1, 0))]


def build(bm):
    edge = kit.cham_rect(36, 35.3, 10.2, cy=CZ)
    surface = kit.cham_rect(35.2, 34.5, 8.8, cy=CZ)
    kit.loft_outline(bm, 'y', [
        (3.3, surface, 0), (4.9, edge, 0), (6.7, edge, 1), (8, surface, 0),
    ])
    kit.extrude_outline(bm, kit.cham_rect(11, 20, 4, cy=CZ), 'y', -8, 4.4,
                        pts2d_end=kit.cham_rect(19, 28, 7, cy=CZ))
    kit.box(bm, (0, -0.7, 14.5), (11.4, 11.7, 26.8))

    # Twin cantilever frames carry the deck out to its broad corners.
    for side in (-1, 1):
        for end in (-1, 1):
            inner = (side * 10, -6.5, CZ + end * 18)
            heel = (side * 23, -6.5, CZ + end * 17)
            shoulder = (side * 30.2, 4, CZ + end * 22)
            kit.beam(bm, inner, heel, 2.0, mat_index=1)
            kit.beam(bm, heel, shoulder, 2.0, mat_index=1)
            kit.beam(bm, inner, shoulder, 2.0)
            kit.beam(bm, heel, (side * 30.2, 4, CZ + end * 5), 1.6)
        kit.beam(bm, (side * 23, -6.5, CZ - 17.5), (side * 23, -6.5, CZ + 17.5), 2.0, mat_index=1)


kit.build_part("PART_DOCK_PAD_M", SOCKETS, build, size=(72, 16, 72), target=(0, 0, 36), distance=210)
