"""The long broom of the hills (eerkil chool): a bamboo stick with a bundle of coconut-leaf ribs bound to its end.

Run:  blender -b -P Tools/blender/make_broom.py -- <output folder>      writes SM_Prop_Broom.fbx, with the materials Stick, Ribs, Binding
In the game the stick hangs from the lower hand along -Y: the hand is at the origin, the tips of the ribs are 0.82 m below it (World:
People/Broom).
"""

import math
import random
import sys

import bpy
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
R = random.Random(4)
v, f, m = [], [], []


def tube(points, radii, sides, mat):
    base = len(v)
    for k, (p, r) in enumerate(zip(points, radii, strict=False)):
        d = (points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]).normalized()
        a = d.cross(Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))).normalized()
        b = d.cross(a)
        for s in range(sides):
            t = 2 * math.pi * s / sides
            v.append(p + a * math.cos(t) * r + b * math.sin(t) * r)
    for k in range(len(points) - 1):
        for s in range(sides):
            f.append(
                (
                    base + k * sides + s,
                    base + k * sides + (s + 1) % sides,
                    base + (k + 1) * sides + (s + 1) % sides,
                    base + (k + 1) * sides + s,
                )
            )
            m.append(mat)


def height_at(z, x=0.0, y=0.0):
    return Vector((x, y, z))


tube(
    [height_at(0.55), height_at(0.30, 0.003), height_at(0), height_at(-0.25, -0.003), height_at(-0.42)],
    [0.012, 0.0135, 0.0125, 0.0135, 0.013],
    9,
    0,
)
for z in (0.36, 0.08, -0.18):
    tube([height_at(z + 0.008), height_at(z), height_at(z - 0.008)], [0.0135, 0.0155, 0.0135], 9, 0)  # the joints of the bamboo
for _i in range(150):  # ribs: they leave the binding close together and spread, more to the sides than to front and back
    a = R.uniform(0, 2 * math.pi)
    q = math.sqrt(R.random())
    x0, y0 = 0.020 * q * math.cos(a), 0.020 * q * math.sin(a)
    length = R.uniform(0.36, 0.43)
    x1, y1 = x0 * 5.2 + R.uniform(-0.012, 0.012), y0 * 2.2 + R.uniform(-0.010, 0.010)
    bend = R.uniform(0.0, 0.025)
    tube(
        [
            height_at(-0.36, x0, y0),
            height_at(-0.36 - length * 0.5, (x0 + x1) * 0.42, (y0 + y1) * 0.42),
            height_at(-0.39 - length, x1 + bend, y1),
        ],
        [0.0016, 0.0013, 0.0005],
        3,
        1,
    )
for k in range(7):
    z = -0.365 - k * 0.011
    tube([height_at(z + 0.0055), height_at(z), height_at(z - 0.0055)], [0.021, 0.0245, 0.021], 12, 2)
me = bpy.data.meshes.new("SM_Prop_Broom")
me.from_pydata([tuple(p) for p in v], [], f)
for n in ("Stick", "Ribs", "Binding"):
    me.materials.append(bpy.data.materials.new(n))
me.polygons.foreach_set("material_index", m)
me.shade_smooth()
o = bpy.data.objects.new("SM_Prop_Broom", me)
bpy.context.collection.objects.link(o)
bpy.context.view_layer.objects.active = o
o.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project()
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.export_scene.fbx(
    filepath=OUT + "/SM_Prop_Broom.fbx",
    use_selection=True,
    object_types={"MESH"},
    apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True,
    axis_forward="-Z",
    axis_up="Y",
    mesh_smooth_type="FACE",
    add_leaf_bones=False,
    bake_anim=False,
)
print("BROOM", len(me.vertices), "points,", len(me.polygons), "faces")
