"""PART_CORE_RING_SEG - 90deg quarter ring, R=120 m, 24x24 octagonal section, pivot at ring center.

Spec: Docs/Art/Station_Modular_Parts_Kit.md section 1 / JSON section 7. 4 copies at Y=0/90/180/270 make a 240 m ring.
Run:  blender -b --factory-startup --python Tools/Blender/parts/PART_CORE_RING_SEG.py -- <out.fbx> [preview.png]
"""
import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

R = 120.0
D = 0.70711
SOCKETS = [  # (name, across, pos, normal)
    ("ArcStart", 24, (R, 0, 0), (0, 0, -1)),
    ("ArcEnd", 24, (0, 0, R), (-1, 0, 0)),
    ("InnerSpoke", 12, (76.37, 0, 76.37), (-D, 0, -D)),
    ("OuterMount", 12, (93.34, 0, 93.34), (D, 0, D)),
]


def build(bm):
    # Keep the curved hull continuous through the wide midspan and end collars.
    profiles = [(1.4, 11.6, 1), (3.3, 11.6, 1), (4.6, 10.25, 1)]
    profiles += [(a, 10.25, 0) for a in (12, 19.5, 27, 34.5, 42)]
    profiles += [(43.2, 10.65, 1), (45, 10.65, 1), (46.8, 10.65, 1)]
    profiles += [(a, 10.25, 0) for a in (48, 55.5, 63, 70.5, 78, 85.4)]
    profiles += [(86.7, 11.6, 1), (88.6, 11.6, 1)]
    previous = None
    for angle, half, material in profiles:
        theta = math.radians(angle)
        height = 11.8 if 43 <= angle <= 47 else half
        outline = kit.cham_rect(half, height, 5.5)
        current = kit.loop(bm, [
            ((R + offset) * math.cos(theta), y, (R + offset) * math.sin(theta))
            for offset, y in outline
        ])
        if previous is not None:
            faces = kit.bridge(bm, previous, current, material)
            if material == 0:
                for edge in (2, 4):
                    faces[edge].material_index = 1
        else:
            kit.cap(bm, current, 1)
        previous = current
    kit.cap(bm, previous, 1)


kit.build_part("PART_CORE_RING_SEG", SOCKETS, build, size=(132, 24, 132), max_tris=3000,
               target=(66, 0, 66), distance=365, recessed_sockets=("ArcStart", "ArcEnd"))
