"""Build the 14 m Sparrow-7 mesh. Run Blender with -- <out.fbx> [preview.png] [--blend out.blend]."""

import argparse
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import station_kit as kit


NAME = "SHIP_S03_Sparrow7"
HULL, TRIM = 0, 1

# Distance along fuselage (nose to tail), beam, cabin deck, outer lip, keel, canopy rise.
STATIONS = [
    (-7.00,.49,-.43,-.56,-.65,0),
    (-6.78,.71,-.38,-.53,-.75,0),
    (-5.70,1.35,-.17,-.47,-.96,0),
    (-4.62,1.99,.08,-.39,-1.16,0),
    (-3.40,2.59,.30,-.35,-1.32,.08),
    (-2.36,3.03,.51,-.30,-1.43,.37),
    (-1.39,3.36,.68,-.27,-1.51,.29),
    (-.43,3.64,.85,-.26,-1.61,.08),
    (.83,3.91,.94,-.24,-1.65,0),
    (2.10,4.02,.94,-.24,-1.65,0),
    (2.88,4.02,.94,-.24,-1.64,0),
    (4.19,4.02,.94,-.24,-1.64,0),
    (5.72,4.02,.94,-.24,-1.64,0),
    (6.15,3.54,.82,-.26,-1.44,0),
    (6.42,3.43,.78,-.26,-1.41,0),
]


def ring(bm, points):
    """Build a loop from ship coordinates (beam, distance aft, elevation)."""
    return kit.loop(bm, [(x,z,-y) for x,y,z in points])


def section_loop(bm, y, profile):
    return ring(bm, [(x,y,z) for x,z in profile])


def profile(width,roof,lip,keel,rise):
    cabin = width*.18
    chamfer = min(.026,width*.033)
    shoulder = lip+.225*width
    lower = min(lip-.052*width,keel+.02+.27*width)
    half = [
        (0,roof+rise),(cabin,roof+rise),
        (cabin+chamfer+rise*.69,roof-chamfer*(1/.69 if rise else .052)),
        (.72*width,shoulder),(.92*width,shoulder-.120*width),
        (width,lip+.027*width),(width,lip-.027*width),
        (.96*width,lower),(.66*width,keel+.02),(0,keel),
    ]
    return half+[(-x,z) for x,z in reversed(half[1:-1])]


def face(bm, verts, material=HULL):
    bm.faces.new(verts).material_index = material


def bridge_except(bm, a, b, skip, material=HULL):
    for i in range(len(a)):
        if i not in skip:
            j = (i+1)%len(a)
            face(bm,[a[i],a[j],b[j],b[i]],material)


def strip_cap(bm, ring, offset=0, material=HULL):
    r = ring[offset:]+ring[:offset]
    n = len(r)//2
    face(bm,[r[0],r[1],r[-1]],material)
    for i in range(1,n-1):
        face(bm,[r[i],r[i+1],r[-i-1],r[-i]],material)
    face(bm,[r[n-1],r[n],r[n+1]],material)


def inset(bm, outline, normal, scales):
    center = sum((v.co for v in outline),Vector())/len(outline)
    points = [v.co.copy() for v in outline]
    for scale, offset, material in scales:
        inner = [bm.verts.new(center+(p-center)*scale+normal*offset) for p in points]
        kit.bridge(bm,outline,inner,material)
        outline = inner
    return outline


def flanks(bm, hull):
    # The three blades on each flank have individual sockets in the parent shell.
    kinds = [
        (3, ((3.66,.69,(3.71,4.79,6.13),.117),
             (4.66,1.69,(5.15,5.73,6.60),.059)), (-.8575,.5145)),
        (5, ((5.31,-.56,(4.37,5.37,6.34),.112),
             (6.985,-1.00,(5.71,5.99,6.45),.034)), (0,1)),
        (7, ((3.66,-1.02,(3.85,4.98,6.02),.110),
             (4.66,-1.83,(5.12,5.75,6.53),.057)), (.7433,.6690)),
    ]
    for sign in (-1,1):
        for j,stations,normal in kinds:
            a,b,c = hull[10:13]
            i,k = (sign*j)%18,(sign*(j+1))%18
            root = [a[i],b[i],c[i],c[k],b[k],a[k]]
            n_x,n_z = normal
            for x,z,y,t in stations:
                outside = [(sign*(x+n_x*t),a,z+n_z*t) for a in y]
                inside = [(sign*(x-n_x*t),a,z-n_z*t) for a in reversed(y)]
                guide = ring(bm,outside+inside)
                kit.bridge(bm,root,guide)
                root = guide
            strip_cap(bm,root,material=TRIM)


def exhausts(bm, tail):
    y0 = STATIONS[-1][0]
    seam = ring(bm,[(0,y0,z) for z in (-.98,-.55,-.08,.40)])
    rim = [
        (.64,.45),(.81,.50),(1.15,.49),(2.38,.35),(2.85,.18),
        (3.07,-.045),(3.07,-.62),(2.77,-.87),(2.40,-1.02),
        (1.03,-1.06),(.49,-.99),(.46,-.55),(.46,-.10),(.48,.26),
    ]
    for sign in (-1,1):
        panel = [tail[(sign*i)%18] for i in range(10)]+seam
        loops = []
        for y, x_scale, z_scale in [
            (y0,1,1),(6.60,1.015,1.01),(6.93,.972,.96),(7.00,.935,.905),
            (7.00,.801,.72),(6.89,.755,.655),(6.57,.625,.53),
            (6.56,.50,.435),(6.46,.49,.43),
        ]:
            shape = [(sign*(1.77+(x-1.77)*x_scale),-.28+(z+.28)*z_scale) for x,z in rim]
            loops.append(section_loop(bm,y,shape))
        r = loops[0]
        bridge_except(bm,panel,r,{0,8,9,13})
        # The two quad reroutes keep the shared center spine at valence five or lower.
        face(bm,[r[13],panel[13],panel[0],panel[1]])
        face(bm,[panel[1],r[1],r[0],r[13]])
        face(bm,[panel[8],panel[9],panel[10],r[10]])
        face(bm,[r[10],r[9],r[8],panel[8]])
        for i,(a,b) in enumerate(zip(loops,loops[1:])):
            kit.bridge(bm,a,b,TRIM if i in (2,4,6) else HULL)
        strip_cap(bm,loops[-1],offset=4,material=TRIM)


def airframe(bm):
    hull = [section_loop(bm,a,profile(w,z,lip,k,rise)) for a,w,z,lip,k,rise in STATIONS]
    # Use a convex, shallow chisel section and carry it across the short leading bevel.
    half = [(0,1),(.20,.99),(.31,.97),(.66,.84),(.89,.52),
            (1,.15),(1,-.18),(.92,-.46),(.814,-.83),(0,-1)]
    outline = half+[(-x,z) for x,z in reversed(half[1:-1])]
    for loop,scale in [(hull[0],.69),(hull[1],1)]:
        for v,(x,z) in zip(loop,outline):
            v.co.x = -.71*x*scale
            v.co.z = -.55+.184*z*scale
    for i in (13,14):
        _,width,_,lip,*_ = STATIONS[i]
        hull[i][7].co.z = hull[i][11].co.z = lip-.0733*width
    for side in (-1,1):
        shoulder = hull[8][(2*side)%18]
        shoulder.co.x = hull[8][side%18].co.x-.012*side
        shoulder.co.z = STATIONS[8][2]-.012/.69
    for i,(a,b) in enumerate(zip(hull,hull[1:])):
        skip = set()
        if i==4:
            skip.update((17,0))
        if i==6:
            skip.update((1,16))
        if i==8:
            skip.update((4,13))
        if i in (10,11):
            skip.update((3,5,7,10,12,14))
        bridge_except(bm,a,b,skip)
    # Chisel tip and recessed windshield with a single continuous glass plane.
    strip_cap(bm,hull[0],offset=6,material=TRIM)
    a,b = hull[4:6]
    outline = [a[17],a[0],a[1],b[1],b[0],b[17]]
    r = inset(bm,outline,Vector((0,-.52,.85)),[(.93,.008,HULL),(.76,-.048,TRIM)])
    face(bm,[r[0],r[1],r[4],r[5]],TRIM)
    face(bm,[r[1],r[2],r[3],r[4]],TRIM)
    a,b = hull[6:8]
    for j,n in [(1,-1),(16,1)]:
        r = inset(bm,[a[j],a[j+1],b[j+1],b[j]],Vector((n*.7,0,.71)),
                  [(.92,.007,HULL),(.71,-.041,TRIM)])
        face(bm,r,TRIM)
    a,b = hull[8:10]
    for j,n in [(4,-1),(13,1)]:
        r = inset(bm,[a[j],a[j+1],b[j+1],b[j]],Vector((n*.86,-.10,.50)),
                  [(.93,.004,HULL),(.78,-.029,TRIM),(.73,-.157,HULL)])
        face(bm,r,TRIM)
    flanks(bm,hull)
    exhausts(bm,hull[-1])


def round_loft(bm, center, axis, stages, count=20, material=TRIM, mount=None):
    axis = Vector(axis).normalized()
    across = axis.cross(Vector((0,1,0))) if abs(axis.y)<.95 else axis.cross(Vector((1,0,0)))
    across.normalize()
    other = axis.cross(across)
    anchor = Vector(center)
    t = [k*math.tau/count for k in range(count)]
    base = [across*math.cos(a)+other*math.sin(a) for a in t]
    loops = [ring(bm,[anchor+axis*d+v*r for v in base]) for d,r in stages]
    if mount:
        y,z,r = mount
        loops.insert(0,ring(bm,[(v.x*r,y,z+v.z*r) for v in base]))
    for a,b in zip(loops,loops[1:]):
        kit.bridge(bm,a,b,material)
    strip_cap(bm,loops[0],material=material)
    strip_cap(bm,loops[-1],material=material)


def yoke(bm):
    xs = (-.31,-.19,.19,.31)
    zs = (1.18,1.43,2.16)
    ys = (2.30,2.62)
    loops = [[ring(bm,[(x,y,z) for z in zs]) for x in xs] for y in ys]
    boundaries = {}
    for i in range(3):
        for j in range(2):
            if (i,j)==(1,1):
                continue
            corners = [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
            for a,b in zip(corners,corners[1:]+corners[:1]):
                edge = tuple(sorted((a,b)))
                boundaries[edge] = boundaries.get(edge,0)+1
            for grid in loops:
                face(bm,[grid[x][z] for x,z in corners],TRIM)
    for ((i,j),(k,l)),count in boundaries.items():
        if count==1:
            face(bm,[loops[0][i][j],loops[0][k][l],loops[1][k][l],loops[1][i][j]],TRIM)


def sensor(bm):
    round_loft(bm,(0,2.19,0),(0,0,1),[(.94,.58),(1.00,.64),(1.11,.62),(1.18,.555)],16)
    yoke(bm)
    block = [(2.405,1.87),(2.44,1.84),(2.565,1.84),(2.595,1.88),
             (2.595,2.11),(2.56,2.14),(2.44,2.14),(2.405,2.11)]
    a,b = [ring(bm,[(x,y,z) for y,z in block]) for x in (-.19,.19)]
    kit.bridge(bm,a,b,TRIM)
    strip_cap(bm,a,material=TRIM)
    strip_cap(bm,b,material=TRIM)
    # Rear of the reflector, thin outer lip, concave front and forward receiver in one shell.
    round_loft(bm,(0,2.10,2.10),(0,-.91,.415),
               [(-.235,.097),(-.116,.25),(-.071,.46),(.083,.714),(.147,.765),
                (.185,.768),(.190,.743),(.148,.657),(.058,.493),
                (-.018,.296),(-.057,.122),(-.015,.081),
                (.31,.061),(.37,.042)],24,mount=(2.405,1.99,.094))


def validate_mesh(bm):
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    bm.faces.ensure_lookup_table()
    bm.faces.index_update()
    assert all(e.is_manifold for e in bm.edges)
    assert all(len(v.link_edges)<=5 for v in bm.verts)
    assert all(3<=len(f.verts)<=4 and f.calc_area()>1e-8 for f in bm.faces)
    vertices = [v.co.copy() for v in bm.verts]
    faces = [tuple(v.index for v in f.verts) for f in bm.faces]
    neighbors = [set(p) for p in faces]
    tree = BVHTree.FromPolygons(vertices,faces)
    parts = {}
    for vertex in bm.verts:
        if vertex in parts:
            continue
        pending = [vertex]
        parts[vertex] = vertex.index
        while pending:
            current = pending.pop()
            for edge in current.link_edges:
                other = edge.other_vert(current)
                if other not in parts:
                    parts[other] = vertex.index
                    pending.append(other)
    labels = [parts[f.verts[0]] for f in bm.faces]
    hit = [(a,b) for a,b in tree.overlap(tree)
           if a<b and labels[a]==labels[b] and not neighbors[a]&neighbors[b]]
    assert not hit, hit


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("fbx")
    parser.add_argument("preview",nargs="?")
    parser.add_argument("--blend")
    args = parser.parse_args(kit.script_args())
    kit.reset_scene()
    scene = bpy.context.scene
    scene["Reference"] = "S-03 | Sparrow-7 Survey Dart | 2x2 reference"
    scene["Axes"] = "Unity +Z nose / +Y up; Blender -Y nose / +Z up"
    bm = bmesh.new()
    airframe(bm)
    sensor(bm)
    validate_mesh(bm)
    materials = [kit.material("Ship_Hull",(.12,.12,.15)),kit.material("Ship_Trim",(.2,.2,.24))]
    obj = kit.finish_mesh(NAME,bm,materials)
    tris,size = kit.report(obj)
    assert tris<3000 and abs(size[2]-14)<.005
    if args.blend:
        for screen in bpy.data.screens:
            for area in screen.areas:
                if area.type=="VIEW_3D":
                    view = area.spaces.active
                    view.region_3d.view_rotation = Vector((-12,17,-9)).to_track_quat("-Z","Y")
                    view.region_3d.view_location = (0,0,.22)
                    view.region_3d.view_distance = 20
                    view.overlay.show_floor = False
                    view.overlay.show_axis_x = False
                    view.overlay.show_axis_y = False
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(args.blend).resolve()))
    if args.preview:
        kit.render_preview(args.preview,target=(0,.35,0),distance=26)
    kit.export_fbx(args.fbx)


if __name__ == "__main__":
    main()

