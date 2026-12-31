"""Hair, moustache, beard and living skin for a MakeHuman head, made from the head itself: strips of strands that grow where the hairline
says and lie the way they are combed; under them the skin is dark, so the hairline is soft and
nothing shines through. Nothing here is traced from anybody's photograph. Used by make_human.py when a face
(Tools/blender/data/faces/*.json) has "hair": {...}."""

import math
import os

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# How high a strand stands off the skin from its root (0) to its tip (1), and which way a hair of the moustache goes.
def lying(high):
    return lambda t: high * (1 - (1 - min(1, t * 2.4)) ** 2) * (1 - 0.35 * t)


def swelling(thick):
    return lambda t: thick * math.sin(min(1, t * 1.25) * 1.9)


def rising(thick):
    return lambda t: thick * t


def hanging(side, out, droop):
    way = np.array([side * (0.25 + 0.75 * out), 0.15 * out, -droop])
    return lambda _root, _t: way


class Head:
    """Where things are on this head, in metres; he faces -Y."""

    def __init__(self, body, eyes):
        me = body.data
        me.calc_loop_triangles()
        M = body.matrix_world
        self.body = body
        self.co = np.array([M @ v.co for v in me.vertices])
        names = {g.index: g.name for g in body.vertex_groups}

        def group(name):
            return np.array([any(names[g.group] == name and g.weight > 0.3 for g in v.groups) for v in me.vertices])

        self.lips, self.ears = group("lips"), group("ears")
        flesh = group("body") if group("body").any() else np.ones(len(self.co), bool)
        self.crown = self.co[flesh, 2].max()
        near = flesh & (self.co[:, 2] > self.crown - 0.30) & (np.abs(self.co[:, 0]) < 0.12)
        self.near = near
        self.tris = np.array([t.vertices for t in me.loop_triangles if all(near[i] for i in t.vertices)])
        self.loops = np.array([t.loops for t in me.loop_triangles if all(near[i] for i in t.vertices)])
        face = near & (np.abs(self.co[:, 0]) < 0.03)
        self.nose = self.co[face][self.co[face][:, 1].argmin()]
        self.mid = np.array(
            [
                0.0,
                (
                    self.co[near & (self.co[:, 2] > self.crown - 0.12), 1].min()
                    + self.co[near & (self.co[:, 2] > self.crown - 0.12), 1].max()
                )
                / 2,
            ]
        )
        e = np.array([eyes.matrix_world @ v.co for v in eyes.data.vertices])
        self.eyes = [e[e[:, 0] > 0].mean(0), e[e[:, 0] < 0].mean(0)]
        lip = self.co[self.lips]
        self.lip = lip
        self.mouth = lip.mean(0)
        ear = self.co[self.ears]
        self.ear_top, self.ear_y = ear[:, 2].max(), ear[:, 1].mean()
        self.tree = BVHTree.FromPolygons([Vector(c) for c in self.co], [tuple(t) for t in self.tris])
        uv = me.uv_layers.active.data
        self.uv = np.array([[uv[i].uv[:] for i in loop] for loop in self.loops])

    def lip_top(self, x):
        """Height of the upper lip's upper edge at a distance from the middle; past the corner it goes on, a little downwards."""
        x = np.abs(np.asarray(x, float))
        wide = np.abs(self.lip[:, 0]).max()
        at = np.linspace(0, wide * 0.96, 12)
        top = np.array([self.lip[np.abs(np.abs(self.lip[:, 0]) - a) < 0.0035, 2].max() for a in at])
        return np.interp(np.minimum(x, at[-1]), at, top) - 0.35 * np.maximum(0, x - at[-1])

    def hairline(self, p, style):
        """0 outside, 1 inside the hair of the head."""
        x, y, z = p[..., 0], p[..., 1], p[..., 2]
        a = np.degrees(np.arctan2(np.abs(x), -(y - self.mid[1])))
        c, e, r = self.crown, self.ear_top, style.get("recede", 0.3)
        edge = np.interp(
            a,
            [0, 16, 30, 42, 54, 64, 71, 80, 88, 100, 112, 128, 150, 180],
            [
                c - 0.037,
                c - 0.036 + 0.004 * r,
                c - 0.033 + 0.016 * r,
                c - 0.040 + 0.012 * r,
                c - 0.060,
                c - 0.078,
                e - 0.016 - 0.012 * style.get("burns", 0.6),
                e - 0.014 - 0.012 * style.get("burns", 0.6),
                e + 0.002,
                e + 0.005,
                e - 0.010,
                e - 0.040,
                e - 0.058,
                e - 0.062,
            ],
        )
        wobble = 0.0022 * np.sin(x * 430 + 1.3) + 0.0016 * np.sin(y * 610 + z * 390) + 0.0012 * np.sin(x * 1210 + z * 870)
        return smooth(-0.0035, 0.0045, z - edge + wobble)

    def moustache(self, p, style):
        x, z = np.abs(p[..., 0]), p[..., 2]
        wide = np.abs(self.lip[:, 0]).max() + style.get("wide", 0.004)
        top = self.lip_top(x)
        high = style.get("high", 0.0125) * (1 - 0.62 * smooth(0.45, 1.0, x / wide))
        above = z - top
        return (
            smooth(-0.0012, 0.0012, above)
            * (1 - smooth(high - 0.002, high + 0.0015, above))
            * (1 - smooth(wide - 0.004, wide + 0.001, x))
            * (p[..., 1] < self.nose[1] + 0.055)
        )

    def beard(self, p, style):
        x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
        behind, down = y - self.nose[1], self.nose[2] - z
        low = np.abs(self.lip[:, 0]).max()
        under = self.lip[:, 2].min()
        jaw = (
            smooth(0.018, 0.046, down + 0.55 * np.maximum(0, x - 0.035) - 0.10 * np.maximum(0, 0.05 - behind) * 4)
            * (1 - smooth(0.098, 0.122, down))
            * (1 - smooth(0.092, 0.110, behind))
        )
        mouth = (
            (1 - smooth(low - 0.001, low + 0.005, x))
            * smooth(under - 0.0055, under - 0.0015, z)
            * (1 - smooth(self.lip_top(x) + 0.001, self.lip_top(x) + 0.003, z))
        )
        side = smooth(0.030, 0.05, x) * smooth(0.0, 0.03, down) * smooth(0.05, 0.085, behind)
        return np.clip(np.maximum(jaw, 0.9 * side) * (1 - mouth), 0, 1)

    def places(self, size):
        """For every texel of the skin's picture the point of the head it lies on, and how much of a lip it is."""
        at = np.full((size, size, 3), np.nan, np.float32)
        lip = np.zeros((size, size), np.float32)
        weight = self.lips.astype(float)
        for t, uv in zip(self.tris, self.uv, strict=False):
            w = uv * size
            x0, y0 = np.maximum(0, np.floor(w.min(0)).astype(int) - 1)
            x1, y1 = np.minimum(size - 1, np.ceil(w.max(0)).astype(int) + 1)
            d = (w[1, 1] - w[2, 1]) * (w[0, 0] - w[2, 0]) + (w[2, 0] - w[1, 0]) * (w[0, 1] - w[2, 1])
            if abs(d) < 1e-9 or x1 <= x0 or y1 <= y0:
                continue
            X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            a = ((w[1, 1] - w[2, 1]) * (X - w[2, 0]) + (w[2, 0] - w[1, 0]) * (Y - w[2, 1])) / d
            b = ((w[2, 1] - w[0, 1]) * (X - w[2, 0]) + (w[0, 0] - w[2, 0]) * (Y - w[2, 1])) / d
            c = 1 - a - b
            inside = np.minimum(np.minimum(a, b), c) > -0.08
            block = at[y0 : y1 + 1, x0 : x1 + 1]
            block[inside] = (a[..., None] * self.co[t[0]] + b[..., None] * self.co[t[1]] + c[..., None] * self.co[t[2]])[inside]
            length = lip[y0 : y1 + 1, x0 : x1 + 1]
            length[inside] = np.maximum(length[inside], (a * weight[t[0]] + b * weight[t[1]] + c * weight[t[2]])[inside])
        return at, lip


def noise(p, scale, seed):
    """Soft unevenness in space, -1 to 1."""
    q = p * scale + seed * 17.3
    i = np.floor(q)
    f = q - i
    f = f * f * (3 - 2 * f)
    total = 0

    def dice(c):
        return (np.sin(c[..., 0] * 127.1 + c[..., 1] * 311.7 + c[..., 2] * 74.7) * 43758.5453) % 1.0

    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                total = total + dice(i + np.array([dx, dy, dz])) * (f[..., 0] if dx else 1 - f[..., 0]) * (
                    f[..., 1] if dy else 1 - f[..., 1]
                ) * (f[..., 2] if dz else 1 - f[..., 2])
    return total * 2 - 1


def paint(px, head, face):
    """Skin that has lived: darker round the eyes and mouth, uneven, browner lips; dark under the hair, the moustache and the beard. px:
    size x size x 4, 0 to 1, bottom row first."""
    size = px.shape[0]
    at, lip = head.places(size)
    on = ~np.isnan(at[..., 0])
    p = np.nan_to_num(at)
    rgb = px[..., :3]
    rng = np.random.default_rng(11)
    grain = rng.random((size, size))
    style = face["hair"]
    lift = 1 + 0.055 * noise(p, 90, 1) + 0.035 * noise(p, 260, 2) + 0.05 * (grain - 0.5)
    near = sum(np.exp(-(((p - e) * np.array([1, 0.8, 1.25]) + np.array([0, 0, 0.006])) ** 2).sum(-1) / 0.017**2) for e in head.eyes)
    mouth = np.exp(-(((p - head.mouth) * np.array([0.8, 0.7, 1.0])) ** 2).sum(-1) / 0.030**2)
    brow = smooth(head.eyes[0][2] + 0.022, head.eyes[0][2] + 0.05, p[..., 2])
    lift = lift * (1 - face.get("shadows", 0.20) * np.clip(near, 0, 1)) * (1 - 0.09 * mouth) * (1 - 0.06 * brow)
    red = 1 + 0.03 * noise(p, 60, 3)
    tone = np.stack([lift * red, lift, lift * (1 - 0.01 * near)], -1)
    lips = np.clip(lip, 0, 1)[..., None]
    skin = rgb * tone
    grey = skin.mean(-1, keepdims=True)
    skin = skin * (1 - lips) + (grey * np.array([1.18, 0.84, 0.80]) * face.get("lips", 0.86)) * lips
    strands = 0.70 + 0.30 * rng.random((size // 5 + 1, size)).repeat(5, 0)[:size]
    head_hair = head.hairline(p, style) * (0.86 + 0.14 * strands)
    lip_hair = head.moustache(p, face.get("moustache_shape", {})) * min(1, face.get("moustache", 0.9)) * 0.80 * strands
    beard = head.beard(p, {}) * face.get("beard", 0.3) * (0.35 + 0.65 * (grain > 0.45)) * 0.85
    dark = np.maximum(np.maximum(head_hair, lip_hair), beard)
    dark = np.where(p[..., 2] > head.crown - 0.30, dark, 0)
    skin = skin * (1 - dark[..., None]) + np.array([0.050, 0.042, 0.040]) * dark[..., None]
    rgb[on] = np.clip(skin[on], 0, 1)
    return px


def strands_picture(path, colour, grey=0.0, seed=3):
    """Four strips of strands side by side, each root at the top; the ends thin out. Colour and cover."""
    from PIL import Image, ImageDraw, ImageFilter

    N, S = 1024, 2
    rng = np.random.default_rng(seed)
    cover = Image.new("L", (N * S, N * S), 0)
    tint = Image.new("RGB", (N * S, N * S), tuple(int(c * 255) for c in colour))
    dc, dt = ImageDraw.Draw(cover), ImageDraw.Draw(tint)
    for strip in range(4):
        x0, w = strip * 256 * S, 256 * S
        for _i in range(64):
            root = x0 + w * (0.06 + 0.88 * rng.random())
            end = root + w * rng.normal(0, 0.06)
            end = min(max(end, x0 + 6), x0 + w - 6)
            long = 0.55 + 0.45 * rng.random() ** 0.6
            bend = w * rng.normal(0, 0.035)
            pts = [(root + (end - root) * t + bend * math.sin(t * math.pi * 1.6), t * long * N * S) for t in np.linspace(0, 1, 16)]
            shade = rng.uniform(0.65, 1.55)
            c = np.array(colour) * shade
            c = np.array([0.42, 0.41, 0.40]) if rng.random() < grey else c
            c = tuple(int(min(255, v * 255)) for v in c)
            for k in range(15):
                width = max(2, int((9.5 - 6.5 * k / 15) * S / 2))
                dc.line([pts[k], pts[k + 1]], fill=255, width=width)
                dt.line([pts[k], pts[k + 1]], fill=c, width=width + 3 * S)
    cover = cover.filter(ImageFilter.GaussianBlur(S * 0.6)).resize((N, N), Image.Resampling.LANCZOS)
    tint = tint.resize((N, N), Image.Resampling.LANCZOS)
    tint.putalpha(cover)
    tint.save(path)


def grow(head, face, name, folder):
    """The strips themselves as one mesh, bound to the head bone."""
    style = face["hair"]
    rng = np.random.default_rng(style.get("seed", 5))
    a, b, c = head.co[head.tris[:, 0]], head.co[head.tris[:, 1]], head.co[head.tris[:, 2]]
    area = np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2
    ear = head.ears[head.tris].any(1)
    V, F, UV, N = [], [], [], []

    def roots(field, wanted):
        out = []
        while len(out) < wanted:
            k = rng.choice(len(area), 4000, p=area / area.sum())
            u, v = rng.random((2, 4000))
            s = u + v > 1
            u[s], v[s] = 1 - u[s], 1 - v[s]
            p = a[k] + (b[k] - a[k]) * u[:, None] + (c[k] - a[k]) * v[:, None]
            keep = (field(p) > rng.random(4000) * 0.8 + 0.15) & ~ear[k]
            if keep.sum() == 0:
                raise SystemExit("no hair grows anywhere: check the landmarks")
            out += list(p[keep])
        return out[:wanted]

    def strip(p, comb, long, width, lift, wave, steps):
        """One strip along the skin: comb gives the way it lies at a place, lift how far it stands off at each part of its length."""
        strand = rng.integers(4)
        phase = rng.random() * 6.28
        first = len(V)
        q, n, _, _ = head.tree.find_nearest(Vector(p))
        way = None
        roll = rng.normal(0, 0.30)
        for s in range(steps + 1):
            t = s / steps
            q, n, _, _ = head.tree.find_nearest(Vector(p))
            q, n = np.array(q), np.array(n)
            want = comb(q, t)
            want = want - n * want.dot(n)
            want /= max(1e-6, np.linalg.norm(want))
            way = want if way is None else way * 0.55 + want * 0.45
            way /= np.linalg.norm(way)
            across = np.cross(way, n)
            across /= np.linalg.norm(across)
            tilted = across * math.cos(roll) + n * math.sin(roll)
            centre = q + n * (lift(t) + 0.0006) + across * (wave * math.sin(phase + t * 5.5) * t)
            half = width * 0.5 * (1 - 0.45 * t)
            for side in (-1, 1):
                V.append(centre + tilted * half * side)
                UV.append(((strand + 0.5 + 0.48 * side) / 4, 1 - t * 0.985))
                nn = n * 0.85 + way * 0.25 + across * side * 0.22
                N.append(nn / np.linalg.norm(nn))
            if s:
                i = first + (s - 1) * 2
                F.append((i, i + 1, i + 3, i + 2))
            p = q + way * (long / steps)

    def top(q):
        return smooth(head.crown - 0.062, head.crown - 0.022, q[2])

    part = style.get("part", 0.022) * (1 if style.get("side", 1) > 0 else -1)
    sweep, back, forward = style.get("sweep", 1.0), style.get("back", 0.6), style.get("forward", 0.0)

    def comb(q, t):
        s = np.tanh((q[0] - part) / 0.012)
        up = np.array([s * sweep, back - forward * (1 - smooth(head.mid[1] - 0.06, head.mid[1], q[1])), 0.10 * (1 - t)])
        front = 1 - smooth(head.mid[1] - 0.05, head.mid[1] + 0.02, q[1])
        down = np.array([np.sign(q[0]) * 0.05, 0.42 * front + 0.05, -1.0])
        w = top(q)
        return up * w + down * (1 - w)

    for p in roots(lambda q: head.hairline(q, style), style.get("count", 950)):
        w = float(top(p))
        front = float(1 - smooth(head.mid[1] - 0.07, head.mid[1] - 0.02, p[1]))
        long = (style.get("sides", 0.020) * (1 - w) + style.get("top", 0.052) * w) * rng.uniform(0.75, 1.15)
        high = style.get("volume", 0.011) * w * (0.7 + 0.6 * front) + 0.0022 * (1 - w)
        strip(
            p,
            comb,
            long,
            (0.0095 * w + 0.0075 * (1 - w)) * rng.uniform(0.8, 1.2),
            lying(high * rng.uniform(0.6, 1.15)),
            style.get("wave", 0.0022) * w,
            5 if w > 0.4 else 3,
        )
    hair_only = len(V)
    shape = face.get("moustache_shape", {})
    if face.get("moustache", 0.9) > 0.5:
        droop = shape.get("droop", 0.75)
        for p in roots(lambda q: head.moustache(q, shape), int(shape.get("count", 330))):
            x = abs(p[0])
            out = min(1, x / 0.012)
            left = p[2] - float(head.lip_top(x))
            long = min(shape.get("long", 0.0095), 0.0055 + left * 0.9) * rng.uniform(0.75, 1.1)
            strip(
                p,
                hanging(np.sign(p[0]) or 1, out, droop),
                long,
                0.0042 * rng.uniform(0.8, 1.2),
                swelling(shape.get("thick", 0.0024) * rng.uniform(0.5, 1.1)),
                0.0003,
                3,
            )
    if face.get("beard", 0) > 0.55:
        for p in roots(lambda q: head.beard(q, {}), int(1300 * face["beard"])):
            strip(
                p,
                lambda q, t: np.array([np.sign(q[0]) * 0.1, 0.15, -1.0]),
                face.get("beard_long", 0.0055) * rng.uniform(0.7, 1.2),
                0.0045,
                rising(face.get("beard_thick", 0.0022)),
                0.0003,
                1,
            )
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in V], [], F)
    layer = me.uv_layers.new(name="UVMap")
    loops = np.array([loop.vertex_index for loop in me.loops])
    layer.data.foreach_set("uv", np.array(UV, np.float32)[loops].ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.normals_split_custom_set_from_vertices([tuple(n) for n in N])
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    path = os.path.join(folder, "strands.png")
    strands_picture(path, style.get("colour", (0.055, 0.045, 0.042)), face.get("grey", 0.0))
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(path)
    b = m.node_tree.nodes["Principled BSDF"]
    m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])
    me.materials.append(m)
    print(f"HUMAN hair: {len(F) * 2} triangles, {hair_only} points on the head, {len(V) - hair_only} in moustache and beard")
    return o
