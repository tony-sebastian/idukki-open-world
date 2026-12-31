"""Build the player's house: a small hill-country Kerala house that can be walked into, and export it as FBX.

Run:  blender -b -P Tools/blender/make_home.py -- <output folder>
Blender axes: +Y is the front (the road), +Z up, origin on the ground at the centre of the rooms. The FBX arrives in Unity turned half
round like the vehicles; the prefab turns it back so the front faces +Z.
Files: SM_Building_Home_A (house, veranda, yard wall), SM_Building_Home_A_Furniture (everything inside) and SM_Building_Home_A_Door
(origin at the hinge, so it can swing). Material slots are named; Unity assigns the real materials by these names.
UVs are in metres (box projection), as for the generated buildings.
Real sizes: rooms 8.8 x 6.8 m, floor 0.45 m above the yard, ceiling 2.9 m, door 1.0 x 2.1 m, veranda 2 m deep behind a half wall.
"""

import math
import sys

import bpy

OUT = sys.argv[sys.argv.index("--") + 1]
PI = math.pi
bpy.ops.wm.read_factory_settings(use_empty=True)
NAMES = [
    "Paint",
    "Band",
    "Inside",
    "Floor",
    "Roof",
    "Wood",
    "Glass",
    "Concrete",
    "Laterite",
    "Iron",
    "Steel",
    "Sheet",
    "Pillow",
    "Plastic",
    "Dark",
    "White",
    "Screen",
    "Cloth",
    "Green",
    "Brass",
]
M = {n: bpy.data.materials.new(n) for n in NAMES}
parts = []


def finish(o, mat, bev=0.0, seg=2):
    if bev:
        m = o.modifiers.new("b", "BEVEL")
        m.width = bev
        m.segments = seg
        m.limit_method = "ANGLE"
        m.angle_limit = math.radians(40)
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def box(x0, x1, y0, y1, z0, z1, mat, bev=0.0, rot=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), rotation=rot or (0, 0, 0))
    o = bpy.context.object
    o.scale = (x1 - x0, y1 - y0, z1 - z0)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, mat, bev)


def cyl(r, depth, x, y, z, mat, rot=(0, 0, 0), verts=20, bev=0.0, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=(x, y, z), rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(radius1=r, radius2=r2, depth=depth, vertices=verts, location=(x, y, z), rotation=rot)
    return finish(bpy.context.object, mat, bev)


def quad(pts, mat, thick=0.0):
    me = bpy.data.meshes.new("q")
    me.from_pydata(pts, [], [tuple(range(len(pts)))])
    o = bpy.data.objects.new("q", me)
    bpy.context.collection.objects.link(o)
    if thick:
        m = o.modifiers.new("s", "SOLIDIFY")
        m.thickness = thick
        m.offset = 1
    return finish(o, mat)


def wall(axis, at, a, b, z0, z1, openings, outside, inside, thick=0.15):
    """A wall along x or y with openings (from, to, sill, head). Its two faces may be painted differently: two half-thick leaves."""
    cuts = sorted(openings)
    spans = []
    p = a
    for o in cuts:
        spans.append((p, o[0], z0, z1))
        spans += [(o[0], o[1], z0, o[2])] if o[2] > z0 + 0.01 else []
        spans.append((o[0], o[1], o[3], z1))
        p = o[1]
    spans.append((p, b, z0, z1))
    for s, e, lo, hi in spans:
        if e - s < 0.01:
            continue
        for side, mat in ((1, outside), (-1, inside)):
            t0, t1 = sorted((at, at + side * thick / 2))
            box(s, e, t0, t1, lo, hi, mat) if axis == "x" else box(t0, t1, s, e, lo, hi, mat)


def window(axis, at, c, sill, head, w, out):
    """Wooden frame, upright iron bars, glass panes behind: the window of nearly every house here."""

    def b(s, e, lo, hi, d0, d1, mat, bev=0.004):
        t0, t1 = sorted((at + out * d0, at + out * d1))
        box(c + s, c + e, t0, t1, lo, hi, mat, bev) if axis == "x" else box(t0, t1, c + s, c + e, lo, hi, mat, bev)

    h = w / 2
    b(-h, h, sill, sill + 0.07, -0.09, 0.10, "Wood")
    b(-h, h, head - 0.07, head, -0.09, 0.10, "Wood")
    for s in (-h, -0.03, h - 0.07):
        b(s, s + 0.07, sill, head, -0.09, 0.09, "Wood")
    n = 5
    for half in (-1, 1):
        for i in range(n):
            x = half * (0.05 + (h - 0.12) * (i + 0.5) / n)
            b(x - 0.006, x + 0.006, sill + 0.05, head - 0.05, 0.02, 0.032, "Dark", 0)
    b(-h + 0.05, h - 0.05, sill + 0.05, head - 0.05, -0.05, -0.045, "Glass", 0)


def uv_metres(o):
    me = o.data
    lay = me.uv_layers.new(name="UVMap") if not me.uv_layers else me.uv_layers[0]
    for loop in list(me.uv_layers)[1:]:
        me.uv_layers.remove(loop)
    lay = me.uv_layers[0]
    roof = [m.name for m in me.materials].index("Roof") if "Roof" in [m.name for m in me.materials] else -1
    for p in me.polygons:
        n = p.normal
        for li in p.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            if p.material_index == roof and abs(n.z) > 0.3:
                math.hypot(n.x, n.y) or 1e-6
                uv = (v.x, v.y / max(0.3, abs(n.z)))
            elif abs(n.x) >= abs(n.y) and abs(n.x) >= abs(n.z):
                uv = (v.y, v.z)
            elif abs(n.y) >= abs(n.z):
                uv = (v.x, v.z)
            else:
                uv = (v.x, v.y)
            lay.data[li].uv = uv


def export(name, origin=(0, 0, 0)):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = o.data.name = name
    uv_metres(o)
    bpy.context.scene.cursor.location = origin
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o.location = (0, 0, 0)
    for p in o.data.polygons:
        p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(35))
    parts.clear()
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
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
    print(f"HOME {name}: {sum(len(p.vertices) - 2 for p in o.data.polygons)} tris, slots {[m.name for m in o.data.materials]}")


HW, HD, V, F, C = 4.4, 3.4, 5.4, 0.45, 3.35  # half width, half depth, front of the veranda, floor, ceiling
PX, PY = 1.0, -0.6  # partitions: bedroom to the right of PX, kitchen behind PY
DOOR = (-2.2, -1.2)
# ================================================================ plinth, floors, steps
box(-HW - 0.12, HW + 0.12, -HD - 0.12, V + 0.05, -1.2, F - 0.03, "Laterite", 0.02)
box(-HW - 0.05, HW + 0.05, -HD - 0.05, V, F - 0.03, F, "Floor")
for d, h in ((0.9, 0.15), (0.6, 0.30), (0.3, 0.44)):
    box(DOOR[0] - 0.4, DOOR[1] + 0.4, V, V + d, -0.6, h, "Floor", 0.015)
# ================================================================ walls: bright outside with a dark band at the foot, pale inside
W1, W2 = (-3.75, -2.55, 1.25, 2.45), (2.1, 3.3, 1.25, 2.45)
wall("x", HD, -HW, HW, F, C, [W1, (DOOR[0], DOOR[1], F, F + 2.1), W2], "Paint", "Inside")
wall("x", -HD, -HW, HW, F, C, [], "Inside", "Paint")
wall("y", HW, -HD, HD, F, C, [(0.8, 2.0, 1.25, 2.45)], "Paint", "Inside")
wall("y", -HW, -HD, HD, F, C, [(0.8, 2.0, 1.25, 2.45), (-2.6, -1.6, 1.45, 2.35)], "Inside", "Paint")
wall("y", PX, -HD, HD, F, C, [(0.2, 1.1, F, F + 2.05)], "Inside", "Inside", 0.12)
wall("x", PY, -HW, HW, F, C, [(-0.4, 0.5, F, F + 2.05)], "Inside", "Inside", 0.12)
for x in (-1, 1):
    box(*sorted((x * HW, x * (HW + 0.09))), -HD, HD, F, F + 0.55, "Band")
box(-HW, DOOR[0] - 0.09, HD, HD + 0.09, F, F + 0.55, "Band")
box(DOOR[1] + 0.09, HW, HD, HD + 0.09, F, F + 0.55, "Band")
box(-HW, HW, -HD - 0.09, -HD, F, F + 0.55, "Band")
window("x", HD, (W1[0] + W1[1]) / 2, 1.25, 2.45, 1.2, 1)
window("x", HD, (W2[0] + W2[1]) / 2, 1.25, 2.45, 1.2, 1)
window("y", HW, 1.4, 1.25, 2.45, 1.2, 1)
window("y", -HW, 1.4, 1.25, 2.45, 1.2, -1)
window("y", -HW, -2.1, 1.45, 2.35, 1.0, -1)
for x in (DOOR[0] - 0.08, DOOR[1]):
    box(x, x + 0.08, HD - 0.10, HD + 0.12, F, F + 2.18, "Wood", 0.006)
box(DOOR[0] - 0.08, DOOR[1] + 0.08, HD - 0.10, HD + 0.12, F + 2.1, F + 2.18, "Wood", 0.006)
box(-HW + 0.07, HW - 0.07, -HD + 0.07, HD - 0.07, C - 0.04, C, "White")  # ceiling
# ================================================================ roof: clay tiles, ridge along x, carried down over the veranda
P = math.tan(math.radians(27))
RIDGE = C + (HD + 0.6) * P
EX = HW + 0.55
EY = HD + 0.65
FE = V + 0.55


def zr(y):
    return RIDGE - abs(y) * P


quad([(EX, 0, RIDGE), (-EX, 0, RIDGE), (-EX, EY, zr(EY)), (EX, EY, zr(EY))][::-1], "Roof", 0.06)
quad([(-EX, 0, RIDGE), (EX, 0, RIDGE), (EX, -EY, zr(EY)), (-EX, -EY, zr(EY))][::-1], "Roof", 0.06)
VZ0, VZ1 = zr(EY) - 0.16, zr(EY) - 0.16 - (FE - HD) * math.tan(math.radians(13))
quad([(EX, HD, VZ0), (-EX, HD, VZ0), (-EX, FE, VZ1), (EX, FE, VZ1)][::-1], "Roof", 0.05)
cyl(0.09, 2 * EX, 0, 0, RIDGE + 0.05, "Roof", rot=(0, PI / 2, 0), verts=12)
for s in (-1, 1):
    quad(
        [(s * HW, -HD, C), (s * HW, HD, C), (s * HW, 0, RIDGE - 0.12)]
        if s > 0
        else [(s * HW, HD, C), (s * HW, -HD, C), (s * HW, 0, RIDGE - 0.12)],
        "Paint",
        0.05,
    )
    for side in (-1, 1):
        o = box(s * EX - 0.02, s * EX + 0.02, 0, EY / math.cos(math.radians(27)), -0.10, 0.08, "Wood")
        o.location = (s * EX, side * EY / 2, (RIDGE + zr(EY)) / 2)
        o.rotation_euler = (-side * math.radians(27), 0, 0)
box(-EX, EX, FE - 0.03, FE + 0.01, VZ1 - 0.06, VZ1 + 0.10, "Wood")
box(-EX, EX, -EY - 0.01, -EY + 0.03, zr(EY) - 0.05, zr(EY) + 0.10, "Wood")
for i in range(9):
    x = -HW + i * HW / 4
    o = box(x - 0.03, x + 0.03, 0, (FE - HD) / math.cos(math.radians(13)), -0.09, 0.0, "Wood")
    o.location = (x, (HD + FE) / 2, (VZ0 + VZ1) / 2 - 0.05)
    o.rotation_euler = (-math.radians(13), 0, 0)
# ================================================================ veranda: pillars, half wall to sit on, a lamp
TOP = VZ0 - (V - 0.23 - HD) * math.tan(math.radians(13)) - 0.14
for x in (-HW + 0.14, DOOR[0] - 0.5, DOOR[1] + 0.5, 1.9, HW - 0.14):
    box(x - 0.13, x + 0.13, V - 0.36, V - 0.10, F, F + 0.62, "Band", 0.012)
    cyl(0.10, TOP - 0.2 - F - 0.6, x, V - 0.23, (TOP - 0.2 + F + 0.6) / 2, "White", verts=18)
    box(x - 0.14, x + 0.14, V - 0.37, V - 0.09, TOP - 0.28, TOP - 0.18, "White", 0.012)
box(-HW, HW, V - 0.33, V - 0.13, TOP - 0.18, TOP, "Paint")
for a, b in ((-HW + 0.27, DOOR[0] - 0.63), (DOOR[1] + 0.63, 1.77), (2.03, HW - 0.27)):
    box(a, b, V - 0.33, V - 0.13, F, F + 0.42, "Paint")
    box(a, b, V - 0.38, V - 0.08, F + 0.42, F + 0.47, "Floor", 0.01)
for s in (-1, 1):
    box(*sorted((s * HW, s * (HW - 0.2))), HD, V - 0.36, F, F + 0.42, "Paint")
    box(*sorted((s * (HW + 0.03), s * (HW - 0.25))), HD, V - 0.36, F + 0.42, F + 0.47, "Floor", 0.01)
cyl(0.05, 0.10, -1.7, 4.4, VZ0 - 0.30, "White")
cyl(0.016, 0.2, -1.7, 4.4, VZ0 - 0.18, "Dark")
# ================================================================ yard: laterite wall with a gateway, water tank on its stand, washing line
Y, G0, G1 = 12.2, 0.7, 5.1
for a, b in ((-8.0, G0), (G1, 8.0)):
    box(a, b, Y - 0.11, Y + 0.11, -1.4, 0.95, "Laterite")
    box(a, b, Y - 0.15, Y + 0.15, 0.95, 1.02, "Concrete", 0.01)
for x in (G0, G1):
    box(x - 0.18, x + 0.18, Y - 0.18, Y + 0.18, -1.4, 1.45, "Paint", 0.01)
    box(x - 0.23, x + 0.23, Y - 0.23, Y + 0.23, 1.45, 1.53, "Band", 0.01)
    cyl(0.10, 0.02, x, Y, 1.54, "White")
for s in (-1, 1):
    box(*sorted((s * 8.0, s * 7.78)), -4.5, Y, -1.4, 0.85, "Laterite")
for dx in (-0.6, 0.6):
    for dy in (-0.6, 0.6):
        box(-6.3 + dx - 0.05, -6.3 + dx + 0.05, -1.5 + dy - 0.05, -1.5 + dy + 0.05, -1.0, 2.6, "Iron")
box(-7.05, -5.55, -2.25, -0.75, 2.6, 2.68, "Concrete")
cyl(0.55, 1.0, -6.3, -1.5, 3.18, "Dark", verts=28, bev=0.05)
cyl(0.52, 0.16, -6.3, -1.5, 3.76, "Dark", verts=28, r2=0.24)
cyl(0.2, 0.06, -6.3, -1.5, 3.86, "Dark")
for x in (5.4, 7.4):
    cyl(0.03, 2.9, x, 1.0, 0.65, "Iron", verts=10)
cyl(0.004, 2.0, 6.4, 1.0, 1.95, "White", rot=(0, PI / 2, 0), verts=6)
box(5.7, 6.35, 0.99, 1.01, 1.05, 1.96, "Cloth")
box(6.5, 7.15, 0.99, 1.01, 0.75, 1.96, "White")
export("SM_Building_Home_A")


# ================================================================ furniture
def chair(x, y, a, z=F, mat="Plastic"):
    made = len(parts)
    box(-0.23, 0.23, -0.22, 0.22, 0.40, 0.43, mat, 0.012)
    box(-0.22, 0.22, -0.25, -0.22, 0.43, 0.84, mat, 0.012, rot=(0.16, 0, 0))
    for s in (-1, 1):
        box(s * 0.25 - 0.025, s * 0.25 + 0.025, -0.22, 0.20, 0.62, 0.645, mat, 0.01)
        [box(s * 0.22 - 0.02, s * 0.22 + 0.02, yy - 0.02, yy + 0.02, 0.0, 0.62 if yy > 0 else 0.45, mat, 0.006) for yy in (-0.19, 0.18)]
    from mathutils import Matrix

    turn = Matrix.Translation((x, y, z)) @ Matrix.Rotation(a, 4, "Z")
    for o in parts[made:]:
        bpy.context.view_layer.update()
        o.matrix_world = turn @ o.matrix_world


chair(-3.7, 2.6, -PI / 2 - 0.4)
chair(-3.75, 1.5, -PI / 2)
chair(0.2, 4.2, PI + 0.3)
chair(3.2, 4.3, PI - 0.25)
# living room: television on its stand, low table, pictures, clock, calendar, tube light, fan
box(-0.1, 0.78, 1.6, 2.9, F, F + 0.5, "Wood", 0.01)
box(0.42, 0.47, 1.75, 2.75, F + 0.60, F + 1.18, "Dark", 0.01)
box(0.412, 0.42, 1.78, 2.72, F + 0.63, F + 1.15, "Screen")
box(0.38, 0.52, 2.1, 2.4, F + 0.5, F + 0.6, "Dark", 0.006)
box(-2.9, -2.1, 0.9, 1.6, F + 0.38, F + 0.42, "Wood", 0.01)
[box(x - 0.025, x + 0.025, y - 0.025, y + 0.025, F, F + 0.38, "Wood") for x in (-2.84, -2.16) for y in (0.96, 1.54)]
cyl(0.04, 0.09, -2.4, 1.3, F + 0.465, "Steel")
box(-2.8, -2.55, 1.05, 1.4, F + 0.42, F + 0.435, "White")
box(-2.75, -2.25, PY + 0.06, PY + 0.09, F + 1.45, F + 1.95, "Brass", 0.006)
box(-2.70, -2.30, PY + 0.09, PY + 0.10, F + 1.50, F + 1.90, "Cloth")
box(-3.6, -3.3, PY + 0.06, PY + 0.07, F + 1.2, F + 1.75, "White")
box(-3.58, -3.32, PY + 0.07, PY + 0.075, F + 1.45, F + 1.73, "Green")
cyl(0.15, 0.03, -1.4, PY + 0.08, F + 1.95, "White", rot=(PI / 2, 0, 0), verts=28)
cyl(0.165, 0.02, -1.4, PY + 0.07, F + 1.95, "Dark", rot=(PI / 2, 0, 0), verts=28)
box(-1.405, -1.395, PY + 0.096, PY + 0.10, F + 1.95, F + 2.05, "Dark")
box(-1.40, -1.33, PY + 0.096, PY + 0.10, F + 1.945, F + 1.955, "Dark")


def fan(x, y):
    cyl(0.012, 0.3, x, y, C - 0.19, "White", verts=8)
    cyl(0.10, 0.09, x, y, C - 0.36, "White", bev=0.015)
    for i in range(3):
        a = i * 2 * PI / 3 + 0.4
        box(
            x + math.cos(a) * 0.36 - 0.27,
            x + math.cos(a) * 0.36 + 0.27,
            y + math.sin(a) * 0.36 - 0.06,
            y + math.sin(a) * 0.36 + 0.06,
            C - 0.372,
            C - 0.362,
            "White",
            0,
            rot=(0, 0, a),
        )


fan(-1.7, 1.5)
fan(2.7, 1.4)
box(-4.32, -4.28, -0.1, 1.1 - 0.4, 2.62, 2.66, "White")
# bedroom: cot with mattress and sheet, steel cupboard, bag and shirt on the wall
box(2.55, 4.15, 1.2, 3.25, F + 0.28, F + 0.36, "Wood", 0.01)
box(2.60, 4.10, 1.25, 3.2, F + 0.36, F + 0.50, "Sheet", 0.03)
box(2.75, 3.30, 2.78, 3.12, F + 0.50, F + 0.60, "Pillow", 0.04)
box(3.42, 3.97, 2.78, 3.12, F + 0.50, F + 0.60, "Pillow", 0.04)
box(2.52, 4.18, 3.22, 3.28, F, F + 0.95, "Wood", 0.012)
box(2.52, 4.18, 1.15, 1.2, F, F + 0.60, "Wood", 0.012)
box(1.9, 2.8, PY + 0.08, PY + 0.55, F, F + 1.95, "Green", 0.012)
box(2.345, 2.355, PY + 0.55, PY + 0.555, F + 0.06, F + 1.9, "Dark")
cyl(0.02, 0.06, 2.42, PY + 0.57, F + 1.05, "Steel", rot=(PI / 2, 0, 0))
box(3.2, 3.62, PY + 0.07, PY + 0.10, F + 1.05, F + 1.65, "Cloth", 0.01)
box(3.1, 3.9, PY + 0.06, PY + 0.085, F + 1.66, F + 1.72, "Wood")
# kitchen: slab, stove, vessels, shelf
box(-4.25, -0.9, -3.3, -2.75, F, F + 0.78, "Concrete")
box(-4.28, -0.85, -3.32, -2.70, F + 0.78, F + 0.82, "Dark", 0.006)
box(-2.9, -2.25, -3.2, -2.85, F + 0.82, F + 0.90, "Steel", 0.01)
for x in (-2.75, -2.4):
    cyl(0.06, 0.03, x, -3.02, F + 0.915, "Dark")
cyl(0.13, 0.16, -2.75, -3.02, F + 1.01, "Steel", verts=24, bev=0.01)
cyl(0.15, 0.20, -3.6, -3.0, F + 0.92, "Steel", verts=24, bev=0.01)
cyl(0.10, 0.22, -1.5, -3.0, F + 0.93, "Brass", verts=24, bev=0.02)
cyl(0.18, 0.52, -0.3, -3.0, F + 0.26, "Band", verts=24, bev=0.03)
box(-3.8, -1.2, -3.3, -3.08, F + 1.55, F + 1.58, "Wood")
[cyl(0.05, 0.13, -3.6 + i * 0.27, -3.19, F + 1.645, ("Steel", "White", "Brass")[i % 3], verts=16) for i in range(9)]
# at the door: slippers left outside, as everybody does
for x in (-0.95, -0.82):
    box(x - 0.045, x + 0.045, 3.75, 4.0, F, F + 0.018, "Dark", 0.006)
    box(x - 0.04, x + 0.04, 3.86, 3.88, F + 0.018, F + 0.05, "Sheet", 0.004)
export("SM_Building_Home_A_Furniture")

# ================================================================ door: planks and rails, hinge on its left edge
box(DOOR[0] + 0.005, DOOR[1] - 0.005, HD - 0.03, HD + 0.01, F + 0.01, F + 2.09, "Wood", 0.004)
for z in (0.12, 0.98, 1.84):
    box(DOOR[0] + 0.07, DOOR[1] - 0.07, HD + 0.01, HD + 0.028, F + z, F + z + 0.12, "Wood", 0.004)
for x in (DOOR[0] + 0.03, DOOR[0] + 0.48, DOOR[1] - 0.12):
    box(x, x + 0.09, HD + 0.01, HD + 0.028, F + 0.05, F + 2.05, "Wood", 0.004)
box(DOOR[1] - 0.09, DOOR[1] - 0.06, HD - 0.07, HD + 0.06, F + 0.98, F + 1.12, "Brass", 0.006)
export("SM_Building_Home_A_Door", origin=(DOOR[0], HD, F))
