"""Shared low-poly helpers for Astral Deep station parts (Blender 5.x, run headless with -b).

All dimensions are Unity metres and Unity axes (+X right, +Y up, +Z forward).
Use u() to convert a Unity position to Blender space; never place geometry in Blender axes directly.
"""
import math
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from station_uv import add_wear_uv, apply_station_uv

# Octagon with flats on the axes: 12 m across flats -> circumradius 6 / cos(22.5deg).
OCT_ROT = math.radians(22.5)


def u(x, y, z):
    """Unity (x, y, z) -> Blender vector, for export_fbx() settings. Verified by Unity import (SKILL.md)."""
    return Vector((-x, -z, y))


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.scene.unit_settings.scale_length = 1.0


def material(name, rgb, roughness=0.6, metallic=0.4):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1.0)
    mat.roughness = roughness
    mat.metallic = metallic
    return mat


def chamfered_box(bm, half, chamfer, mat_index=0):
    """Box of half-extent `half` (Unity xyz) with 1-segment chamfered edges (26 faces)."""
    geom = bmesh.ops.create_cube(bm, size=1.0)
    verts = geom["verts"]
    hx, hy, hz = half
    bmesh.ops.scale(bm, vec=u(hx * 2, hy * 2, hz * 2), verts=verts)
    edges = list({e for v in verts for e in v.link_edges})
    bmesh.ops.bevel(bm, geom=verts + edges, offset=chamfer, segments=1, affect='EDGES', profile=0.5)
    for f in bm.faces:
        f.material_index = mat_index


def box(bm, center, size, yaw_deg=0.0, mat_index=0):
    """Axis box in Unity space (center, size xyz), optionally yawed about Unity +Y. 12 tris."""
    c = math.cos(math.radians(yaw_deg))
    s = math.sin(math.radians(yaw_deg))
    hx, hy, hz = (v / 2 for v in size)
    vs = []
    for dx, dy, dz in [(-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1),
                       (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)]:
        x, z = dx * hx, dz * hz
        vs.append(bm.verts.new(u(center[0] + x * c + z * s, center[1] + dy * hy, center[2] - x * s + z * c)))
    for idx in [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]:
        bm.faces.new([vs[i] for i in idx]).material_index = mat_index


def oct_prism(bm, across, start, end, caps=True, mat_index=0, across_end=None):
    """Octagonal prism (flats on the axes) from Unity point `start` to `end`. 16 side tris + 12 per cap.
    `across_end` makes a frustum (tapers, cones). Skip caps that a flange covers (caps=False)."""
    a, b = u(*start), u(*end)
    rot = _frame(b - a)
    r0 = _octagon(bm, across, Matrix.Translation(a) @ rot)
    r1 = _octagon(bm, across_end or across, Matrix.Translation(b) @ rot)
    faces = [bm.faces.new((r0[i], r0[(i + 1) % 8], r1[(i + 1) % 8], r1[i])) for i in range(8)]
    if caps:
        faces += [bm.faces.new(r0), bm.faces.new(r1)]
    for f in faces:
        f.material_index = mat_index
    return faces


def oct_sweep(bm, across, points, caps=True, mat_index=0):
    """Octagonal tube swept through Unity `points` (curves, pipes). Flats stay aligned with Unity up
    (no twist, unlike to_track_quat). 16 tris per span + 12 per cap."""
    pts = [u(*p) for p in points]
    rings = []
    for i, p in enumerate(pts):
        t = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]
        rings.append(_octagon(bm, across, Matrix.Translation(p) @ _frame(t)))
    faces = [bm.faces.new((a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i]))
             for a, b in zip(rings, rings[1:]) for i in range(8)]
    if caps:
        faces += [bm.faces.new(rings[0]), bm.faces.new(rings[-1])]
    for f in faces:
        f.material_index = mat_index
    return faces


def _frame(direction):
    """4x4 rotation whose local +Z = direction and local +Y stays toward Unity up (no twist)."""
    t = Vector(direction).normalized()
    up = Vector((0, 0, 1)) if abs(t.z) < 0.99 else Vector((0, -1, 0))  # Unity up = Blender +Z
    x = up.cross(t).normalized()
    return Matrix((x, t.cross(x), t)).transposed().to_4x4()


def loop(bm, points):
    """Verts for a closed loop of Unity points."""
    return [bm.verts.new(u(*p)) for p in points]


def bridge(bm, a, b, mat_index=0):
    """Quad strip between two equal-length closed loops."""
    n = len(a)
    faces = [bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])) for i in range(n)]
    for f in faces:
        f.material_index = mat_index
    return faces


def cap(bm, ring, mat_index=0):
    f = bm.faces.new(ring)
    f.material_index = mat_index
    return f


def cham_rect(hw, hh, c, cx=0.0, cy=0.0):
    """2D chamfered rectangle (8 points): half width/height, corner cut c."""
    return [(cx + x, cy + y) for x, y in [(hw - c, -hh), (hw, -hh + c), (hw, hh - c), (hw - c, hh),
                                          (-hw + c, hh), (-hw, hh - c), (-hw, -hh + c), (-hw + c, -hh)]]


def _to3(p, axis, a):
    return {'x': (a, p[1], p[0]), 'y': (p[0], a, p[1]), 'z': (p[0], p[1], a)}[axis]


def extrude_outline(bm, pts2d, axis, a0, a1, caps=True, mat_index=0, pts2d_end=None):
    """Prism of a 2D outline along a Unity axis from a0 to a1.
    2D coords: axis 'y' -> (x, z), 'z' -> (x, y), 'x' -> (z, y). `pts2d_end` tapers the far end."""
    r0 = loop(bm, [_to3(p, axis, a0) for p in pts2d])
    r1 = loop(bm, [_to3(p, axis, a1) for p in (pts2d_end or pts2d)])
    faces = bridge(bm, r0, r1, mat_index)
    if caps:
        faces += [cap(bm, r0, mat_index), cap(bm, r1, mat_index)]
    return faces


def loft_outline(bm, axis, profiles):
    """Closed hull through (position, outline, material) profiles, in extrude_outline coordinates.

    Each strip takes the material from its ending profile. The end caps take their own profile's material.
    """
    rings = [loop(bm, [_to3(p, axis, at) for p in outline]) for at, outline, _ in profiles]
    cap(bm, rings[0], profiles[0][2])
    for previous, current, (_, _, mat_index) in zip(rings, rings[1:], profiles[1:]):
        bridge(bm, previous, current, mat_index)
    cap(bm, rings[-1], profiles[-1][2])


def beam(bm, a, b, w, mat_index=0):
    """Square beam (strut, longeron, cage bar) of width w from Unity point a to b. 12 tris."""
    pa, pb = u(*a), u(*b)
    fr = _frame(pb - pa).to_3x3()
    h = w / 2
    corners = [fr @ Vector((x, y, 0)) for x, y in [(-h, -h), (h, -h), (h, h), (-h, h)]]
    r0 = [bm.verts.new(pa + c) for c in corners]
    r1 = [bm.verts.new(pb + c) for c in corners]
    for f in bridge(bm, r0, r1, mat_index) + [cap(bm, r0, mat_index), cap(bm, r1, mat_index)]:
        f.material_index = mat_index


def sphere(bm, center, r, mat_index=0):
    """Low-poly sphere (8x6, 80 tris) for tanks."""
    geom = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=r,
                                     matrix=Matrix.Translation(u(*center)))
    for f in {f for v in geom["verts"] for f in v.link_faces}:
        f.material_index = mat_index


def build_part(name, sockets, build, size, max_tris=1000, target=(0, 0, 0), distance=100.0, tol=0.05,
               recessed_sockets=()):
    """Standard part pipeline: build(bm) -> flanges -> mesh -> sockets -> checks -> preview -> FBX.
    sockets: (name, across or None, pos, normal); across=None = gameplay anchor (DockPoint_*) without flange.
    Names without a prefix get 'Socket_'. Args after `--`: <out.fbx> [preview.png]."""
    args = script_args()
    reset_scene()
    mats = [material("Station_Hull", (0.045, 0.045, 0.05)), material("Station_Trim", (0.16, 0.16, 0.17))]
    bm = bmesh.new()
    build(bm)
    socket_face = bm.faces.layers.int.new("station_socket_face")
    for sname, across, pos, n in sockets:
        if across:
            if sname in recessed_sockets:
                faces = flange(bm, u(*pos), u(*n), across=across, base_depth=3.5, recess_depth=1.25)
                faces[-1].material_index = 0
            else:
                faces = flange(bm, u(*pos), u(*n), across=across, base_depth=3.5)
            for face in faces:
                face[socket_face] = 1
    obj = finish_mesh(name, bm, mats)
    add_wear_uv(obj.data, name)
    apply_station_uv(obj.data, name, sockets)
    for sname, _, pos, n in sockets:
        add_socket(obj, sname if sname.startswith("DockPoint_") else f"Socket_{sname}", pos, n)
    tris, got = report(obj)
    assert tris < max_tris, f"poly budget blown: {tris} >= {max_tris} tris"
    assert all(abs(a - b) < tol for a, b in zip(got, size)), f"bounds must be {size}, got {got}"
    if len(args) > 1:
        render_preview(args[1], target=target, distance=distance)
    export_fbx(args[0])


def _octagon(bm, across_flats, at):
    r = (across_flats / 2) / math.cos(math.radians(22.5))
    ring = bmesh.ops.create_circle(bm, cap_ends=False, segments=8, radius=r,
                                   matrix=at @ Matrix.Rotation(OCT_ROT, 4, 'Z'))
    return ring["verts"]


def flange(bm, center, normal, across=12.0, base_depth=1.5, mat_index=1, recess_depth=0.35):
    """Octagonal mating flange (SOCK_ARM_12 / SOCK_CAP_12: across=12, SOCK_CORE_24: across=24).

    Mating face sits exactly at `center` facing `normal`. Profile (outward): base plate `across`
    wide, step in to a rim, shallow recessed center; all scaled by across/12.
    `base_depth` (unscaled, m) is how far the buried edge sinks below the mating face.
    `recess_depth` is the socket floor depth at the 12 m scale and leaves the mating rim in place.
    No back cap: the flange is meant to sink into the body it is attached to.
    Every part must use this function so flanges mate identically.
    """
    k = across / 12.0
    n = Vector(normal).normalized()
    rot = n.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    # profile rows: (across_flats, offset from mating face along -normal), at 12 m scale
    profile = [
        (12.0, base_depth / k),  # buried edge
        (12.0, 0.7),          # base plate top
        (10.4, 0.7),          # step in
        (10.4, 0.0),          # rim top = mating face
        (8.6, 0.0),           # rim inner edge
        (8.6, recess_depth),  # recess floor edge
    ]
    rings = []
    for af, d in profile:
        af, d = af * k, d * k
        at = Matrix.Translation(center - n * d) @ rot
        rings.append(_octagon(bm, af, at))
    faces = []
    for a, b in zip(rings, rings[1:]):
        for i in range(8):
            faces.append(bm.faces.new((a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i])))
    faces.append(bm.faces.new(rings[-1]))  # recess floor
    for f in faces:
        f.material_index = mat_index
    return faces


def finish_mesh(name, bm, materials):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for m in materials:
        mesh.materials.append(m)
    for p in mesh.polygons:
        p.use_smooth = False  # flat-shaded hard surface, no custom normals needed
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    return obj


def add_socket(parent, name, pos, normal):
    """Empty child at Unity pos; in Unity its transform.forward = normal (Blender local -Y maps to Unity +Z)."""
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = 'SINGLE_ARROW'
    e.empty_display_size = 2.0
    e.location = u(*pos)
    e.rotation_mode = 'QUATERNION'
    e.rotation_quaternion = u(*normal).to_track_quat('-Y', 'Z')
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    return e


def report(obj):
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    xs = [(obj.matrix_world @ v.co) for v in obj.data.vertices]
    b = [max(c[i] for c in xs) - min(c[i] for c in xs) for i in range(3)]
    size = (b[0], b[2], b[1])  # Unity order (x, y, z)
    print(f"[station_kit] {obj.name}: verts={len(obj.data.vertices)} tris={tris} "
          f"size_unity=({size[0]:.2f}, {size[1]:.2f}, {size[2]:.2f})")
    return tris, size


def export_fbx(path):
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, object_types={'MESH', 'EMPTY'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        mesh_smooth_type='FACE', add_leaf_bones=False, use_mesh_modifiers=True)
    print(f"[station_kit] exported {path}")


def render_preview(path, target, distance):
    """Workbench 3/4 preview on black, like the ImageRef shots."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.display.shading.show_cavity = True
    scene.display.shading.show_object_outline = False
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("Black")
    world.color = (0, 0, 0)
    scene.world = world
    scene.display.shading.background_type = 'WORLD'
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
    scene.collection.objects.link(cam)
    d = distance
    cam.data.clip_end = d * 4  # default 100 m clips big parts
    cam.location = u(d * 0.62, d * 0.45, d * 0.62) + u(*target)  # front-right-above: shows +Z ends (hangar mouth)
    cam.rotation_euler = (u(*target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    print(f"[station_kit] preview {path}")


def script_args():
    """Args after `--` on the blender command line."""
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
