"""Build the insides of the shops of a Kerala bazaar, one room for each trade, and export them as FBX.

Run:  blender -b -P Tools/blender/make_shops.py -- <folder of fetch_shop_models.py, with fields.json of make_shop_atlas.py> <output folder>
[room ...]
Blender axes: +Y is the front (the road), +Z up. The origin is on the floor in the middle of the open front; a room reaches from x = -1.45
to 1.45 and back to y = -3.5, and what stands
outside under the awning reaches to y = 1.2. Files: SM_Shop_<Room>.fbx with the mesh SM_Shop_<Room> (materials Things and Glass) and
SM_Shop_<Room>_Solid, the few boxes one bumps into
(left out where there are none: Unity warns of an empty mesh).
Everything uses the one picture sheet T_Shop_Things, so a room is one draw call, two with its glass. Scanned models are thinned to what is
needed at two metres.
"""

import itertools
import json
import math
import os
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

SRC, OUT, *ONLY = sys.argv[sys.argv.index("--") + 1 :]
F = json.loads(Path(SRC + "/fields.json").read_text(encoding="utf-8"))
PI = math.pi
os.makedirs(OUT, exist_ok=True)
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
        both and self.face([q[1], q[0], q[3], q[2]], [t[1], t[0], t[3], t[2]], mat)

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
    len(meshes) > 1 and bpy.ops.object.join()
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


# ---- what several shops have
def packets(r, x0, x1, y, z, tall=0.26, field="packets", n=8, size=(0.09, 0.15), rows=1):
    x = x0
    while x < x1 - size[0]:
        w, h, i = R.uniform(*size), tall * R.uniform(0.62, 1), R.randrange(n * n)
        for _ in range(R.randint(1, 4)):
            if x + w > x1:
                break
            up = z
            for _ in range(rows if h * rows <= tall * 1.1 else 1):
                r.box(
                    x + 0.003, x + w - 0.003, y - 0.09 + R.uniform(0, 0.02), y + R.uniform(0, 0.015), up, up + h - 0.003, cell(field, n, i)
                )
                up += h
            x += w
        x += R.uniform(0, 0.03)


def jars(r, x0, x1, y, z, h=0.24, fill=None):
    x = x0 + 0.07
    while x < x1 - 0.06:
        c = R.choice(fill or [ORANGE, TAN, BROWN, YELLOW, RED, CREAM])
        r.lathe(
            x,
            y,
            z,
            [(0.05, 0), (0.062, 0.01), (0.062, h * 0.72), (0.045, h * 0.82), (0.052, h * 0.82), (0.052, h), (0, h)],
            [c, c, WHITE, RED, RED, RED],
            10,
        )
        x += R.uniform(0.135, 0.16)


def bottles(r, x0, x1, y, z, h=0.26, colours=None):
    x = x0 + 0.04
    while x < x1 - 0.03:
        c = R.choice(colours or [ORANGE, BROWN, LIME, BLACK, YELLOW, RED])
        for _ in range(R.randint(2, 5)):
            if x > x1 - 0.03:
                break
            r.lathe(
                x,
                y,
                z,
                [(0.03, 0), (0.032, h * 0.55), (0.012, h * 0.82), (0.012, h * 0.93), (0.016, h * 0.93), (0.016, h), (0, h)],
                [c, c, c, WHITE, RED, RED],
                7,
            )
            x += 0.072


def folded(r, x0, x1, y, z, tall=0.34, deep=0.26):
    x = x0
    while x < x1 - 0.2:
        w, up = R.uniform(0.24, 0.32), z
        while up < z + tall - 0.05:
            h = R.uniform(0.03, 0.05)
            r.box(
                x + 0.005,
                min(x1, x + w) - 0.005,
                y - deep,
                y + R.uniform(-0.012, 0.012),
                up,
                up + h - 0.002,
                cell("cloth", 8, R.randrange(64)),
            )
            up += h
        x += w


def spines(r, x0, x1, y, z, tall=0.25):
    x = x0
    while x < x1 - 0.03:
        if R.random() < 0.3 and x < x1 - 0.22:
            w = 0.2
            [
                r.box(x, x + w, y - 0.15, y, z + k * 0.018, z + k * 0.018 + 0.016, cell("books", 8, R.randrange(64)))
                for k in range(R.randint(5, 12))
            ]
            x += w + 0.02
            continue
        i = R.randrange(64)
        h, w = tall * R.uniform(0.75, 1), R.uniform(0.014, 0.034)
        for _ in range(R.randint(3, 9)):
            if x + w > x1:
                break
            r.box(x, x + w - 0.001, y - 0.16, y - 0.01, z, z + h, cell("books", 8, i))
            x += w


def pots(r, x0, x1, y, z, size=0.13, look=None):
    x = x0 + size
    while x < x1 - size * 0.6:
        s, up = size * R.uniform(0.7, 1), z
        c = look or R.choice([STEEL, STEEL, SHINE, BRASS])
        k = R.randrange(3)
        for _ in range(R.randint(1, 3)):
            if k == 0:
                r.lathe(
                    x,
                    y,
                    up,
                    [(0, 0), (s * 0.7, 0), (s, s * 0.35), (s, s * 0.9), (s * 1.08, s * 0.92), (s * 0.94, s * 0.9), (s * 0.9, s * 0.3)],
                    c,
                    12,
                )
                up += s * 0.5
            elif k == 1:
                r.lathe(
                    x,
                    y,
                    up,
                    [
                        (0, 0),
                        (s * 0.55, 0),
                        (s * 0.95, s * 0.5),
                        (s * 0.7, s * 1.05),
                        (s * 0.55, s * 1.15),
                        (s * 0.75, s * 1.35),
                        (0, s * 1.3),
                    ],
                    c,
                    12,
                )
                break
            else:
                r.lathe(
                    x,
                    y,
                    up,
                    [
                        (0, 0),
                        (s * 0.8, 0),
                        (s * 0.85, s * 0.7),
                        (s * 0.9, s * 0.7),
                        (s * 0.9, s * 0.8),
                        (s * 0.1, s * 0.9),
                        (s * 0.1, s),
                        (0, s),
                    ],
                    c,
                    12,
                )
                up += s * 0.85
        x += s * 2.2


def shelves(r, fills, x0=-HALF + 0.06, x1=HALF - 0.06, y=BACK + 0.06, deep=0.3, low=0.35, high=2.45, look="wood", side=None):
    """Shelves against the back wall (or with side = -1 or 1 against that wall, x0 and x1 being then along the room), each filled by its own
    function(room, x0, x1, front, height)."""
    part = Room("part") if side else r
    n = len(fills)
    step = (high - low) / n
    for x in np.linspace(x0, x1, 1 + max(1, round((x1 - x0) / 1.0))):
        part.wood(x - 0.015, x + 0.015, y, y + deep, 0, high, look=look)
    part.wood(x0, x1, y, y + deep, high - 0.015, high + 0.015, look=look)
    for i, fill in enumerate(fills):
        z = low + i * step
        part.wood(x0, x1, y, y + deep, z - 0.02, z, look=look)
        fill and fill(part, x0 + 0.03, x1 - 0.03, y + deep - 0.03, z)
    if side:  # the wall at x = -1.45 or 1.45: the shelf's front turned towards the middle of the room
        M = Matrix.Translation((side * HALF, 0, 0)) @ Matrix.Rotation(PI / 2 * side, 4, "Z") @ Matrix.Translation((0, -y, 0))
        i = len(r.v)
        r.v += [M @ Vector(p) for p in part.v]
        r.f += [tuple(i + k for k in f) for f in part.f]
        r.t += part.t
        r.m += part.m
        a, b = sorted((side * x0, side * x1))
        r.hit(min(side * HALF, side * (HALF - deep)), max(side * HALF, side * (HALF - deep)), a, b, 0, high)
    else:
        r.hit(x0, x1, y, y + deep, 0, high)


def counter(r, x0, x1, y0, y1, h=0.92, look="wood", top=None):
    r.wood(x0 + 0.03, x1 - 0.03, y0 + 0.03, y1 - 0.03, 0, h - 0.035, look=look)
    [
        r.wood(x, x + 0.05, y1 - 0.035, y1 - 0.012, 0.06, h - 0.06, look=look)
        for x in np.linspace(x0 + 0.03, x1 - 0.08, max(2, round((x1 - x0) / 0.5) + 1))
    ]
    if top:
        r.box(x0, x1, y0, y1, h - 0.035, h, top)
    else:
        r.wood(x0, x1, y0, y1, h - 0.035, h, look=look)
    r.hit(x0, x1, y0, y1, 0, h)


def showcase(r, x0, x1, y0, y1, z0, z1, fills, look=STEEL, foot=None):
    """A glass case with shelves, each filled by its own function."""
    if foot:
        r.box(x0, x1, y0, y1, 0, z0, foot)
    for x in (x0, x1 - 0.02):
        for y in (y0, y1 - 0.02):
            r.box(x, x + 0.02, y, y + 0.02, z0, z1, look)
    for z in (z0, z1 - 0.02):
        r.box(x0, x1, y1 - 0.02, y1, z, z + 0.02, look)
        r.box(x0, x1, y0, y0 + 0.02, z, z + 0.02, look)
        r.box(x0, x0 + 0.02, y0, y1, z, z + 0.02, look)
        r.box(x1 - 0.02, x1, y0, y1, z, z + 0.02, look)
    step = (z1 - z0 - 0.02) / len(fills)
    for i, fill in enumerate(fills):
        z = z0 + 0.015 + i * step
        r.box(x0 + 0.015, x1 - 0.015, y0 + 0.02, y1 - 0.03, z - 0.008, z, WHITE)
        fill(r, x0 + 0.05, x1 - 0.05, y1 - 0.1, z)
    r.pane(x0 + 0.005, x1 - 0.005, y1 - 0.012, y1 - 0.006, z0 + 0.02, z1 - 0.02)
    r.pane(x0 + 0.006, x0 + 0.012, y0 + 0.02, y1 - 0.02, z0 + 0.02, z1 - 0.02)
    r.pane(x1 - 0.012, x1 - 0.006, y0 + 0.02, y1 - 0.02, z0 + 0.02, z1 - 0.02)
    r.pane(x0 + 0.02, x1 - 0.02, y0 + 0.02, y1 - 0.02, z1 - 0.004, z1)
    r.hit(x0, x1, y0, y1, 0, z1)


def along(items, step, tris=260, scale=1.0, rows=1, gap=0.2):
    def fill(r, x0, x1, y, z):
        x = x0 + step / 2
        i = 0
        while x < x1 - step / 2 + 0.01:
            for k in range(rows):
                r.put(items[i % len(items)], x, y - k * gap - 0.05, z, R.uniform(0, 360), scale * R.uniform(0.94, 1.05), tris)
            x += step
            i += R.randint(1, 3)

    return fill


def snacks(r, x0, x1, y, z):  # vada, bonda, banana fritters, in heaps on steel plates
    x = x0 + 0.13
    k = 0
    while x < x1 - 0.08:
        r.lathe(x, y - 0.1, z, [(0, 0.004), (0.11, 0.004), (0.125, 0.02), (0.12, 0.02), (0.105, 0.008)], STEEL, 14)
        for i in range(13):
            a, d, h = R.uniform(0, 6.3), 0.075 * math.sqrt(R.random()) * (1 if i < 7 else 0.55), 0.008 if i < 7 else 0.042
            px, py = x + d * math.cos(a), y - 0.1 + d * math.sin(a)
            if k % 3 == 0:
                r.lathe(px, py, z + h, [(0, 0), (0.026, 0.006), (0.032, 0.018), (0.022, 0.032), (0, 0.034)], plain(13, 1 + i % 2), 8)
            elif k % 3 == 1:
                r.lathe(px, py, z + h, [(0, 0), (0.022, 0.008), (0.028, 0.024), (0.018, 0.044), (0, 0.05)], plain(5, 2 + i % 3), 8)
            else:
                r.lathe(
                    px,
                    py,
                    z + h + 0.012,
                    [(0, -0.055), (0.014, -0.045), (0.017, 0), (0.014, 0.045), (0, 0.055)],
                    plain(6, 2 + i % 3),
                    6,
                    Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(PI / 2, 4, "X"),
                    scale=(1.5, 0.8),
                )
        x += 0.27
        k += 1


def bananas(r, x, y, z, n=1):
    """A whole bunch as it is cut from the plant, hanging from its stalk: hands of bananas in rings, smaller towards the tip."""
    tall = 0.34 + 0.15 * n
    r.rod((x, y, z), (x, y, z - 0.1), 0.006, plain(14))
    r.lathe(x, y, z - 0.1 - tall, [(0.014, 0), (0.024, 0.1), (0.028, tall)], plain(7, 3), 7)
    for i in range(n + 1):
        for k in range(4):
            a = k * 90 + i * 45 + R.uniform(-12, 12)
            f = 1 - 0.1 * i
            t = math.radians(a)
            r.put(
                "bananas",
                x + 0.075 * f * math.cos(t),
                y + 0.075 * f * math.sin(t),
                z - 0.30 - i * 0.15,
                a - 90,
                0.82 * f,
                130,
                Matrix.Rotation(math.radians(-38), 4, "X"),
            )


def strips(r, x, y, z, n=9, field="packets"):  # small packets hanging in a chain
    c = R.randrange(64)
    [
        r.box(x - 0.035, x + 0.035, y - 0.006 - 0.008 * (k % 2), y + 0.006, z - 0.085 * (k + 1) + 0.004, z - 0.085 * k, cell(field, 8, c))
        for k in range(n)
    ]


def fan(r):
    R.uniform(0, 90)  # it turns, so it is a thing of its own in the game (room "Fan"), hung at 2.6 m, 1.8 m in from the front (Bazaar.Fit)


def calendar(r, x, z=1.75, y=BACK + 0.02):
    r.box(x - 0.16, x + 0.16, y, y + 0.012, z, z + 0.24, cell("papers", 4, 8 + R.randrange(8)))
    r.box(x - 0.16, x + 0.16, y, y + 0.01, z - 0.24, z, cell("papers", 4, R.randrange(8)))


def sack(r, x, y, top, s=1.0, h=0.62):
    r.lathe(
        x,
        y,
        0,
        [
            (0, 0),
            (0.2 * s, 0),
            (0.25 * s, 0.08),
            (0.255 * s, h * 0.55),
            (0.225 * s, h - 0.06),
            (0.25 * s, h - 0.03),
            (0.245 * s, h + 0.02),
            (0.215 * s, h - 0.005),
        ],
        whole("jute"),
        16,
    )
    r.lathe(
        x,
        y,
        h - 0.03,
        [(0.225 * s, 0), (0.17 * s, 0.05), (0.09 * s, 0.095), (0, 0.115)],
        lambda u, v: uv(top, 0.5 + (1 - v) * 0.48 * math.cos(u * 2 * PI), 0.5 + (1 - v) * 0.48 * math.sin(u * 2 * PI)),
        16,
    )
    r.hit(x - 0.22 * s, x + 0.22 * s, y - 0.22 * s, y + 0.22 * s, 0, h)


def full_sack(r, x, y, z, turn=0.0):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    n = 9

    def place(i, j, up):
        return M @ Vector(
            (
                (i / (n - 1) - 0.5) * 0.8,
                (j / (n - 1) - 0.5) * 0.5,
                0.1 + up * 0.1 * (max(0, 1 - (2 * i / (n - 1) - 1) ** 4) * max(0, 1 - (2 * j / (n - 1) - 1) ** 4)) ** 0.5,
            )
        )

    for up in (1, -1):
        for i in range(n - 1):
            for j in range(n - 1):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                q = q if up > 0 else q[::-1]
                r.face([place(a, b, up) for a, b in q], [uv("jute", a / (n - 1), b / (n - 1)) for a, b in q])


def scales(r, x, y, z):
    r.box(x - 0.15, x + 0.15, y - 0.14, y + 0.14, z, z + 0.09, plain(1))
    r.box(x - 0.08, x + 0.08, y + 0.14, y + 0.143, z + 0.02, z + 0.07, BLACK)
    r.lathe(x, y, z + 0.09, [(0.03, 0), (0.03, 0.03), (0.15, 0.035), (0.17, 0.055), (0.15, 0.045), (0, 0.04)], STEEL, 16)


def glasses(r, x0, x1, y, z, tea=True):
    x = x0
    while x < x1:
        r.lathe(
            x,
            y + R.uniform(-0.01, 0.01),
            z,
            [
                (0.026, 0),
                (0.028, 0.065 if tea else 0.01),
                (0.034, 0.10),
                (0.03, 0.10),
                (0.028, 0.07 if tea else 0.012),
                (0, 0.07 if tea else 0.012),
            ],
            [plain(13, 8) if tea else GREY, GREY, GREY, GREY, plain(14, 8)],
            9,
        )
        x += 0.085


def table(r, x, y, turn=0, w=1.1, d=0.6, look="wood"):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    r.wood(-w / 2, w / 2, -d / 2, d / 2, 0.72, 0.75, look=look, turn=M)
    [
        r.wood(a - 0.025, a + 0.025, b - 0.025, b + 0.025, 0, 0.72, look=look, turn=M)
        for a in (-w / 2 + 0.06, w / 2 - 0.06)
        for b in (-d / 2 + 0.06, d / 2 - 0.06)
    ]
    r.wood(-w / 2 + 0.05, w / 2 - 0.05, -0.02, 0.02, 0.6, 0.7, look=look, turn=M)
    a, b = (w, d) if turn % 180 == 0 else (d, w)
    r.hit(x - a / 2, x + a / 2, y - b / 2, y + b / 2, 0, 0.75)


def bench(r, x, y, turn=0, w=1.2, look="wood"):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    r.wood(-w / 2, w / 2, -0.15, 0.15, 0.42, 0.455, look=look, turn=M)
    [
        (
            r.wood(a - 0.025, a + 0.025, -0.13, -0.08, 0, 0.42, look=look, turn=M),
            r.wood(a - 0.025, a + 0.025, 0.08, 0.13, 0, 0.42, look=look, turn=M),
            r.wood(a - 0.02, a + 0.02, -0.1, 0.1, 0.15, 0.19, look=look, turn=M),
        )
        for a in (-w / 2 + 0.1, w / 2 - 0.1)
    ]
    a, b = (w, 0.3) if turn % 180 == 0 else (0.3, w)
    r.hit(x - a / 2, x + a / 2, y - b / 2, y + b / 2, 0, 0.455)


def fridge(r, x, y, look=RED):
    r.box(x - 0.33, x + 0.33, y - 0.3, y + 0.27, 0.05, 1.9, look, solid=True)
    r.box(x - 0.33, x + 0.33, y + 0.27, y + 0.3, 1.62, 1.9, WHITE)
    r.box(x - 0.29, x + 0.29, y + 0.271, y + 0.276, 0.2, 1.58, plain(2, 5))
    [
        (
            bottles(r, x - 0.27, x + 0.27, y + 0.315, 0.22 + k * 0.34, 0.27),
            r.box(x - 0.29, x + 0.29, y + 0.27, y + 0.36, 0.2 + k * 0.34, 0.215 + k * 0.34, WHITE),
        )
        for k in range(4)
    ]
    for a in (-0.33, 0.29):
        r.box(x + a, x + a + 0.04, y + 0.27, y + 0.38, 0.15, 1.62, look)
    r.box(x - 0.33, x + 0.33, y + 0.27, y + 0.38, 0.1, 0.19, look)
    r.pane(x - 0.29, x + 0.29, y + 0.372, y + 0.378, 0.19, 1.62)


def news(r, x, y, z, turn=0.0, i=0):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    r.sheet(
        M @ Vector((-0.19, -0.27, 0.004)),
        M @ Vector((0.19, -0.27, 0.006)),
        M @ Vector((0.19, 0.27, 0.004)),
        M @ Vector((-0.19, 0.27, 0.009)),
        cell("papers", 4, i % 8),
    )


def tiled(r, h=1.5):
    for k in range(3):
        x = -HALF + k * HALF * 2 / 3
        r.sheet(
            (x + HALF * 2 / 3, BACK + 0.012, 0),
            (x, BACK + 0.012, 0),
            (x, BACK + 0.012, h),
            (x + HALF * 2 / 3, BACK + 0.012, h),
            whole("tiles"),
            both=False,
        )
    for s in (-1, 1):
        for k in range(3):
            y = BACK + k * 3.4 / 3
            a, b = (s * (HALF - 0.012), y, 0), (s * (HALF - 0.012), y + 3.4 / 3, 0)
            a, b = (a, b) if s < 0 else (b, a)
            a, b = b, a
            r.sheet(a, b, (b[0], b[1], h), (a[0], a[1], h), whole("tiles"))


def board(r, x, y, z, w=0.6, h=0.8, lines=7):  # what there is today, in chalk: strokes, not letters
    r.box(x - w / 2, x + w / 2, y, y + 0.02, z, z + h, plain(3, 2))
    [
        r.wood(*a)
        for a in (
            (x - w / 2 - 0.03, x - w / 2, y, y + 0.03, z - 0.03, z + h + 0.03),
            (x + w / 2, x + w / 2 + 0.03, y, y + 0.03, z - 0.03, z + h + 0.03),
            (x - w / 2, x + w / 2, y, y + 0.03, z - 0.03, z),
            (x - w / 2, x + w / 2, y, y + 0.03, z + h, z + h + 0.03),
        )
    ]
    for k in range(lines):
        up, a = z + h - 0.1 - k * (h - 0.14) / lines, x + w / 2 - 0.06
        while a > x + 0.02:
            length = R.uniform(0.02, 0.06)
            r.box(a - length, a, y + 0.02, y + 0.022, up, up + R.uniform(0.02, 0.035), plain(0, 2))
            a -= length + 0.012
        r.box(x - w / 2 + 0.05, x - w / 2 + 0.12, y + 0.02, y + 0.022, up, up + 0.03, plain(6, 1))


def crate(r, x, y, z, item, n, turn=0.0, tilt=0.0, tris=60, look=None, scale=1.0, spread=(0.21, 0.15)):
    M = Matrix.Rotation(math.radians(tilt), 4, "X")
    c = look or R.choice([BLUE, GREEN, RED, YELLOW])
    T = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ M
    w, d, h = spread[0] + 0.05, spread[1] + 0.05, 0.17
    r.box(-w, w, -d, d, 0, 0.015, c, turn=T)
    [
        r.box(*a, c, turn=T)
        for a in (
            (-w, w, -d, -d + 0.012, 0, h),
            (-w, w, d - 0.012, d, 0, h),
            (-w, -w + 0.012, -d, d, 0, h),
            (w - 0.012, w, -d, d, 0, h),
            (-w - 0.01, w + 0.01, d, d + 0.012, h - 0.03, h),
            (-w - 0.01, w + 0.01, -d - 0.012, -d, h - 0.03, h),
        )
    ]
    if item in ("greens", "chilli"):
        g = 7
        for i in range(g - 1):
            for j in range(g - 1):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]

                def height_at(a, b):
                    return h * 0.8 + 0.1 * math.sin(a / (g - 1) * PI) * math.sin(b / (g - 1) * PI) + 0.018 * math.sin(a * 5 + b * 9)

                r.face(
                    [T @ Vector(((a / (g - 1) * 2 - 1) * (w - 0.014), (b / (g - 1) * 2 - 1) * (d - 0.014), height_at(a, b))) for a, b in q],
                    [uv(item, a / (g - 1), b / (g - 1)) for a, b in q],
                )
        return
    r.box(-w + 0.013, w - 0.013, -d + 0.013, d - 0.013, 0.016, h * 0.7, plain(13, 5), turn=T)
    for k in range(n):
        f = k / n
        p = T @ Vector((R.uniform(-1, 1) * spread[0] * (1 - f * 0.45), R.uniform(-1, 1) * spread[1] * (1 - f * 0.45), h * 0.66 + f * 0.11))
        r.put(item, *p, R.uniform(0, 360), scale * R.uniform(0.88, 1.1), tris, Matrix.Rotation(R.uniform(0, 3), 4, "X"))


def chair(r, x, y, turn=0, solid=True):
    r.put("plastic_monobloc_chair_01", x, y, 0, turn, 1, 900, solid=solid)


# ---- the shops
def tea_(r, other=False):
    s = -1 if other else 1

    def across(a, b):
        return (min(s * a, s * b), max(s * a, s * b))

    look = "blue" if other else "wood"
    a, b = across(0.05, 1.38)
    counter(r, a, b, -0.85, -0.2, 0.9, look)
    c, d = across(0.68, 1.34)
    showcase(r, c, d, -0.75, -0.24, 0.9, 1.5, [snacks, snacks])
    sx, sy = s * 0.33, -0.52
    r.lathe(
        sx,
        sy,
        0.9,
        [
            (0.13, 0),
            (0.15, 0.02),
            (0.15, 0.05),
            (0.17, 0.06),
            (0.17, 0.46),
            (0.15, 0.5),
            (0.1, 0.56),
            (0.06, 0.58),
            (0.06, 0.62),
            (0.075, 0.66),
            (0, 0.68),
        ],
        [IRON, IRON, BRASS, COPPER, BRASS, BRASS, BRASS, BRASS, BRASS, BRASS],
        20,
    )
    r.rod((sx, sy + 0.16, 1.03), (sx, sy + 0.25, 1.03), 0.013, BRASS)
    r.rod((sx, sy + 0.24, 0.985), (sx, sy + 0.24, 1.07), 0.012, BRASS)
    [
        r.lathe(sx, sy, 0.9 + z, [(0.172, 0), (0.176, 0.01), (0.172, 0.02)], BRASS, 20) for z in (0.12, 0.26, 0.4)
    ]  # the boiler that hisses all day
    e, f = across(0.12, 0.56)
    glasses(r, e, f, -0.27, 0.9)
    r.put("metal_jug", s * 0.6, -0.68, 0.9, 40, 0.9, 400)
    strips(r, s * 1.42 - s * 0.06, -0.12, 2.3, 10)
    strips(r, s * 1.42 - s * 0.16, -0.12, 2.3, 8)
    r.rod((-1.42, 0.12, 2.36), (1.42, 0.12, 2.36), 0.015, BROWN)
    [bananas(r, s * x, 0.12, 2.36, n) for x, n in ((0.3, 2), (0.62, 2), (0.95, 1))]
    shelves(r, [jars, lambda *q: jars(*q, 0.2), lambda *q: packets(*q, 0.2)], *across(0.1, 1.4), low=1.15, high=2.3, look=look)
    g, h = across(0.12, 1.36)
    counter(r, g, h, BACK + 0.05, BACK + 0.6, 0.82, "plank")
    r.put("small_lpg_tank", s * 0.2, -2.6, 0, 30, 1, 800, solid=True)
    r.lathe(s * 0.75, BACK + 0.36, 0.82, [(0.2, 0), (0.2, 0.03), (0.1, 0.035), (0.1, 0.07), (0, 0.07)], DARK, 14)
    r.lathe(s * 0.75, BACK + 0.36, 0.89, [(0, 0), (0.13, 0), (0.15, 0.03), (0.15, 0.17), (0.165, 0.175), (0.14, 0.16)], STEEL, 16)
    r.put("brass_pot_01", s * 1.15, BACK + 0.34, 0.82, 0, 0.9, 500)
    table(r, -s * 0.85, -2.0, 90, 1.25, 0.58, look)
    bench(r, -s * 1.27, -2.0, 90, 1.25, look)
    bench(r, -s * 0.4, -2.0, 90, 1.25, look)
    news(r, -s * 0.85, -1.85, 0.75, 12, 1)
    glasses(r, -0.9 * s - 0.05, -0.9 * s + 0.1, -2.35, 0.75)
    bench(r, -s * 0.75, 0.62, 0, 1.3, "plank")
    news(r, -s * 0.95, 0.62, 0.455, 80, 3)
    board(r, -s * 0.85, BACK + 0.01, 1.35)
    calendar(r, -s * 0.25, 1.8)
    fan(r)
    return {"keeper": (s * 0.7, -1.35), "stand": (s * 0.5, 0.35)}


def tea_two(r):
    return tea_(r, True)


def cakes(r, x0, x1, y, z):
    along(["strawberry_chocolate_cake", "carrot_cake"], 0.3, 420)(r, x0, x1, y - 0.07, z)


def buns(r, x0, x1, y, z):
    along(["croissant", "hamburger_buns", "croissant"], 0.21, 150, 1, 2, 0.14)(r, x0, x1, y, z)


def bakery(r):
    showcase(r, -0.55, 1.4, -0.95, -0.35, 0.32, 1.28, [buns, cakes, snacks], foot=RED)
    r.box(-0.56, 1.41, -0.96, -0.33, 0, 0.06, STEEL)
    r.put("CashRegister_01", -0.3, -0.68, 1.28, 180, 0.55, 900)
    jars(r, 0.15, 1.35, -0.72, 1.28, 0.26)
    shelves(
        r,
        [
            lambda *q: packets(*q, 0.3),
            lambda *q: jars(*q, 0.26),
            lambda *q: packets(*q, 0.3),
            lambda *q: packets(*q, 0.28, size=(0.12, 0.2)),
            lambda *q: jars(*q, 0.24),
        ],
        -0.7,
        1.4,
        look="wood",
    )
    fridge(r, -1.08, BACK + 0.36)
    [strips(r, x, -0.1, 2.42, R.randint(7, 11)) for x in np.arange(-1.35, 1.4, 0.13) if abs(x + 0.3) > 0.35]
    r.rod((-1.42, -0.1, 2.42), (1.42, -0.1, 2.42), 0.008, IRON)
    shelves(r, [lambda *q: packets(*q, 0.24)] * 4, -2.6, -1.1, low=0.5, high=2.0, deep=0.24, side=1)
    r.put("metal_stool_02", -1.1, -1.1, 0, 0, 1, 500, solid=True)
    r.box(-1.2, -0.75, 0.15, 0.5, 0.0, 0.32, plain(10))
    crate(r, -0.98, 0.32, 0.32, "food_apple_01", 16, tris=90)
    fan(r)
    return {"keeper": (0.4, -1.45), "stand": (0.4, 0.3)}


def barber(r):
    for y in (-1.15, -2.45):
        r.put("BarberShopChair_01", 0.3, y, 0, -90, 0.92, 2600, solid=True)
        r.wood(1.4, 1.44, y - 0.5, y + 0.5, 0.98, 2.02)
        r.sheet((1.395, y - 0.46, 1.02), (1.395, y + 0.46, 1.02), (1.395, y + 0.46, 1.98), (1.395, y - 0.46, 1.98), SHINE)
        r.box(1.1, 1.44, y - 0.55, y + 0.55, 0.84, 0.875, WHITE)
        r.wood(1.14, 1.44, y - 0.53, y + 0.53, 0.55, 0.84)
        bottles(r, 0, 0, 0, 0)
        for k in range(7):
            z = R.uniform(0.12, 0.22)
            c = R.choice(PAINTS)
            r.lathe(
                1.36,
                y - 0.48 + k * 0.07,
                0.875,
                [(0.022, 0), (0.024, z * 0.7), (0.01, z * 0.8), (0.01, z), (0, z)],
                [c, c, WHITE, WHITE],
                8,
            )
        r.box(1.18, 1.3, y + 0.22, y + 0.4, 0.875, 0.905, cell("cloth", 8, 4 + int(-y * 3)))
        r.lathe(1.25, y + 0.08, 0.875, [(0, 0), (0.05, 0), (0.06, 0.05), (0.055, 0.05), (0.04, 0.012)], STEEL, 12)
        r.box(1.385, 1.44, y - 0.4, y + 0.4, 2.08, 2.12, plain(0, 6))
    r.hit(1.1, 1.45, -3.0, -0.6, 0, 0.9)
    r.put("painted_wooden_bench", -1.18, -1.4, 0, 90, 0.72, 600, solid=True)
    r.put("painted_wooden_bench", -1.18, -2.65, 0, 90, 0.72, 600, solid=True)
    news(r, -1.12, -1.6, 0.475, 70, 2)
    [news(r, -1.1, -2.6 - 0.02 * k, 0.475 + 0.004 * k, 80 + 9 * k, 5 + k) for k in range(3)]
    r.rod((-1.3, BACK + 0.12, 1.9), (-0.1, BACK + 0.12, 1.9), 0.01, STEEL)
    [
        r.sheet(
            (x + 0.17, BACK + 0.125, 1.35), (x - 0.17, BACK + 0.13, 1.35), (x - 0.16, BACK + 0.12, 1.905), (x + 0.16, BACK + 0.12, 1.905), c
        )
        for x, c in ((-1.1, WHITE), (-0.7, plain(10, 1)), (-0.3, WHITE))
    ]
    r.put("wall_clock", 0.5, BACK + 0.05, 1.95, 180, 1, 500)
    calendar(r, 0.5, 1.45)
    [r.box(-1.44, -1.425, -0.95 - k * 0.6, -0.55 - k * 0.6, 1.5, 2.05, cell("papers", 4, 8 + k)) for k in range(4)]
    r.wood(-1.45, -0.35, -0.06, -0.03, 0.75, 1.7, look="blue")
    fan(r)
    return {"keeper": (-0.6, -1.8), "stand": (-0.1, 0.35)}


def stationery(r):
    pens = along(["stationery_supplies"], 0.34, 700)
    showcase(r, -1.38, 0.75, -0.9, -0.4, 0.42, 1.0, [lambda *q: spines(*q, 0.16), pens], foot=whole("blue"))
    [r.box(-1.25 + k * 0.24, -1.05 + k * 0.24, -0.8, -0.52, 1.0, 1.0 + 0.02 * (3 + k % 4), cell("books", 8, 9 * k + 3)) for k in range(5)]
    r.put("stationery_supplies", 0.25, -0.62, 1.0, 180, 1, 900)
    r.put("stationery_supplies", 0.55, -0.6, 1.0, 170, 0.9, 900)
    shelves(
        r,
        [
            spines,
            lambda *q: packets(*q, 0.24, "books", 8, (0.12, 0.2)),
            spines,
            lambda *q: packets(*q, 0.2, "cartons"),
            spines,
            lambda *q: packets(*q, 0.26),
        ],
        low=0.25,
        high=2.5,
    )
    shelves(r, [spines] * 5, 1.0, 2.9, low=0.4, high=2.2, deep=0.24, side=-1)
    r.rod((-1.42, 0.02, 2.36), (1.42, 0.02, 2.36), 0.006, IRON)
    [
        r.sheet((x + 0.1, 0.03, 2.08), (x - 0.1, 0.03, 2.08), (x - 0.1, 0.02, 2.36), (x + 0.1, 0.02, 2.36), cell("papers", 4, 8 + k % 8))
        for k, x in enumerate(np.arange(-1.3, 0.6, 0.22))
    ]
    for k, x in enumerate((0.72, 0.98, 1.24)):
        c = PAINTS[k * 3 % 9]
        r.lathe(
            x,
            -0.02,
            1.72,
            [(0, 0), (0.13, 0.02), (0.15, 0.1), (0.14, 0.32), (0.08, 0.4), (0, 0.41)],
            [c, c, plain(3), c, c],
            10,
            scale=(1, 0.6),
        )
        r.lathe(x, 0.06, 1.75, [(0.0, 0), (0.1, 0.02), (0.1, 0.16), (0, 0.18)], plain(3), 8, scale=(1, 0.5))
        r.rod((x, 0, 2.12), (x, 0.02, 2.36), 0.008, BLACK)
    r.put("football", 1.05, -0.6, 2.0, 0, 1, 500)
    [
        r.lathe(1.2 + 0.06 * k, -0.35, 0.0, [(0.02, 0), (0.025, 0.1), (0.028, 0.75), (0.008, 0.85), (0.012, 0.92)], PAINTS[k * 2], 8)
        for k in range(3)
    ]
    fan(r)
    return {"keeper": (-0.3, -1.5), "stand": (-0.3, 0.3)}


def provision(r):
    counter(r, -0.95, 0.75, -1.05, -0.5, 0.92, "wood")
    scales(r, -0.65, -0.78, 0.92)
    jars(r, -0.35, 0.7, -0.62, 0.92, 0.2, [CREAM, BROWN, TAN, YELLOW])
    shelves(
        r,
        [
            lambda *q: packets(*q, 0.3, size=(0.12, 0.18)),
            lambda *q: packets(*q, 0.26, rows=2),
            lambda *q: packets(*q, 0.3),
            lambda *q: packets(*q, 0.26),
            lambda *q: jars(*q, 0.24),
            lambda *q: packets(*q, 0.28),
        ],
        low=0.2,
        high=2.55,
    )
    shelves(r, [lambda *q: packets(*q, 0.28)] * 5, -3.0, -1.3, low=0.3, high=2.3, deep=0.26, side=1)
    shelves(r, [lambda *q: packets(*q, 0.24), bottles] * 2, 1.3, 3.0, low=0.3, high=2.1, deep=0.26, side=-1)
    [
        sack(r, x, y, t, s, h)
        for x, y, t, s, h in (
            (-1.15, 0.12, "rice", 1, 0.55),
            (-0.62, 0.16, "chilli", 0.95, 0.5),
            (-1.12, -0.42, "coffee", 0.9, 0.5),
            (1.15, -0.05, "rice", 1, 0.6),
            (0.68, 0.2, "pepper", 0.85, 0.42),
        )
    ]
    [strips(r, x, -0.15, 2.42, R.randint(6, 12)) for x in np.arange(-0.9, 1.0, 0.12)]
    r.rod((-1.42, -0.15, 2.42), (1.42, -0.15, 2.42), 0.008, IRON)
    bananas(r, 1.2, 0.2, 2.4, 2)
    bananas(r, -1.2, 0.2, 2.4, 1)
    [r.put("oil_tin", 1.1 - 0.14 * k, -0.75, 0.0, 90, 1.5, 300) for k in range(2)]
    fan(r)
    return {"keeper": (-0.1, -1.6), "stand": (-0.1, 0.75)}


def vegetables(r):
    r.wood(-1.4, 1.4, -0.3, 0.1, 0.55, 0.58, look="plank")
    r.wood(-1.4, 1.4, 0.1, 0.5, 0.33, 0.36, look="plank")
    r.wood(-1.4, 1.4, 0.5, 0.9, 0.1, 0.13, look="plank")
    [r.wood(x - 0.03, x + 0.03, -0.3, 0.9, 0, z, look="plank") for x, z in ((-1.35, 0.1), (0, 0.1), (1.35, 0.1))]
    [r.wood(x - 0.03, x + 0.03, -0.3, y, 0, z, look="plank") for x in (-1.35, 0, 1.35) for y, z in ((0.1, 0.55), (0.5, 0.33))]
    r.hit(-1.4, 1.4, -0.3, 0.1, 0, 0.7)
    r.hit(-1.4, 1.4, 0.1, 0.9, 0, 0.45)
    goods = [
        ("yellow_onion", 24, 1),
        ("sweet_potato", 22, 1),
        ("lemon", 26, 0.8),
        ("greens", 0, 1),
        ("chilli", 0, 1),
        ("food_ginger_01", 5, 0.45),
        ("food_pomegranate_01", 14, 0.95),
        ("food_apple_01", 16, 0.9),
        ("food_lime_01", 26, 0.9),
        ("greens", 0, 1),
        ("yellow_onion", 24, 0.9),
        ("sweet_potato", 22, 1),
        ("lemon", 24, 0.8),
        ("food_pomegranate_01", 14, 1),
        ("greens", 0, 1),
    ]
    for k, (item, n, s) in enumerate(goods):
        row, c = divmod(k, 5)
        crate(r, -1.1 + c * 0.55, (-0.1, 0.3, 0.7)[row], (0.58, 0.36, 0.13)[row], item, n, 0, 0, 56, scale=s, spread=(0.2, 0.13))
    counter(r, 0.3, 1.38, -1.35, -0.8, 0.9, "plank")
    scales(r, 0.75, -1.05, 0.9)
    r.rod((-1.42, 0.25, 2.36), (1.42, 0.25, 2.36), 0.016, BROWN)
    [bananas(r, x, 0.25, 2.36, n) for x, n in ((-1.2, 3), (-0.85, 2), (-0.45, 3), (0.5, 1), (0.9, 2), (1.25, 2))]
    for k in range(9):
        a, d = R.uniform(0, 6.3), 0.28 * math.sqrt(R.random())
        r.lathe(
            -0.9 + d * math.cos(a),
            -1.1 + d * math.sin(a),
            0.0 if k < 6 else 0.17,
            [(0, 0), (0.07, 0.02), (0.105, 0.1), (0.09, 0.19), (0.03, 0.23), (0, 0.23)],
            plain(7 if k % 3 else 5, 3),
            10,
        )
    for x, y in ((-1.1, -1.9), (-0.7, -2.1), (-1.15, -2.4)):
        r.lathe(
            x, y, 0, [(0, 0.03), (0.1, 0), (0.19, 0.06), (0.2, 0.13), (0.13, 0.22), (0.03, 0.2), (0.02, 0.26), (0, 0.26)], plain(5, 2), 14
        )
    [
        crate(r, 0.2 + c * 0.6, BACK + 0.3, z, i, n, tris=50)
        for c, z, i, n in (
            (0, 0, "yellow_onion", 18),
            (1, 0, "sweet_potato", 18),
            (0, 0.2, "yellow_onion", 20),
            (1, 0.2, "greens", 0),
            (1.7, 0, "food_lime_01", 20),
        )
    ]
    [full_sack(r, -0.75, BACK + 0.4, 0.2 * k, 4 * k) for k in range(4)]
    return {"keeper": (-0.1, -0.95), "stand": (0, 1.35)}


def meals(r):
    tiled(r, 1.35)
    for x, y in ((-0.95, -1.55), (-0.95, -2.85), (0.85, -2.85)):
        table(r, x, y, 0, 0.95, 0.6, "blue")
        chair(r, x - 0.2, y + 0.62, 180)
        r.put("metal_jug", x + 0.3, y, 0.75, R.uniform(0, 360), 0.8, 300)
        glasses(r, x - 0.1, x + 0.05, y + 0.1, 0.75, False)
        r.lathe(x - 0.28, y + 0.05, 0.75, [(0, 0), (0.13, 0), (0.15, 0.015), (0.13, 0.008)], STEEL, 16)
    counter(r, 0.35, 1.4, -1.05, -0.5, 0.95, "wood")
    r.put("CashRegister_01", 1.1, -0.78, 0.95, 180, 0.55, 800)
    jars(r, 0.4, 0.85, -0.62, 0.95, 0.2)
    r.lathe(-0.85, -0.05, 0.0, [(0.3, 0), (0.32, 0.7), (0.34, 0.72)], DARK, 18)
    r.lathe(-0.85, -0.05, 0.72, [(0.34, 0), (0.36, 0.02), (0.36, 0.05), (0, 0.05)], plain(3, 1), 20)
    r.hit(-1.2, -0.5, -0.4, 0.3, 0, 0.78)
    for k in range(4):
        a = k * 1.6
        r.lathe(
            -0.85 + 0.19 * math.cos(a),
            -0.05 + 0.19 * math.sin(a),
            0.77,
            [(0, 0), (0.085, 0), (0.09, 0.008), (0, 0.014)],
            plain(15, 1 + k % 2),
            14,
        )
    counter(r, -1.42, -0.3, -1.0, -0.45, 0.8, "plank")
    [
        r.lathe(
            x,
            -0.72,
            0.8,
            [(0, 0), (0.13, 0), (0.16, 0.04), (0.16, 0.2), (0.175, 0.205), (0.15, 0.19), (0, 0.17)],
            [STEEL] * 5 + [plain(c, 2)],
            16,
        )
        for x, c in ((-1.18, 4), (-0.8, 6), (-0.48, 0))
    ]
    r.box(1.0, 1.4, -1.9, -1.45, 0.75, 0.82, WHITE)
    r.rod((1.4, -1.68, 1.05), (1.24, -1.68, 1.05), 0.012, STEEL)
    r.put("plastic_jerrycan", 1.2, -1.65, 0, 20, 1, 400)
    board(r, 0.3, BACK + 0.02, 1.45, 0.7, 0.85, 8)
    calendar(r, -0.6, 1.85)
    bananas(r, 1.2, -0.1, 2.35, 1)
    bananas(r, 0.85, -0.1, 2.35, 2)
    fan(r)
    return {"keeper": (0.85, -1.45), "stand": (0.5, 0.3)}


def medicals(r):
    def c(*q):
        return packets(*q, 0.17, "cartons", 8, (0.06, 0.13), 2)

    showcase(
        r,
        -1.4,
        1.0,
        -0.85,
        -0.4,
        0.4,
        1.02,
        [lambda *q: packets(*q, 0.18, "cartons"), lambda *q: bottles(*q, 0.16, [WHITE, BROWN, GREEN])],
        foot=WHITE,
    )
    shelves(r, [c] * 8, low=0.2, high=2.6, look="plank")
    shelves(r, [c] * 7, -3.1, -1.0, low=0.3, high=2.4, deep=0.22, side=1)
    shelves(r, [c] * 7, 1.0, 3.1, low=0.3, high=2.4, deep=0.22, side=-1)
    r.put("CashRegister_01", -1.0, -0.62, 1.02, 180, 0.5, 800)
    r.box(0.1, 0.42, -0.72, -0.5, 1.02, 1.06, cell("papers", 4, 2))
    r.box(1.1, 1.38, 0.08, 0.11, 1.95, 2.05, GREEN)
    r.box(1.19, 1.29, 0.08, 0.11, 1.86, 2.14, GREEN)
    r.put("metal_stool_02", 0, -1.6, 0, 0, 1.1, 400)
    fan(r)
    return {"keeper": (-0.2, -1.35), "stand": (-0.2, 0.3)}


def textiles(r):
    shelves(r, [folded] * 5, low=0.25, high=2.5)
    shelves(r, [folded] * 5, -3.0, -1.0, low=0.3, high=2.4, side=1)
    counter(r, -1.0, 0.75, -1.5, -0.7, 0.78, "wood")
    for k in range(5):
        y = -1.35 + k * 0.14
        r.box(-0.8 + 0.05 * k, 0.4 + 0.05 * k, y - 0.06, y + 0.06, 0.78, 0.80 + 0.008 * k, cell("cloth", 8, 7 * k + 2))
    r.rod((-1.42, -0.05, 2.42), (1.42, -0.05, 2.42), 0.014, STEEL)
    for k, x in enumerate(np.arange(-1.25, 1.4, 0.3)):
        if -0.55 < x < 0.5:
            continue
        c = cell("cloth", 8, 5 * k + 1)
        n = 6

        def y(j, k=k):
            return -0.05 + 0.03 * math.sin(j * 1.9 + k)

        [
            r.sheet(
                (x + 0.13 - j * 0.26 / n, y(j), 0.85),
                (x + 0.13 - (j + 1) * 0.26 / n, y(j + 1), 0.85),
                (x + 0.13 - (j + 1) * 0.26 / n, y(j + 1) * 0.6 - 0.02, 2.42),
                (x + 0.13 - j * 0.26 / n, y(j) * 0.6 - 0.02, 2.42),
                lambda u, v, j=j, c=c, n=n: c((j + u) / n, v),
            )
            for j in range(n)
        ]
    for k in range(5):  # shirts on hangers along the other wall
        y = -1.0 - k * 0.4
        c = cell("cloth", 8, 11 * k + 6)
        r.sheet((-1.4, y + 0.2, 1.25), (-1.4, y - 0.2, 1.25), (-1.4, y - 0.22, 1.9), (-1.4, y + 0.22, 1.9), c)
        r.sheet((-1.4, y + 0.2, 1.6), (-1.39, y + 0.34, 1.62), (-1.39, y + 0.24, 1.9), (-1.4, y + 0.18, 1.9), c)
        r.sheet((-1.39, y - 0.34, 1.62), (-1.4, y - 0.2, 1.6), (-1.4, y - 0.18, 1.9), (-1.39, y - 0.24, 1.9), c)
    r.put("metal_stool_02", 0.2, -0.35, 0, 0, 1, 400)
    fan(r)
    return {"keeper": (-0.1, -1.95), "stand": (0, 0.3)}


def sacks(r):
    [
        sack(r, x, y, t, 1.05, h)
        for x, y, t, h in (
            (-1.15, -0.05, "cardamom", 0.62),
            (-0.58, -0.02, "pepper", 0.6),
            (0, -0.05, "coffee", 0.62),
            (-1.15, -0.62, "cardamom", 0.66),
            (-0.58, -0.6, "cardamom", 0.62),
            (1.15, 0.05, "pepper", 0.55),
        )
    ]
    for x, n in ((-0.98, 7), (-0.05, 6), (0.95, 4)):
        [full_sack(r, x + R.uniform(-0.03, 0.03), BACK + 0.4, 0.19 * k, R.uniform(-5, 5)) for k in range(n)]
        r.hit(x - 0.42, x + 0.42, BACK, BACK + 0.7, 0, 0.19 * n)
    [full_sack(r, -0.98, BACK + 1.0, 0.19 * k, R.uniform(-4, 4)) for k in range(4)]
    r.hit(-1.4, -0.55, BACK + 0.7, BACK + 1.3, 0, 0.8)
    table(r, 0.85, -1.25, 0, 1.0, 0.6)
    chair(r, 0.85, -1.85, 0)
    r.box(0.6, 0.85, -1.35, -1.1, 0.75, 0.775, cell("books", 8, 5))
    r.put("CashRegister_01", 1.12, -1.25, 0.75, 180, 0.5, 700)
    r.box(0.35, 0.85, -0.75, -0.25, 0.04, 0.12, plain(8, 2))
    r.box(0.3, 0.36, -0.55, -0.45, 0, 1.0, plain(8, 2))
    r.box(0.24, 0.42, -0.62, -0.38, 1.0, 1.2, plain(1))
    r.box(0.42, 0.423, -0.58, -0.42, 1.06, 1.14, BLACK)
    r.hit(0.3, 0.85, -0.75, -0.25, 0, 0.3)
    r.put("wicker_basket_01", 0.1, -1.3, 0, 20, 1.2, 500)
    calendar(r, 0.95, 1.7)
    fan(r)
    return {"keeper": (0.05, -1.5), "stand": (0.35, 0.55)}


def tins(r, x0, x1, y, z, s=0.075):
    x = x0 + s
    while x < x1 - s * 0.6:
        c = R.choice(PAINTS)
        [
            r.lathe(
                x,
                y - s,
                z + k * s * 2.1,
                [
                    (s * 0.94, 0),
                    (s * 0.94, s * 0.5),
                    (s * 0.94, s * 1.5),
                    (s * 0.94, s * 2),
                    (s, s * 2),
                    (s * 0.85, s * 2.02),
                    (0, s * 1.96),
                ],
                [STEEL, c, STEEL, STEEL, STEEL, STEEL],
                10,
            )
            for k in range(R.randint(1, 2))
        ]
        x += s * 2.05


def hardware(r):
    counter(r, -0.5, 0.85, -1.0, -0.5, 0.92, "plank")
    shelves(
        r,
        [
            lambda *q: tins(*q, 0.1),
            tins,
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.12, 0.2)),
            tins,
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.1, 0.2), 2),
        ],
        low=0.25,
        high=2.5,
        look="plank",
    )
    [r.put("cement_bag", 1.1, -0.0 + R.uniform(-0.02, 0.02), 0.16 * k, R.uniform(-4, 4), 1, 220) for k in range(5)]
    r.hit(0.85, 1.35, -0.35, 0.35, 0, 0.85)
    for k, c in enumerate((RED, BLUE, GREEN, YELLOW)):
        [
            r.lathe(
                -1.18 + (k % 2) * 0.42,
                0.15 - (k // 2) * 0.45,
                0.1 * j,
                [(0, 0), (0.11, 0), (0.15, 0.26), (0.165, 0.27), (0.15, 0.26), (0.115, 0.02)],
                c,
                14,
            )
            for j in range(4)
        ]
    [
        r.lathe(
            -1.36 + 0.035 * k, -1.0 - 0.05 * k, 0, [(0.022, 0), (0.022, 2.5)], WHITE if k % 3 else BLUE, 8, Matrix.Rotation(0.04, 4, "X")
        )
        for k in range(9)
    ]
    [r.put("rusted_spade_01", -1.38, -1.7 - k * 0.25, 1.2, 90, 1, 300) for k in range(4)]
    [r.put("hatchet", x, -0.75, 2.0, 0, 1, 250) for x in (-0.4, -0.25)]
    for k in range(4):  # rolls of pipe and wire hung on the wall
        y, c = -1.5 - k * 0.45, (YELLOW, GREEN, BLACK, BLUE)[k]
        pts = [(1.38, y + 0.2 * math.cos(a), 1.85 + 0.2 * math.sin(a)) for a in np.linspace(0, 2 * PI, 15)]
        [
            [r.rod((p[0] - j * 0.035, p[1], p[2]), (q[0] - j * 0.035, q[1], q[2]), 0.017, c, 5) for p, q in itertools.pairwise(pts)]
            for j in range(2)
        ]
    r.put("plastic_jerrycan", 0.3, -0.72, 0.92, 30, 1, 400)
    r.rod((-0.6, -0.1, 2.4), (0.8, -0.1, 2.4), 0.01, IRON)
    [r.rod((x, -0.1, 2.4), (x, -0.1, 2.1), 0.004, IRON) for x in (0, 0.3, 0.6)]
    [r.lathe(x, -0.1, 1.93, [(0, 0), (0.09, 0.02), (0.12, 0.16), (0.125, 0.165), (0.1, 0.03)], STEEL, 12) for x in (0, 0.3, 0.6)]
    r.put("Barrel_01", 1.12, -2.6, 0, 0, 0.9, 600, solid=True)
    fan(r)
    return {"keeper": (0.2, -1.5), "stand": (0.1, 0.4)}


def fish(r):
    tiled(r, 1.7)
    r.box(-1.4, 1.2, -0.55, 0.15, 0, 0.8, whole("tiles"), solid=True)
    r.box(-1.42, 1.22, -0.58, 0.18, 0.8, 0.85, plain(1))
    Matrix.Rotation(PI / 2, 4, "X")
    for k in range(34):
        c, row = k % 9, k // 9
        s = (1.0, 1.35, 0.8, 1.1)[row % 4]
        x, y = -1.22 + c * (0.15 if row != 1 else 0.17), 0.02 - row * 0.155
        M = Matrix.Rotation(math.radians(R.uniform(60, 82)), 4, "Z") @ Matrix.Rotation(PI / 2, 4, "Y")
        body = plain((1, 0, 5, 6)[row], 13)
        r.lathe(
            x,
            y,
            0.872,
            [
                (0, -0.11 * s),
                (0.012 * s, -0.1 * s),
                (0.026 * s, -0.05 * s),
                (0.028 * s, 0),
                (0.014 * s, 0.07 * s),
                (0.006 * s, 0.1 * s),
                (0.022 * s, 0.135 * s),
                (0, 0.13 * s),
            ],
            [body] * 7,
            8,
            M,
            scale=(0.8, 1.5),
        )
    r.wood(0.65, 1.1, -0.42, 0.02, 0.85, 0.92, look="plank")
    r.box(0.72, 0.95, -0.2, -0.14, 0.92, 0.925, STEEL)
    r.box(0.95, 1.06, -0.185, -0.155, 0.92, 0.94, BLACK)
    scales(r, 0.4, -0.38, 0.85)
    [r.box(-1.3 + k * 0.62, -0.75 + k * 0.62, -1.9, -1.4, 0, 0.36, (WHITE, plain(10), WHITE)[k], solid=True) for k in range(3)]
    [r.box(-1.32 + k * 0.62, -0.73 + k * 0.62, -1.92, -1.38, 0.36, 0.4, (BLUE, WHITE, BLUE)[k]) for k in range(3)]
    r.put("Barrel_01", 1.1, -2.9, 0, 0, 0.95, 600, solid=True)
    r.put("plastic_container", -0.6, -2.9, 0, 0, 1, 500, solid=True)
    r.lathe(
        0.3, -2.9, 0, [(0, 0), (0.16, 0), (0.2, 0.34), (0.215, 0.35), (0.2, 0.33), (0.17, 0.28), (0, 0.27)], [BLUE] * 5 + [plain(9, 9)], 14
    )
    return {"keeper": (-0.2, -1.0), "stand": (-0.2, 0.7)}


def sandal(r, M, c, s=1.0):
    out = [
        (0.0, -0.125),
        (0.032, -0.105),
        (0.03, -0.02),
        (0.044, 0.06),
        (0.03, 0.12),
        (-0.012, 0.13),
        (-0.04, 0.07),
        (-0.03, -0.02),
        (-0.032, -0.105),
    ]
    top = [M @ Vector((x * s, y * s, 0.018)) for x, y in out]
    low = [M @ Vector((x * s, y * s, 0)) for x, y in out]
    k = plain(13, 3)(0, 0)
    d = c(0, 0)
    r.face(top, [k] * len(top))
    [r.face([low[i], low[(i + 1) % 9], top[(i + 1) % 9], top[i]], [d] * 4) for i in range(9)]
    a = [Vector((0.042 * math.cos(t) * s, 0.05 * s, 0.018 + 0.045 * math.sin(t) * s)) for t in np.linspace(0, PI, 6)]
    [
        r.sheet(
            M @ (p + Vector((0, -0.022, 0))),
            M @ (p + Vector((0, 0.022, 0))),
            M @ (q + Vector((0, 0.022, 0))),
            M @ (q + Vector((0, -0.022, 0))),
            c,
        )
        for p, q in itertools.pairwise(a)
    ]


def pairs(r, x0, x1, y, z):
    x = x0 + 0.1
    Matrix.Rotation(math.radians(24), 4, "X")
    while x < x1 - 0.08:
        c = plain(R.choice([3, 13, 14, 4, 10, 12, 11]), R.choice([2, 8]))
        s = R.uniform(0.8, 1.05)
        [
            sandal(
                r,
                Matrix.Translation((x + d, y - 0.13, z + 0.06)) @ Matrix.Rotation(PI, 4, "Z") @ Matrix.Rotation(math.radians(-22), 4, "X"),
                c,
                s,
            )
            for d in (-0.045, 0.045)
        ]
        x += 0.22


def footwear(r):
    shelves(r, [pairs] * 7, low=0.25, high=2.4, look="plank")
    shelves(r, [pairs] * 6, -3.0, -0.6, low=0.3, high=2.1, deep=0.26, side=1)
    shelves(r, [pairs] * 6, 0.6, 3.0, low=0.3, high=2.1, deep=0.26, side=-1)
    bench(r, 0, -2.25, 90, 1.1)
    counter(r, -0.45, 0.45, -0.6, -0.2, 0.9, "blue")
    packets(r, -0.4, 0.4, -0.25, 0.9, 0.16, "cartons", 8, (0.26, 0.34), 2)
    r.rod((-1.42, 0.0, 2.4), (1.42, 0.0, 2.4), 0.008, IRON)
    [
        sandal(r, Matrix.Translation((x, 0.0, 2.08)) @ Matrix.Rotation(-PI / 2, 4, "X"), plain(R.choice([3, 4, 10, 12, 13]), 8))
        for x in np.arange(-1.35, 1.4, 0.1)
    ]
    r.put("rubber_boots", 1.0, 0.1, 0, 180, 0.9, 500)
    fan(r)
    return {"keeper": (0.0, -0.95), "stand": (0, 0.35)}


def reading(r):
    table(r, 0, -1.7, 90, 2.0, 0.85, "wood")
    [bench(r, x, -1.7, 90, 1.9) for x in (-0.75, 0.75)]
    [news(r, R.uniform(-0.2, 0.2), -2.5 + k * 0.36, 0.752 + 0.002 * k, R.choice([90, 80, 100, 270]), k) for k in range(6)]
    shelves(r, [spines] * 6, low=0.2, high=2.5)
    shelves(r, [spines] * 6, -3.0, -1.0, low=0.2, high=2.4, deep=0.24, side=1)
    r.put("wall_clock", -0.0, BACK + 0.05, 2.62, 180, 1, 400)
    [r.box(-1.44, -1.425, -1.0 - k * 0.5, -0.62 - k * 0.5, 1.45, 1.98, cell("papers", 4, k + 8)) for k in range(5)]
    table(r, -1.05, -0.45, 0, 0.7, 0.5)
    chair(r, -1.05, -0.95, 0)
    r.box(-1.2, -0.95, -0.55, -0.35, 0.75, 0.78, cell("books", 8, 8))
    bench(r, 0.7, 0.6, 0, 1.3, "plank")
    fan(r)
    return {"keeper": (-0.1, -0.33), "stand": (-0.35, 0.75)}


def workshop(r):
    Matrix()
    [
        r.put("old_tyre", -1.05, -0.1, 0.08 + 0.16 * k, 40 * k, 1, 500, Matrix.Rotation(PI / 2, 4, "X") @ Matrix.Translation((0, 0, -0.3)))
        for k in range(5)
    ]
    r.hit(-1.35, -0.75, -0.4, 0.2, 0, 0.8)
    [r.put("old_tyre", -1.33, -1.1 - k * 0.55, 1.6, 90, 0.9, 450) for k in range(3)]
    r.put("tool_cart", 0.95, -1.6, 0, 200, 1, 900, solid=True)
    r.put("Barrel_01", 1.12, -0.5, 0, 0, 0.95, 600, solid=True)
    counter(r, -0.9, 1.0, BACK + 0.05, BACK + 0.6, 0.88, "plank")
    r.box(-0.9, 1.0, BACK + 0.01, BACK + 0.03, 1.1, 2.2, plain(9, 3))
    [
        r.box(x, x + 0.03, BACK + 0.03, BACK + 0.045, 1.95 - length, 1.95, STEEL)
        or r.lathe(x + 0.015, BACK + 0.05, 1.95, [(0.03, -0.01), (0.035, 0.0), (0.03, 0.01)], STEEL, 8, Matrix.Rotation(PI / 2, 4, "X"))
        for x, length in ((-0.7 + k * 0.13, 0.16 + 0.03 * (k % 6)) for k in range(12))
    ]
    [r.put("oil_tin", -0.7 + k * 0.17, BACK + 0.3, 0.88, 0, 1.2, 250) for k in range(4)]
    r.put("hatchet", 0.35, BACK + 0.06, 1.2, 0, 1, 250)
    r.lathe(0.65, BACK + 0.35, 0.88, [(0, 0), (0.16, 0), (0.19, 0.06), (0.16, 0.05), (0, 0.03)], IRON, 12)
    r.put("plastic_jerrycan", 0.55, -2.4, 0, 60, 1, 400)
    r.put("old_tyre", 0.1, -1.7, 0.08, 0, 1, 500, Matrix.Rotation(PI / 2, 4, "X") @ Matrix.Translation((0, 0, -0.3)))
    r.put("wooden_stool_01", -0.3, -1.2, 0, 0, 0.8, 400)
    r.box(-0.7, 0.8, -2.2, -0.7, 0.001, 0.004, plain(3, 4))
    tins(r, -0.8, 0.2, BACK + 0.5, 2.25)
    r.wood(-0.9, 1.0, BACK + 0.02, BACK + 0.3, 2.22, 2.25, look="plank")
    return {"keeper": (-0.3, -0.75), "stand": (0.1, 0.4)}


def cool_bar(r):
    def fruit(i, n, s):
        return lambda q, x0, x1, y, z: [
            q.put(i, R.uniform(x0, x1), y - R.uniform(0, 0.28), z + (0.0 if k < n * 0.6 else 0.07), R.uniform(0, 360), s, 80)
            for k in range(n)
        ]

    counter(r, -1.38, 0.7, -0.95, -0.35, 0.95, "blue", plain(0))
    showcase(r, -1.32, -0.2, -0.88, -0.42, 0.95, 1.45, [fruit("food_pomegranate_01", 30, 1), fruit("food_apple_01", 32, 1)])
    r.lathe(
        0.1,
        -0.62,
        0.95,
        [(0.1, 0), (0.1, 0.13), (0.06, 0.14), (0.055, 0.16), (0.08, 0.38), (0.08, 0.4), (0, 0.41)],
        [RED, RED, BLACK, GREY, GREY, BLACK],
        12,
    )
    glasses(r, 0.3, 0.66, -0.5, 0.95, False)
    shelves(
        r,
        [lambda *q: packets(*q, 0.26), bottles, jars, bottles],
        -0.65,
        1.4,
        low=0.9,
        high=2.4,
    )
    fridge(r, -1.08, BACK + 0.36, plain(10))
    counter(r, -0.6, 1.38, BACK + 0.05, BACK + 0.5, 0.85, "blue")
    r.rod((-1.42, 0.0, 2.36), (1.42, 0.0, 2.36), 0.014, BROWN)
    [bananas(r, x, 0.0, 2.36, n) for x, n in ((-1.2, 2), (-0.9, 2), (0.9, 2), (1.25, 1))]
    [r.put("metal_stool_02", x, 0.25, 0, 40 * x, 1.15, 500, solid=True) for x in (-1.0, -0.5)]
    chair(r, 1.0, -1.5, 90)
    table(r, 1.0, -2.2, 0, 0.7, 0.6, "blue")
    board(r, 1.44, -1.4, 5)
    r.v = [Vector(p) for p in r.v]
    fan(r)
    return {"keeper": (-0.2, -1.5), "stand": (0.35, 0.35)}


def vessels(r):
    shelves(
        r,
        [lambda *q, size=size: pots(q[0], q[1], q[2], q[3] - 0.13, q[4], size) for size in (0.15, 0.13, 0.11, 0.13, 0.1)],
        low=0.3,
        high=2.55,
        look="plank",
    )
    shelves(r, [lambda *q: pots(q[0], q[1], q[2], q[3] - 0.12, q[4], 0.11)] * 5, -3.0, -1.0, low=0.3, high=2.3, deep=0.28, side=1)
    counter(r, -1.0, 0.6, -1.1, -0.6, 0.88, "wood")
    pots(r, -0.95, 0.5, -0.85, 0.88, 0.12)
    r.put("brass_pot_02", -1.05, 0.0, 0, 30, 1.3, 600)
    r.put("brass_pot_01", -0.65, 0.1, 0, 10, 1.2, 600)
    for k in range(6):
        x, y = 1.12 - (k % 2) * 0.4, 0.15 - (k // 2) * 0.42
        [
            r.lathe(
                x,
                y,
                0.1 * j,
                [(0, 0), (0.12, 0), (0.16, 0.26), (0.175, 0.27), (0.16, 0.26), (0.125, 0.02)],
                PAINTS[(k * 2 + j) % 9] if k % 2 else STEEL,
                14,
            )
            for j in range(3)
        ]
    r.rod((-1.42, -0.05, 2.42), (1.42, -0.05, 2.42), 0.01, IRON)
    [
        (
            r.rod((x, -0.05, 2.42), (x, -0.05, 2.12), 0.006, STEEL),
            r.lathe(x, -0.05, 2.02, [(0, 0), (0.05, 0.01), (0.075, 0.06), (0.06, 0.03)], STEEL, 10, Matrix.Rotation(1.2, 4, "X")),
        )
        for x in np.arange(-1.3, 1.4, 0.17)
    ]
    [r.put("brass_pan_01", -1.4, -1.2 - k * 0.4, 1.5, 90, 1, 300, Matrix.Rotation(PI / 2, 4, "X")) for k in range(4)]
    fan(r)
    return {"keeper": (-0.2, -1.6), "stand": (-0.2, 0.4)}


def counter_(r):
    def small(*q):
        return packets(*q, 0.1, "cartons", 8, (0.05, 0.11))

    showcase(r, -1.4, 0.7, -0.85, -0.42, 0.35, 1.0, [small, small, small], foot=BLACK)
    showcase(
        r,
        0.72,
        1.12,
        -2.2,
        -0.42,
        0.35,
        1.0,
        [
            lambda q, x0, x1, y, z: [
                q.box(x0 + 0.02, x1 - 0.02, y - 0.1 - k * 0.2, y - k * 0.2, z, z + 0.1, cell("cartons", 8, R.randrange(64)))
                for k in range(8)
            ]
        ]
        * 3,
        foot=BLACK,
    )
    shelves(
        r,
        [
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.1, 0.18)),
            small,
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.1, 0.16)),
            small,
            lambda *q: packets(*q, 0.2, "packets"),
            small,
        ],
        low=0.8,
        high=2.5,
        look="plank",
    )
    r.put("Television_01", -1.0, -0.62, 1.0, 180, 0.8, 700)
    r.put("wall_clock", 1.42, -2.7, 1.9, 90, 1, 400)
    [strips(r, x, -0.1, 2.4, 6, "cartons") for x in np.arange(-1.35, 0.7, 0.16)]
    r.rod((-1.42, -0.1, 2.4), (0.8, -0.1, 2.4), 0.006, IRON)
    r.put("metal_stool_02", -0.3, -0.1, 0, 0, 1.2, 500, solid=True)
    fan(r)
    return {"keeper": (-0.3, -1.4), "stand": (0.45, 0.3)}


def furniture(r):
    r.wood(-1.35, -0.2, BACK + 0.05, BACK + 0.6, 0.08, 1.95, solid=True)
    [r.wood(-1.32 + k * 0.56, -0.79 + k * 0.56, BACK + 0.6, BACK + 0.625, 0.14, 1.9) for k in range(2)]
    [r.lathe(-0.82 + k * 0.09, BACK + 0.64, 1.0, [(0, 0), (0.012, 0.005), (0.012, 0.09), (0, 0.095)], BRASS, 6) for k in range(2)]
    r.sheet((-0.3, BACK + 0.628, 0.5), (-0.68, BACK + 0.628, 0.5), (-0.68, BACK + 0.628, 1.75), (-0.3, BACK + 0.628, 1.75), SHINE)
    r.put("wooden_display_shelves_01", 0.75, BACK + 0.25, 0, 180, 1.1, 900, solid=True)
    table(r, -0.75, -1.7, 0, 1.15, 0.75)
    [r.put("plastic_monobloc_chair_01", 1.05, -0.25, 0.075 * k, 180 + k, 1, 700) for k in range(7)]
    r.hit(0.7, 1.4, -0.6, 0.1, 0, 1.3)
    r.put("painted_wooden_bench", -0.8, 0.3, 0, 0, 1.05, 600, solid=True)
    [chair(r, -1.0 + k * 0.5, -1.15, 180) for k in range(2)]
    r.wood(0.35, 1.35, -2.75, -0.95, 0.28, 0.33, solid=True)
    r.wood(0.35, 1.35, -2.8, -2.74, 0, 0.95)
    r.wood(0.35, 1.35, -0.95, -0.9, 0, 0.6)
    r.box(0.38, 1.32, -2.72, -0.98, 0.33, 0.45, cell("cloth", 8, 12))
    [r.put("wooden_stool_01", -1.15 + 0.45 * k, -0.35, 0, 30 * k, 1, 500) for k in range(2)]
    r.put("wall_clock", -0.1, BACK + 0.05, 2.1, 180, 1, 400)
    table(r, -0.75, -2.35, 0, 1.0, 0.5)
    r.put("Television_01", -0.75, -2.35, 0.75, 180, 0.9, 800)
    fan(r)
    return {"keeper": (0.3, -0.5), "stand": (0.1, 0.45)}


# ---- what gives a junction its face. These stand free: the origin is on the ground in the middle, the front is +Y, and they reach 0.9 m
# into the ground, which is never quite level.
def shed(r):  # where one waits for the bus
    c, trim = plain(9, 1), plain(6, 2)
    r.box(-2.3, 2.3, -1.1, 1.2, -0.9, 0.16, plain(1, 5), solid=True)
    r.box(-2.2, 2.2, -1.02, -0.88, 0.16, 2.5, c, solid=True)
    [r.box(x - 0.07, x + 0.07, -1.0, 0.55, 0.16, 1.25, c, solid=True) for x in (-2.13, 2.13)]
    for x in (-2.1, -0.7, 0.7, 2.1):
        r.box(x - 0.09, x + 0.09, 0.82, 1.0, 0.16, 2.55, trim, solid=True)
    r.box(-2.55, 2.55, -1.3, 1.55, 2.5, 2.64, plain(1, 4))
    r.box(-2.56, 2.56, 1.55, 1.6, 2.42, 2.82, trim)
    r.box(-2.2, 2.2, -0.88, -0.45, 0.54, 0.62, plain(4, 3))
    [r.box(x - 0.12, x + 0.12, -0.88, -0.5, 0.16, 0.54, c) for x in (-1.9, -0.65, 0.65, 1.9)]
    r.hit(-2.2, 2.2, -0.88, -0.45, 0.16, 0.62)
    [
        r.box(
            -1.9 + k * 0.44,
            -1.9 + k * 0.44 + R.uniform(0.26, 0.36),
            -0.879,
            -0.872,
            1.15 + R.uniform(0, 0.3),
            1.75 + R.uniform(0, 0.2),
            cell("papers", 4, R.randrange(16)),
        )
        for k in range(9)
    ]
    r.box(-2.2, 2.2, -0.88, -0.87, 0.62, 0.95, plain(4, 1))
    news(r, 0.9, -0.66, 0.62, 12, 2)
    r.box(-1.0, 1.0, 1.6, 1.62, 2.48, 2.76, plain(10, 2))
    return {}


def well(r):
    for a, b, h0, h1, look in ((1.05, 1.05, -0.9, 0.95, plain(1, 4)), (1.05, 0.82, 0.95, 0.97, plain(1, 3))):
        r.lathe(0, 0, 0, [(a, h0), (b, h1)], look, 28)
    r.lathe(0, 0, 0, [(0.82, 0.95), (0.82, -0.6)], plain(2, 3), 28)
    r.lathe(0, 0, -0.6, [(0.82, 0), (0, 0.001)], plain(3, 8), 28)
    r.lathe(0, 0, 0, [(1.9, -0.9), (1.9, 0.06), (1.05, 0.1)], plain(1, 5), 28)
    r.lathe(0, 0, 0, [(1.075, 0.1), (1.075, 0.22), (1.05, 0.23)], plain(4, 2), 28)
    [
        r.hit(math.cos(t) * 0.92 - 0.22, math.cos(t) * 0.92 + 0.22, math.sin(t) * 0.92 - 0.22, math.sin(t) * 0.92 + 0.22, -0.5, 0.97)
        for t in np.arange(0, 2 * PI, PI / 5)
    ]
    r.hit(-1.6, 1.6, -1.6, 1.6, -0.9, 0.08)
    [r.box(x - 0.09, x + 0.09, -0.09, 0.09, 0.9, 2.5, plain(1, 4)) for x in (-0.95, 0.95)]
    r.wood(-1.15, 1.15, -0.07, 0.07, 2.42, 2.56)
    r.lathe(0, 0, 2.26, [(0.02, -0.03), (0.12, -0.03), (0.1, 0), (0.12, 0.03), (0.02, 0.03)], IRON, 14, Matrix.Rotation(PI / 2, 4, "X"))
    r.rod((-0.11, 0, 2.26), (-0.11, 0, 1.12), 0.012, plain(14))
    r.rod((0.11, 0, 2.26), (0.5, 0.75, 1.0), 0.012, plain(14))
    r.lathe(-0.11, 0, 0.84, [(0, 0), (0.11, 0), (0.14, 0.24), (0.13, 0.23), (0.1, 0.02)], STEEL, 14)
    r.rod((-0.25, 0, 1.08), (-0.11, 0, 1.2), 0.006, IRON)
    r.rod((0.03, 0, 1.08), (-0.11, 0, 1.2), 0.006, IRON)
    [
        r.lathe(x, y, 0.08, [(0, 0), (0.12, 0), (0.16, 0.26), (0.175, 0.27), (0.15, 0.26), (0.12, 0.03)], c, 14)
        for x, y, c in ((1.35, 0.7, PINK), (1.1, 1.15, GREEN))
    ]
    r.put("brass_pot_01", -1.3, 0.75, 0.08, 0, 1.1, 500)
    return {}


def lamp(r):
    r.lathe(0, 0, 0, [(1.1, -0.9), (1.1, 0.42), (1.0, 0.46), (0, 0.47)], plain(1, 5), 24)
    [
        r.lathe(0, 0, 0, [(1.125, 0.06 + 0.14 * k), (1.125, 0.06 + 0.14 * k + 0.07)], c, 24)
        for k, c in ((0, plain(3)), (1, plain(6)), (2, plain(3)))
    ]
    r.hit(-0.8, 0.8, -0.8, 0.8, -0.9, 0.47)
    r.lathe(0, 0, 0.46, [(0.24, 0), (0.24, 0.05), (0.13, 0.06), (0.11, 3.5), (0.075, 8.6), (0, 8.62)], plain(1, 13), 14)
    r.hit(-0.14, 0.14, -0.14, 0.14, 0.4, 6)
    for k in range(6):
        a = k * PI / 3
        x, y = math.cos(a), math.sin(a)
        r.rod((0, 0, 8.7), (x * 0.62, y * 0.62, 8.85), 0.025, STEEL)
        T = Matrix.Translation((x * 0.72, y * 0.72, 8.8)) @ Matrix.Rotation(a - PI / 2, 4, "Z") @ Matrix.Rotation(math.radians(-58), 4, "X")
        r.box(-0.17, 0.17, -0.06, 0.06, -0.14, 0.14, plain(2, 8), turn=T)
        r.box(-0.15, 0.15, 0.06, 0.066, -0.12, 0.12, plain(0, 6), turn=T)
    r.box(-0.16, 0.16, 0.1, 0.3, 0.95, 1.5, plain(2, 8))
    [
        r.box(
            math.cos(a) * 0.7 - 0.16,
            math.cos(a) * 0.7 + 0.16,
            math.sin(a) * 0.7 - 0.004,
            math.sin(a) * 0.7 + 0.004,
            1.3,
            1.75,
            cell("papers", 4, k + 4),
            turn=None,
        )
        for k, a in ()
    ]
    return {}


def tree_seat(r):  # a round seat of stone round the foot of a great tree; the tree is one of the game's own
    r.lathe(
        0,
        0,
        0,
        [(1.95, -0.9), (1.95, 0.44), (2.0, 0.45), (2.0, 0.52), (1.25, 0.54), (1.2, 0.4), (0, 0.42)],
        [plain(1, 5), plain(1, 4), plain(1, 4), plain(1, 4), plain(1, 5), plain(13, 5)],
        30,
    )
    r.lathe(0, 0, 0, [(1.975, 0.1), (1.975, 0.3)], plain(4, 3), 30)
    [
        r.hit(math.cos(t) * 1.6 - 0.35, math.cos(t) * 1.6 + 0.35, math.sin(t) * 1.6 - 0.35, math.sin(t) * 1.6 + 0.35, -0.9, 0.53)
        for t in np.arange(0, 2 * PI, PI / 6)
    ]
    r.hit(-1.3, 1.3, -1.3, 1.3, -0.9, 0.42)
    news(r, 0.2, 1.6, 0.535, 100, 1)
    glasses(r, -0.35, -0.2, 1.6, 0.53)
    return {}


def petty_shop(r):  # the wooden box on legs that sells everything small
    Matrix.Translation((0, 0, 0.45))
    [r.wood(x - 0.05, x + 0.05, y - 0.05, y + 0.05, -0.9, 0.45) for x in (-0.95, 0.95) for y in (-0.6, 0.55)]
    look = "blue"
    r.wood(-1.05, 1.05, -0.7, 0.6, 0.42, 0.48, look=look)
    r.wood(-1.05, 1.05, -0.7, -0.66, 0.48, 2.2, look=look)
    [r.wood(x - 0.02, x + 0.02, -0.68, 0.6, 0.48, 2.2, look=look) for x in (-1.03, 1.03)]
    r.wood(-1.05, 1.05, 0.56, 0.6, 0.48, 1.0, look=look)
    r.wood(-1.12, 1.12, 0.3, 0.85, 1.0, 1.04)
    r.hit(-1.08, 1.08, -0.7, 0.85, -0.9, 2.2)
    M = Matrix.Translation((0, 0, 2.28)) @ Matrix.Rotation(math.radians(-7), 4, "X")
    r.box(-1.35, 1.35, -1.0, 1.35, 0, 0.025, plain(2, 13), turn=M)
    r.wood(-1.2, 1.2, 0.6, 0.64, 2.1, 2.2)
    [r.rod((x, 0.58, 1.0), (x, 0.58, 2.2), 0.025, BROWN) for x in (-1.0, 1.0)]
    for k in range(3):
        z = 1.12 + k * 0.32
        r.wood(-1.0, 1.0, -0.64, -0.4, z - 0.02, z, look=look)
        (packets, jars, packets)[k](r, -0.98, 0.98, -0.45, z, 0.24)
    jars(r, -1.05, 0.1, 0.62, 1.04, 0.22)
    [strips(r, x, 0.72, 2.17, R.randint(6, 9)) for x in np.arange(-1.0, 0.2, 0.12)]
    r.rod((-1.1, 0.72, 2.17), (1.1, 0.72, 2.17), 0.008, IRON)
    bananas(r, 0.55, 0.72, 2.17, 1)
    bananas(r, 0.9, 0.72, 2.17, 2)
    [
        r.sheet(
            (-1.06, 0.4 - k * 0.36, 0.75),
            (-1.06, 0.1 - k * 0.36, 0.75),
            (-1.06, 0.1 - k * 0.36, 1.15),
            (-1.06, 0.4 - k * 0.36, 1.15),
            cell("papers", 4, 8 + k),
        )
        for k in range(3)
    ]
    bottles(r, 0.2, 0.9, 0.6, 1.04, 0.22)
    bench(r, -1.75, 0.2, 90, 1.2, "plank")
    return {}


def camp(r):  # a shelter in the forest: a tarpaulin on poles, and what somebody lives with who does not want to be found
    tops = {}
    for i, x in enumerate((-1.9, 0, 1.9)):
        for j, y in enumerate((-1.5, 0, 1.5)):
            tops[i, j] = (x, y, 2.05 - 0.30 * abs(i - 1) - 0.42 * abs(j - 1) + (0.0 if (i + j) % 2 else -0.05))
    for i in range(2):
        for j in range(2):
            r.sheet(tops[i, j], tops[i + 1, j], tops[i + 1, j + 1], tops[i, j + 1], TEAL)
    for (i, j), p in tops.items():
        if (i, j) in ((0, 0), (2, 0), (0, 2), (2, 2), (0, 1), (2, 1)):
            r.rod((p[0], p[1], -0.4), (p[0], p[1], p[2] + 0.08), 0.032, whole("wood"))
            r.hit(p[0] - 0.05, p[0] + 0.05, p[1] - 0.05, p[1] + 0.05, -0.4, p[2])
    r.rod((-1.95, 0, 1.74), (0, 0, 2.02), 0.028, whole("wood"))
    r.rod((0, 0, 2.02), (1.95, 0, 1.74), 0.028, whole("wood"))
    for k in range(9):
        y = -1.05 + k * 0.09
        r.rod((-1.6, y, 0.42), (0.1, y, 0.42), 0.03, whole("wood"))  # a bed of poles
    for x in (-1.5, 0):
        r.wood(x - 0.04, x + 0.04, -1.12, -0.28, 0.30, 0.39)
    for x, y in ((-1.5, -1.08), (-1.5, -0.32), (0, -1.08), (0, -0.32)):
        r.rod((x, y, -0.3), (x, y, 0.34), 0.035, whole("wood"))
    r.box(-1.58, 0.08, -1.08, -0.30, 0.45, 0.48, BROWN)
    r.hit(-1.6, 0.1, -1.1, -0.28, -0.3, 0.48)
    folded(r, -1.5, -1.1, -0.9, 0.48, 0.14)
    r.put("plastic_jerrycan", 0.75, -1.0, 0, 20, 1, 500, solid=True)
    r.put("plastic_jerrycan", 1.12, -0.92, 0, 75, 1, 500)
    r.put("compost_bag_02", 1.45, -0.45, 0, 95, 1, 500, solid=True)
    r.put("compost_bag_02", 1.4, -0.05, 0, 80, 1, 500)
    full_sack(r, 0.7, -0.35, 0, 30)
    r.put("wooden_stool_01", -0.5, 0.55, 0, 15, 1, 400, solid=True)
    r.put("wicker_basket_01", 1.2, 0.6, 0, 40, 1, 500)
    r.put("rusted_spade_01", 1.78, 0.4, 0.55, 10, 1, 300, Matrix.Rotation(math.radians(78), 4, "X"))
    r.put("rubber_boots", 0.25, -0.55, 0, 160, 1, 400)
    for k in range(9):
        a = k * 2 * PI / 9
        r.lathe(
            -0.6 + math.cos(a) * 0.3,
            1.75 + math.sin(a) * 0.3,
            -0.05,
            [(0, 0), (0.11, 0.03), (0.12, 0.1), (0.07, 0.17), (0, 0.19)],
            plain(1 + k % 2),
            7,
        )  # stones round a dead fire
    for k in range(5):
        a = k * 1.3
        r.rod(
            (-0.6 - math.cos(a) * 0.22, 1.75 - math.sin(a) * 0.22, 0.02),
            (-0.6 + math.cos(a) * 0.18, 1.75 + math.sin(a) * 0.18, 0.07),
            0.025,
            plain(3),
        )
    r.put("pot_enamel_01", -0.6, 1.75, 0.13, 0, 1, 500)
    return {}


def fan_(r):
    r.put("ceiling_fan", 0, 0, 0, 0, 0.82, 900)
    return {}


def load(r):
    [
        full_sack(r, x + R.uniform(-0.02, 0.02), R.uniform(-0.03, 0.03), 0.19 * k, 90 + R.uniform(-5, 5))
        for k in range(3)
        for x in (-0.27, 0.27)
    ]
    full_sack(r, 0, 0.03, 0.57, 86)
    return {}  # what a trader gives to carry


ROOMS = {
    "Tea": tea_,
    "Tea2": tea_two,
    "Bakery": bakery,
    "Barber": barber,
    "Stationery": stationery,
    "Provision": provision,
    "Vegetables": vegetables,
    "Meals": meals,
    "Medicals": medicals,
    "Textiles": textiles,
    "Sacks": sacks,
    "Hardware": hardware,
    "Fish": fish,
    "Footwear": footwear,
    "Reading": reading,
    "Workshop": workshop,
    "CoolBar": cool_bar,
    "Vessels": vessels,
    "Counter": counter_,
    "Furniture": furniture,
    "Shed": shed,
    "Well": well,
    "Lamp": lamp,
    "TreeSeat": tree_seat,
    "PettyShop": petty_shop,
    "Camp": camp,
    "Fan": fan_,
    "Load": load,
}
if __name__ == "__main__":
    spots = {}
    made = {}
    for k, (name, build) in enumerate(ROOMS.items()):
        if ONLY and name not in ONLY and "pictures" not in ONLY:
            continue
        R.seed(100 + k)
        room = Room(name)
        spots[name] = build(room)
        made[name] = room.save()
        for who, (x, y) in spots[name].items():  # nobody stands in the furniture
            for x0, x1, y0, y1, z0, z1 in room.solid:
                if z1 > 0.35 and z0 < 1.6 and x0 - 0.27 < x < x1 + 0.27 and y0 - 0.27 < y < y1 + 0.27:
                    print(
                        f"SPOT {name}: the {who} at {x}, {y} stands in the thing at x {x0:.2f}..{x1:.2f}, y {y0:.2f}..{y1:.2f}, up to "
                        f"{z1:.2f}"
                    )
    print("SPOTS", json.dumps({k: v for k, v in spots.items() if v}))
    if os.environ.get("PICTURES"):  # look at them: one picture of each, from where a customer stands
        sc = bpy.context.scene
        sc.render.engine = "BLENDER_WORKBENCH"
        sc.render.resolution_x, sc.render.resolution_y = 640, 560
        sc.display.shading.light = "STUDIO"
        sc.display.shading.color_type = "TEXTURE"
        sc.display.shading.show_shadows = True
        sc.display.shading.show_cavity = True
        img = bpy.data.images.load(os.path.abspath(OUT + "/T_Shop_Things_Albedo.png"))
        THINGS.use_nodes = True
        n = THINGS.node_tree.nodes.new("ShaderNodeTexImage")
        n.image = img
        THINGS.node_tree.nodes.active = n
        GLASS.diffuse_color = (0.8, 0.9, 0.95, 0.15)
        GLASS.use_nodes = False
        wall = bpy.data.materials.new("Wall")
        wall.diffuse_color = (0.75, 0.8, 0.7, 1)
        w = Room("Walls")
        w.m = []
        w.box(-1.47, 1.47, BACK - 0.02, BACK, 0, 3.0, lambda u, v: (0, 0))
        w.box(-1.47, -1.455, BACK, 0, 0, 3, lambda u, v: (0, 0))
        w.box(1.455, 1.47, BACK, 0, 0, 3, lambda u, v: (0, 0))
        w.box(-2, 2, BACK, 2, -0.05, 0, lambda u, v: (0, 0))
        me = bpy.data.meshes.new("w")
        me.from_pydata(w.v, [], w.f)
        me.materials.append(wall)
        o = bpy.data.objects.new("w", me)
        bpy.context.collection.objects.link(o)
        if not spots[name]:
            o.hide_render = True  # what stands free is looked at without the walls
        c = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
        c.data.lens_unit = "FOV"
        c.data.angle = math.radians(62)
        c.location = (0.35, 3.3, 1.65)
        c.rotation_euler = (Vector((0, -1, 1.15)) - c.location).to_track_quat("-Z", "Y").to_euler()
        bpy.context.collection.objects.link(c)
        sc.camera = c
        for name, o in made.items():
            [setattr(q, "hide_render", q is not o) for q in made.values()]
            [setattr(q, "hide_render", True) for q in bpy.data.objects if q.name.endswith("_Solid")]
            sc.render.filepath = f"{os.environ['PICTURES']}/{name}.png"
            bpy.ops.render.render(write_still=True)
