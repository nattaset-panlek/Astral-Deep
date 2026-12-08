"""PART_CORE_SPINE - vertical octagonal spine column, 24x60x24 m, pivot at bottom flange center.

Spec: Docs/Art/Station_Modular_Parts_Kit.md section 1 / JSON section 7.
Run:  blender -b --factory-startup --python Tools/Blender/parts/PART_CORE_SPINE.py -- <out.fbx> [preview.png]
"""
import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

H = 60.0
SOCKETS = [  # (name, across, pos, normal)
    ("Base", 24, (0, 0, 0), (0, -1, 0)), ("Top", 24, (0, H, 0), (0, 1, 0)),
    ("Mid_N", 12, (0, 30, 12), (0, 0, 1)), ("Mid_S", 12, (0, 30, -12), (0, 0, -1)),
    ("Mid_E", 12, (12, 30, 0), (1, 0, 0)), ("Mid_W", 12, (-12, 30, 0), (-1, 0, 0)),
]


def build(bm):
    shoulder = kit.cham_rect(11.15, 11.15, 6.53)
    shaft = kit.cham_rect(9.6, 9.6, 5.62)
    socket_belt = kit.cham_rect(10.63, 10.63, 6.23)
    kit.loft_outline(bm, 'y', [
        (2.7, shoulder, 0), (4.7, shoulder, 1), (6.5, shaft, 0),
        (24.5, shaft, 0), (26, socket_belt, 0), (34, socket_belt, 0),
        (35.5, shaft, 0), (53.5, shaft, 0), (55.3, shoulder, 0),
        (57.3, shoulder, 1),
    ])

    radius = 9.5 / math.cos(math.radians(22.5))
    for i in range(8):
        angle = math.radians(22.5 + 45 * i)
        x, z = radius * math.cos(angle), radius * math.sin(angle)
        kit.box(bm, (x, H / 2, z), (1.45, 51.5, 1.45), yaw_deg=-math.degrees(angle), mat_index=1)


kit.build_part("PART_CORE_SPINE", SOCKETS, build, size=(24, 60, 24), target=(0, 30, 0), distance=184)
