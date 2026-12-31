"""What every shop is built with: the picture sheet's fields and colours, scanned models, and the room itself."""

import json
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

SRC, OUT, *ONLY = sys.argv[sys.argv.index("--") + 1 :]
F = json.loads(Path(SRC + "/fields.json").read_text(encoding="utf-8"))
PI = math.pi
BACK = -3.5
HALF = 1.45
bpy.ops.wm.read_factory_settings(use_empty=True)
THINGS, GLASS = bpy.data.materials.new("Things"), bpy.data.materials.new("Glass")
R = random.Random(1)


def uv(field, u, v):
    x, y, s = F[field]
    return x + s * min(max(u, 0.004), 0.996), y + s * min(max(v, 0.004), 0.996)


def cell(field, n, i):
    c, r = i % n, i // n % n
    return lambda u, v: uv(field, (c + 0.04 + 0.92 * u) / n, 1 - (r + 0.96 - 0.92 * v) / n)


def plain(c, r=7):
    return lambda u, v: uv("plain", (c + 0.5) / 16, 1 - (r + 0.5) / 16)


WHITE, GREY, MID, BLACK, RED, ORANGE, YELLOW, LIME, GREEN, TEAL, BLUE, PURPLE, PINK, BROWN, TAN, CREAM = [plain(i) for i in range(16)]
STEEL, IRON, BRASS, COPPER, DARK = [plain(i, 13) for i in range(5)]
SHINE = plain(10, 13)
PAINTS = [RED, ORANGE, YELLOW, LIME, GREEN, TEAL, BLUE, PURPLE, PINK, WHITE]


def whole(field):
    return lambda u, v: uv(field, u, v)


class Room:
    def __init__(self, name):
        self.name = name
        self.v, self.f, self.t, self.m, self.solid = [], [], [], [], []

    def face(self, points, uvs, mat=0):
        i = len(self.v)
        self.v += points
        self.f.append(tuple(range(i, i + len(points))))
        self.t += uvs
        self.m.append(mat)

    def hit(self, x0, x1, y0, y1, z0, z1):
        self.solid.append((x0, x1, y0, y1, z0, z1))

    def box(self, x0, x1, y0, y1, z0, z1, look, mat=0, grain=False, turn=None, solid=False):
        """A box. The picture stands upright on its sides; with grain, its up runs along the longest side, as planks are cut."""
        if solid:
            self.hit(x0, x1, y0, y1, z0, z1)

        def place(x, y, z):
            return Vector((x, y, z))

        s = (
            (place(x1, y1, z0), place(x0, y1, z0), place(x0, y1, z1), place(x1, y1, z1)),
            (place(x0, y0, z0), place(x1, y0, z0), place(x1, y0, z1), place(x0, y0, z1)),
            (place(x1, y0, z0), place(x1, y1, z0), place(x1, y1, z1), place(x1, y0, z1)),
            (place(x0, y1, z0), place(x0, y0, z0), place(x0, y0, z1), place(x0, y1, z1)),
            (place(x1, y1, z1), place(x0, y1, z1), place(x0, y0, z1), place(x1, y0, z1)),
            (place(x1, y0, z0), place(x0, y0, z0), place(x0, y1, z0), place(x1, y1, z0)),
        )
        off = R.random() * 0.4
        for a, b, c, d in s:
            w, h = (b - a).length, (d - a).length
            t = [look(0, 0), look(1, 0), look(1, 1), look(0, 1)]
            if grain:
                k = max(w, h, 1.2)
                u, length = min(w, h) / 1.2 * 0.8 + off, max(w, h) / k
                t = (
                    [look(off, 0), look(u, 0), look(u, length), look(off, length)]
                    if h >= w
                    else [look(off, 0), look(off, length), look(u, length), look(u, 0)]
                )
            q = [a, b, c, d]
            self.face([turn @ p for p in q] if turn else q, t, mat)

    def wood(self, *a, look="wood", solid=False, turn=None):
        self.box(*a, whole(look), grain=True, solid=solid, turn=turn)

    def lathe(self, x, y, z, profile, look, seg=12, tilt=None, mat=0, scale=(1, 1)):
        """Turned things: pots, jars, glasses. profile is (radius, height) from the bottom; look is one colour, or one for each step."""
        M = Matrix.Translation((x, y, z)) @ (tilt or Matrix())

        def ring(r, h):
            return [
                M @ Vector((math.cos(k * 2 * PI / seg) * r * scale[0], math.sin(k * 2 * PI / seg) * r * scale[1], h)) for k in range(seg)
            ]

        for j in range(len(profile) - 1):
            (r0, h0), (r1, h1) = profile[j], profile[j + 1]
            a, b = ring(r0, h0), ring(r1, h1)
            c = look[j] if isinstance(look, (list, tuple)) else look
            for k in range(seg):
                n = (k + 1) % seg
                u0, u1, v0, v1 = k / seg, (k + 1) / seg, j / (len(profile) - 1), (j + 1) / (len(profile) - 1)
                if r0 < 1e-5:
                    self.face([a[k], b[n], b[k]], [c(u0, v0), c(u1, v1), c(u0, v1)], mat)
                elif r1 < 1e-5:
                    self.face([a[k], a[n], b[k]], [c(u0, v0), c(u1, v0), c(u0, v1)], mat)
                else:
                    self.face([a[k], a[n], b[n], b[k]], [c(u0, v0), c(u1, v0), c(u1, v1), c(u0, v1)], mat)

    def rod(self, a, b, r, look, seg=6):
        a, b = Vector(a), Vector(b)
        d = b - a
        self.lathe(*a, [(r, 0), (r, d.length)], look, seg, d.to_track_quat("Z", "Y").to_matrix().to_4x4())

    def sheet(self, a, b, c, d, look, mat=0, both=True):
        q = [Vector(p) for p in (a, b, c, d)]
        t = [look(0, 0), look(1, 0), look(1, 1), look(0, 1)]
        self.face(q, t, mat)
        if both:
            self.face([q[1], q[0], q[3], q[2]], [t[1], t[0], t[3], t[2]], mat)

    def pane(self, x0, x1, y0, y1, z0, z1):
        self.box(x0, x1, y0, y1, z0, z1, lambda u, v: (u, v), 1)

    def put(self, name, x, y, z, turn=0.0, scale=1.0, tris=600, tilt=None, solid=False):
        verts, faces, uvs = model(name, tris)
        M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ (tilt or Matrix()) @ Matrix.Scale(scale, 4)
        i = len(self.v)
        w = [M @ p for p in verts]
        self.v += w
        for f in faces:
            self.f.append(tuple(i + j for j in f))
            self.m.append(0)
        self.t += uvs
        if solid:
            self.hit(
                min(p.x for p in w), max(p.x for p in w), min(p.y for p in w), max(p.y for p in w), min(p.z for p in w), max(p.z for p in w)
            )

    def save(self):
        me = bpy.data.meshes.new("SM_Shop_" + self.name)
        me.from_pydata(self.v, [], self.f)
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array(self.t, np.float32).ravel())
        me.materials.append(THINGS)
        me.materials.append(GLASS)
        me.polygons.foreach_set("material_index", self.m)
        o = bpy.data.objects.new(me.name, me)
        bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.remove_doubles(threshold=0.0004)
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(38))
        v, f = [], []
        for x0, x1, y0, y1, z0, z1 in self.solid:
            i = len(v)
            v += [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
            f += [tuple(i + k for k in q) for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))]
        if v:
            s = bpy.data.meshes.new(me.name + "_Solid")
            s.from_pydata(v, [], f)
            q = bpy.data.objects.new(s.name, s)
            bpy.context.collection.objects.link(q)
            q.select_set(True)
        bpy.ops.export_scene.fbx(
            filepath=f"{OUT}/{me.name}.fbx",
            use_selection=True,
            object_types={"MESH"},
            apply_scale_options="FBX_SCALE_UNITS",
            mesh_smooth_type="FACE",
            use_tspace=False,
            bake_anim=False,
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=True,
        )
        print("ROOM", self.name, sum(len(p.vertices) - 2 for p in me.polygons), "triangles", len(me.vertices), "points", flush=True)
        bpy.ops.object.select_all(action="DESELECT")
        o.hide_render = True
        return o


CACHE = {}


def model(name, tris):
    """A scanned model: only its first material, thinned, standing on its middle, with its picture moved into its field of the sheet."""
    key = (name, tris)
    if key in CACHE:
        return CACHE[key]
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=f"{SRC}/{name}/model.gltf")
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    first = json.loads(Path(f"{SRC}/{name}/model.gltf").read_text(encoding="utf-8"))["materials"][0]["name"]
    bpy.ops.object.select_all(action="DESELECT")
    if name == "bananas":
        meshes = [max(meshes, key=lambda o: len(o.data.vertices))]  # the model is a set, from one banana to a whole hand: the hand
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    if len(meshes) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    import bmesh

    bm = bmesh.new()
    bm.from_mesh(o.data)
    keep = [i for i, m in enumerate(o.data.materials) if m and m.name.split(".")[0] == first]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if keep and f.material_index not in keep], context="FACES")
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00005)
    bm.to_mesh(o.data)
    bm.free()
    n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n > tris:
        d = o.modifiers.new("d", "DECIMATE")
        d.ratio = tris / n
        bpy.ops.object.modifier_apply(modifier="d")
    me = o.data
    layer = me.uv_layers[0].data
    p = [v.co.copy() for v in me.vertices]
    lo = [min(q[i] for q in p) for i in range(3)]
    hi = [max(q[i] for q in p) for i in range(3)]
    at = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]))
    faces, uvs = [], []
    for q in me.polygons:
        t = [layer[i].uv.copy() for i in q.loop_indices]
        c = [math.floor(sum(a[k] for a in t) / len(t)) for k in (0, 1)]
        faces.append(tuple(q.vertices))
        uvs += [uv(name, a[0] - c[0], a[1] - c[1]) for a in t]
    for q in [q for q in bpy.data.objects if q not in before]:
        bpy.data.objects.remove(q)
    CACHE[key] = ([q - at for q in p], faces, uvs)
    return CACHE[key]
