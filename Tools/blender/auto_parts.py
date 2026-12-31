"""How the auto is put together: boxes, tubes and skins of one paint each, baked and joined to one part."""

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
