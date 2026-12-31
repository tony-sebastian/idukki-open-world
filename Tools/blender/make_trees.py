"""Generate game-ready vegetation meshes (two detail levels each) and export them as FBX.

Run:  blender -b -P Tools/blender/make_trees.py -- <output folder> <leaves.json of make_leaf_sheet.py>
How games do it, and so do we: a real trunk and branches, and on them a limited number of cards, each with the picture of a whole spray or
frond, slightly bent. The normals of the cards are
those of a round crown, not of the flat cards, so that the crown takes the light as one soft volume. All trees use the one sheet
T_Leaves_Idukki. Farther off the importer (VegetationFactory)
replaces the tree by pictures of it from the side and from above.
Two material slots: 0 = Bark, 1 = Leaves. Units are metres, +Z up in Blender; the FBX is exported so Unity sees +Y up with scale 1.
"""

import json
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

OUT, SHEET = sys.argv[sys.argv.index("--") + 1 :][:2]
FIELD = json.loads(Path(SHEET).read_text(encoding="utf-8"))


class Builder:
    def __init__(self):
        self.v, self.f, self.uv, self.mat, self.nrm = [], [], [], [], []

    def tube(self, pts, radii, sides, vtile=2.0):
        ref, rings, dist = None, [], 0.0
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            ref = t.orthogonal().normalized() if ref is None else (ref - t * ref.dot(t)).normalized()
            b = t.cross(ref)
            if i:
                dist += (p - pts[i - 1]).length
            base = len(self.v)
            for k in range(sides):
                a = 2 * math.pi * k / sides
                self.v.append(p + (ref * math.cos(a) + b * math.sin(a)) * radii[i])
            rings.append((base, dist))
        for i in range(len(rings) - 1):
            (a, d0), (b2, d1) = rings[i], rings[i + 1]
            for k in range(sides):
                k1 = (k + 1) % sides
                self.f.append((a + k, a + k1, b2 + k1, b2 + k))
                self.mat.append(0)
                self.nrm.append(None)
                self.uv.append(
                    (
                        (k / sides * 2, d0 / vtile),
                        ((k + 1) / sides * 2, d0 / vtile),
                        ((k + 1) / sides * 2, d1 / vtile),
                        (k / sides * 2, d1 / vtile),
                    )
                )

    def card(self, base, up, right, w, h, normal):
        i = len(self.v)
        r = right.normalized() * (w / 2)
        u = up.normalized() * h
        self.v += [base - r, base + r, base + r + u, base - r + u]
        self.f.append((i, i + 1, i + 2, i + 3))
        self.mat.append(1)
        self.uv.append(((0, 0), (1, 0), (1, 1), (0, 1)))
        self.nrm.append(normal)

    def strip(self, pts, right, widths, normal):
        """A ribbon along pts (palm frond): UV v runs 0..1 from first to last point."""
        base = len(self.v)
        n = len(pts)
        for p, w in zip(pts, widths, strict=False):
            self.v += [p - right * (w / 2), p + right * (w / 2)]
        for i in range(n - 1):
            a = base + i * 2
            self.f.append((a, a + 1, a + 3, a + 2))
            self.mat.append(1)
            self.nrm.append(normal)
            self.uv.append(((0, i / (n - 1)), (1, i / (n - 1)), (1, (i + 1) / (n - 1)), (0, (i + 1) / (n - 1))))

    def to_object(self, name):
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(v) for v in self.v], [], self.f)
        me.update()
        uvl = me.uv_layers.new(name="UVMap")
        for poly, uvs, m in zip(me.polygons, self.uv, self.mat, strict=False):
            poly.material_index = m
            poly.use_smooth = True
            for li, uv in zip(poly.loop_indices, uvs, strict=False):
                uvl.data[li].uv = uv
        for mname in ("Bark", "Leaves"):
            me.materials.append(bpy.data.materials.get(mname) or bpy.data.materials.new(mname))
        normals = [None] * len(me.loops)
        for poly, n in zip(me.polygons, self.nrm, strict=False):
            if isinstance(n, list):
                for li, q in zip(poly.loop_indices, n, strict=False):
                    normals[li] = tuple(q)
                continue
            for li in poly.loop_indices:
                normals[li] = tuple(n) if n is not None else tuple(me.vertices[me.loops[li].vertex_index].normal)
        me.normals_split_custom_set(normals)
        ob = bpy.data.objects.new(name, me)
        bpy.context.collection.objects.link(ob)
        return ob


def bend(rnd, d, amount, lift):
    return (d + Vector((rnd.uniform(-amount, amount), rnd.uniform(-amount, amount), lift))).normalized()


def ribbon(B, field, line, right, widths, light, twist=0.0):
    """A bent card along a line of points, with the whole of a field of the sheet on it: its foot at the first point. light(point) is the
    normal there."""
    x, y, w, h = FIELD[field]
    n = len(line)
    base = len(B.v)
    e = 0.004
    for i, (p, wd) in enumerate(zip(line, widths, strict=False)):
        r = right if not twist else (Matrix.Rotation(twist * i / (n - 1), 3, (line[-1] - line[0]).normalized()) @ right)
        B.v += [p - r * (wd / 2), p + r * (wd / 2)]
    for i in range(n - 1):
        a = base + i * 2
        q = (a, a + 1, a + 3, a + 2)
        B.f.append(q)
        B.mat.append(1)
        B.nrm.append([light(B.v[k]) for k in q])
        v0, v1 = y + e + (h - 2 * e) * i / (n - 1), y + e + (h - 2 * e) * (i + 1) / (n - 1)
        B.uv.append(((x + e, v0), (x + w - e, v0), (x + w - e, v1), (x + e, v1)))


def lump(B, at, r, h, spot=("Teak", 0.5, 0.45)):
    """A fruit: a small round thing coloured from one spot of the sheet."""
    x, y, w, hh = FIELD[spot[0]]
    u, v = x + w * spot[1], y + hh * spot[2]
    base = len(B.v)
    rings = [(0.02, 0), (0.75, 0.16), (1, 0.5), (0.72, 0.86), (0.02, 1)]
    for rr, z in rings:
        B.v += [at + Vector((math.cos(k * math.pi / 3) * r * rr, math.sin(k * math.pi / 3) * r * rr, -h * z)) for k in range(6)]
    for j in range(4):
        for k in range(6):
            q = (base + j * 6 + k, base + (j + 1) * 6 + k, base + (j + 1) * 6 + (k + 1) % 6, base + j * 6 + (k + 1) % 6)
            B.f.append(q)
            B.mat.append(1)
            B.nrm.append([(B.v[m] - at + Vector((0, 0, h / 2))).normalized() for m in q])
            B.uv.append(((u, v), (u + 0.004, v), (u + 0.004, v + 0.004), (u, v + 0.004)))


def dome(t):
    return math.sqrt(max(0.05, 1 - (1.9 * t - 0.72) ** 2 * 0.72))


def cone(t):
    return 1.05 - 0.88 * t


def egg(t):
    return math.sin(math.pi * (0.16 + 0.74 * t)) ** 0.7


def flat_(t):
    return 0.45 + 0.75 * t**1.4 if t < 0.8 else 1.0


def column(t):
    return math.sin(math.pi * (0.12 + 0.78 * t)) ** 0.5


def tree(
    seed, lod, field, height, reach, clear, shape, limbs, el, sprays, size, r0, droop=0.25, vine=0.0, fruit=0, crook=0.05, up=0.35, fork=2
):
    """clear: how much of the height is bare trunk. shape(t): how far the crown reaches at t of its own height. el: how steeply the limbs
    rise, at the foot of the crown and at its top. sprays: cards on a limb."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    sides = (9, 5) if near else (5, 3)
    segs = 9 if near else 4
    pts, d = [Vector((0, 0, -0.5))], Vector((0, 0, 1))
    R = height * reach
    top = height - size * 0.45
    for _ in range(segs):
        d = (d + Vector((rnd.uniform(-crook, crook), rnd.uniform(-crook, crook), 0.10))).normalized()
        pts.append(pts[-1] + d * (top + 0.5) / segs)

    def at(h):
        along = max(0.0, min(0.999, (h + 0.5) / (top + 0.5))) * segs
        k = min(int(along), segs - 1)
        return pts[k].lerp(pts[k + 1], along - k)

    B.tube(pts, [r0 * (1.45 if i == 0 else 1.06 if i == 1 else 1 - 0.80 * i / segs) for i in range(segs + 1)], sides[0], vtile=1.6)
    low, tall = height * clear, height * (1 - clear)
    heart = Vector((pts[-1].x * 0.6, pts[-1].y * 0.6, low + tall * 0.42))
    squash = max(0.45, min(2.2, tall * 0.5 / R))

    def light(p):
        n = p - heart
        n.z = n.z / squash + R * 0.22
        return n.normalized()

    def spray(p, d, length, flat=0.52):
        n = light(p + d * length * 0.5)
        d = (
            d
            - n * d.dot(n) * rnd.uniform(0.25, 0.7)
            + Vector((rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25), rnd.uniform(-0.15, 0.2)))
        ).normalized()
        face = (n * flat + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * (1 - flat)).normalized()
        right = d.cross(face).normalized()
        k = 3 if near else 1
        line, q = [p - d * length * 0.12], d
        for _i in range(k):
            line.append(line[-1] + q * length / k)
            q = (q + Vector((0, 0, -droop * 2 / k)) - n * 0.10).normalized()
        ribbon(B, field, line, right, [length * 1.0] * (k + 1), light)

    m = limbs if near else max(5, limbs * 5 // 9)
    count = sprays if near else max(2, round(sprays * 0.5))
    big = 1.0 if near else 1.5
    for j in range(m):
        t = (j + 0.5) / m
        az = j * 2.399963 + rnd.uniform(-0.35, 0.35)
        e = math.radians(el[0] + (el[1] - el[0]) * t + rnd.uniform(-9, 9))
        start = at(low + tall * t * 0.86 - size * 0.2 * (1 - t))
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
            spray(q, dd, size * big * rnd.uniform(0.85, 1.2))
    for c in range(6 if near else 3):
        a = c * 2.4 + seed
        spray(
            pts[-1] - Vector((0, 0, size * 0.1)),
            Vector((math.cos(a) * 0.8, math.sin(a) * 0.8, 1.0 if c % 2 else 0.5)).normalized(),
            size * big * rnd.uniform(0.85, 1.1),
        )
    # Pepper climbs the trunks here; its leaves lie on the bark like tiles.
    if vine:
        rows = int(vine / (0.9 if near else 1.8))
        round_ = 5 if near else 3
        for i in range(rows):
            for k in range(round_):
                h0 = vine * i / rows + rnd.uniform(-0.1, 0.1)
                a = k * 2 * math.pi / round_ + i * 0.7
                o = Vector((math.cos(a), math.sin(a), 0))
                rr = r0 * (1 - 0.5 * h0 / height) + 0.10
                span = vine / rows * 1.25
                ribbon(
                    B,
                    "PepperVine",
                    [at(h0) + o * rr, at(h0 + span * 0.55) + o * (rr + 0.10), at(h0 + span) + o * (rr + 0.02)]
                    if near
                    else [at(h0) + o * rr, at(h0 + span) + o * rr],
                    Vector((-o.y, o.x, 0)),
                    [2 * rr * math.tan(math.pi / round_) * 1.35] * (3 if near else 2),
                    lambda p, o=o: (o + Vector((0, 0, 0.25))).normalized(),
                )
    for _ in range(fruit if near else 0):
        h0 = rnd.uniform(1.2, height * 0.42)
        a = rnd.uniform(0, 6.3)
        lump(B, at(h0) + Vector((math.cos(a), math.sin(a), 0)) * (r0 * 0.86 + 0.05), rnd.uniform(0.11, 0.16), rnd.uniform(0.30, 0.45))
    return B


def palm(seed, lod, field, height, r0, fronds, length, width, lean, el=(78, -28), arch=70, along=0.0, shaft=False, nuts=0):
    """A bare trunk and a head of fronds, each frond one long bent picture. along: over how much of the trunk they are spread (fishtail)."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    segs = 9 if near else 4
    sides = 8 if near else 5
    tilt = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0)).normalized() * lean
    pts = [Vector((0, 0, -0.4))]
    for i in range(segs):
        t = (i + 1) / segs
        pts.append(Vector((tilt.x * height * t * t, tilt.y * height * t * t, -0.4 + (height + 0.4) * t)))
    B.tube(pts, [r0 * (1.5 if i == 0 else 1.0 - 0.28 * i / segs) for i in range(segs + 1)], sides, vtile=1.2)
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


def bush(seed, lod, field, height, reach, cards, size):
    """A shrub of sprays from the ground up: coffee, cocoa."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    heart = Vector((0, 0, height * 0.4))

    def light(p):
        return ((p - heart) + Vector((0, 0, reach * 0.5))).normalized()

    n = cards if near else cards // 2
    for s in range(3):
        a = s * 2.1
        B.tube(
            [
                Vector((0, 0, -0.2)),
                Vector((math.cos(a) * reach * 0.22, math.sin(a) * reach * 0.22, height * 0.45)),
                Vector((math.cos(a) * reach * 0.4, math.sin(a) * reach * 0.4, height * 0.8)),
            ],
            [0.04, 0.028, 0.01],
            4 if near else 3,
        )
    for j in range(n):
        t = (j + 0.5) / n
        a = j * 2.399963
        o = Vector((math.cos(a), math.sin(a), 0))
        p = o * reach * 0.18 + Vector((0, 0, height * (0.10 + 0.66 * t)))
        d = (o * (1 - 0.72 * t) + Vector((0, 0, 0.15 + 0.9 * t))).normalized()
        length = size * (1 if near else 1.35) * rnd.uniform(0.85, 1.15)
        right = d.cross(o * 0.5 + Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), 1))).normalized()
        q = p + d * length * 0.55
        ribbon(B, field, [p, q, q + (d + Vector((0, 0, -0.45))).normalized() * length * 0.5], right, [length] * 3, light)
    return B


def tea(seed, lod):
    """Four metres of a tea garden: three clipped hedges, flat on top."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    n = 5 if near else 3
    for row in (-1.45, 0, 1.45):
        for k in range(n):
            x = -2.0 + 4.0 * (k + 0.5) / n
            w = 4.0 / n * 1.35
            for a, z, ln in ((0, 0.10, 0.80), (math.pi, 0.10, 0.80)):
                o = Vector((0, math.cos(a), 0))
                p = Vector((x + rnd.uniform(-0.1, 0.1), row, z)) + o * 0.46
                ribbon(
                    B,
                    "Tea",
                    [p, p + Vector((0, 0, ln)) + o * 0.06],
                    Vector((1, 0, 0)),
                    [w] * 2,
                    lambda q, o=o: (o * 0.7 + Vector((0, 0, 0.7))).normalized(),
                )
            p = Vector((x, row - 0.60, 0.80 + rnd.uniform(-0.03, 0.03)))
            ribbon(B, "Tea", [p, p + Vector((0, 1.2, rnd.uniform(-0.03, 0.05)))], Vector((1, 0, 0)), [w] * 2, lambda q: Vector((0, 0, 1)))
    return B


def cardamom(seed, lod):
    rnd = random.Random(seed)
    B = Builder()
    n = 5 if lod == 0 else 3
    for j in range(n):
        az = math.pi * j / n + rnd.uniform(-0.2, 0.2)
        right = Vector((math.cos(az), math.sin(az), 0))
        tilt = rnd.uniform(-0.12, 0.12)
        up = (Vector((0, 0, 1)) + right.cross(Vector((0, 0, 1))) * tilt).normalized()
        s = rnd.uniform(2.3, 3.0)
        B.card(Vector((rnd.uniform(-0.15, 0.15), rnd.uniform(-0.15, 0.15), -0.1)), up, right, s, s, Vector((0, 0, 1)))
    return B


def bougainvillea(seed, lod):
    """Long arching shoots from one root, heavy with colour towards their ends, falling over like they do over a wall."""
    rnd = random.Random(seed)
    B = Builder()
    n = 11 if lod == 0 else 7
    segs = 6 if lod == 0 else 3
    for j in range(n):
        az = j * 2.399963 + rnd.uniform(-0.2, 0.2)
        out = Vector((math.cos(az), math.sin(az), 0))
        L = rnd.uniform(2.0, 3.0)
        el = math.radians(rnd.uniform(58, 86))
        pts = [Vector((rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), -0.15))]
        for i in range(segs):
            e = el - math.radians(105) * ((i + 0.5) / segs) ** 1.6
            pts.append(pts[-1] + (out * math.cos(e) + Vector((0, 0, math.sin(e)))) * L / segs)
        B.tube(pts, [0.035 * (1 - 0.75 * i / segs) for i in range(segs + 1)], 4 if lod == 0 else 3)
        for i in range(1, segs + 1):
            for _c in range(2 if lod == 0 else 1):
                size = rnd.uniform(0.75, 1.1) * (1.0 if lod == 0 else 1.45)
                d = (pts[i] - pts[i - 1]).normalized()
                up = (d * 0.6 + out * 0.3 + Vector((rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), rnd.uniform(0, 0.5)))).normalized()
                right = up.cross(Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))).normalized()
                B.card(pts[i] - up * size * 0.45, up, right, size, size, (pts[i] - Vector((0, 0, 0.7))).normalized())
    return B


def croton(seed, lod):
    rnd = random.Random(seed)
    B = Builder()
    n = 7 if lod == 0 else 4
    for j in range(n):
        az = math.pi * j / n + rnd.uniform(-0.2, 0.2)
        right = Vector((math.cos(az), math.sin(az), 0))
        up = (Vector((0, 0, 1)) + right.cross(Vector((0, 0, 1))) * rnd.uniform(-0.35, 0.35)).normalized()
        s = rnd.uniform(0.9, 1.35)
        B.card(Vector((rnd.uniform(-0.22, 0.22), rnd.uniform(-0.22, 0.22), rnd.uniform(-0.06, 0.25))), up, right, s, s, Vector((0, 0, 1)))
    return B


def banana(seed, height, lod):
    """A clump: one tall plant and a sucker or two beside it, each a smooth false stem with a crown of arching leaves."""
    rnd = random.Random(seed)
    B = Builder()
    for x, y, k in ((0, 0, 1.0), (0.75, 0.35, 0.62), (-0.5, 0.7, 0.42)):
        h = height * k * 0.52
        foot = Vector((x, y, -0.2))
        lean = Vector((rnd.uniform(-0.08, 0.08), rnd.uniform(-0.08, 0.08), 0))
        pts = [foot + Vector((0, 0, (h + 0.2) * i / 4)) + lean * h * (i / 4) ** 2 for i in range(5)]
        B.tube(pts, [0.15 * k**0.6 * (1.15 - 0.13 * i) for i in range(5)], 9 if lod == 0 else 5)
        n = 9 if lod == 0 else 6
        fs = 7 if lod == 0 else 4
        for j in range(n):
            az = j * 2.399963 + rnd.uniform(-0.2, 0.2)
            out = Vector((math.cos(az), math.sin(az), 0))
            L = height * k * rnd.uniform(0.50, 0.62)
            el = math.radians(86 - 52 * (j / n))
            p = pts[-1] + Vector((0, 0, -0.05 * j * k))
            line = [p]
            for i in range(fs):
                e = el - math.radians(100) * ((i + 0.5) / fs) ** 1.7
                line.append(line[-1] + (out * math.cos(e) + Vector((0, 0, math.sin(e)))) * L / fs)
            B.strip(line, out.cross(Vector((0, 0, 1))).normalized(), [L * 0.31] * (fs + 1), (out * 0.3 + Vector((0, 0, 1))).normalized())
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
    print(f"TREE {name}: {len(ob.data.polygons) * 2} tris")
    bpy.data.objects.remove(ob)


bpy.ops.wm.read_factory_settings(use_empty=True)
for lod in (0, 1):
    #                  field, height, reach, clear, crown, limbs, rise of the limbs, sprays on each, size of a spray, trunk
    export(
        tree(11, lod, "Jackfruit", 13.0, 0.40, 0.20, dome, 24, (22, 66), 8, 1.75, 0.27, 0.22, 0, 7),
        f"SM_Tree_Jackfruit_A_{('LOD0', 'Far1')[lod]}",
    )
    export(tree(12, lod, "Mango", 12.0, 0.52, 0.22, dome, 28, (6, 62), 9, 1.9, 0.30, 0.34), f"SM_Tree_Mango_A_{('LOD0', 'Far1')[lod]}")
    export(
        tree(13, lod, "Anjili", 25.0, 0.23, 0.52, dome, 24, (28, 68), 9, 2.2, 0.42, 0.18, crook=0.025),
        f"SM_Tree_Anjili_A_{('LOD0', 'Far1')[lod]}",
    )
    export(
        tree(14, lod, "SilverOak", 19.0, 0.17, 0.28, cone, 26, (32, 60), 5, 1.9, 0.22, 0.15, 8.0, crook=0.02),
        f"SM_Tree_SilverOak_A_{('LOD0', 'Far1')[lod]}",
    )
    export(
        tree(15, lod, "Murikku", 9.5, 0.36, 0.42, flat_, 16, (40, 66), 8, 1.6, 0.17, 0.16, 4.5, crook=0.10),
        f"SM_Tree_Murikku_A_{('LOD0', 'Far1')[lod]}",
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
    export(cardamom(3, lod), f"SM_Shrub_Cardamom_A_{('LOD0', 'Far1')[lod]}")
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
