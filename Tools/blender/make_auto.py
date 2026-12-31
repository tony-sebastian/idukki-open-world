"""Build the auto rickshaw (three-wheeler of the Bajaj RE kind, the taxi of every Kerala junction) and export its parts as FBX.

Run:  blender -b -P Tools/blender/make_auto.py -- <output folder> [preview.png]
Blender axes: +Y is the front, +Z up, origin on the ground midway between the front wheel and the rear axle.
The FBX arrives in Unity as (x, y, z) -> (-x, z, -y); the prefab turns each part half a turn so the nose faces +Z.
Published dimensions (Bajaj RE): length 2.635 m, width 1.30 m, height 1.70 m, wheelbase 2.00 m, ground clearance 0.17 m.
Assumed: rear track 1.15 m, tyres 4.00-8 (0.205 m radius). The driver sits in the middle, behind a handlebar.
Four files: Body (everything fixed), Fork (front mudguard and fork legs: turns with the steering, origin on the steering
axis at the front axle), Handlebar (origin at the top of the steering column) and Wheel (axis along X, centred).
Material slots: Paint (black body), Yellow (the cream-yellow band), Rubber, Rim, Metal, Glass, Canvas, Seat, Dark, Lights,
Amber, RedLight, Plate, Dial (meter and speedometer faces). Unity assigns the real materials by these names.
"""

import itertools
import math
import sys

import bmesh
import bpy

args = sys.argv[sys.argv.index("--") + 1 :]
OUT = args[0]
PREVIEW = args[1] if len(args) > 1 else None
PI = math.pi
bpy.ops.wm.read_factory_settings(use_empty=True)
M = {
    n: bpy.data.materials.new(n)
    for n in [
        "Paint",
        "Yellow",
        "Rubber",
        "Rim",
        "Metal",
        "Glass",
        "Canvas",
        "Seat",
        "Dark",
        "Lights",
        "Amber",
        "RedLight",
        "Plate",
        "Dial",
    ]
}
parts = []
R = 0.205
HALF_TRACK = 0.575
FRONT = 1.0
REAR = -1.0


def finish(o, mat, bev, seg=2):
    if bev:
        m = o.modifiers.new("b", "BEVEL")
        m.width = bev
        m.segments = seg
        m.limit_method = "ANGLE"
        m.angle_limit = math.radians(40)
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def box(sx, sy, sz, x, y, z, mat, bev=0.012, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z), rotation=rot)
    o = bpy.context.object
    o.scale = (sx, sy, sz)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, mat, bev)


def cyl(r, depth, x, y, z, mat, rot=(0, PI / 2, 0), verts=24, bev=0.006, seg=2):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=(x, y, z), rotation=rot)
    return finish(bpy.context.object, mat, bev, seg)


def tube(points, r, mat, verts=10):
    """A round bar through the given points (a bent pipe)."""
    curve = bpy.data.curves.new("t", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = r
    curve.bevel_resolution = max(1, verts // 4 - 1)
    curve.use_fill_caps = True
    s = curve.splines.new("POLY")
    s.points.add(len(points) - 1)
    for p, q in zip(s.points, points, strict=False):
        p.co = (*q, 1)
    o = bpy.data.objects.new("t", curve)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def skin(rows, mat, thickness=0.012, close=False, smooth=1):
    """A sheet through rows of points (each row the same length): body panels, hood, mudguards. Thickened to both sides."""
    mesh = bpy.data.meshes.new("s")
    bm = bmesh.new()
    grid = [[bm.verts.new(p) for p in row] for row in rows]
    for a, b in itertools.pairwise(grid):
        n = len(a)
        for i in range(n if close else n - 1):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new("s", mesh)
    bpy.context.scene.collection.objects.link(o)
    if smooth:
        m = o.modifiers.new("ss", "SUBSURF")
        m.levels = smooth
        m.render_levels = smooth
    if thickness:
        m = o.modifiers.new("so", "SOLIDIFY")
        m.thickness = thickness
        m.offset = 0
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def arc(n, a0, a1):
    return [a0 + (a1 - a0) * i / (n - 1) for i in range(n)]


def bake_and_join(name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o = bpy.context.object
    o.name = name
    o.data.name = name
    for p in o.data.polygons:
        p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(42))
    parts.clear()
    return o


made = []


def export(o, name, origin=(0, 0, 0)):
    bpy.context.scene.cursor.location = origin
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    where = o.location.copy()
    o.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(
        filepath=f"{OUT}/{name}.fbx",
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="EDGE",
        add_leaf_bones=False,
    )
    o.location = where
    made.append(o)
    print(f"AUTO {name}: {sum(len(p.vertices) - 2 for p in o.data.polygons)} tris, origin {tuple(round(c, 3) for c in origin)}")


# ================================================================ body
FLOOR = 0.30
SILL = 0.92
W = 0.62  # floor height, top of the metal body, half width of the tub
# Front shield: a rounded apron from the floor up to the windscreen, widest and furthest forward at the waist.
rows = []
for z, half, nose in (
    (FLOOR - 0.04, 0.34, 1.10),
    (0.46, 0.44, 1.22),
    (0.66, 0.50, 1.27),
    (0.84, 0.52, 1.25),
    (1.00, 0.52, 1.17),
    (1.10, 0.51, 1.10),
):
    rows.append([(half * math.sin(a), 0.72 + (nose - 0.72) * math.cos(a) ** 0.8, z) for a in arc(13, -PI / 2, PI / 2)])
skin(rows, "Paint", 0.014, smooth=2)
# the cream-yellow band across the top of the shield and along the top of the tub
skin(
    [
        [(0.515 * math.sin(a), 0.72 + (1.215 - 0.72) * math.cos(a) ** 0.8 + 0.006, z) for a in arc(13, -PI / 2, PI / 2)]
        for z in (0.955, 1.03)
    ],
    "Yellow",
    0.006,
    smooth=2,
)
# dashboard shelf behind the shield, with the meter
box(1.00, 0.20, 0.03, 0, 0.80, 1.08, "Dark", 0.01)
box(0.14, 0.09, 0.11, -0.30, 0.82, 1.15, "Dark", 0.012)
cyl(0.045, 0.012, -0.30, 0.772, 1.155, "Dial", rot=(PI / 2, 0, 0), verts=20, bev=0)
# headlamp in the shield, indicators either side, front number plate
cyl(0.085, 0.07, 0, 1.275, 0.74, "Metal", rot=(PI / 2, 0, 0), verts=28, bev=0.012)
cyl(0.072, 0.08, 0, 1.28, 0.74, "Lights", rot=(PI / 2, 0, 0), verts=28, bev=0.02, seg=3)
for s in (-1, 1):
    cyl(0.035, 0.05, s * 0.36, 1.13, 0.80, "Amber", rot=(PI / 2, 0, s * 0.5), verts=16, bev=0.008)
box(0.30, 0.012, 0.10, 0, 1.245, 0.95, "Plate", 0.004, rot=(-0.12, 0, 0))
# floor, with a rubber mat, and the step boards
box(2 * W, 2.02, 0.04, 0, -0.30, FLOOR, "Dark", 0.01)
box(0.90, 0.62, 0.012, 0, 0.40, FLOOR + 0.026, "Rubber", 0.004)
# windscreen: two pillars, top rail, glass, a wiper
RAKE = 0.16


def ws(z):
    return 1.10 - (z - 1.10) * RAKE  # the screen leans back as it rises


for s in (-1, 1):
    tube([(s * 0.50, ws(1.08), 1.08), (s * 0.50, ws(1.64), 1.64)], 0.018, "Dark")
tube([(-0.50, ws(1.64), 1.64), (0.50, ws(1.64), 1.64)], 0.018, "Dark")
tube([(-0.50, ws(1.10), 1.10), (0.50, ws(1.10), 1.10)], 0.014, "Dark")
skin([[(-0.49, ws(1.11), 1.11), (0.49, ws(1.11), 1.11)], [(-0.49, ws(1.63), 1.63), (0.49, ws(1.63), 1.63)]], "Glass", 0.005, smooth=0)
tube([(0.05, ws(1.12) + 0.012, 1.12), (0.20, ws(1.38) + 0.012, 1.38)], 0.006, "Dark")
# mirrors on stalks
for s in (-1, 1):
    tube([(s * 0.50, ws(1.30), 1.30), (s * 0.63, ws(1.30) + 0.04, 1.34), (s * 0.66, ws(1.30) + 0.04, 1.40)], 0.007, "Metal")
    box(0.10, 0.02, 0.15, s * 0.67, ws(1.30) + 0.04, 1.45, "Dark", 0.012)
    box(0.085, 0.004, 0.13, s * 0.67, ws(1.30) + 0.028, 1.45, "Metal", 0)
# driver's seat: a bench across the middle, with the partition behind it that the passengers face
box(
    0.92,
    0.40,
    0.10,
    0,
    -0.02,
    0.62,
    "Seat",
    0.035,
)
box(0.96, 0.44, 0.30, 0, -0.02, 0.45, "Dark", 0.01)
box(1.08, 0.05, 0.42, 0, -0.27, 0.90, "Seat", 0.02, rot=(-0.10, 0, 0))
tube([(-0.55, -0.29, 0.70), (-0.55, -0.31, 1.13), (0.55, -0.31, 1.13), (0.55, -0.29, 0.70)], 0.014, "Metal")
# passenger bench and backrest
box(1.14, 0.46, 0.12, 0, -0.80, 0.60, "Seat", 0.04)
box(1.16, 0.50, 0.28, 0, -0.80, 0.42, "Dark", 0.01)
box(1.14, 0.10, 0.50, 0, -1.08, 0.90, "Seat", 0.04, rot=(-0.20, 0, 0))


# the tub: side panels from behind the driver to the tail, rounded tail panel, wheel-arch bulges
def tub_row(z, half, tail):
    corner = [(half - 0.18 + 0.18 * math.cos(a), tail + 0.18 - 0.18 * math.sin(a), z) for a in arc(6, 0, PI / 2)]
    return (
        [(half, -0.30, z), (half, -0.75, z)]
        + corner
        + [(-x, y, zz) for x, y, zz in reversed(corner)]
        + [(-half, -0.75, z), (-half, -0.30, z)]
    )


skin(
    [tub_row(FLOOR - 0.02, W - 0.02, -1.26), tub_row(0.55, W + 0.015, -1.31), tub_row(0.78, W + 0.02, -1.32), tub_row(SILL, W, -1.30)],
    "Paint",
    0.014,
    smooth=1,
)
skin([tub_row(SILL - 0.075, W + 0.012, -1.312), tub_row(SILL + 0.002, W + 0.006, -1.305)], "Yellow", 0.006, smooth=1)
tube(list(tub_row(SILL + 0.01, W, -1.30)), 0.014, "Dark")  # rolled top edge of the tub
# low side walls beside the driver, front of the tub down to the floor
for s in (-1, 1):
    skin(
        [[(s * W, -0.30, FLOOR), (s * W, -0.30, SILL)], [(s * (W - 0.01), -0.10, FLOOR), (s * (W - 0.01), -0.12, 0.62)]],
        "Paint",
        0.012,
        smooth=0,
    )
# rear mudguards over the wheels (the wheels stand a little outside the tub)
for s in (-1, 1):
    skin(
        [
            [(s * x, REAR + (R + 0.07) * math.cos(a), R + (R + 0.07) * math.sin(a)) for a in arc(9, -0.15, PI + 0.15)]
            for x in (HALF_TRACK - 0.09, HALF_TRACK + 0.085)
        ],
        "Paint",
        0.01,
        smooth=1,
    )
# tail: engine cover louvres, lamps, number plate, bumper bar
for i in range(5):
    box(0.46, 0.012, 0.016, 0, -1.325, 0.44 + i * 0.045, "Dark", 0.003)
for s in (-1, 1):
    box(0.07, 0.03, 0.13, s * 0.50, -1.30, 0.80, "RedLight", 0.012)
    box(0.07, 0.03, 0.05, s * 0.50, -1.30, 0.69, "Amber", 0.01)
box(0.34, 0.012, 0.12, 0, -1.33, 0.76, "Plate", 0.004)
tube([(-0.56, -1.36, 0.36), (0.56, -1.36, 0.36)], 0.02, "Dark")
# ---------------------------------------------------------------- hood: canvas over a bent-tube frame
TOP = 1.66
HOOD = 0.632


def crown(x, z):
    return z - 0.07 * (1 - math.cos(math.asin(max(-1.0, min(1.0, x / HOOD)))))  # the roof's cross-section: flat top, rounded shoulders


def hood_row(y, z, half):
    return [(half * math.sin(a), y, z - 0.07 * (1 - math.cos(a))) for a in arc(11, -PI / 2, PI / 2)]


ribs = [(0.98, TOP - 0.01, 0.545), (0.60, TOP + 0.02, 0.60), (0.0, TOP + 0.03, HOOD), (-0.70, TOP + 0.02, HOOD), (-1.18, TOP - 0.03, HOOD)]
skin([hood_row(*r) for r in ribs], "Canvas", 0.010, smooth=2)
# back of the hood: one sheet from the last rib down to the top of the tub, bellying out a little, with a window
xs = [HOOD * math.sin(a) for a in arc(11, -PI / 2, PI / 2)]
skin(
    [
        [(x, -1.18 - 0.135 * math.sin(min(1.0, t * 1.8) * PI / 2), crown(x, TOP - 0.03) * (1 - t) + (SILL + 0.015) * t) for x in xs]
        for t in (0, 0.12, 0.3, 0.55, 0.8, 1.0)
    ],
    "Canvas",
    0.010,
    smooth=1,
)
skin([[(-0.26, -1.330, 1.20), (0.26, -1.330, 1.20)], [(-0.26, -1.322, 1.42), (0.26, -1.322, 1.42)]], "Glass", 0.004, smooth=0)
# rear quarter curtains: flat canvas beside the passengers' shoulders, the front edge sloping back as it comes down
for s in (-1, 1):
    skin(
        [
            [(s * HOOD, -0.74, TOP - 0.10), (s * HOOD, -1.19, TOP - 0.10)],
            [(s * HOOD, -0.84, 1.30), (s * HOOD, -1.30, 1.30)],
            [(s * (W + 0.004), -0.98, SILL + 0.015), (s * (W + 0.004), -1.30, SILL + 0.015)],
        ],
        "Canvas",
        0.008,
        smooth=0,
    )
# frame: two hoops and side rails
for y in (-0.72, -1.16):  # hoops: up from the tub, over, and down
    tube(
        [(-W, y - 0.06, SILL)]
        + [(0.622 * math.sin(a), y, TOP - 0.02 - 0.07 * (1 - math.cos(a)) - 0.012) for a in arc(9, -PI / 2, PI / 2)]
        + [(W, y - 0.06, SILL)],
        0.011,
        "Dark",
    )
for s in (-1, 1):
    tube(
        [(s * 0.50, ws(1.64), 1.64), (s * 0.60, 0.60, TOP - 0.09), (s * 0.625, -0.70, TOP - 0.10), (s * 0.62, -1.18, TOP - 0.13)],
        0.011,
        "Dark",
    )
body = bake_and_join("SM_Vehicle_Auto_A_Body")
export(body, "SM_Vehicle_Auto_A_Body")

# ================================================================ fork: turns with the steering (origin: steering axis at the axle)
skin(
    [[(x, FRONT + (R + 0.055) * math.cos(a), R + (R + 0.055) * math.sin(a)) for a in arc(11, -0.35, PI + 0.5)] for x in (-0.085, 0.085)],
    "Paint",
    0.01,
    smooth=1,
)
for s in (-1, 1):
    tube([(s * 0.075, FRONT, R), (s * 0.075, FRONT - 0.10, R + 0.30), (s * 0.03, FRONT - 0.16, 0.66)], 0.016, "Dark")
cyl(0.022, 0.19, 0, FRONT, R, "Metal", verts=12, bev=0)
fork = bake_and_join("SM_Vehicle_Auto_A_Fork")
export(fork, "SM_Vehicle_Auto_A_Fork", origin=(0, FRONT, R))

# ================================================================ handlebar (origin: top of the steering column)
HB = (0, 0.56, 1.02)
tube(
    [
        (-0.29, HB[1] - 0.09, HB[2] + 0.035),
        (-0.20, HB[1] - 0.05, HB[2] + 0.03),
        (-0.07, HB[1], HB[2]),
        (0.07, HB[1], HB[2]),
        (0.20, HB[1] - 0.05, HB[2] + 0.03),
        (0.29, HB[1] - 0.09, HB[2] + 0.035),
    ],
    0.014,
    "Metal",
)
for s in (-1, 1):
    tube([(s * 0.29, HB[1] - 0.09, HB[2] + 0.035), (s * 0.40, HB[1] - 0.135, HB[2] + 0.04)], 0.018, "Rubber")  # grips
    tube([(s * 0.31, HB[1] - 0.07, HB[2] + 0.04), (s * 0.40, HB[1] - 0.085, HB[2] + 0.03)], 0.005, "Metal")  # clutch and brake levers
box(0.16, 0.10, 0.07, 0, HB[1] + 0.01, HB[2] + 0.03, "Dark", 0.02)
cyl(0.04, 0.012, 0, HB[1] - 0.035, HB[2] + 0.055, "Dial", rot=(1.1, 0, 0), verts=20, bev=0)  # speedometer pod
tube([(0, HB[1], HB[2]), (0, HB[1] + 0.20, 0.62)], 0.02, "Dark")  # column down into the shield
bar = bake_and_join("SM_Vehicle_Auto_A_Handlebar")
export(bar, "SM_Vehicle_Auto_A_Handlebar", origin=HB)

# ================================================================ wheel (axis along X, centred on the origin)
cyl(R, 0.105, 0, 0, 0, "Rubber", verts=36, bev=0.03, seg=4)
for i in range(44):
    a = 2 * PI * i / 44
    box(
        0.034,
        0.016,
        0.007,
        -0.022 if i % 2 else 0.022,
        math.cos(a) * (R - 0.001),
        math.sin(a) * (R - 0.001),
        "Rubber",
        0.002,
        rot=(a + PI / 2, 0, 0),
    )
cyl(0.108, 0.108, 0, 0, 0, "Rim", verts=28, bev=0.008)
cyl(0.086, 0.114, 0, 0, 0, "Dark", verts=28, bev=0)
cyl(0.078, 0.09, -0.016, 0, 0, "Rim", verts=28, bev=0.012, seg=3)
cyl(0.034, 0.122, 0, 0, 0, "Metal", verts=16, bev=0.006)
for i in range(4):
    a = 2 * PI * i / 4
    cyl(0.008, 0.116, 0, math.cos(a) * 0.055, math.sin(a) * 0.055, "Metal", verts=8, bev=0)
wheel = bake_and_join("SM_Vehicle_Auto_A_Wheel")
export(wheel, "SM_Vehicle_Auto_A_Wheel")
print("AUTO_OK size", [round(c, 3) for c in body.dimensions])

# ================================================================ a look at the result
if PREVIEW:
    colours = {
        "Paint": (0.02, 0.02, 0.022),
        "Yellow": (0.9, 0.72, 0.18),
        "Rubber": (0.02, 0.02, 0.02),
        "Rim": (0.55, 0.55, 0.52),
        "Metal": (0.7, 0.7, 0.72),
        "Glass": (0.55, 0.7, 0.75),
        "Canvas": (0.035, 0.035, 0.035),
        "Seat": (0.10, 0.07, 0.05),
        "Dark": (0.04, 0.04, 0.045),
        "Lights": (0.95, 0.95, 0.9),
        "Amber": (0.9, 0.45, 0.05),
        "RedLight": (0.6, 0.03, 0.03),
        "Plate": (0.9, 0.9, 0.85),
        "Dial": (0.85, 0.85, 0.8),
    }
    for n, c in colours.items():
        m = M[n]
        m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*c, 1)
        b.inputs["Roughness"].default_value = 0.35 if n in ("Paint", "Yellow", "Metal", "Lights") else 0.7
        if n == "Glass":
            b.inputs["Alpha"].default_value = 0.25
            m.blend_method = "BLEND"
    for o, _at in ((wheel, None),):
        for x, y in ((0, FRONT), (-HALF_TRACK, REAR), (HALF_TRACK, REAR)):
            c = o.copy()
            bpy.context.scene.collection.objects.link(c)
            c.location = (x, y, R)
        o.hide_render = True
    fork.location = (0, FRONT, R)
    bar.location = HB
    bpy.ops.mesh.primitive_plane_add(size=30)
    g = bpy.context.object
    gm = bpy.data.materials.new("g")
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.35, 0.35, 0.36, 1)
    g.data.materials.append(gm)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 1000
    scene.render.resolution_y = 640
    world = bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.8, 0.85, 0.95, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), 0, math.radians(35)))
    bpy.context.object.data.energy = 3.5
    for i, (loc, look) in enumerate((((3.4, 3.6, 1.7), (0, 0, 0.85)), ((-3.2, -3.8, 1.8), (0, 0, 0.85)), ((4.6, -0.2, 1.3), (0, 0, 0.85)))):
        bpy.ops.object.camera_add(location=loc)
        cam = bpy.context.object
        d = [length - c for length, c in zip(look, loc, strict=False)]
        from mathutils import Vector

        cam.rotation_euler = Vector(d).to_track_quat("-Z", "Y").to_euler()
        cam.data.lens = 40
        scene.camera = cam
        scene.render.filepath = PREVIEW.replace(".png", f"_{i}.png")
        bpy.ops.render.render(write_still=True)
