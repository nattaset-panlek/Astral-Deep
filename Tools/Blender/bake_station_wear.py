"""Place generated scratches on convex edges using the station meshes' UVWear layer.

blender -b --python Tools/Blender/bake_station_wear.py -- <parts directory> <output PNG>
Re-export the parts with station_kit before baking from their FBXs.
"""

from collections import defaultdict
from math import cos, radians, sqrt
from pathlib import Path
import sys

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from station_uv import ATLAS_SIZE, CELL_SIZE, PALETTE, wear_cell


def convex_edges(mesh, vertices):
    """Only exterior bends qualify. Coplanar edges, seams and recesses stay clean."""
    neighbors = defaultdict(list)
    for face in mesh.polygons:
        for key in face.edge_keys:
            neighbors[tuple(sorted(key))].append(face)

    by_face = defaultdict(list)
    for (a, b), faces in neighbors.items():
        if len(faces) != 2:
            continue
        first, second = faces
        between = second.center - first.center
        if (first.normal.dot(second.normal) > cos(radians(28))
                or first.normal.dot(between) >= -0.01
                or second.normal.dot(between) <= 0.01):
            continue
        start = vertices[a]
        delta = vertices[b] - start
        length = float(np.linalg.norm(delta))
        if length < 0.4:
            continue
        edge = start, delta / length, length, (a * 29 + b * 61) % 509
        by_face[first.index].append(edge)
        by_face[second.index].append(edge)
    return by_face


def raster_triangle(uv):
    """Return its pixel slice, coverage and weights used to interpolate surface positions."""
    lower = np.maximum(np.floor(uv.min(axis=0)).astype(int), 0)
    upper = np.minimum(np.ceil(uv.max(axis=0)).astype(int), CELL_SIZE - 1)
    x0, y0 = lower
    x1, y1 = upper
    x, y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
    a, b, c = uv
    bx, by = b - a
    cx, cy = c - a
    det = bx * cy - by * cx
    if abs(det) < 1e-6:
        return None
    x, y = x - a[0], y - a[1]
    u = (x * cy - y * cx) / det
    v = (y * bx - x * by) / det
    coverage = (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1.000001)
    return (slice(y0, y1 + 1), slice(x0, x1 + 1)), coverage, u[coverage], v[coverage]


def edge_wear(positions, edges, width, pattern):
    """Use the AI mask for chip shapes, with matching coordinates on either side of an edge."""
    height, length = pattern.shape
    result = np.zeros(len(positions), dtype=np.float32)
    for start, direction, extent, offset in edges:
        along = np.clip((positions - start) @ direction, 0, extent)
        distance = np.linalg.norm(positions - (start + along[:, None] * direction), axis=1)
        corner = 1 - np.clip(np.minimum(along, extent - along) / 2.5, 0, 1)
        influence = np.clip(1 - distance / (width + 0.35 * corner), 0, 1)
        x = (along * 25 + offset).astype(int) % length
        y = (distance * 62 + offset * 3).astype(int) % height
        detail = pattern[y, x]
        broad = pattern[(y // 2 + 173) % height, (x // 2 + 231) % length]
        chip = np.clip(2.15 * (np.maximum(detail, 0.70 * broad) - 0.055), 0, 1)
        np.maximum(result, influence ** 0.66 * chip, out=result)
    return result


def pad_charts(tile, occupied):
    """Extend texels a few pixels past chart edges for bilinear and mip filtering."""
    for _ in range(4):
        expanded = occupied.copy()
        for axis in (0, 1):
            for shift in (-1, 1):
                source = np.roll(occupied, shift, axis=axis)
                destination = source & ~expanded
                tile[destination] = np.roll(tile, shift, axis=axis)[destination]
                expanded[destination] = True
        occupied = expanded


def bake_part(mesh, column, row, pattern):
    vertices = np.array([v.co[:] for v in mesh.vertices], dtype=np.float32)
    uv = np.array([corner.vector[:] for corner in mesh.uv_layers["UVWear"].uv])
    uv = uv * ATLAS_SIZE - np.array([column, row]) * CELL_SIZE
    tile = np.zeros((CELL_SIZE, CELL_SIZE), dtype=np.float32)
    occupied = np.zeros(tile.shape, dtype=bool)
    edges = convex_edges(mesh, vertices)
    mesh.calc_loop_triangles()
    for triangle in mesh.loop_triangles:
        raster = raster_triangle(uv[list(triangle.loops)])
        if raster is None:
            continue
        window, coverage, u, v = raster
        occupied[window][coverage] = True
        face = mesh.polygons[triangle.polygon_index]
        if face.index not in edges:
            continue
        a, b, c = vertices[list(triangle.vertices)]
        positions = a + u[:, None] * (b - a) + v[:, None] * (c - a)
        width = min(1.30, max(0.34, 0.082 * sqrt(face.area)))
        values = edge_wear(positions, edges[face.index], width, pattern)
        pixels = tile[window]
        pixels[coverage] = np.maximum(pixels[coverage], values)

    pad_charts(tile, occupied)
    return tile


def bake(parts, output):
    scratch = bpy.data.images.load(str(Path(__file__).with_name("Station_WearSource.png")))
    scratch.colorspace_settings.name = "Non-Color"
    pixels = np.empty(len(scratch.pixels), dtype=np.float32)
    scratch.pixels.foreach_get(pixels)
    pattern = pixels.reshape(scratch.size[1], scratch.size[0], 4)[:, :, 0]
    atlas = np.zeros((ATLAS_SIZE, ATLAS_SIZE), dtype=np.float32)
    for name in PALETTE:
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.object.delete()
        bpy.ops.import_scene.fbx(filepath=str(parts / (name + ".fbx")))
        mesh, = (obj.data for obj in bpy.context.selected_objects if obj.type == 'MESH')
        column, row = wear_cell(name)
        tile = bake_part(mesh, column, row, pattern)
        assert np.max(tile) > 0.27, f"{name}: no usable edge wear"
        atlas[row * CELL_SIZE:(row + 1) * CELL_SIZE, column * CELL_SIZE:(column + 1) * CELL_SIZE] = tile
        print(f"{name}: {np.count_nonzero(tile > 0.27)} wear texels")

    image = bpy.data.images.new("Station_EdgeWear", ATLAS_SIZE, ATLAS_SIZE, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    rgba = np.ones((ATLAS_SIZE, ATLAS_SIZE, 4), dtype=np.float32)
    rgba[:, :, :3] = atlas[:, :, None]
    image.pixels.foreach_set(rgba.ravel())
    image.file_format = "PNG"
    image.filepath_raw = str(output)
    image.save()


if __name__ == "__main__":
    parts_path, output_path = map(Path, sys.argv[sys.argv.index("--") + 1:])
    bake(parts_path.resolve(), output_path.resolve())
