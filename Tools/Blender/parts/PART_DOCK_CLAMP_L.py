"""PART_DOCK_CLAMP_L - large ship docking gantry 32x28x90 m, pivot root flange, extends +Z. Spec §3 / JSON §7.
Berth anchor sits outside the mesh at X=+46; clamp arms reach toward +X."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

SOCKETS = [("Mount", 12, (0, 0, 0), (0, 0, -1)),
           ("DockPoint_ShipBerth_L", None, (46, 0, 45), (1, 0, 0))]


def build(bm):
    heel = kit.cham_rect(7.4, 8.4, 2.7, cx=-0.2)
    hull = kit.cham_rect(7.7, 14, 3.8, cx=-8.3)
    joint = kit.cham_rect(7.2, 13.5, 3.55, cx=-8.3)
    nose = kit.cham_rect(5.9, 10.3, 2.7, cx=-8.3)
    kit.loft_outline(bm, 'z', [
        (1.3, heel, 1), (4.5, heel, 1), (13, hull, 0), (31, hull, 0),
        (32.4, joint, 1), (33.8, hull, 1), (59, hull, 0), (60.4, joint, 1),
        (61.8, hull, 1), (85.2, hull, 0), (90, nose, 0),
    ])

    jaw = [(8.2, 2.15), (10.9, 3.65), (14.5, 3.65), (16, 2.7), (16, 1.6), (11.2, 1.7), (9.2, 0.85)]
    for z in (27, 62):
        kit.extrude_outline(bm, kit.cham_rect(5.5, 5, 1.5, cx=z), 'x', -1.5, 2.6, mat_index=1)
        kit.extrude_outline(bm, kit.cham_rect(2.95, 2.3, 0.75, cx=z), 'x', 1.8, 9.8)
        kit.extrude_outline(bm, kit.cham_rect(3.65, 2.6, 0.8, cx=z), 'x', 8.4, 10.4, mat_index=1)
        for side in (-1, 1):
            fork = [(x, side * offset) for x, offset in jaw]
            kit.extrude_outline(bm, fork, 'z', z - 2.35, z + 2.35, mat_index=1)


kit.build_part("PART_DOCK_CLAMP_L", SOCKETS, build, size=(32, 28, 90), target=(0, 0, 45), distance=230)
