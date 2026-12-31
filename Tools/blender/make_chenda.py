"""The drum of Kerala's festivals (chenda), its stick (kol) and a cymbal (ilathalam).

Run:  blender -b -P Tools/blender/make_chenda.py -- <output folder>      writes SM_Prop_Chenda.fbx, SM_Prop_Chenda_Stick.fbx,
SM_Prop_Ilathalam.fbx
The chenda stands upright round its own middle: 0.56 m tall, played on the upper hide. The stick runs up from the fist (origin) to its
slightly bent tip. The cymbal faces +X.
"""

import math
import sys

import bpy
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)


class Shape:
    def __init__(self):
        self.v, self.f, self.m = [], [], []

    def tube(self, points, radii, sides, mat, close=False, caps=False):
        base = len(self.v)
        n = len(points)
        for k, (p, r) in enumerate(zip(points, radii, strict=False)):
            nxt, prv = (points[(k + 1) % n], points[k - 1]) if close else (points[min(k + 1, n - 1)], points[max(k - 1, 0)])
            d = (nxt - prv).normalized()
            a = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))).normalized()
            b = d.cross(a)
            for i in range(sides):
                t = 2 * math.pi * i / sides
                self.v.append(p + a * math.cos(t) * r + b * math.sin(t) * r)
        for k in range(n if close else n - 1):
            q = (k + 1) % n
            for i in range(sides):
                j = (i + 1) % sides
                self.f.append((base + k * sides + i, base + k * sides + j, base + q * sides + j, base + q * sides + i))
                self.m.append(mat)
        if caps:
            self.f += [tuple(base + i for i in range(sides)), tuple(base + (n - 1) * sides + i for i in range(sides))]
            self.m += [mat, mat]

    def turned(self, profile, sides, mat):  # (radius, height) round the upright axis
        base = len(self.v)
        for r, z in profile:
            for i in range(sides):
                t = 2 * math.pi * i / sides
                self.v.append(Vector((r * math.cos(t), r * math.sin(t), z)))
        for k in range(len(profile) - 1):
            for i in range(sides):
                j = (i + 1) % sides
                self.f.append((base + k * sides + i, base + k * sides + j, base + (k + 1) * sides + j, base + (k + 1) * sides + i))
                self.m.append(mat)

    def out(self, name, mats, turn=None):
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(turn(p) if turn else p) for p in self.v], [], self.f)
        for n in mats:
            me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
        me.polygons.foreach_set("material_index", self.m)
        me.shade_smooth()
        o = bpy.data.objects.new(name, me)
        bpy.context.collection.objects.link(o)
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.uv.smart_project()
        bpy.ops.object.mode_set(mode="OBJECT")
        mod = o.modifiers.new("E", "EDGE_SPLIT")
        mod.split_angle = math.radians(40)
        bpy.ops.export_scene.fbx(
            filepath=f"{OUT}/{name}.fbx",
            use_selection=True,
            object_types={"MESH"},
            apply_scale_options="FBX_SCALE_UNITS",
            bake_space_transform=True,
            axis_forward="-Z",
            axis_up="Y",
            use_mesh_modifiers=True,
            add_leaf_bones=False,
        )
        print(name, len(me.vertices), "points,", len(me.polygons), "faces")


def colour(r, a, z):
    return Vector((r * math.cos(a), r * math.sin(a), z))


H, T = 0.28, 2 * math.pi
d = Shape()
d.turned([(0.112, -H + 0.01), (0.121, -0.12), (0.123, 0), (0.121, 0.12), (0.112, H - 0.01)], 40, 0)  # the hollow body of jack wood
for up in (1, -1):  # hide on a hoop of bamboo wider than the body
    d.turned(
        [
            (0.0005, up * H),
            (0.05, up * H),
            (0.10, up * (H + 0.001)),
            (0.138, up * H),
            (0.146, up * (H - 0.006)),
            (0.147, up * (H - 0.022)),
            (0.140, up * (H - 0.030)),
            (0.112, up * (H - 0.030)),
        ],
        40,
        1,
    )
    d.tube([colour(0.146, T * k / 40, up * (H - 0.019)) for k in range(40)], [0.0062] * 40, 6, 2, close=True)
N = 14
for k in range(N):  # the cords that keep it tuned, drawn together in pairs by a ring below the middle
    a, b, c = T * k / N, T * (k + 0.5) / N, T * (k + 1) / N
    d.tube([colour(0.149, a, H - 0.02), colour(0.131, a + (b - a) * 0.7, 0.02), colour(0.129, b, -0.07)], [0.0032] * 3, 5, 2)
    d.tube([colour(0.149, c, H - 0.02), colour(0.131, c + (b - c) * 0.7, 0.02), colour(0.129, b, -0.07)], [0.0032] * 3, 5, 2)
    d.tube([colour(0.129, b, -0.07), colour(0.149, b, -H + 0.02)], [0.0036] * 2, 5, 2)
    d.tube([colour(0.133, b, -0.055), colour(0.134, b, -0.085)], [0.0075] * 2, 6, 2, caps=True)
d.out("SM_Prop_Chenda", ("Wood", "Hide", "Cord"))
s = Shape()
s.tube(
    [Vector((0, z, y)) for y, z in ((-0.045, 0), (0, 0), (0.12, 0), (0.22, 0.002), (0.262, 0.008), (0.285, 0.018))],
    [0.0062, 0.0070, 0.0066, 0.0068, 0.0076, 0.0060],
    8,
    0,
    caps=True,
)
s.out("SM_Prop_Chenda_Stick", ("Stick",))
i = Shape()
i.turned(
    [
        (0.0005, 0.030),
        (0.016, 0.029),
        (0.028, 0.022),
        (0.036, 0.008),
        (0.045, 0.003),
        (0.080, 0),
        (0.092, 0.001),
        (0.092, -0.003),
        (0.080, -0.004),
        (0.045, -0.001),
        (0.034, 0.003),
        (0.025, 0.017),
        (0.0005, 0.025),
    ],
    32,
    0,
)
i.tube([Vector((0, 0, 0.028)), Vector((0, 0.004, 0.05)), Vector((0, 0, 0.075))], [0.004, 0.004, 0.010], 6, 1, caps=True)
i.out("SM_Prop_Ilathalam", ("Bronze", "Cord"), turn=lambda p: Vector((-p.z, p.y, p.x)))
