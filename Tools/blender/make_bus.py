"""Build the private bus of the Kerala hills and export its parts as FBX.

Run:  blender -b -P Tools/blender/make_bus.py -- <output folder> [preview folder]
Blender axes: +Y is the front, +Z up, origin on the ground midway between the axles. Arrives in Unity as make_auto.py's parts do.
A front-engined bus with a body built in a local workshop, as they are here: open window bays with bars and roller shutters instead of
glass, two folding doors on the left side, a carrier on the
roof with a ladder at the back, two rows of seats with a gangway. Length 8.6 m, width 2.42 m, height 3.05 m without the carrier, wheelbase
4.40 m, tyres 0.47 m radius. The driver sits on the right.
No maker's badge and no operator's name. Files: Body, Wheel (axis along X, centred, the outer one of the rear pair included), WheelRear,
SteeringWheel (origin at its middle, axis along Y).
Material slots: Paint, Trim (the light band), Stripe, Rubber, Rim, Metal, Glass, Seat, Dark, Floor, Lights, Amber, RedLight, Plate, Board
(destination board; its own UVs, 0 to 1).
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
        "Trim",
        "Stripe",
        "Rubber",
        "Rim",
        "Metal",
        "Glass",
        "Seat",
        "Dark",
        "Floor",
        "Lights",
        "Amber",
        "RedLight",
        "Plate",
        "Board",
    ]
}
parts = []
R = 0.47
FRONT, REAR = 2.20, -2.20
NOSE, TAIL, W = 3.95, -4.65, 1.21
FLOOR, SILL, HEAD, TOP = 0.98, 1.62, 2.38, 3.05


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


def box(x0, x1, y0, y1, z0, z1, mat, bev=0.0, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), rotation=rot)
    o = bpy.context.object
    o.scale = (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0))
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, mat, bev)


def cyl(r, depth, x, y, z, mat, rot=(0, PI / 2, 0), verts=24, bev=0.0):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=(x, y, z), rotation=rot)
    return finish(bpy.context.object, mat, bev)


def tube(points, r, mat, res=1):
    curve = bpy.data.curves.new("t", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = r
    curve.bevel_resolution = res
    s = curve.splines.new("POLY")
    s.points.add(len(points) - 1)
    for p, q in zip(s.points, points, strict=False):
        p.co = (*q, 1)
    o = bpy.data.objects.new("t", curve)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def sheet(rows, mat, flat=False):
    mesh = bpy.data.meshes.new("s")
    bm = bmesh.new()
    grid = [[bm.verts.new(p) for p in row] for row in rows]
    for a, b in itertools.pairwise(grid):
        for i in range(len(a) - 1):
            bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new("s", mesh)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def solid(rows, mat, thick=0.03):
    o = sheet(rows, mat)
    m = o.modifiers.new("so", "SOLIDIFY")
    m.thickness = thick
    m.offset = 0
    return o


# ---- the sides: panels below the windows with arches for the wheels, bays, a band above
def arch(y):
    return max((math.sqrt(max(0, 0.60**2 - (y - c) ** 2)) + R if abs(y - c) < 0.60 else 0) for c in (FRONT, REAR))


DOORS = [(2.98, 3.74), (-4.05, -3.25)]  # on the left side only: one before the front wheel, one behind the back wheel


def side(s):
    x = s * W
    doors = DOORS if s < 0 else []
    ys = sorted(
        {round(TAIL + 0.12 + k * 0.1, 3) for k in range(int((NOSE - 0.25 - TAIL) / 0.1))} | {y for d in doors for y in d} | {NOSE - 0.2}
    )

    def in_door(y):
        return any(a - 1e-6 <= y <= b + 1e-6 for a, b in doors)

    run = []
    for y in ys:
        if in_door(y) and not any(abs(y - e) < 1e-6 for d in doors for e in d):
            if len(run) > 1:
                skirt(run, x, s)
            run = []
            continue
        run.append(y)
        if any(abs(y - d[0]) < 1e-6 for d in doors):
            skirt(run, x, s)
            run = []
    if len(run) > 1:
        skirt(run, x, s)
    for a, b, z, mat, out in ((TAIL + 0.1, NOSE - 0.2, 1.30, "Trim", 0.012), (TAIL + 0.1, NOSE - 0.2, 1.42, "Stripe", 0.010)):
        cuts = [a] + [e for d in sorted(doors) for e in d] + [b]
        for k in range(0, len(cuts), 2):
            box(x, x + s * out, cuts[k], cuts[k + 1], z - (0.05 if mat == "Trim" else 0.028), z + (0.05 if mat == "Trim" else 0.028), mat)
    box(x - s * 0.03, x, TAIL + 0.1, NOSE - 0.15, HEAD, 2.62, "Paint")
    box(x, x + s * 0.01, TAIL + 0.1, NOSE - 0.15, 2.47, 2.52, "Trim")
    # pillars between the bays, rails across them, rolled-up shutters under the head
    bays = [TAIL + 0.12 + k * (NOSE - 0.95 - TAIL - 0.12) / 8 for k in range(9)] + [NOSE - 0.2]
    for y in bays:
        box(x - s * 0.045, x + s * 0.004, y - 0.035, y + 0.035, SILL - 0.05, HEAD + 0.02, "Paint")
    for a, b in itertools.pairwise(bays):
        if any(a < (d[0] + d[1]) / 2 < b for d in doors):
            continue
        for z in (SILL + 0.17, SILL + 0.31):
            box(x - s * 0.03, x - s * 0.012, a, b, z - 0.008, z + 0.008, "Metal")
        box(x - s * 0.04, x - s * 0.008, a + 0.03, b - 0.03, HEAD - 0.10, HEAD, "Dark")
    for a, b in doors:  # the leaves stand folded open against the edge; two steps
        box(x + 0.02, x + 0.30, b - 0.035, b - 0.005, 0.55, 2.36, "Paint")
        box(x + 0.05, x + 0.27, b - 0.037, b - 0.003, 1.35, 2.2, "Glass")
        box(x, x + 0.42, a, b, 0.52, 0.56, "Metal")
        box(x + 0.16, x + 0.42, a, b, 0.74, 0.78, "Metal")
        tube([(x + 0.03, a + 0.03, 0.75), (x + 0.03, a + 0.03, 2.3)], 0.014, "Metal")


def skirt(ys, x, s):
    solid(
        [
            [(x - s * 0.012, y, max(0.50, arch(y))) for y in ys],
            [(x - s * 0.012, y, max(1.02, arch(y))) for y in ys],
            [(x - s * 0.012, y, SILL) for y in ys],
        ],
        "Paint",
        0.024,
    )


side(1)
side(-1)


# ---- roof: rounded over, a carrier on top, a ladder at the back
def over(y, drop=0.0):
    return [
        (math.copysign(abs(math.cos(a)) ** 0.42, math.cos(a)) * W, y, 2.60 + (abs(math.sin(a)) ** 0.75) * (TOP - 2.60) - drop)
        for a in [PI * k / 18 for k in range(19)]
    ]


solid(
    [over(TAIL + 0.02, 0.09), over(TAIL + 0.12, 0.02), over(TAIL + 0.5)]
    + [over(TAIL + 0.5 + k * (NOSE - 0.7 - TAIL - 0.5) / 6) for k in range(1, 7)]
    + [over(NOSE - 0.3, 0.03), over(NOSE - 0.06, 0.12)],
    "Paint",
    0.03,
)
sheet([[(p[0] * 0.97, p[1], p[2] - 0.05) for p in over(y)] for y in (TAIL + 0.15, NOSE - 0.3)], "Trim")  # the ceiling
for y, d, z in ((TAIL + 0.05, 0.07, 2.60), (NOSE - 0.10, 0.10, 2.62)):
    rim = over(y, d)
    solid([rim, [(p[0], y, (p[2] + z) / 2) for p in rim], [(p[0], y, z) for p in rim]], "Paint", 0.02)  # closed front and back
for s in (-1, 1):
    tube(
        [(s * 0.86, -3.9, TOP + 0.02), (s * 0.86, -3.9, TOP + 0.26), (s * 0.86, 1.0, TOP + 0.26), (s * 0.86, 1.0, TOP + 0.02)],
        0.016,
        "Metal",
    )
    tube([(s * 0.86, -3.9, TOP + 0.14), (s * 0.86, 1.0, TOP + 0.14)], 0.012, "Metal")
for y in (-3.9, 1.0):
    tube([(-0.86, y, TOP + 0.26), (0.86, y, TOP + 0.26)], 0.016, "Metal")
for k in range(9):
    y = -3.9 + k * 4.9 / 8
    box(-0.86, 0.86, y - 0.03, y + 0.03, TOP + 0.03, TOP + 0.05, "Metal")
for x in (0.55, 0.85):
    tube([(x, TAIL - 0.10, 1.1), (x, TAIL - 0.10, 3.0), (x, TAIL + 0.1, TOP + 0.12)], 0.015, "Metal")
for k in range(7):
    tube([(0.55, TAIL - 0.10, 1.2 + k * 0.29), (0.85, TAIL - 0.10, 1.2 + k * 0.29)], 0.012, "Metal")


# ---- the face: a slightly bowed front with a split windscreen, a visor board, a grille, round lamps in square bezels, a steel bumper
def bow(x, z):
    return NOSE - 0.10 * (abs(x) / W) ** 2.4 - max(0, z - 1.55) * 0.075


X = [-W + k * W / 8 for k in range(17)]


def face(z0, z1, mat, inset=0.0, xs=X, thick=0.03):
    return solid([[(x, bow(x, z) - inset, z) for x in xs] for z in [z0 + (z1 - z0) * k / 4 for k in range(5)]], mat, thick)


face(0.62, 1.50, "Paint")
face(2.36, 2.66, "Paint")
face(1.50, 2.36, "Glass", 0.03, [x for x in X if abs(x) < W - 0.1], 0.008)
for x in (-W + 0.06, 0, W - 0.06):
    box(x - 0.035, x + 0.035, bow(x, 1.9) - 0.07, bow(x, 1.5) + 0.012, 1.48, 2.38, "Paint" if x else "Dark")
face(1.44, 1.52, "Trim", -0.015)
face(0.62, 0.70, "Trim", -0.012)
box(-0.86, 0.86, bow(0, 2.5) - 0.01, bow(0, 2.5) + 0.05, 2.37, 2.64, "Dark", 0.01)
for k in range(9):
    box(-0.52, 0.52, NOSE + 0.012, NOSE + 0.03, 0.86 + k * 0.052, 0.885 + k * 0.052, "Metal")
box(-0.56, 0.56, NOSE - 0.02, NOSE + 0.014, 0.82, 1.33, "Dark", 0.01)
for s in (-1, 1):
    box(s * 0.70, s * 1.02, bow(0.86, 0.95) - 0.01, bow(0.86, 0.95) + 0.045, 0.82, 1.10, "Metal", 0.012)
    cyl(0.105, 0.05, s * 0.86, bow(0.86, 0.95) + 0.045, 0.96, "Lights", (PI / 2, 0, 0), 24)
    box(s * 0.72, s * 1.0, bow(0.86, 1.2) - 0.01, bow(0.86, 1.2) + 0.035, 1.15, 1.23, "Amber", 0.008)
box(-1.18, 1.18, NOSE + 0.02, NOSE + 0.15, 0.44, 0.62, "Metal", 0.025)
box(-0.26, 0.26, NOSE + 0.15, NOSE + 0.16, 0.47, 0.59, "Plate")
for s in (-1, 1):
    tube([(s * 1.16, NOSE - 0.18, 2.30), (s * 1.44, NOSE + 0.10, 2.24), (s * 1.46, NOSE + 0.12, 1.98)], 0.014, "Dark")
    box(s * 1.36, s * 1.56, NOSE + 0.10, NOSE + 0.14, 1.72, 2.06, "Dark", 0.015)
for s in (-1, 1):
    tube([(s * 0.55 - 0.32, NOSE + 0.035, 1.53), (s * 0.55 + 0.12, NOSE - 0.035, 2.02)], 0.010, "Dark")

# ---- the back
solid([[(x, TAIL + 0.10 * (abs(x) / W) ** 3, z) for x in X] for z in (0.62, 1.0, 1.62)], "Paint")
solid([[(x, TAIL + 0.10 * (abs(x) / W) ** 3 + (z - 1.6) * 0.03, z) for x in X] for z in (2.32, 2.5, 2.64)], "Paint")
for x0, x1 in ((-W, -0.93), (0.93, W), (-0.06, 0.06)):
    solid(
        [
            [(x, TAIL + 0.10 * (abs(x) / W) ** 3 + (z - 1.6) * 0.03, z) for x in [x0 + (x1 - x0) * k / 5 for k in range(6)]]
            for z in (1.6, 2.0, 2.34)
        ],
        "Paint",
        0.03,
    )
for x0, x1 in ((-0.95, -0.06), (0.06, 0.95)):
    box(x0, x1, TAIL + 0.02, TAIL + 0.03, 1.62, 2.32, "Glass")
box(-1.16, 1.16, TAIL - 0.14, TAIL + 0.02, 0.46, 0.62, "Metal", 0.02)
box(-0.26, 0.26, TAIL - 0.02, TAIL - 0.01, 0.80, 0.92, "Plate")
solid([[(x, TAIL - 0.012, z) for x in (-1.1, 1.1)] for z in (1.25, 1.36)], "Trim", 0.012)
for s in (-1, 1):
    box(s * 0.96, s * 1.10, TAIL - 0.03, TAIL + 0.02, 0.98, 1.20, "RedLight", 0.01)
    box(s * 0.96, s * 1.10, TAIL - 0.03, TAIL + 0.02, 0.86, 0.96, "Amber", 0.01)

# ---- inside: floor, engine cover beside the driver, seats, rails, dashboard
box(-W + 0.43, W - 0.03, TAIL + 0.1, NOSE - 0.15, FLOOR - 0.05, FLOOR, "Floor")
[box(-W + 0.02, -W + 0.43, a, b, FLOOR - 0.05, FLOOR, "Floor") for a, b in ((-3.25, 2.98), (TAIL + 0.1, -4.05))]
box(-0.42, 0.30, 2.45, NOSE - 0.2, FLOOR, 1.42, "Dark", 0.05)
box(0.34, W - 0.05, NOSE - 0.50, NOSE - 0.13, 1.18, 1.46, "Dark", 0.03)
box(-W + 0.5, 0.34, NOSE - 0.34, NOSE - 0.13, 1.30, 1.46, "Dark", 0.02)


def seat(x0, x1, y, dark=False):
    box(x0, x1, y - 0.20, y + 0.20, FLOOR + 0.36, FLOOR + 0.46, "Seat", 0.03)
    box(x0, x1, y - 0.27, y - 0.19, FLOOR + 0.42, FLOOR + 0.92, "Seat", 0.03)
    [box(x - 0.015, x + 0.015, y - 0.18, y + 0.16, FLOOR, FLOOR + 0.36, "Metal") for x in (x0 + 0.06, x1 - 0.06)]
    tube(
        [
            (x0 + 0.03, y - 0.24, FLOOR + 0.9),
            (x0 + 0.03, y - 0.24, FLOOR + 1.0),
            (x1 - 0.03, y - 0.24, FLOOR + 1.0),
            (x1 - 0.03, y - 0.24, FLOOR + 0.9),
        ],
        0.013,
        "Metal",
    )


rows = [-3.0 + k * 0.74 for k in range(7)]
for y in rows:
    seat(0.12, W - 0.06, y)
    seat(-W + 0.06, -0.36, y)
seat(-0.80, W - 0.06, TAIL + 0.45)
seat(0.46, 0.94, 2.62)
for x in (-0.32, 0.10):
    tube([(x, TAIL + 0.5, 2.62), (x, 2.4, 2.62)], 0.014, "Metal")
for x, y in ((-0.32, 2.3), (-0.32, -0.7), (0.10, -1.5), (-0.55, 2.9), (-0.55, -3.2)):
    tube([(x, y, FLOOR), (x, y, 2.66)], 0.015, "Metal")
tube([(0.70, NOSE - 0.42, 1.30), (0.70, 3.20, 1.60)], 0.022, "Dark")  # steering column
tube([(0.22, 3.05, 1.40), (0.20, 3.0, 1.72)], 0.012, "Metal")
cyl(0.026, 0.05, 0.20, 3.0, 1.74, "Dark", (0, 0, 0), 12)
# under it: chassis, tank, the arches' insides, mudflaps
for s in (-1, 1):
    box(s * 0.38, s * 0.46, TAIL + 0.1, NOSE - 0.1, 0.58, 0.78, "Dark")
box(0.60, 1.12, -0.6, 0.4, 0.46, 0.82, "Dark", 0.05)
box(-1.10, -0.62, -0.2, 0.5, 0.5, 0.82, "Dark", 0.02)
for c, wide in ((FRONT, 0.34), (REAR, 0.58)):
    for s in (-1, 1):
        solid(
            [
                [(s * x, c + math.cos(a) * 0.61, R + math.sin(a) * 0.61) for a in [PI * k / 12 for k in range(13)]]
                for x in (W - 0.02, W - 0.03 - wide)
            ],
            "Dark",
            0.012,
        )
        box(s * (W - 0.02 - wide), s * (W - 0.06), c - 0.70, c - 0.69, 0.22, 0.58, "Rubber")
for c in (FRONT, REAR):
    cyl(0.07, 1.7, 0, c, R, "Dark")
cyl(0.19, 0.34, 0, REAR, R, "Dark", verts=20, bev=0.05)


def join(name):
    bpy.ops.object.select_all(action="DESELECT")
    [o.select_set(True) for o in parts]
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o = bpy.context.object
    o.name = o.data.name = name
    [setattr(p, "use_smooth", True) for p in o.data.polygons]
    o.data.set_sharp_from_angle(angle=math.radians(38))
    parts.clear()
    return o


def export(o, name):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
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
    print(f"BUS {name}: {sum(len(p.vertices) - 2 for p in o.data.polygons)} triangles, {[round(d, 2) for d in o.dimensions]}")


body = join("Body")
board = sheet([[(-0.80, bow(0, 2.5) + 0.056, z), (0.80, bow(0, 2.5) + 0.056, z)] for z in (2.40, 2.61)], "Board")
uv = board.data.uv_layers.new(name="UVMap")
[
    setattr(
        uv.data[loop],
        "uv",
        (
            (board.data.vertices[board.data.loops[loop].vertex_index].co.x + 0.8) / 1.6,
            (board.data.vertices[board.data.loops[loop].vertex_index].co.z - 2.40) / 0.21,
        ),
    )
    for loop in range(len(board.data.loops))
]
made_board = join("Board")


def wheel(xs):
    for x in xs:
        cyl(R, 0.23, x, 0, 0, "Rubber", verts=36, bev=0.035)
        cyl(0.27, 0.235, x, 0, 0, "Rim", verts=28, bev=0.02)
        for k in range(36):
            a = k * PI / 18
            bpy.ops.mesh.primitive_cube_add(size=1, location=(x, math.cos(a) * (R + 0.002), math.sin(a) * (R + 0.002)), rotation=(a, 0, 0))
            o = bpy.context.object
            o.scale = (0.20, 0.012, 0.035)
            bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
            finish(o, "Rubber", 0)
    cyl(0.10, 0.30, xs[0], 0, 0, "Rim", verts=16, bev=0.02)
    [cyl(0.016, 0.26, xs[0] + 0.01, math.cos(k * PI / 4) * 0.17, math.sin(k * PI / 4) * 0.17, "Metal", verts=6) for k in range(8)]


wheel([0])
front = join("Wheel")
wheel([0.02, -0.27])
rear = join("WheelRear")
bpy.ops.mesh.primitive_torus_add(major_radius=0.24, minor_radius=0.016, major_segments=40, minor_segments=8, rotation=(PI / 2, 0, 0))
finish(bpy.context.object, "Dark", 0)
[
    tube([(math.cos(a) * 0.235, 0, math.sin(a) * 0.235), (math.cos(a) * 0.05, 0.04, math.sin(a) * 0.05)], 0.010, "Metal")
    for a in (PI * 0.5, PI * 1.17, PI * 1.83)
]
cyl(0.055, 0.03, 0, 0.04, 0, "Dark", (PI / 2, 0, 0), 20)
steer = join("SteeringWheel")
for o, n in (
    (body, "SM_Vehicle_Bus_A_Body"),
    (made_board, "SM_Vehicle_Bus_A_Board"),
    (front, "SM_Vehicle_Bus_A_Wheel"),
    (rear, "SM_Vehicle_Bus_A_WheelRear"),
    (steer, "SM_Vehicle_Bus_A_SteeringWheel"),
):
    export(o, n)
if PREVIEW:
    look = {
        "Paint": (0.45, 0.03, 0.05),
        "Trim": (0.92, 0.86, 0.68),
        "Stripe": (0.95, 0.62, 0.08),
        "Rubber": (0.03, 0.03, 0.03),
        "Rim": (0.6, 0.6, 0.58),
        "Metal": (0.55, 0.56, 0.58),
        "Glass": (0.10, 0.14, 0.16),
        "Seat": (0.10, 0.22, 0.42),
        "Dark": (0.04, 0.04, 0.045),
        "Floor": (0.16, 0.14, 0.12),
        "Lights": (0.9, 0.9, 0.85),
        "Amber": (0.9, 0.4, 0.05),
        "RedLight": (0.6, 0.02, 0.02),
        "Plate": (0.95, 0.85, 0.1),
        "Board": (0.98, 0.9, 0.2),
    }
    for n, c in look.items():
        M[n].use_nodes = True
        b = M[n].node_tree.nodes["Principled BSDF"]
        b.inputs[0].default_value = (*c, 1)
        b.inputs["Roughness"].default_value = 0.35 if n in ("Paint", "Trim", "Glass", "Stripe") else 0.6
        b.inputs["Metallic"].default_value = 1 if n in ("Metal",) else 0
    M["Glass"].node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.35
    for c, src in ((FRONT, front), (REAR, rear)):
        for s in (-1, 1):
            o = src.copy()
            bpy.context.collection.objects.link(o)
            o.location = (s * 1.05, c, R)
            o.rotation_euler = (0, 0, 0 if s > 0 else PI)
    front.location = rear.location = (0, 0, -50)
    steer.location = (0.70, 3.20, 1.60)
    steer.rotation_euler = (math.radians(-55), 0, 0)
    bpy.ops.mesh.primitive_plane_add(size=80)
    g = bpy.data.materials.new("g")
    g.use_nodes = True
    g.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.35, 0.33, 0.3, 1)
    bpy.context.object.data.materials.append(g)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 20
    w = bpy.data.worlds.new("w")
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.7, 0.8, 0.95, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
    sun.data.energy = 3
    sun.rotation_euler = (math.radians(48), 0, math.radians(-140))
    sc.collection.objects.link(sun)
    c = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    sc.collection.objects.link(c)
    sc.camera = c
    from mathutils import Vector

    sc.render.resolution_x, sc.render.resolution_y = 800, 520
    for name, at, to, lens in (
        ("front", (-6.5, 9.0, 2.2), (0, 0.6, 1.5), 40),
        ("back", (7.0, -9.5, 2.6), (0, -0.8, 1.5), 40),
        ("side", (-13, -0.3, 1.9), (0, -0.3, 1.55), 45),
        ("inside", (0.1, -3.6, 2.35), (0, 3.0, 1.6), 20),
    ):
        c.location = at
        c.data.lens = lens
        c.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = f"{PREVIEW}/bus_{name}.png"
        bpy.ops.render.render(write_still=True)
