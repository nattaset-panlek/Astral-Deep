"""PART_ARM_JUNCTION_T - 6-way junction cube, 20x20x20 m, pivot at center.

Spec: Docs/Art/Station_Modular_Parts_Kit.md section 2. Ref: Assets/AstralDeep/Model/Station/ImageRef/PART_ARM_JUNCTION_T.jpg
Run:  blender -b --factory-startup --python Tools/Blender/parts/PART_ARM_JUNCTION_T.py -- <out.fbx> [preview.png]
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import station_kit as kit  # noqa: E402

AXES = [("PosX", (1, 0, 0)), ("NegX", (-1, 0, 0)), ("PosY", (0, 1, 0)),
        ("NegY", (0, -1, 0)), ("PosZ", (0, 0, 1)), ("NegZ", (0, 0, -1))]
SOCKETS = [(label, 12, tuple(10 * c for c in normal), normal) for label, normal in AXES]


def build(bm):
    # The cast frame remains visible between six inset armored faces.
    kit.chamfered_box(bm, (8.05, 8.05, 8.05), chamfer=1.7, mat_index=1)
    shoulder = kit.cham_rect(7.04, 7.04, 1.55)
    face = kit.cham_rect(6.6, 6.6, 1.35)
    for axis in "xyz":
        for side in (-1, 1):
            kit.loft_outline(bm, axis, [
                (side * 7.85, shoulder, 0),
                (side * 8.24, shoulder, 0),
                (side * 8.64, face, 0),
            ])


kit.build_part("PART_ARM_JUNCTION_T", SOCKETS, build, size=(20, 20, 20), distance=76)
