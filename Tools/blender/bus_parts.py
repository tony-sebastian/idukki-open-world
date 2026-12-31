"""How the bus is put together: its measures, and boxes, tubes and sheets joined to one part."""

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


# ---- the face: a slightly bowed front with a split windscreen, a visor board, a grille, round lamps in square bezels, a steel bumper
def bow(x, z):
    return NOSE - 0.10 * (abs(x) / W) ** 2.4 - max(0, z - 1.55) * 0.075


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
