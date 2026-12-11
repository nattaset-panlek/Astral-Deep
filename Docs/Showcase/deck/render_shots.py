"""Render deck stills from the game's own 3D assets (ship/station FBX + their in-game textures) over the game skybox.

Materials rebuild the layer maths of ShipSurface.shader / StationSurface.shader in Cycles nodes (preview only,
nothing in Assets/ is written). Output: Docs/Showcase/deck/renders/*.png, 1920x1080.

Run: blender -b --factory-startup --python Docs/Showcase/deck/render_shots.py -- [shot ...]
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
A =lambda *p: os.path.join(ROOT, "Assets", *p)  # noqa: E731
OUT = os.path.join(HERE, "renders")
os.makedirs(OUT, exist_ok=True)

SHIPS = {"lantern": "S01_Lantern", "mule": "S02_Mule", "sparrow": "S03_Sparrow7"}
STATION_RECIPE = [  # OUTPOST_Z10 from Tools/Blender/assemble_station.py
    ("hub", "PART_CORE_HUB_S", None, None, None),
    ("spire", "PART_UTIL_SPIRE_COMMS", "hub", "Top", "Base"),
    ("silo", "PART_UTIL_FUEL_SILO", "hub", "Bottom", "Mount"),
    ("trN", "PART_ARM_TRUSS", "hub", "North", "Root"),
    ("padS", "PART_DOCK_PAD_S", "trN", "Tip", "Mount"),
    ("trE", "PART_ARM_TRUSS", "hub", "East", "Root"),
    ("padM", "PART_DOCK_PAD_M", "trE", "Tip", "Mount"),
    ("trW", "PART_ARM_TRUSS", "hub", "West", "Root"),
    ("clamp", "PART_DOCK_CLAMP_L", "trW", "Tip", "Mount"),
    ("junc", "PART_ARM_JUNCTION_T", "hub", "South", "PosZ"),
    ("radL", "PART_UTIL_RADIATOR", "junc", "NegX", "Mount"),
    ("radR", "PART_UTIL_RADIATOR", "junc", "PosX", "Mount"),
]


# ------------------------------------------------------------------ scene
def reset(sky_rot=114):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.samples = 96
    s.cycles.use_denoising = True
    try:
        prefs = bpy.context.preferences.addons["cycles"].preferences
        prefs.compute_device_type = "OPTIX"
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        s.cycles.device = "GPU"
    except Exception:  # no GPU backend: CPU is fine, just slower
        pass
    s.render.resolution_x, s.render.resolution_y = 1920, 1080
    s.view_settings.view_transform = "AgX"
    s.view_settings.look = "AgX - Medium High Contrast"
    world_skybox(s, rot_deg=sky_rot)
    return s


def world_skybox(s, strength=1.6, rot_deg=114):
    """The game's space skybox (SpaceSkybox.mat: NBL_00.png, rotation 114) as background; it lights the scene
    only a little so the key light shapes the hull."""
    w = bpy.data.worlds.new("Sky")
    s.world = w
    w.use_nodes = True
    nt = w.node_tree
    nt.nodes.clear()
    env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(A("AstralDeep", "Shared", "Textures", "NBL_00.png"))
    co = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Rotation"].default_value = (0, 0, math.radians(rot_deg))
    nt.links.new(co.outputs["Generated"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], env.inputs["Vector"])
    cam_bg = nt.nodes.new("ShaderNodeBackground")
    cam_bg.inputs["Strength"].default_value = strength
    lit_bg = nt.nodes.new("ShaderNodeBackground")
    lit_bg.inputs["Color"].default_value = (0.03, 0.035, 0.05, 1)
    lp = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    out = nt.nodes.new("ShaderNodeOutputWorld")
    nt.links.new(env.outputs["Color"], cam_bg.inputs["Color"])
    nt.links.new(lp.outputs["Is Camera Ray"], mix.inputs["Fac"])
    nt.links.new(lit_bg.outputs["Background"], mix.inputs[1])
    nt.links.new(cam_bg.outputs["Background"], mix.inputs[2])
    nt.links.new(mix.outputs["Shader"], out.inputs["Surface"])


NO_SHADOW = False  # "--noshadow" on the command line: lights cast no shadows, files get a _noshadow suffix


def sun(name, rot_deg, energy, color=(1, 0.97, 0.92)):
    l = bpy.data.lights.new(name, "SUN")
    l.energy, l.color, l.angle = energy, color, math.radians(1.5)
    l.use_shadow = not NO_SHADOW
    o = bpy.data.objects.new(name, l)
    o.rotation_euler = [math.radians(a) for a in rot_deg]
    bpy.context.scene.collection.objects.link(o)


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def bounds(objs):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type == "MESH" for c in o.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    return lo, hi


def camera(target, direction, dist, lens=50, shift=(0, 0)):
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    bpy.context.scene.collection.objects.link(cam)
    cam.data.lens = lens
    cam.data.shift_x, cam.data.shift_y = shift
    cam.data.clip_end = dist * 50
    cam.location = target + Vector(direction).normalized() * dist
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    return cam


def render(name):
    s = bpy.context.scene
    s.render.filepath = os.path.join(OUT, name + ("_noshadow" if NO_SHADOW else "") + ".png")
    bpy.ops.render.render(write_still=True)
    print("[render]", s.render.filepath)


# ------------------------------------------------------------------ materials
def tex(nt, path, non_color=False):
    n = nt.nodes.new("ShaderNodeTexImage")
    n.image = bpy.data.images.load(path, check_existing=True)
    if non_color:
        n.image.colorspace_settings.name = "Non-Color"
    return n


def mix(nt, fac, a, b):
    m = nt.nodes.new("ShaderNodeMix")
    m.data_type = "RGBA"
    nt.links.new(fac, m.inputs["Factor"])
    for key, v in (("A", a), ("B", b)):
        if isinstance(v, tuple):
            m.inputs[key].default_value = v
        else:
            nt.links.new(v, m.inputs[key])
    return m.outputs["Result"]


def math_node(nt, op, a, b=None):
    n = nt.nodes.new("ShaderNodeMath")
    n.operation = op
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            n.inputs[i].default_value = v
        else:
            nt.links.new(v, n.inputs[i])
    return n.outputs[0]


def ship_material(code):
    """ShipSurface.shader: base, skin1 over, skin2 over, wear chips skin and tints to worn metal; G of glow = engines."""
    sid = code[:3]  # S01
    m = bpy.data.materials.new("Ship_" + sid)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    base = tex(nt, A("Addressable", "Skins", sid, "Default", "Base.png"))
    skin1 = tex(nt, A("Addressable", "Skins", sid, "Default", "Decoration.png"))
    skin2 = tex(nt, A("Addressable", "Textures", sid, "PanelSeams.png"))
    wearm = tex(nt, A("Addressable", "Textures", "Shared", "Wear_Scuffs.png"), True)
    glow = tex(nt, A("Addressable", "Textures", sid, "Glow.png"), True)
    # wear = smoothstep(edge - soft, edge, mask), amount 0.75 soft 0.15 (S0x mats) -> edge 0.2875
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.interpolation_type = "SMOOTHSTEP"
    mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = 0.1375, 0.2875
    nt.links.new(wearm.outputs["Color"], mr.inputs["Value"])
    wear = mr.outputs["Result"]
    chip = math_node(nt, "SUBTRACT", 1.0, wear)
    a1 = math_node(nt, "MULTIPLY", skin1.outputs["Alpha"], chip)
    a2 = math_node(nt, "MULTIPLY", skin2.outputs["Alpha"], chip)
    col = mix(nt, a1, base.outputs["Color"], skin1.outputs["Color"])
    col = mix(nt, a2, col, skin2.outputs["Color"])
    worn = math_node(nt, "MULTIPLY", wear, 0.25)
    col = mix(nt, worn, col, (0.42, 0.43, 0.46, 1))
    nt.links.new(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = 0.3
    bsdf.inputs["Roughness"].default_value = 0.6
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(glow.outputs["Color"], sep.inputs["Color"])
    bsdf.inputs["Emission Color"].default_value = (0.4, 0.7, 1.0, 1)
    nt.links.new(math_node(nt, "MULTIPLY", sep.outputs["Green"], 16.0), bsdf.inputs["Emission Strength"])
    return m


def station_material(name, metallic, smooth):
    """StationSurface.shader without the relief: base map, edge-wear mask (second UV) to exposed metal."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    base = tex(nt, A("Addressable", "Stations", "Materials", "Station_BaseColor.png"))
    wearm = tex(nt, A("Addressable", "Stations", "Materials", "Station_EdgeWear.png"), True)
    uv2 = nt.nodes.new("ShaderNodeUVMap")
    uv2.uv_map = "UVMap.001"  # falls back to the active UV when the part has only one
    nt.links.new(uv2.outputs["UV"], wearm.inputs["Vector"])
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = 0.55, 0.75
    nt.links.new(wearm.outputs["Color"], mr.inputs["Value"])
    nt.links.new(mix(nt, mr.outputs["Result"], base.outputs["Color"], (0.47, 0.50, 0.53, 1)), bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = 1 - smooth
    return m


def gas_planet_material():
    """Banded gas giant in the spirit of PlanetGas.shader: stretched noise bands + soft limb."""
    m = bpy.data.materials.new("GasPlanet")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    co = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1.2, 1.2, 16.0)
    nt.links.new(co.outputs["Generated"], mp.inputs["Vector"])
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 1.4
    noise.inputs["Detail"].default_value = 8
    noise.inputs["Distortion"].default_value = 0.5
    nt.links.new(mp.outputs["Vector"], noise.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = 0.3, (0.42, 0.30, 0.20, 1)
    els[1].position, els[1].color = 0.7, (0.86, 0.76, 0.60, 1)
    e = els.new(0.5)
    e.color = (0.66, 0.48, 0.32, 1)
    nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    return m


# ------------------------------------------------------------------ builders
def place_ship(key, size=None, loc=(0, 0, 0), rot_z=0.0):
    objs = import_fbx(A("Addressable", "Models", "SHIP_" + SHIPS[key] + ".fbx"))
    mat = ship_material(SHIPS[key])
    for o in objs:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(mat)
    roots = [o for o in objs if o.parent is None]
    lo, hi = bounds(objs)
    k = 1.0 if size is None else size / (hi - lo).length
    for r in roots:
        r.scale = r.scale * k
        r.rotation_euler.z += rot_z
    bpy.context.view_layer.update()
    lo, hi = bounds(objs)
    c = (lo + hi) / 2
    for r in roots:
        r.location += Vector(loc) - c
    return objs


def station(groups=None):
    """Snap parts by Socket_ empties, same rule as Tools/Blender/assemble_station.py (that script runs on import).
    groups, if given, collects (part id, objects) per placed part."""
    hull = station_material("Station_Hull", 0.18, 0.31)
    trim = station_material("Station_Trim", 0.32, 0.38)
    parts_dir = A("Addressable", "Stations")
    placed, objs = {}, []
    for sid, part, parent, psock, csock in STATION_RECIPE:
        new = import_fbx(os.path.join(parts_dir, part + ".fbx"))
        objs += new
        root = next(o for o in new if o.type == "MESH")
        socks = {o.name.split(".")[0].removeprefix("Socket_"): o for o in new if o.type == "EMPTY"}
        if parent:
            bpy.context.view_layer.update()
            from mathutils import Matrix
            target = placed[parent][psock].matrix_world.normalized() @ Matrix.Rotation(math.pi, 4, "Y")
            rel = root.matrix_world.inverted() @ socks[csock].matrix_world
            root.matrix_world = target @ rel.inverted()
        placed[sid] = socks
        dress_part(new, hull, trim)
        if groups is not None:
            groups.append((sid, new))
    return objs


def dress_part(objs, hull, trim):
    for o in objs:
        if o.type == "MESH":
            for i, slot in enumerate(o.material_slots):
                o.material_slots[i].material = trim if slot.material and "trim" in slot.material.name.lower() else hull
            if not o.material_slots:
                o.data.materials.append(hull)


def gas_planet(radius, loc):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=128, ring_count=64, radius=radius, location=loc)
    p = bpy.context.object
    bpy.ops.object.shade_smooth()
    p.data.materials.append(gas_planet_material())
    p.rotation_euler = (math.radians(14), math.radians(-20), 0)
    return p


def ring(planet, inner, outer):
    """Flat annulus around the planet, lit from both sides (alpha bands like PlanetRing.shader)."""
    import bmesh
    me = bpy.data.meshes.new("Ring")
    bm = bmesh.new()
    n = 256
    vi = [bm.verts.new((inner * math.cos(2 * math.pi * i / n), inner * math.sin(2 * math.pi * i / n), 0)) for i in range(n)]
    vo = [bm.verts.new((outer * math.cos(2 * math.pi * i / n), outer * math.sin(2 * math.pi * i / n), 0)) for i in range(n)]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((vi[i], vo[i], vo[j], vi[j]))
    bm.to_mesh(me)
    o = bpy.data.objects.new("Ring", me)
    bpy.context.scene.collection.objects.link(o)
    o.location, o.rotation_euler = planet.location, planet.rotation_euler
    m = bpy.data.materials.new("Ring")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    co = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1 / outer,) * 3
    nt.links.new(co.outputs["Object"], mp.inputs["Vector"])
    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type, wave.rings_direction = "RINGS", "SPHERICAL"
    wave.inputs["Scale"].default_value = 7
    wave.inputs["Distortion"].default_value = 1.5
    wave.inputs["Detail"].default_value = 6
    nt.links.new(mp.outputs["Vector"], wave.inputs["Vector"])
    bsdf.inputs["Base Color"].default_value = (0.78, 0.70, 0.60, 1)
    nt.links.new(math_node(nt, "ADD", math_node(nt, "MULTIPLY", wave.outputs["Fac"], 0.3), 0.2), bsdf.inputs["Alpha"])
    bsdf.inputs["Roughness"].default_value = 1.0
    o.data.materials.append(m)
    return o


def sun_from(name, direction, energy, color=(1, 0.97, 0.92)):
    """Sun shining FROM direction (world vector towards the light)."""
    l = bpy.data.lights.new(name, "SUN")
    l.energy, l.color, l.angle = energy, color, math.radians(1.5)
    l.use_shadow = not NO_SHADOW
    o = bpy.data.objects.new(name, l)
    o.rotation_euler = Vector(direction).normalized().to_track_quat("Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)


# ------------------------------------------------------------------ shots
def shot_ship(key, sky_rot=200):
    reset(sky_rot)
    objs = place_ship(key)
    lo, hi = bounds(objs)
    c, d = (lo + hi) / 2, (hi - lo).length
    sun("Key", (50, 0, -150), 5.0)
    sun("Rim", (115, 0, 40), 3.0, (0.7, 0.8, 1.0))
    camera(c, (1.0, -1.25, 0.6), d * 1.3, lens=32, shift=(-0.2, 0))  # subject in the right half: slide text sits left
    render(f"ship_{key}")


def shot_station(name="station_hero", side=1.0, shift=-0.06):
    reset(sky_rot=275)
    objs = station()
    lo, hi = bounds(objs)
    c, d = (lo + hi) / 2, (hi - lo).length
    view = Vector((-0.75, -1.0, 0.28)).normalized()  # from target to camera
    right = view.cross(Vector((0, 0, 1))).normalized() * -1
    p = gas_planet(d * 1.6, c - view * d * 22 + right * d * 6.5 * side + Vector((0, 0, -d * 1.0)))
    ring(p, d * 2.05, d * 3.1)
    place_ship("lantern", size=d * 0.09, loc=c + view * d * 0.55 - right * d * 0.22 - Vector((0, 0, d * 0.12)),
               rot_z=math.radians(-60))
    sun_from("Key", -view * 0.3 - right * 1.0 + Vector((0, 0, 0.6)), 4.5)
    sun_from("Rim", -view + right * 0.6 + Vector((0, 0, 0.3)), 2.5, (0.75, 0.8, 1.0))
    camera(c, view, d * 1.3, lens=32, shift=(shift, 0.02))
    render(name)


def shot_planet():
    reset(sky_rot=258)
    p = gas_planet(100, (0, 0, 0))
    ring(p, 135, 215)
    view = Vector((-0.35, -1.0, 0.16)).normalized()
    right = view.cross(Vector((0, 0, 1))).normalized() * -1
    sun_from("Key", -right * 1.0 + view * 0.5 + Vector((0, 0, 0.3)), 4.0)
    camera(Vector((0, 0, 0)), view, 560, lens=40, shift=(0.18, 0))
    render("planet_gas")


def shot_parts():
    """Every station part alone, same 3/4 angle, transparent film (deck_kit lays them on a grey tile)."""
    parts_dir = A("Addressable", "Stations")
    os.makedirs(os.path.join(OUT, "parts"), exist_ok=True)
    for f in sorted(os.listdir(parts_dir)):
        if not (f.startswith("PART_") and f.endswith(".fbx")):
            continue
        s = reset()
        s.cycles.samples = 48
        s.render.resolution_x = s.render.resolution_y = 800
        s.render.film_transparent = True
        objs = import_fbx(os.path.join(parts_dir, f))
        dress_part(objs, station_material("Station_Hull", 0.18, 0.31), station_material("Station_Trim", 0.32, 0.38))
        lo, hi = bounds(objs)
        c, d = (lo + hi) / 2, (hi - lo).length
        sun("Key", (50, 0, -140), 4.5)
        sun("Rim", (115, 0, 50), 2.5, (0.75, 0.8, 1.0))
        camera(c, (1.0, -1.2, 0.75), d * 1.15, lens=40)
        render(os.path.join("parts", f[:-4]))


def shot_lineup():
    """The three ships side by side at true relative scale, 2.39:1 for a letterbox strip."""
    s = reset(sky_rot=200)
    s.render.resolution_x, s.render.resolution_y = 2400, 1004
    sizes = {}
    for k in SHIPS:  # measure first: true scale says more about roles than equal sizes
        objs = place_ship(k)
        lo, hi = bounds(objs)
        sizes[k] = (hi - lo).length
        for o in objs:
            bpy.data.objects.remove(o)
    print("[lineup] sizes", sizes)
    x, gap, all_objs = 0.0, max(sizes.values()) * 0.25, []
    for k in ("sparrow", "lantern", "mule"):
        x += sizes[k] / 2
        all_objs += place_ship(k, loc=(x, 0, 0), rot_z=math.radians(-35))
        x += sizes[k] / 2 + gap
    lo, hi = bounds(all_objs)
    c, d = (lo + hi) / 2, (hi - lo).length
    sun("Key", (50, 0, -150), 5.0)
    sun("Rim", (115, 0, 40), 3.0, (0.7, 0.8, 1.0))
    width = (hi - lo).x * 1.3  # row plus margin; 36 mm sensor -> distance that fits it at this lens
    camera(c, (0.0, -1.0, 0.28), width / 2 / (18 / 70), lens=70)
    render("ship_lineup")


# ------------------------------------------------------------------ wireframe sheets (clay + every edge drawn)
def wire_scene(s, w, h):
    s.render.resolution_x, s.render.resolution_y = w, h
    s.cycles.samples = 32
    w_ = bpy.data.worlds.new("Studio")
    s.world = w_
    w_.use_nodes = True
    bg = w_.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.012, 0.012, 0.013, 1)
    bg.inputs["Strength"].default_value = 1.0
    s.view_settings.look = "None"
    s.render.use_freestyle = True
    s.render.line_thickness_mode = "ABSOLUTE"
    s.render.line_thickness = 1.1 * w / 1920
    fs = s.view_layers[0].freestyle_settings
    fs.crease_angle = math.radians(179.9)  # every edge counts as a crease: the whole wire shows
    ls = fs.linesets[0] if fs.linesets else fs.linesets.new("Wire")
    ls.select_by_visibility = True
    ls.visibility = "VISIBLE"
    ls.select_by_edge_types = True
    ls.select_crease = ls.select_silhouette = ls.select_border = True
    if ls.linestyle is None:
        ls.linestyle = bpy.data.linestyles.new("Wire")
    ls.linestyle.color = (0.82, 0.83, 0.86)
    ls.linestyle.alpha = 0.55
    ls.linestyle.thickness = 1.0


def clay(objs):
    m = bpy.data.materials.new("Clay")
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.11, 0.11, 0.12, 1)
    b.inputs["Roughness"].default_value = 0.75
    for o in objs:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(m)


def ortho(target, direction, scale, up=None):
    cam = camera(target, direction, scale * 4)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = scale
    if up is not None:
        cam.rotation_euler = (-Vector(direction)).to_track_quat("-Z", up).to_euler()
    return cam


def shot_wire_ship(key):
    """Front / side / top orthographic and a 3/4 view of one ship: clay hull, every edge in light grey."""
    for view in ("persp", "side", "front", "top"):
        s = reset()
        wire_scene(s, 1600, 1600)
        objs = place_ship(key)
        clay(objs)
        lo, hi = bounds(objs)
        c, size = (lo + hi) / 2, hi - lo
        length_axis = 0 if size.x >= size.y else 1
        along = Vector((1, 0, 0)) if length_axis == 0 else Vector((0, 1, 0))
        across = Vector((0, 1, 0)) if length_axis == 0 else Vector((1, 0, 0))
        span = max(size) * 1.2
        sun("Key", (50, 0, -140), 3.5)
        sun("Fill", (70, 0, 60), 0.8, (0.8, 0.85, 1.0))
        if view == "persp":
            camera(c, along * 1.0 + across * -1.1 + Vector((0, 0, 0.55)), size.length * 1.4, lens=40)
        elif view == "side":
            ortho(c, across * -1, span)
        elif view == "front":
            ortho(c, along, span)
        else:
            ortho(c, Vector((0, 0, 1)), span, up="Y" if length_axis == 1 else "X")
        render(f"wire_{key}_{view}")


VIEW_STATION = (-0.75, -1.0, 0.45)


def spread_apart(groups, view, gap=0.12, step=0.06):
    """Push parts out from the hub until no two overlap as the camera sees them (rectangles in the view plane, each
    grown by gap of its size). Each part moves along its own line from the hub, so the layout still reads as the kit."""
    w = Vector(view).normalized()
    u = w.cross(Vector((0, 0, 1))).normalized()
    v = u.cross(w).normalized()

    def rect(part):
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in part if o.type == "MESH" for c in o.bound_box]
        us, vs = [p.dot(u) for p in pts], [p.dot(v) for p in pts]
        pad = gap * max(max(us) - min(us), max(vs) - min(vs))
        return min(us) - pad, max(us) + pad, min(vs) - pad, max(vs) + pad

    def move(part, delta):
        for o in part:
            if o.parent is None or o.parent not in part:
                o.location += delta

    hub = next(p for sid, p in groups if sid == "hub")
    hlo, hhi = bounds(hub)
    centre = (hlo + hhi) / 2
    size = (hhi - hlo).length
    rays = {}
    for sid, part in groups:
        plo, phi = bounds(part)
        ray = (plo + phi) / 2 - centre
        ray -= w * ray.dot(w)  # move across the picture, not toward the lens
        rays[sid] = ray.normalized() if ray.length > 1e-3 else v
    for _ in range(400):
        boxes = {sid: rect(p) for sid, p in groups}
        def reach(sid):  # distance from the hub across the picture
            b = boxes[sid]
            return math.hypot((b[0] + b[1]) / 2 - centre.dot(u), (b[2] + b[3]) / 2 - centre.dot(v))

        ids = list(boxes)
        outer = set()
        for i, a in enumerate(ids):
            for b in ids[i + 1:]:
                A, B = boxes[a], boxes[b]
                if A[0] < B[1] and B[0] < A[1] and A[2] < B[3] and B[2] < A[3]:
                    # the outer one of the pair moves, so parts on one line from the hub still come apart
                    outer.add(b if a == "hub" or (b != "hub" and reach(b) >= reach(a)) else a)
        if not outer:
            return
        for sid, part in groups:
            if sid in outer:
                move(part, rays[sid] * size * step)
    print("spread_apart: still crowded after 400 steps")


def shot_wire_station():
    """The OUTPOST assembly pulled apart along each part's line from the hub: the kit as a technical sheet."""
    s = reset()
    wire_scene(s, 2400, 1350)
    groups = []
    objs = station(groups)
    clay(objs)
    spread_apart(groups, VIEW_STATION)
    # Fit the camera to the spread layout: its extent across the picture, the deeper half of the 2.39 frame's fov.
    w = Vector(VIEW_STATION).normalized()
    u = w.cross(Vector((0, 0, 1))).normalized()
    v = u.cross(w).normalized()
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(k) for o in objs if o.type == "MESH" for k in o.bound_box]
    us, vs, ws = [p.dot(u) for p in pts], [p.dot(v) for p in pts], [p.dot(w) for p in pts]
    c = u * (min(us) + max(us)) / 2 + v * (min(vs) + max(vs)) / 2 + w * (min(ws) + max(ws)) / 2
    tan_h = 18 / 50
    tan_v = tan_h * 1350 / 2400
    dist = max((max(us) - min(us)) / 2 / tan_h, (max(vs) - min(vs)) / 2 / tan_v) * 1.08 + (max(ws) - min(ws)) / 2
    sun("Key", (50, 0, -140), 3.5)
    sun("Fill", (70, 0, 60), 0.8, (0.8, 0.85, 1.0))
    camera(c, VIEW_STATION, dist, lens=50)
    render("wire_station_exploded")


def station_from_layout(layout):
    """Assemble one StationPool.json layout (a preset or generated station) the way StationAssembly.Resolve does:
    sockets meet with opposite normals (socket normal = empty local +Z), roll turns the child about that joint."""
    from mathutils import Matrix
    hull = station_material("Station_Hull", 0.18, 0.31)
    trim = station_material("Station_Trim", 0.32, 0.38)
    parts_dir = A("Addressable", "Stations")
    placed, objs = {}, []
    for n in layout["nodes"]:
        if n.get("parent") and n["parent"] not in placed:
            continue  # parent was skipped
        new = import_fbx(os.path.join(parts_dir, n["part"] + ".fbx"))
        root = next(o for o in new if o.type == "MESH")
        socks = {o.name.split(".")[0].removeprefix("Socket_"): o for o in new if o.type == "EMPTY"}
        if n.get("parent"):
            psock = placed[n["parent"]].get(n["parentSocket"])
            csock = socks.get(n["socket"])
            if psock is None or csock is None:
                print("station_from_layout: missing socket", n)
                for o in new:
                    bpy.data.objects.remove(o)
                continue
            bpy.context.view_layer.update()
            target = (psock.matrix_world.normalized() @ Matrix.Rotation(math.radians(n.get("roll", 0)), 4, "Z")
                      @ Matrix.Rotation(math.pi, 4, "Y"))
            rel = root.matrix_world.inverted() @ csock.matrix_world
            root.matrix_world = target @ rel.inverted()
        placed[n["id"]] = socks
        dress_part(new, hull, trim)
        objs += new
    return objs


def fit_camera(objs, view, w, h, lens=50, margin=1.1, shift=(0, 0)):
    """Camera along view (target to camera) framing every mesh of objs in a w x h picture."""
    w_ = Vector(view).normalized()
    u = w_.cross(Vector((0, 0, 1))).normalized()
    v = u.cross(w_).normalized()
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(k) for o in objs if o.type == "MESH" for k in o.bound_box]
    us, vs, ws = [p.dot(u) for p in pts], [p.dot(v) for p in pts], [p.dot(w_) for p in pts]
    c = u * (min(us) + max(us)) / 2 + v * (min(vs) + max(vs)) / 2 + w_ * (min(ws) + max(ws)) / 2
    tan_h = 18 / lens
    tan_v = tan_h * h / w
    dist = max((max(us) - min(us)) / 2 / tan_h, (max(vs) - min(vs)) / 2 / tan_v) * margin + (max(ws) - min(ws)) / 2
    camera(c, view, dist, lens=lens, shift=shift)


def station_pool():
    import json
    with open(A("Addressable", "Data", "StationPool.json"), encoding="utf-8") as f:
        return json.load(f)


def shot_station_design(layout, name, w=2400, h=1350, view=(-0.8, -1.0, 0.42), margin=1.18):
    """One assembled station on the starfield, key from the upper left, cool rim behind."""
    s = reset(sky_rot=200)
    s.render.resolution_x, s.render.resolution_y = w, h
    objs = station_from_layout(layout)
    vw = Vector(view).normalized()
    right = vw.cross(Vector((0, 0, 1))).normalized() * -1
    sun_from("Key", vw * 0.4 - right * 1.0 + Vector((0, 0, 0.7)), 4.5)
    sun_from("Rim", -vw + right * 0.7 + Vector((0, 0, 0.4)), 3.0, (0.7, 0.8, 1.0))
    fit_camera(objs, vw, w, h, lens=50, margin=margin)
    render(name)


def shot_station_designs():
    """The five hand-built presets, then one generated station per tier and theme (StationPool.json)."""
    pool = station_pool()
    for p in pool["presets"]:
        shot_station_design(p, "design_" + p["id"].lower())
    seen = set()
    for st in pool["stations"]:
        key = (st["settings"]["theme"], st["settings"]["tier"])
        if key in seen:
            continue
        seen.add(key)
        shot_station_design(st, "gen_%s_%s" % key, w=1200, h=1200, margin=1.12)


def shot_wire_designs():
    """Six assembled stations as wireframe tiles (same look as wire_station_exploded), composed 3 x 2 by compose_wire_grid.py."""
    pool = station_pool()
    layouts = [(p["id"].lower(), p) for p in pool["presets"]]
    layouts.append(("gen_habitat_l", next(st for st in pool["stations"]
                                          if st["settings"]["theme"] == "habitat" and st["settings"]["tier"] == "L")))
    os.makedirs(os.path.join(OUT, "wire_designs"), exist_ok=True)
    for key, layout in layouts:
        s = reset()
        wire_scene(s, 1200, 1000)
        objs = station_from_layout(layout)
        clay(objs)
        sun("Key", (50, 0, -140), 3.5)
        sun("Fill", (70, 0, 60), 0.8, (0.8, 0.85, 1.0))
        fit_camera(objs, Vector(VIEW_STATION).normalized(), 1200, 1000, lens=50, margin=1.12)
        render(os.path.join("wire_designs", key))


def nav_lights(objs, d):
    """Obstruction lights like a tall building near an airport: red at the outer tips of the parts, a white beacon on the
    highest point. Small emissive spheres; returns [(object, kind)] for the flare pass."""
    import bmesh
    bpy.context.view_layer.update()
    meshes = [o for o in objs if o.type == "MESH"]
    pts = [o.matrix_world @ Vector(k) for o in meshes for k in o.bound_box]
    centre = sum(pts, Vector()) / len(pts)
    spots = []
    for o in meshes:
        mw = o.matrix_world
        far = max((mw @ v.co for v in o.data.vertices), key=lambda p: (p - centre).length)  # on the hull, not a box corner
        if (far - centre).length > d * 0.18:
            spots.append((far, "red"))
    spots.append((max((o.matrix_world @ v.co for o in meshes for v in o.data.vertices), key=lambda p: p.z), "white"))
    kept = []
    for p, kind in sorted(spots, key=lambda sp: sp[1] != "white"):
        if all((p - q).length > d * 0.06 for q, _ in kept):
            kept.append((p, kind))
    mats = {}
    for kind, col, power in (("red", (1.0, 0.04, 0.02), 14.0), ("white", (1.0, 0.95, 0.88), 30.0)):
        m = bpy.data.materials.new("Nav_" + kind)
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        em = nt.nodes.new("ShaderNodeEmission")
        em.inputs["Color"].default_value = (*col, 1)
        em.inputs["Strength"].default_value = power
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(em.outputs[0], out.inputs[0])
        m.cycles.emission_sampling = "NONE"  # a lamp you see, not one that lights the hull
        mats[kind] = m
    r = d * 0.003
    lights = []
    for p, kind in kept[:40]:
        p = p + (p - centre).normalized() * r * 1.2
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=r, location=p)
        o = bpy.context.object
        o.name = "Nav_" + kind
        o.data.materials.append(mats[kind])
        # No visible bead (user: just the light): the sphere only marks the spot for the flare pass and the occlusion test;
        # a small lamp next to it gives the hull its glow.
        o.hide_render = True
        lamp = bpy.data.objects.new("NavLamp_" + kind, bpy.data.lights.new("NavLamp", "POINT"))
        lamp.data.color = (1.0, 0.1, 0.05) if kind == "red" else (1.0, 0.95, 0.9)
        lamp.data.energy = 40.0 * (d * 0.02) ** 2
        lamp.data.shadow_soft_size = r
        lamp.location = p
        bpy.context.scene.collection.objects.link(lamp)
        lights.append((o, kind))
    return lights


def light_marks(lights, name):
    """Where each light lands in the picture and whether the station hides it: renders/<name>_lights.json."""
    import json
    from bpy_extras.object_utils import world_to_camera_view
    s = bpy.context.scene
    cam = s.camera
    deps = bpy.context.evaluated_depsgraph_get()
    marks = []
    for o, kind in lights:
        p = o.matrix_world.translation
        v = world_to_camera_view(s, cam, p)
        if v.z <= 0 or not (0 <= v.x <= 1 and 0 <= v.y <= 1):
            continue
        ray = p - cam.location
        hit, loc, _n, _i, obj, _m = s.ray_cast(deps, cam.location, ray.normalized(), distance=ray.length * 1.001)
        visible = (not hit) or obj.name == o.name
        marks.append({"x": v.x, "y": 1 - v.y, "kind": kind, "visible": visible, "depth": v.z})
    with open(os.path.join(OUT, name + "_lights.json"), "w") as f:
        json.dump(marks, f)


LIT_SHOTS = [
    # key, layout id, view (target to camera), lens, distance x size, focus (0 = station centre, <0 toward camera), f-stop, shift, planet
    # f-stops are tiny because the station is hundreds of metres across: a real lens at this scale would barely blur
    ("lit_lantern", "TOURISM_LANTERN", (-1.0, -0.35, -0.12), 135, 3.2, -0.22, 0.10, (0.12, 0.05), True),
    ("lit_haven", "HABITAT_HAVEN", (-0.5, -1.0, -0.45), 85, 2.0, -0.3, 0.08, (-0.1, 0.1), False),
    ("lit_meridian", "FLEET_MERIDIAN", (-0.9, -1.0, 0.18), 50, 0.95, -0.25, 0.06, (0.0, 0.0), True),
    ("lit_foundry", "MINING_FOUNDRY", (0.2, -1.0, 0.05), 100, 2.6, -0.1, 0.12, (-0.14, 0.0), True),
    ("lit_outpost", "OUTPOST_Z10", (-1.0, -0.8, 0.35), 135, 3.0, -0.2, 0.10, (0.1, -0.05), False),
    ("lit_gen", None, (0.9, -1.0, 0.1), 85, 2.2, -0.15, 0.10, (0.12, 0.0), True),
]


def shot_station_lit():
    """New station frames (not replacements): warning lights on, long lenses, real depth of field, dim key so the lights read."""
    pool = station_pool()
    presets = {p["id"]: p for p in pool["presets"]}
    gen = next(st for st in pool["stations"] if st["settings"]["theme"] == "habitat" and st["settings"]["tier"] == "L")
    for key, pid, view, lens, dist, focus, fstop, shift, planet in LIT_SHOTS:
        s = reset(sky_rot=150)
        s.render.resolution_x, s.render.resolution_y = 2400, 1350
        objs = station_from_layout(presets[pid] if pid else gen)
        lo, hi = bounds(objs)
        c, d = (lo + hi) / 2, (hi - lo).length
        lights = nav_lights(objs, d)
        vw = Vector(view).normalized()
        right = vw.cross(Vector((0, 0, 1))).normalized() * -1
        if planet:
            p = gas_planet(d * 14, c - vw * d * 90 + right * d * 14 + Vector((0, 0, -d * 6)))
        sun_from("Key", vw * 0.1 - right * 1.0 + Vector((0, 0, 0.4)), 1.4)
        sun_from("Rim", -vw + right * 0.6 + Vector((0, 0, 0.3)), 3.5, (0.7, 0.8, 1.0))
        cam = camera(c, vw, d * dist, lens=lens, shift=shift)
        cam.data.dof.use_dof = True
        cam.data.dof.focus_distance = d * dist * (1 + focus)  # focus < 0: nearer parts sharp, the far side soft
        cam.data.dof.aperture_fstop = fstop
        render(key)
        light_marks(lights, key)


SHOTS = {"wire_station": shot_wire_station, "wire_lantern": lambda: shot_wire_ship("lantern"),
         "wire_mule": lambda: shot_wire_ship("mule"), "wire_sparrow": lambda: shot_wire_ship("sparrow"), "parts": shot_parts, "ship_lineup": shot_lineup, "ship_lantern": lambda: shot_ship("lantern"), "ship_mule": lambda: shot_ship("mule"),
         "ship_sparrow": lambda: shot_ship("sparrow"), "station_hero": shot_station,
         "station_cover": lambda: shot_station("station_cover", side=-1.9, shift=-0.24), "planet_gas": shot_planet,
         "station_designs": shot_station_designs,
         "wire_designs": shot_wire_designs,
         "station_lit": shot_station_lit}

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    NO_SHADOW = "--noshadow" in args
    args = [a for a in args if a != "--noshadow"]
    for name in args or SHOTS:
        SHOTS[name]()
