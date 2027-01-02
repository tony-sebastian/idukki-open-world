"""Generate game-ready vegetation meshes (two detail levels each) and export them as FBX.

Run:  blender -b -P Tools/blender/make_trees.py -- <output folder> <leaves.json of make_leaf_sheet.py>
How games do it, and so do we: a real trunk and branches, and on them a limited number of cards, each with the picture of a whole spray or
frond, slightly bent. The normals of the cards are
those of a round crown, not of the flat cards, so that the crown takes the light as one soft volume. All trees use the one sheet
T_Leaves_Idukki. Farther off the importer (VegetationFactory)
replaces the tree by pictures of it from the side and from above.
Two material slots: 0 = Bark, 1 = Leaves. Units are metres, +Z up in Blender; the FBX is exported so Unity sees +Y up with scale 1.
"""

import math
import os
import random
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from cardamom import clump
from garden_plants import banana, bougainvillea, bush, croton, tea
from pepper import CLOSE, FAR, NEAR, vine
from tree_parts import OUT, Builder, at, column, cone, dome, egg, flat_, lump, ribbon, spray


def limb(m, j, rnd, el, pts, segs, top, low, size, tall, R, shape, near, r0, B, sides, count, droop, field, heart, squash, fork, big, up):
    t = (j + 0.5) / m
    az = j * 2.399963 + rnd.uniform(-0.35, 0.35)
    e = math.radians(el[0] + (el[1] - el[0]) * t + rnd.uniform(-9, 9))
    start = at(pts, segs, top, low + tall * t * 0.86 - size * 0.2 * (1 - t))
    B.part(2 + j, start)
    L = max(size * 0.5, R * shape(t) * rnd.uniform(0.85, 1.12) / (0.30 + 0.70 * math.cos(e)) - size * 0.40)
    d1 = Vector((math.cos(az) * math.cos(e), math.sin(az) * math.cos(e), math.sin(e)))
    line = [start]
    n1 = 4 if near else 2
    for _ in range(n1):
        d1 = (d1 + Vector((rnd.uniform(-0.14, 0.14), rnd.uniform(-0.14, 0.14), 0.07 if el[0] > 0 else -0.04))).normalized()
        line.append(line[-1] + d1 * L / n1)
    rb = r0 * (0.46 - 0.26 * t)
    B.tube(line, [max(0.012, rb * (1 - 0.82 * i / n1)) for i in range(n1 + 1)], sides[1])
    for c in range(count):
        u = 1.0 if c == 0 else rnd.uniform(0.38, 1.0)
        k = min(n1 - 1, int(u * n1))
        p = line[k].lerp(line[k + 1], u * n1 - k)
        side = Vector((-math.sin(az), math.cos(az), 0)) * rnd.choice((1, -1))
        dd = (
            d1 * (1.0 if c == 0 else rnd.uniform(0.2, 0.8))
            + side * (0 if c == 0 else rnd.uniform(0.4, 1.1))
            + Vector((0, 0, rnd.uniform(-0.1, up * 2)))
        ).normalized()
        q = p
        if near and c and c <= fork:
            q = p + dd * size * 0.45
            B.tube([p, q], [max(0.010, rb * 0.34), 0.008], 3)
        spray(B, R, droop, field, heart, near, rnd, squash, q, dd, size * big * rnd.uniform(0.85, 1.2))


def between(values, t):
    """A value from a row of them, t of the way along it."""
    along = max(0.0, min(0.999, t)) * (len(values) - 1)
    k = int(along)
    return values[k] + (values[k + 1] - values[k]) * (along - k)


def climb(B, seed, lod, tall, pts, thick, top):
    """A pepper vine up so many metres of a trunk, whatever trunk it is."""
    shape = CLOSE if lod == CLOSE else NEAR if lod == 0 else FAR
    segs = len(pts) - 1
    vine(B, random.Random(seed), tall, lambda h: at(pts, segs, top, h), lambda h: between(thick, (h + 0.5) / (top + 0.5)), shape)


def fruits(B, rnd, count, height, r0, pts, segs, top):
    """Fruit that hangs on the trunk itself."""
    for _ in range(count):
        h0 = rnd.uniform(1.2, height * 0.42)
        a = rnd.uniform(0, 6.3)
        lump(
            B,
            at(pts, segs, top, h0) + Vector((math.cos(a), math.sin(a), 0)) * (r0 * 0.86 + 0.05),
            rnd.uniform(0.11, 0.16),
            rnd.uniform(0.30, 0.45),
        )


def tree(
    seed, lod, field, height, reach, clear, shape, limbs, el, sprays, size, r0, droop=0.25, pepper=0.0, fruit=0, crook=0.05, up=0.35, fork=2
):
    """clear: how much of the height is bare trunk. shape(t): how far the crown reaches at t of its own height. el: how steeply the limbs
    rise, at the foot of the crown and at its top. sprays: cards on a limb. pepper: how many metres a pepper vine climbs it, for any tree.
    lod: 0, 1, or CLOSE, which is 0 with every leaf of the vine by itself."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod != 1
    sides = (9, 5) if near else (5, 3)
    segs = 9 if near else 4
    pts, d = [Vector((0, 0, -0.5))], Vector((0, 0, 1))
    R = height * reach
    top = height - size * 0.45
    for _ in range(segs):
        d = (d + Vector((rnd.uniform(-crook, crook), rnd.uniform(-crook, crook), 0.10))).normalized()
        pts.append(pts[-1] + d * (top + 0.5) / segs)

    B.part(1)
    thick = [r0 * (1.45 if i == 0 else 1.06 if i == 1 else 1 - 0.80 * i / segs) for i in range(segs + 1)]
    B.tube(pts, thick, sides[0], vtile=1.6)
    low, tall = height * clear, height * (1 - clear)
    heart = Vector((pts[-1].x * 0.6, pts[-1].y * 0.6, low + tall * 0.42))
    squash = max(0.45, min(2.2, tall * 0.5 / R))

    m = limbs if near else max(5, limbs * 5 // 9)
    count = sprays if near else max(2, round(sprays * 0.5))
    big = 1.0 if near else 1.5
    for j in range(m):
        limb(
            m, j, rnd, el, pts, segs, top, low, size, tall, R, shape, near, r0, B, sides, count, droop, field, heart, squash, fork, big, up
        )
    for c in range(6 if near else 3):
        a = c * 2.4 + seed
        B.part(100 + c, pts[-1])
        spray(
            B,
            R,
            droop,
            field,
            heart,
            near,
            rnd,
            squash,
            pts[-1] - Vector((0, 0, size * 0.1)),
            Vector((math.cos(a) * 0.8, math.sin(a) * 0.8, 1.0 if c % 2 else 0.5)).normalized(),
            size * big * rnd.uniform(0.85, 1.1),
        )
    B.part(1)
    if pepper:
        climb(B, seed, lod, pepper, pts, thick, top)
    if near and fruit:
        fruits(B, rnd, fruit, height, r0, pts, segs, top)
    return B


def palm(seed, lod, field, height, r0, fronds, length, width, lean, el=(78, -28), arch=70, along=0.0, shaft=False, nuts=0, pepper=0.0):
    """A bare trunk and a head of fronds, each frond one long bent picture. along: over how much of the trunk they are spread (fishtail).
    pepper: how many metres a pepper vine climbs it. lod: as in tree()."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod != 1
    segs = 9 if near else 4
    sides = 8 if near else 5
    tilt = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0)).normalized() * lean
    pts = [Vector((0, 0, -0.4))]
    for i in range(segs):
        t = (i + 1) / segs
        pts.append(Vector((tilt.x * height * t * t, tilt.y * height * t * t, -0.4 + (height + 0.4) * t)))
    B.part(1)
    thick = [r0 * (1.5 if i == 0 else 1.0 - 0.28 * i / segs) for i in range(segs + 1)]
    B.tube(pts, thick, sides, vtile=1.2)
    if pepper:
        climb(B, seed, lod, pepper, pts, thick, height)
    top = pts[-1]
    if shaft:
        B.tube([top - Vector((0, 0, 0.1)), top + Vector((0, 0, 0.5)), top + Vector((0, 0, 1.0))], [r0 * 1.0, r0 * 1.15, r0 * 0.5], sides)
        top = top + Vector((0, 0, 0.85))
    n = fronds if near else max(6, fronds * 5 // 8)
    fs = 6 if near else 3
    for j in range(n):
        t = j / (n - 1)
        az = j * 2.399963 + rnd.uniform(-0.15, 0.15)
        out = Vector((math.cos(az), math.sin(az), 0))
        e0 = math.radians(el[0] + (el[1] - el[0]) * t**0.85 + rnd.uniform(-7, 7))
        L = length * rnd.uniform(0.88, 1.08) * (1 - 0.22 * (1 - t) ** 4)
        foot = top - Vector((0, 0, height * along * t)) + out * r0 * 0.6
        B.part(2 + j, foot)
        line = [foot]
        for i in range(fs):
            e = e0 - math.radians(arch) * ((i + 0.5) / fs) ** 1.5
            line.append(line[-1] + (out * math.cos(e) + Vector((0, 0, math.sin(e)))) * L / fs)
        ribbon(
            B,
            field,
            line,
            out.cross(Vector((0, 0, 1))).normalized(),
            [L * width * (1 if near else 1.25)] * (fs + 1),
            lambda p, o=out: (o * 0.45 + Vector((0, 0, 1))).normalized(),
            rnd.uniform(-0.35, 0.35),
        )
    B.part(1)
    for k in range(nuts if near else 0):
        a = k * 2.1
        lump(
            B,
            top + Vector((math.cos(a) * 0.26, math.sin(a) * 0.26, -0.12 - 0.10 * (k % 3))),
            0.12,
            0.25,
            ("Coconut", 0.5, 0.5) if k % 3 else ("Teak", 0.5, 0.45),
        )
    return B


def bamboo(seed, lod, height=12.0):
    """A clump: many culms from one foot, straight up and then bowing outwards under their leaves."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    n = 15 if near else 8
    segs = 6 if near else 3
    for j in range(n):
        a = j * 2.4
        o = Vector((math.cos(a), math.sin(a), 0))
        h = height * rnd.uniform(0.65, 1.05)
        bow = rnd.uniform(0.12, 0.42)
        foot = o * rnd.uniform(0.1, 0.85)
        B.part(2 + j, foot)
        pts = [
            foot + Vector((0, 0, -0.3)) + (o * bow * (i / segs) ** 2.2 + Vector((0, 0, (i / segs) * (1 - 0.16 * bow * (i / segs))))) * h
            for i in range(segs + 1)
        ]
        B.tube(pts, [0.055 * (1 - 0.75 * i / segs) for i in range(segs + 1)], 5 if near else 3, vtile=0.6)
        for c in range(6 if near else 3):
            u = 0.36 + 0.64 * (c + rnd.random() * 0.6) / (6 if near else 3)
            u = min(0.995, u)
            k = int(u * segs)
            p = pts[k].lerp(pts[k + 1], u * segs - k)
            az = rnd.uniform(0, 6.3)
            d = (Vector((math.cos(az), math.sin(az), rnd.uniform(0.1, 0.7))) + o * 0.5).normalized()
            length = 2.1 * (1 if near else 1.6) * rnd.uniform(0.8, 1.15)
            right = d.cross(Vector((rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), 1))).normalized()
            line = [p, p + d * length * 0.5, p + d * length * 0.92 + Vector((0, 0, -length * 0.22))]
            ribbon(
                B,
                "Bamboo",
                line if near else [line[0], line[2]],
                right,
                [length] * (3 if near else 2),
                lambda q, f=foot: ((q - f) * 0.5 + Vector((0, 0, 1.5 - 0.5 * (q - f).z + (q - f).z * 0.4))).normalized(),
            )
    return B


def export(builder, name):
    bpy.ops.object.select_all(action="DESELECT")
    ob = builder.to_object(name)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(
        filepath=f"{OUT}/{name}.fbx",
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
    ob.data.calc_loop_triangles()
    print(f"TREE {name}: {len(ob.data.loop_triangles)} tris")
    bpy.data.objects.remove(ob)


bpy.ops.wm.read_factory_settings(use_empty=True)
for lod, called in ((CLOSE, CLOSE), (0, NEAR), (1, FAR)):  # the cardamom, and those that carry pepper here
    export(clump(3, called), f"SM_Shrub_Cardamom_A_{called}")
    export(palm(25, lod, "Coconut", 12.5, 0.17, 22, 4.9, 0.46, 0.12, nuts=9, pepper=5.5), f"SM_Tree_Coconut_B_{called}")
    arecanut = palm(26, lod, "Arecanut", 11.5, 0.085, 9, 2.3, 0.50, 0.02, (72, -8), 62, shaft=True, pepper=6.5)
    export(arecanut, f"SM_Tree_Arecanut_B_{called}")
    jackfruit = tree(11, lod, "Jackfruit", 13.0, 0.40, 0.20, dome, 24, (22, 66), 8, 1.75, 0.27, 0.22, 3.6, 7)
    export(jackfruit, f"SM_Tree_Jackfruit_A_{called}")
    oak = tree(14, lod, "SilverOak", 19.0, 0.17, 0.28, cone, 26, (32, 60), 5, 1.9, 0.22, 0.15, 7.0, crook=0.02)
    export(oak, f"SM_Tree_SilverOak_A_{called}")
    murikku = tree(15, lod, "Murikku", 9.5, 0.36, 0.42, flat_, 16, (40, 66), 8, 1.6, 0.17, 0.16, 5.5, crook=0.10)
    export(murikku, f"SM_Tree_Murikku_A_{called}")
for lod in (0, 1):
    #                  field, height, reach, clear, crown, limbs, rise of the limbs, sprays on each, size of a spray, trunk
    export(tree(12, lod, "Mango", 12.0, 0.52, 0.22, dome, 28, (6, 62), 9, 1.9, 0.30, 0.34), f"SM_Tree_Mango_A_{('LOD0', 'Far1')[lod]}")
    export(
        tree(13, lod, "Anjili", 25.0, 0.23, 0.52, dome, 24, (28, 68), 9, 2.2, 0.42, 0.18, crook=0.025),
        f"SM_Tree_Anjili_A_{('LOD0', 'Far1')[lod]}",
    )
    export(tree(16, lod, "Karuna", 15.0, 0.34, 0.42, flat_, 22, (30, 58), 8, 1.9, 0.24, 0.20), f"SM_Tree_Karuna_A_{('LOD0', 'Far1')[lod]}")
    export(
        tree(17, lod, "RedCedar", 21.0, 0.30, 0.48, dome, 22, (30, 64), 9, 2.2, 0.32, 0.36, crook=0.03),
        f"SM_Tree_RedCedar_A_{('LOD0', 'Far1')[lod]}",
    )
    export(
        tree(18, lod, "Teak", 17.0, 0.25, 0.42, egg, 20, (36, 66), 8, 1.9, 0.22, 0.16, crook=0.02),
        f"SM_Tree_Teak_A_{('LOD0', 'Far1')[lod]}",
    )
    export(
        tree(19, lod, "Rubber", 16.0, 0.26, 0.46, egg, 19, (44, 72), 8, 1.8, 0.19, 0.20, crook=0.05),
        f"SM_Tree_Rubber_A_{('LOD0', 'Far1')[lod]}",
    )
    export(
        tree(20, lod, "Eucalyptus", 27.0, 0.15, 0.55, column, 20, (42, 68), 6, 2.2, 0.26, 0.55, crook=0.02),
        f"SM_Tree_Eucalyptus_A_{('LOD0', 'Far1')[lod]}",
    )
    export(
        tree(21, lod, "Gulmohar", 9.0, 0.74, 0.50, flat_, 22, (10, 30), 11, 2.1, 0.26, 0.22, crook=0.08),
        f"SM_Tree_Gulmohar_A_{('LOD0', 'Far1')[lod]}",
    )  # low, with a crown wider than it is high
    export(
        tree(22, lod, "Jacaranda", 12.0, 0.44, 0.34, dome, 21, (30, 62), 8, 1.9, 0.22, 0.18, crook=0.08),
        f"SM_Tree_Jacaranda_A_{('LOD0', 'Far1')[lod]}",
    )
    export(
        tree(23, lod, "TulipTree", 18.0, 0.25, 0.36, egg, 22, (34, 66), 8, 1.9, 0.28, 0.20), f"SM_Tree_TulipTree_A_{('LOD0', 'Far1')[lod]}"
    )
    export(
        tree(24, lod, "Konna", 9.0, 0.42, 0.30, dome, 18, (26, 60), 8, 1.6, 0.17, 0.45, crook=0.09),
        f"SM_Tree_Konna_A_{('LOD0', 'Far1')[lod]}",
    )
    export(palm(5, lod, "Coconut", 13.5, 0.17, 22, 4.9, 0.46, 0.20, nuts=9), f"SM_Tree_Coconut_A_{('LOD0', 'Far1')[lod]}")
    export(
        palm(6, lod, "Arecanut", 12.5, 0.085, 9, 2.3, 0.50, 0.02, (72, -8), 62, shaft=True), f"SM_Tree_Arecanut_A_{('LOD0', 'Far1')[lod]}"
    )
    export(
        palm(7, lod, "Fishtail", 11.0, 0.16, 15, 4.2, 0.56, 0.02, (66, 8), 58, along=0.45), f"SM_Tree_Fishtail_A_{('LOD0', 'Far1')[lod]}"
    )
    export(bamboo(8, lod), f"SM_Tree_Bamboo_A_{('LOD0', 'Far1')[lod]}")
    export(bush(31, lod, "Coffee", 2.3, 1.0, 22, 1.05), f"SM_Shrub_Coffee_A_{('LOD0', 'Far1')[lod]}")
    export(bush(32, lod, "Cocoa", 4.2, 1.7, 22, 1.7), f"SM_Shrub_Cocoa_A_{('LOD0', 'Far1')[lod]}")
    export(bush(34, lod, "Cannabis", 1.9, 0.75, 20, 0.85), f"SM_Plant_Cannabis_A_{('LOD0', 'Far1')[lod]}")
    export(tea(33, lod), f"SM_Shrub_Tea_A_{('LOD0', 'Far1')[lod]}")
    export(banana(7, 4.6, lod), f"SM_Plant_Banana_A_{('LOD0', 'Far1')[lod]}")
    export(bougainvillea(9, lod), f"SM_Shrub_Bougainvillea_A_{('LOD0', 'Far1')[lod]}")
    export(croton(10, lod), f"SM_Shrub_Croton_A_{('LOD0', 'Far1')[lod]}")

if len(sys.argv) > sys.argv.index("--") + 3:  # look at them: every tree beside the others, from the side and from above
    sc = bpy.context.scene
    folder, picture = sys.argv[sys.argv.index("--") + 3 :][:2]
    import glob
    import os

    names = [
        n
        for n in sorted(os.path.basename(p)[3:-9] for p in glob.glob(OUT + "/SM_*_LOD0.fbx"))
        if not any(k in n for k in ("Cardamom", "Banana", "Bougain", "Croton"))
    ]
    img = bpy.data.images.load(picture)
    leaf = bpy.data.materials["Leaves"]
    bark = bpy.data.materials["Bark"]
    leaf.use_nodes = bark.use_nodes = True
    t = leaf.node_tree
    tex = t.nodes.new("ShaderNodeTexImage")
    tex.image = img
    t.links.new(tex.outputs["Color"], t.nodes["Principled BSDF"].inputs["Base Color"])
    t.links.new(tex.outputs["Alpha"], t.nodes["Principled BSDF"].inputs["Alpha"])
    t.nodes["Principled BSDF"].inputs["Roughness"].default_value = 1
    t.nodes["Principled BSDF"].inputs["Specular IOR Level"].default_value = 0
    bark.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.12, 0.09, 0.06, 1)
    leaf.blend_method = "CLIP"
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 12
    sc.cycles.use_denoising = False
    sc.cycles.transparent_max_bounces = 24
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.68, 0.85, 1)
    sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0.7
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
    sun.data.energy = 4
    sun.rotation_euler = (0.7, 0.3, 0.5)
    bpy.context.collection.objects.link(sun)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    sc.view_settings.view_transform = "Standard"
    x = 0
    per = 11
    for k, n in enumerate(names):
        bpy.ops.import_scene.fbx(filepath=f"{OUT}/SM_{n}_LOD0.fbx")
        o = bpy.context.selected_objects[0]
        o.location = ((k % per) * 13, (k // per) * 60, 0)
        [setattr(sl, "material", leaf if sl.material.name.startswith("Leaves") else bark) for sl in o.material_slots]
    print("ORDER", names)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 13 * per
    sc.render.resolution_x, sc.render.resolution_y = 1980, 420
    for row in range((len(names) - 1) // per + 1):
        for what, loc, rot in (
            ("side", (13 * (per - 1) / 2, row * 60 - 25, 13.5), (math.pi / 2, 0, 0)),
            ("top", (13 * (per - 1) / 2, row * 60, 45), (0, 0, 0)),
        ):
            cam.location = loc
            cam.rotation_euler = rot
            cam.data.clip_end = 54
            sc.render.filepath = f"{folder}/{what}_{row}.png"
            bpy.ops.render.render(write_still=True)
