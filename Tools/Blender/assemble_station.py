"""Assemble station recipes (Docs/Art/Station_Modular_Parts_Kit.md §6) from the exported part FBXs by
snapping Socket_ empties (child socket at parent socket, normals opposite), then render a preview per recipe.
Preview only: nothing is written to Assets/. Colors are random per part so parts are easy to tell apart.

Run: blender -b --factory-startup --python Tools/Blender/assemble_station.py -- <parts_dir> <out_dir> [recipe ...]
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import station_kit as kit  # noqa: E402

# step: (id, part, parent_id, parent_socket, child_socket); first step is the root at the origin.
RECIPES = {
    "OUTPOST_Z10": [
        ("hub", "PART_CORE_HUB_S", None, None, None),
        ("spire", "PART_UTIL_SPIRE_COMMS", "hub", "Top", "Base"),
        ("silo", "PART_UTIL_FUEL_SILO", "hub", "Bottom", "Mount"),        # CORE_24 -> ARM_12 size mismatch (spec)
        ("trN", "PART_ARM_TRUSS", "hub", "North", "Root"),
        ("padS", "PART_DOCK_PAD_S", "trN", "Tip", "Mount"),
        ("trE", "PART_ARM_TRUSS", "hub", "East", "Root"),
        ("padM", "PART_DOCK_PAD_M", "trE", "Tip", "Mount"),
        ("trW", "PART_ARM_TRUSS", "hub", "West", "Root"),
        ("clamp", "PART_DOCK_CLAMP_L", "trW", "Tip", "Mount"),
        ("junc", "PART_ARM_JUNCTION_T", "hub", "South", "PosZ"),
        ("radL", "PART_UTIL_RADIATOR", "junc", "NegX", "Mount"),
        ("radR", "PART_UTIL_RADIATOR", "junc", "PosX", "Mount"),
    ],
    "MINING_FOUNDRY": [
        ("hub", "PART_CORE_HUB_S", None, None, None),
        ("hangar", "PART_DOCK_HANGAR_L", "hub", "North", "Rear"),         # ARM_12 -> CORE_24 size mismatch (spec)
        ("trE", "PART_ARM_TRUSS", "hub", "East", "Root"),
        ("refE", "PART_UTIL_REFINERY", "trE", "Tip", "Mount"),
        ("radE", "PART_UTIL_RADIATOR", "refE", "EndCap", "Mount"),
        ("trW", "PART_ARM_TRUSS", "hub", "West", "Root"),
        ("refW", "PART_UTIL_REFINERY", "trW", "Tip", "Mount"),
        ("radW", "PART_UTIL_RADIATOR", "refW", "EndCap", "Mount"),
        ("vault1", "PART_UTIL_CARGO_VAULT", "hub", "South", "Rear"),
        ("vault2", "PART_UTIL_CARGO_VAULT", "vault1", "Front", "Rear"),
        ("padS", "PART_DOCK_PAD_S", "vault2", "Front", "Mount"),          # spec says roof; Top would stand the pad on edge
    ],
}


def load(parts_dir, part):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(parts_dir, part + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    root = next(o for o in new if o.type == 'MESH')
    socks = {o.name.split('.')[0].removeprefix("Socket_"): o for o in new if o.type == 'EMPTY'}
    return root, socks


def snap(child_root, child_sock, parent_sock):
    """Move child so child_sock sits on parent_sock with opposite normal.
    After FBX import a socket's normal is its local +Z and its up is local +Y (importer adds a 90deg X),
    so flip 180deg about local Y."""
    bpy.context.view_layer.update()
    target = parent_sock.matrix_world.normalized() @ Matrix.Rotation(math.pi, 4, 'Y')
    rel = child_root.matrix_world.inverted() @ child_sock.matrix_world
    child_root.matrix_world = target @ rel.inverted()


def render(path):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == 'MESH' for c in o.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    center, d = (lo + hi) / 2, (hi - lo).length * 1.5
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'RANDOM'
    scene.display.shading.show_cavity = True
    world = bpy.data.worlds.new("Black")
    world.color = (0, 0, 0)
    scene.world = world
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(cam)
    cam.data.clip_end = d * 4
    cam.location = center + kit.u(0.62, 0.5, 0.62).normalized() * d
    cam.rotation_euler = (center - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print(f"[assemble] {path} size_unity=({hi.x - lo.x:.0f}, {hi.z - lo.z:.0f}, {hi.y - lo.y:.0f})")


args = kit.script_args()
parts_dir, out_dir = args[0], args[1]
for name in args[2:] or RECIPES:
    kit.reset_scene()
    placed = {}
    for sid, part, parent, psock, csock in RECIPES[name]:
        root, socks = load(parts_dir, part)
        if parent:
            assert psock in placed[parent][1], f"{name}: {parent} has no socket {psock}"
            assert csock in socks, f"{name}: {part} has no socket {csock}"
            snap(root, socks[csock], placed[parent][1][psock])
        placed[sid] = (root, socks)
    render(os.path.join(out_dir, f"STATION_{name}.png"))
