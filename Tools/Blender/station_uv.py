"""Map station UV0 to the shared 4×4 Station_BaseColor atlas."""

from math import atan2, degrees

from mathutils import Vector

CERAMIC, NAVY, TEAL, COPPER, SAFETY, TITANIUM, GRAPHITE, SLATE = range(8)
LANDING, RUNWAY, HANGAR, SERVICE, CARGO, POWER, DRIVE, CONTROL = range(8, 16)

# Hull and trim assignments follow the existing structural boundaries in each mesh.
PALETTE = {
    "PART_ARM_JUNCTION_T": (TITANIUM, NAVY),
    "PART_ARM_TRUSS": (NAVY, TITANIUM),
    "PART_CORE_HUB_S": (CERAMIC, NAVY),
    "PART_CORE_RING_SEG": (CERAMIC, TEAL),
    "PART_CORE_SPINE": (NAVY, TITANIUM),
    "PART_DOCK_CLAMP_L": (NAVY, COPPER),
    "PART_DOCK_HANGAR_L": (CERAMIC, TITANIUM),
    "PART_DOCK_PAD_M": (CERAMIC, TITANIUM),
    "PART_DOCK_PAD_S": (CERAMIC, TITANIUM),
    "PART_FLEET_DRIVE_BLOCK": (GRAPHITE, SLATE),
    "PART_ORB_NADIR_PYLON": (NAVY, COPPER),
    "PART_UTIL_CARGO_VAULT": (TEAL, TITANIUM),
    "PART_UTIL_FUEL_SILO": (CERAMIC, COPPER),
    "PART_UTIL_RADIATOR": (TITANIUM, GRAPHITE),
    "PART_UTIL_REFINERY": (GRAPHITE, COPPER),
    "PART_UTIL_SPIRE_COMMS": (CERAMIC, TEAL),
}

ATLAS_SIZE = 2048
CELL_SIZE = 512
CELL_INSET = 16


def wear_cell(name):
    index = tuple(PALETTE).index(name)
    return index % 4, 3 - index // 4


def add_wear_uv(mesh, name):
    """Save the part's unwrap in a cell of the shared wear atlas (UV1)."""
    base_index = mesh.uv_layers.active_index
    wear = mesh.uv_layers.new(name="UVWear", do_init=False)
    base = mesh.uv_layers[base_index]
    column, row = wear_cell(name)
    span = CELL_SIZE - 2 * CELL_INSET
    for source, target in zip(base.uv, wear.uv):
        u, v = source.vector
        target.vector = ((column * CELL_SIZE + CELL_INSET + u * span) / ATLAS_SIZE,
                         (row * CELL_SIZE + CELL_INSET + v * span) / ATLAS_SIZE)
    mesh.uv_layers.active_index = base_index


def surface_art(name, face):
    """Choose artwork only for exposed surfaces large enough to carry it."""
    x, y, z = face.center
    nx, ny, nz = face.normal
    is_trim = face.material_index == 1
    side = abs(nz) < 0.25

    if name == "PART_DOCK_HANGAR_L":
        if abs(z + 22) < 0.001 and nz > 0.999:
            return RUNWAY
        if is_trim and -y > 135:
            return SAFETY
        if not is_trim and face.area > 750:
            if abs(z - 27.2) < 0.001 and nz > 0.999:
                return HANGAR
            if abs(abs(x) - 58.6) < 0.001 and abs(nx) > 0.999:
                return HANGAR
            if abs(abs(x) - 50) < 0.001 and abs(nx) > 0.999:
                return SERVICE
            if abs(y + 20) < 0.001 and ny < -0.999:
                return SERVICE
    elif name == "PART_CORE_HUB_S" and not is_trim and side:
        if abs(max(abs(x), abs(y)) - 18.62) < 0.001 and len(face.vertices) == 8:
            return CONTROL
    elif name == "PART_CORE_RING_SEG" and not is_trim and nz > 0.999:
        if 20 < degrees(atan2(-y, -x)) < 27:
            return CONTROL
    elif name == "PART_CORE_SPINE" and not is_trim and side and face.area > 140:
        return SERVICE
    elif name == "PART_DOCK_CLAMP_L" and not is_trim and abs(nx) > 0.999 and face.area > 330:
        return SERVICE
    elif name == "PART_UTIL_CARGO_VAULT" and is_trim:
        if (abs(x) > 18.5 and abs(nx) > 0.999) or (nz > 0.999 and abs(x) > 10 and -y < 25):
            return CARGO
    elif name == "PART_UTIL_REFINERY" and not is_trim and abs(y + 25) < 0.001 and face.area > 350:
        if nz > 0.9 or abs(nx) > 0.9:
            return POWER
    elif name == "PART_UTIL_FUEL_SILO" and is_trim and abs(z) < 0.001 and abs(x) > 12 and abs(nx) > 0.9:
        return POWER
    elif name == "PART_UTIL_RADIATOR" and is_trim and abs(nx) > 0.999 and face.area > 500:
        return SERVICE
    elif name == "PART_ORB_NADIR_PYLON" and not is_trim and z < -58 and face.area > 100:
        return POWER
    elif name == "PART_FLEET_DRIVE_BLOCK" and is_trim and 26 < y < 41 and face.area > 110:
        return DRIVE

    return None


def art_projection(face, tile, points):
    """Keep marks upright on walls, and align floor guidance with the dock axis."""
    normal = face.normal
    if tile == HANGAR and normal.z > 0.999:
        return [(0.5 + p.x / 95.2, (132 + p.y) / 122) for p in points]
    if tile == HANGAR:
        return [(0.5 + p.y * normal.x / 122 + 71 * normal.x / 122, 0.5 + p.z / 32.4) for p in points]
    if tile == RUNWAY:
        return [(0.5 - p.x / 88, (-p.y - 20) / 116.8) for p in points]

    up = Vector((0, 0, 1))
    if abs(normal.z) > 0.9:
        right = Vector((0, -1, 0)) if tile in (POWER, DRIVE) else Vector((-1, 0, 0))
    else:
        right = up.cross(normal).normalized()
    up = normal.cross(right).normalized()
    flat = [(point.dot(right), point.dot(up)) for point in points]
    u_min, v_min = map(min, zip(*flat))
    u_max, v_max = map(max, zip(*flat))
    return [((u - u_min) / (u_max - u_min), (v - v_min) / (v_max - v_min)) for u, v in flat]


def apply_station_uv(mesh, name, sockets):
    """Keep the unwrap for finishes and place generated art on selected faces."""
    hull, trim = PALETTE[name]
    touchdown = next((pos for label, _, pos, _ in sockets if label.startswith("DockPoint_ShipTouchdown_")), None)
    uv = mesh.uv_layers.active.data
    socket_faces = mesh.attributes["station_socket_face"].data
    for face in mesh.polygons:
        tile = trim if face.material_index == 1 else hull
        if socket_faces[face.index].value:
            tile = GRAPHITE
        elif touchdown is not None:
            if abs(face.center.z - touchdown[1]) < 0.001 and face.normal.z > 0.999:
                tile = LANDING
            elif face.material_index == 1 and face.center.z > touchdown[1] - 2.5:
                tile = SAFETY
        else:
            art = surface_art(name, face)
            if art is not None:
                tile = art

        points = [mesh.vertices[mesh.loops[index].vertex_index].co for index in face.loop_indices]
        if tile == LANDING:
            # The pad is XY in Blender, with Unity forward along -Y.
            extent = 2 * max(max(abs(p.x + touchdown[0]), abs(p.y + touchdown[2])) for p in points)
            coords = [(0.5 - (p.x + touchdown[0]) / extent, 0.5 - (p.y + touchdown[2]) / extent) for p in points]
        elif tile >= RUNWAY:
            coords = art_projection(face, tile, points)
        else:
            coords = [uv[index].uv for index in face.loop_indices]

        column, row = tile % 4, 3 - tile // 4
        origin_u = column * CELL_SIZE + CELL_INSET
        origin_v = row * CELL_SIZE + CELL_INSET
        span = CELL_SIZE - 2 * CELL_INSET
        for loop_index, (u, v) in zip(face.loop_indices, coords):
            assert -0.001 <= u <= 1.001 and -0.001 <= v <= 1.001, (name, face.index, tile, u, v)
            uv[loop_index].uv = ((origin_u + u * span) / ATLAS_SIZE, (origin_v + v * span) / ATLAS_SIZE)

    mesh.attributes.remove(mesh.attributes["station_socket_face"])
