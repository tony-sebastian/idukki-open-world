"""Clumps of grass as meshes, SM_Grass_<name>.fbx, made of cards with the pictures of make_grass_sheet.py.

Run:  blender -b -P Tools/blender/make_grass.py -- <output folder>
Never a cross of two upright cards, which shows as one flat picture from the front and as a bare cross from above. Each clump has at least
four cards; they do not meet in the middle, differ in size
and in picture, and lean over so that there is grass to see from straight above; two stand nearly upright in the middle and fill it. Their
feet go a little into the ground and fade out in the picture. +Z up here, +Y up in Unity.
"""

import math
import random
import sys

import bpy
from mathutils import Matrix, Vector

OUT = sys.argv[sys.argv.index("--") + 1]
PICTURE = {n: (i % 4 / 4, i // 4 / 2) for i, n in enumerate(("short", "wiry", "carpet", "weeds", "guinea", "lemon", "seeding", "fern"))}
#        name: seed, cards, pictures, width and height of a card, how far off the middle, how far they lean (degrees)
CLUMPS = {
    "Meadow": (1, 7, ("carpet", "short", "short", "carpet", "wiry", "weeds", "short"), 1.05, 0.50, 0.24, (14, 44)),
    "Verge": (2, 6, ("wiry", "short", "seeding", "weeds", "wiry", "short"), 0.98, 0.64, 0.20, (12, 38)),
    "Guinea": (3, 6, ("guinea", "guinea", "lemon", "guinea", "short", "guinea"), 1.05, 1.15, 0.22, (10, 40)),
    "Fern": (4, 5, ("fern", "fern", "carpet", "fern", "weeds"), 0.95, 0.70, 0.16, (16, 48)),
}
bpy.ops.wm.read_factory_settings(use_empty=True)
for name, (seed, cards, pictures, wide, tall, apart, lean) in CLUMPS.items():
    r = random.Random(seed)
    v, f, uv, nr = [], [], [], []
    for k in range(cards):
        a = 1.3 * k if k < 2 else math.pi * 2 * (k - 2 + r.uniform(-0.25, 0.25)) / (cards - 2)
        s = r.uniform(0.72, 1.15)
        w, h = wide * s, tall * s * r.uniform(0.88, 1.1)
        out = Vector((math.cos(a), math.sin(a), 0))
        right = Matrix.Rotation(r.uniform(-0.5, 0.5), 3, "Z") @ Vector((-out.y, out.x, 0))
        inner = k < 2
        at = out * apart * (r.uniform(0.05, 0.2) if inner else r.uniform(0.35, 1.0))
        tilt = math.radians(r.uniform(3, 14) if inner else r.uniform(*lean))
        x0, y0 = PICTURE[pictures[k % len(pictures)]]
        mirror = r.random() < 0.5
        rows = [at + Vector((0, 0, -0.045 * tall / 0.4))]
        for part, t in ((0.5, tilt * 0.6), (0.5, tilt * 1.5)):
            rows.append(rows[-1] + (out * math.sin(t) + Vector((0, 0, math.cos(t)))) * h * part)  # bends over towards its tip
        i = len(v)
        up = [0, 0.5, 1]
        for p in rows:
            v += [p - right * w / 2, p + right * w / 2]
        for j in range(2):
            q = (i + j * 2, i + j * 2 + 1, i + j * 2 + 3, i + j * 2 + 2)
            f.append(q)
            e = 0.004
            u0, u1 = (x0 + 0.25 - e, x0 + e) if mirror else (x0 + e, x0 + 0.25 - e)
            uv += [
                (u0, y0 + e + up[j] * (0.5 - 2 * e)),
                (u1, y0 + e + up[j] * (0.5 - 2 * e)),
                (u1, y0 + e + up[j + 1] * (0.5 - 2 * e)),
                (u0, y0 + e + up[j + 1] * (0.5 - 2 * e)),
            ]
    me = bpy.data.meshes.new("SM_Grass_" + name)
    me.from_pydata([tuple(p) for p in v], [], f)
    me.uv_layers.new(name="UVMap").data.foreach_set("uv", [c for t in uv for c in t])
    [setattr(p, "use_smooth", True) for p in me.polygons]
    heart = Vector((0, 0, -tall * 1.2))
    me.normals_split_custom_set_from_vertices([tuple((p.co - heart).normalized()) for p in me.vertices])
    me.materials.append(bpy.data.materials.new("Grass") if "Grass" not in bpy.data.materials else bpy.data.materials["Grass"])
    o = bpy.data.objects.new(me.name, me)
    bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(
        filepath=f"{OUT}/{me.name}.fbx",
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="OFF",
        use_mesh_modifiers=False,
        add_leaf_bones=False,
    )
    print("CLUMP", name, len(f) * 2, "triangles")
