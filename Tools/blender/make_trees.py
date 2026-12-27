"""Generate game-ready vegetation meshes (two detail levels each) and export them as FBX.

Run:  blender -b -P Tools/blender/make_trees.py -- <output folder>
Each mesh has two material slots: 0 = Bark, 1 = Leaves (alpha-tested cards using the textures made by
Tools/assets/make_foliage_textures.py). Leaf normals point away from the crown centre so the crown shades as one volume.
Units are metres, +Z up in Blender; the FBX is exported so Unity sees +Y up with scale 1.
"""
import bpy, math, random, sys
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1]

class Builder:
    def __init__(self): self.v, self.f, self.uv, self.mat, self.nrm = [], [], [], [], []
    def tube(self, pts, radii, sides, vtile=2.0):
        ref, rings, dist = None, [], 0.0
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            ref = t.orthogonal().normalized() if ref is None else (ref - t * ref.dot(t)).normalized()
            b = t.cross(ref)
            if i: dist += (p - pts[i - 1]).length
            base = len(self.v)
            for k in range(sides):
                a = 2 * math.pi * k / sides; self.v.append(p + (ref * math.cos(a) + b * math.sin(a)) * radii[i])
            rings.append((base, dist))
        for i in range(len(rings) - 1):
            (a, d0), (b2, d1) = rings[i], rings[i + 1]
            for k in range(sides):
                k1 = (k + 1) % sides
                self.f.append((a + k, a + k1, b2 + k1, b2 + k)); self.mat.append(0); self.nrm.append(None)
                self.uv.append(((k / sides * 2, d0 / vtile), ((k + 1) / sides * 2, d0 / vtile), ((k + 1) / sides * 2, d1 / vtile), (k / sides * 2, d1 / vtile)))
    def card(self, base, up, right, w, h, normal):
        i = len(self.v); r = right.normalized() * (w / 2); u = up.normalized() * h
        self.v += [base - r, base + r, base + r + u, base - r + u]
        self.f.append((i, i + 1, i + 2, i + 3)); self.mat.append(1); self.uv.append(((0, 0), (1, 0), (1, 1), (0, 1))); self.nrm.append(normal)
    def strip(self, pts, right, widths, normal):
        """A ribbon along pts (palm frond): UV v runs 0..1 from first to last point."""
        base = len(self.v); n = len(pts)
        for p, w in zip(pts, widths): self.v += [p - right * (w / 2), p + right * (w / 2)]
        for i in range(n - 1):
            a = base + i * 2; self.f.append((a, a + 1, a + 3, a + 2)); self.mat.append(1); self.nrm.append(normal)
            self.uv.append(((0, i / (n - 1)), (1, i / (n - 1)), (1, (i + 1) / (n - 1)), (0, (i + 1) / (n - 1))))
    def to_object(self, name):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in self.v], [], self.f); me.update()
        uvl = me.uv_layers.new(name="UVMap")
        for poly, uvs, m in zip(me.polygons, self.uv, self.mat):
            poly.material_index = m; poly.use_smooth = True
            for li, uv in zip(poly.loop_indices, uvs): uvl.data[li].uv = uv
        for mname in ("Bark", "Leaves"): me.materials.append(bpy.data.materials.get(mname) or bpy.data.materials.new(mname))
        normals = [None] * len(me.loops)
        for poly, n in zip(me.polygons, self.nrm):
            for li in poly.loop_indices: normals[li] = tuple(n) if n is not None else tuple(me.vertices[me.loops[li].vertex_index].normal)
        me.normals_split_custom_set(normals)
        ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); return ob

def bend(rnd, d, amount, lift): return (d + Vector((rnd.uniform(-amount, amount), rnd.uniform(-amount, amount), lift))).normalized()

def broadleaf(seed, height, spread, lod):
    rnd = random.Random(seed); B = Builder()
    sides = (10, 6, 4) if lod == 0 else (6, 4, 3); segs = (8, 5, 3) if lod == 0 else (5, 3, 2)
    r0 = height * 0.016 + 0.05; pts, d = [Vector((0, 0, -0.4))], Vector((rnd.uniform(-.04, .04), rnd.uniform(-.04, .04), 1)).normalized()
    trunk_len = height * 0.72
    for i in range(segs[0]): d = bend(rnd, d, 0.05, 0.02); pts.append(pts[-1] + d * trunk_len / segs[0])
    B.tube(pts, [r0 * (1.25 if i == 0 else 1 - 0.7 * i / segs[0]) for i in range(segs[0] + 1)], sides[0])
    crown = Vector((0, 0, height * 0.68)); n1 = 11 if lod == 0 else 9
    def outward(p): n = (p - crown); n.z += height * 0.12; return n.normalized()
    def leaves(p, d, size):
        up = (d * 0.5 + outward(p) * 0.4 + Vector((rnd.uniform(-.4, .4), rnd.uniform(-.4, .4), rnd.uniform(-.1, .5)))).normalized()
        right = up.cross(Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))).normalized()
        B.card(p - up * size * 0.35, up, right, size, size, outward(p + up * size * 0.3))
    for j in range(n1):
        t = 0.38 + 0.62 * j / (n1 - 1); k = t * segs[0]; i0 = min(int(k), segs[0] - 1); start = pts[i0].lerp(pts[i0 + 1], k - i0)
        az = j * 2.399963 + rnd.uniform(-.3, .3); el = math.radians(rnd.uniform(18, 50) + 30 * (t - 0.4))
        d1 = Vector((math.cos(az) * math.cos(el), math.sin(az) * math.cos(el), math.sin(el)))
        L1 = height * spread * rnd.uniform(0.75, 1.1) * (1.15 - 0.55 * t); bp = [start]
        for i in range(segs[1]): d1 = bend(rnd, d1, 0.16, 0.06); bp.append(bp[-1] + d1 * L1 / segs[1])
        rb = r0 * 0.42 * (1.1 - 0.6 * t); B.tube(bp, [rb * (1 - 0.8 * i / segs[1]) for i in range(segs[1] + 1)], sides[1])
        size = height * (0.115 if lod == 0 else 0.16)
        for m in range(4 if lod == 0 else 2):
            tt = 0.35 + 0.65 * (m + rnd.random() * 0.6) / 4; kk = tt * segs[1]; a = min(int(kk), segs[1] - 1); ps = bp[a].lerp(bp[a + 1], kk - a)
            d2 = (d1 + Vector((rnd.uniform(-.9, .9), rnd.uniform(-.9, .9), rnd.uniform(-.2, .7)))).normalized(); L2 = L1 * rnd.uniform(0.3, 0.5); tp = [ps]
            for i in range(segs[2]): d2 = bend(rnd, d2, 0.2, 0.05); tp.append(tp[-1] + d2 * L2 / segs[2])
            if lod == 0: B.tube(tp, [rb * 0.35 * (1 - 0.8 * i / segs[2]) for i in range(segs[2] + 1)], sides[2])
            for c in range(3 if lod == 0 else 2): leaves(tp[min(len(tp) - 1, 1 + c)], d2, size * rnd.uniform(0.85, 1.25))
        for c in range(3): leaves(bp[-1 - (c % 2)], d1, size * rnd.uniform(0.9, 1.3))
    for c in range(6): leaves(pts[-1] + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-.5, .8))), Vector((0, 0, 1)), height * 0.14)
    return B

def coconut(seed, height, lod):
    rnd = random.Random(seed); B = Builder(); segs = 9 if lod == 0 else 5; sides = 8 if lod == 0 else 5
    lean = Vector((rnd.uniform(-.25, .25), rnd.uniform(-.25, .25), 0)); pts = [Vector((0, 0, -0.4))]
    for i in range(segs): t = (i + 1) / segs; pts.append(Vector((lean.x * height * t * t, lean.y * height * t * t, -0.4 + (height + 0.4) * t)))
    B.tube(pts, [0.21 if i == 0 else 0.16 - 0.04 * i / segs for i in range(segs + 1)], sides, vtile=1.2)
    top = pts[-1]; n = 18 if lod == 0 else 11; fs = 7 if lod == 0 else 4
    for j in range(n):
        az = j * 2.399963; el0 = math.radians(75 - 95 * (j / n) ** 0.8 + rnd.uniform(-8, 8)); L = rnd.uniform(4.2, 5.4)
        out = Vector((math.cos(az), math.sin(az), 0)); fp, wd = [], []
        for i in range(fs + 1):
            t = i / fs; el = el0 - math.radians(70) * t * t
            p = top + (out * (math.sin(t * 1.25) * L * math.cos(max(el0 - 0.6, -0.3)) * 0.95) + Vector((0, 0, 1)) * (math.sin(el0) * L * t - 1.9 * L * 0.5 * t * t * (1 - math.sin(el0) * 0.5)))
            fp.append(p); wd.append(1.5 * (0.35 + 0.65 * math.sin(math.pi * min(1, 0.12 + t * 0.9))))
        B.strip(fp, out.cross(Vector((0, 0, 1))).normalized(), wd, (out * 0.35 + Vector((0, 0, 1))).normalized())
    return B

def cardamom(seed, lod):
    rnd = random.Random(seed); B = Builder(); n = 5 if lod == 0 else 3
    for j in range(n):
        az = math.pi * j / n + rnd.uniform(-.2, .2); right = Vector((math.cos(az), math.sin(az), 0)); tilt = rnd.uniform(-.12, .12)
        up = (Vector((0, 0, 1)) + right.cross(Vector((0, 0, 1))) * tilt).normalized(); s = rnd.uniform(2.3, 3.0)
        B.card(Vector((rnd.uniform(-.15, .15), rnd.uniform(-.15, .15), -0.1)), up, right, s, s, Vector((0, 0, 1)))
    return B

def bougainvillea(seed, lod):
    """Long arching shoots from one root, heavy with colour towards their ends, falling over like they do over a wall."""
    rnd = random.Random(seed); B = Builder(); n = 11 if lod == 0 else 7; segs = 6 if lod == 0 else 3
    for j in range(n):
        az = j * 2.399963 + rnd.uniform(-.2, .2); out = Vector((math.cos(az), math.sin(az), 0)); L = rnd.uniform(2.0, 3.0); el = math.radians(rnd.uniform(58, 86)); pts = [Vector((rnd.uniform(-.1, .1), rnd.uniform(-.1, .1), -0.15))]
        for i in range(segs): e = el - math.radians(105) * ((i + 0.5) / segs) ** 1.6; pts.append(pts[-1] + (out * math.cos(e) + Vector((0, 0, math.sin(e)))) * L / segs)
        B.tube(pts, [0.035 * (1 - 0.75 * i / segs) for i in range(segs + 1)], 4 if lod == 0 else 3)
        for i in range(1, segs + 1):
            for c in range(2 if lod == 0 else 1):
                size = rnd.uniform(0.75, 1.1) * (1.0 if lod == 0 else 1.45); d = (pts[i] - pts[i - 1]).normalized(); up = (d * 0.6 + out * 0.3 + Vector((rnd.uniform(-.5, .5), rnd.uniform(-.5, .5), rnd.uniform(0, .5)))).normalized(); right = up.cross(Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))).normalized()
                B.card(pts[i] - up * size * 0.45, up, right, size, size, (pts[i] - Vector((0, 0, 0.7))).normalized())
    return B

def croton(seed, lod):
    rnd = random.Random(seed); B = Builder(); n = 7 if lod == 0 else 4
    for j in range(n):
        az = math.pi * j / n + rnd.uniform(-.2, .2); right = Vector((math.cos(az), math.sin(az), 0)); up = (Vector((0, 0, 1)) + right.cross(Vector((0, 0, 1))) * rnd.uniform(-.35, .35)).normalized(); s = rnd.uniform(0.9, 1.35)
        B.card(Vector((rnd.uniform(-.22, .22), rnd.uniform(-.22, .22), rnd.uniform(-0.06, 0.25))), up, right, s, s, Vector((0, 0, 1)))
    return B

def banana(seed, height, lod):
    """A clump: one tall plant and a sucker or two beside it, each a smooth false stem with a crown of arching leaves."""
    rnd = random.Random(seed); B = Builder()
    for (x, y, k) in ((0, 0, 1.0), (0.75, 0.35, 0.62), (-0.5, 0.7, 0.42)):
        h = height * k * 0.52; foot = Vector((x, y, -0.2)); lean = Vector((rnd.uniform(-.08, .08), rnd.uniform(-.08, .08), 0)); pts = [foot + Vector((0, 0, (h + 0.2) * i / 4)) + lean * h * (i / 4) ** 2 for i in range(5)]; B.tube(pts, [0.15 * k ** 0.6 * (1.15 - 0.13 * i) for i in range(5)], 9 if lod == 0 else 5)
        n = 9 if lod == 0 else 6; fs = 7 if lod == 0 else 4
        for j in range(n):
            az = j * 2.399963 + rnd.uniform(-.2, .2); out = Vector((math.cos(az), math.sin(az), 0)); L = height * k * rnd.uniform(0.50, 0.62); el = math.radians(86 - 52 * (j / n)); p = pts[-1] + Vector((0, 0, -0.05 * j * k)); line = [p]
            for i in range(fs): e = el - math.radians(100) * ((i + 0.5) / fs) ** 1.7; line.append(line[-1] + (out * math.cos(e) + Vector((0, 0, math.sin(e)))) * L / fs)
            B.strip(line, out.cross(Vector((0, 0, 1))).normalized(), [L * 0.31] * (fs + 1), (out * 0.3 + Vector((0, 0, 1))).normalized())
    return B

def export(builder, name):
    bpy.ops.object.select_all(action="DESELECT"); ob = builder.to_object(name); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS",
                             bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False)
    print(f"TREE {name}: {len(ob.data.polygons) * 2} tris"); bpy.data.objects.remove(ob)

bpy.ops.wm.read_factory_settings(use_empty=True)
for lod in (0, 1):
    export(broadleaf(11, 17.0, 0.34, lod), f"SM_Tree_Broadleaf_A_LOD{lod}")
    export(broadleaf(23, 24.0, 0.26, lod), f"SM_Tree_Broadleaf_B_LOD{lod}")
    export(broadleaf(37, 11.0, 0.40, lod), f"SM_Tree_Broadleaf_C_LOD{lod}")
    export(coconut(5, 14.0, lod), f"SM_Tree_Coconut_A_LOD{lod}")
    export(cardamom(3, lod), f"SM_Shrub_Cardamom_A_LOD{lod}")
    export(broadleaf(52, 10.5, 0.56, lod), f"SM_Tree_Gulmohar_A_LOD{lod}")               # low, with a crown wider than it is high
    export(broadleaf(64, 10.0, 0.34, lod), f"SM_Tree_Flowering_A_LOD{lod}")
    export(banana(7, 4.6, lod), f"SM_Plant_Banana_A_LOD{lod}")
    export(bougainvillea(9, lod), f"SM_Shrub_Bougainvillea_A_LOD{lod}")
    export(croton(10, lod), f"SM_Shrub_Croton_A_LOD{lod}")
