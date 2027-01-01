"""The lamps that hang in the shops: an old glass bulb, a CFL with its glass wound round, a tube light and a white LED bulb.

Run:  blender -b -P Tools/blender/make_shop_lamps.py -- <output folder>
Files: SM_Lamp_{Bulb,BulbShort,Spiral,Tube,Led}.fbx, with the materials Holder and Glow. The origin is where the light is.
The wire goes up from it to the ceiling, 95 cm higher (for the tube two short rods). Sizes are those of the real things:
a bulb 60 mm wide and 105 mm long, a CFL of 23 W 55 by 110 mm, a tube of four feet, 26 mm thick, on its batten.
"""

import math
import sys

import bpy
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1]
UP = 0.95  # metres from the light to the ceiling
HOLDER, GLOW = 0, 1


class Shape:
    def __init__(self):
        self.v, self.f, self.m = [], [], []

    def tube(self, points, radii, sides, mat):
        """A hose along points, closed where its radius is nothing."""
        base, across = len(self.v), None
        for k, (p, r) in enumerate(zip(points, radii, strict=True)):
            d = (points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]).normalized()
            if across is None:
                across = d.cross(Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))).normalized()
            across = (across - d * across.dot(d)).normalized()  # carried along, so that the hose does not twist
            other = d.cross(across)
            for s in range(sides):
                t = 2 * math.pi * s / sides
                self.v.append(p + across * math.cos(t) * r + other * math.sin(t) * r)
        for k in range(len(points) - 1):
            for s in range(sides):
                n = (s + 1) % sides
                self.f.append((base + k * sides + s, base + k * sides + n, base + (k + 1) * sides + n, base + (k + 1) * sides + s))
                self.m.append(mat)

    def turned(self, outline, sides, mat):
        """Turned on a lathe round the upright: (radius, height) from the top down."""
        self.tube([Vector((0, 0, z)) for _, z in outline], [max(r, 1e-4) for r, _ in outline], sides, mat)

    def box(self, middle, size, mat):
        b = len(self.v)
        for x in (-0.5, 0.5):
            for y in (-0.5, 0.5):
                for z in (-0.5, 0.5):
                    self.v.append(Vector(middle) + Vector((x * size[0], y * size[1], z * size[2])))
        for face in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            self.f.append(tuple(b + i for i in face))
            self.m.append(mat)

    def hangs(self, top, up=UP):
        """The wire from the ceiling, the rose it comes out of, and the black holder whose lower edge is at top."""
        self.tube([Vector((0, 0, up)), Vector((0.004, 0, up * 0.6)), Vector((0, 0, top + 0.05))], [0.0028] * 3, 6, HOLDER)
        self.turned([(0, up), (0.036, up), (0.036, up - 0.012), (0.012, up - 0.024), (0, up - 0.024)], 16, HOLDER)
        self.turned([(0.006, top + 0.055), (0.013, top + 0.048), (0.017, top + 0.030), (0.0185, top), (0.0140, top - 0.001)], 16, HOLDER)

    def save(self, name):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(p) for p in self.v], [], self.f)
        for n in ("Holder", "Glow"):
            me.materials.append(bpy.data.materials.new(n))
        me.polygons.foreach_set("material_index", self.m)
        me.uv_layers.new(name="UVMap")
        me.shade_smooth()
        o = bpy.data.objects.new(name, me)
        bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
        bpy.ops.export_scene.fbx(
            filepath=f"{OUT}/{name}.fbx",
            use_selection=True,
            object_types={"MESH"},
            apply_scale_options="FBX_SCALE_UNITS",
            mesh_smooth_type="FACE",
            use_mesh_modifiers=True,
            bake_anim=False,
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=True,
        )
        print("LAMP", name, sum(len(p.vertices) - 2 for p in me.polygons), "triangles", flush=True)


def old_bulb(name="SM_Lamp_Bulb", up=UP):
    s = Shape()
    s.hangs(0.062, up)
    s.turned([(0.0130, 0.062), (0.0130, 0.046)], 16, HOLDER)  # its brass cap
    neck = [(0.0135, 0.046), (0.0150, 0.036), (0.0195, 0.024)]
    ball = [(0.030 * math.cos(a), -0.012 + 0.030 * math.sin(a)) for a in (math.radians(d) for d in range(40, -91, -13))]
    s.turned([*neck, *ball, (0, -0.042)], 20, GLOW)
    s.save(name)


def spiral():
    s = Shape()
    s.hangs(0.095)
    s.turned(
        [(0.013, 0.095), (0.013, 0.080), (0.022, 0.074), (0.026, 0.060), (0.026, 0.040), (0, 0.039)], 18, HOLDER
    )  # the white foot holds its choke
    turns, steps = 3.5, 60
    for side in (0, math.pi):  # two arms of glass go down side by side and meet at the foot
        path = []
        for i in range(steps + 1):
            t = i / steps
            a = side + 2 * math.pi * turns * 0.5 * t * 2
            r = 0.0205 * min(1.0, 0.35 + t * 8) * (1 - 0.62 * max(0.0, t - 0.9) * 10)
            path.append(Vector((r * math.cos(a), r * math.sin(a), 0.040 - 0.072 * t)))
        s.tube(path, [0.0052] * (steps + 1), 6, GLOW)
    s.save("SM_Lamp_Spiral")


def tube_light():
    s = Shape()
    for x in (-0.42, 0.42):
        s.tube([Vector((x, 0, UP)), Vector((x, 0, 0.05))], [0.004] * 2, 6, HOLDER)
    s.box((0, 0, 0.040), (1.22, 0.042, 0.032), HOLDER)
    for x in (-0.604, 0.604):
        s.box((x, 0, 0.012), (0.012, 0.030, 0.048), HOLDER)
    s.tube([Vector((x, 0, 0)) for x in (-0.598, -0.597, 0.597, 0.598)], [1e-4, 0.013, 0.013, 1e-4], 12, GLOW)
    s.save("SM_Lamp_Tube")


def led():
    s = Shape()
    s.hangs(0.070)
    s.turned([(0.013, 0.070), (0.013, 0.054), (0.017, 0.050), (0.029, 0.012), (0.030, 0.002)], 20, HOLDER)  # the white cone that cools it
    s.turned(
        [(0.030, 0.002), *((0.030 * math.cos(a), -0.026 * math.sin(a)) for a in (math.radians(d) for d in range(12, 91, 13))), (0, -0.026)],
        20,
        GLOW,
    )
    s.save("SM_Lamp_Led")


for make in (old_bulb, spiral, tube_light, led):
    make()
old_bulb("SM_Lamp_BulbShort", 0.24)  # for the low roof of the petty shop
