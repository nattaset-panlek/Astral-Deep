"""PART_CORE_HUB_S - octagonal core hub, 40x40x40 m, pivot at center.

Spec: Docs/Art/Station_Modular_Parts_Kit.md section 1 / JSON section 7.
Run:  blender -b --factory-startup --python Tools/Blender/parts/PART_CORE_HUB_S.py -- <out.fbx> [preview.png]
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

PORTS = [
    ("Top", 24, (0, 1, 0)), ("Bottom", 24, (0, -1, 0)),
    ("North", 12, (0, 0, 1)), ("South", 12, (0, 0, -1)),
    ("East", 12, (1, 0, 0)), ("West", 12, (-1, 0, 0)),
]
SOCKETS = [(label, across, tuple(20 * c for c in normal), normal) for label, across, normal in PORTS]


def build(bm):
    crown = kit.cham_rect(13.8, 13.8, 4)
    shoulder = kit.cham_rect(16.5, 16.5, 4.8)
    belt = kit.cham_rect(17.8, 17.8, 4.7)
    kit.loft_outline(bm, 'y', [
        (-17.25, crown, 0), (-15.2, shoulder, 1), (-12.2, belt, 0),
        (12.2, belt, 0), (15.2, shoulder, 1), (17.25, crown, 0),
    ])

    # Broad lateral armor collars frame the smaller standard arm sockets.
    seat = kit.cham_rect(12.4, 11.3, 3.8)
    face = kit.cham_rect(11.4, 10.3, 3.5)
    for axis in "xz":
        for side in (-1, 1):
            kit.loft_outline(bm, axis, [
                (side * 17.55, seat, 0),
                (side * 18.18, seat, 0),
                (side * 18.62, face, 0),
            ])


kit.build_part("PART_CORE_HUB_S", SOCKETS, build, size=(40, 40, 40), distance=150)
