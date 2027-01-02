"""What trees are built of: trunks, ribbons of leaves, lumps, and the shapes of crowns."""

import json
import math
import sys
from functools import partial
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

OUT, SHEET = sys.argv[sys.argv.index("--") + 1 :][:2]
FIELD = json.loads(Path(SHEET).read_text(encoding="utf-8"))


def joints(parts, count):
    """For every point its joint as Unity sees it (x and z; height) and the number of its part: two spare pairs of picture coordinates."""
    ends = [first for first, _, _ in parts[1:]] + [count]
    flat, rest = [(0.0, 0.0)] * count, [(0.0, 0.0)] * count
    for (first, number, (x, y, z)), end in zip(parts, ends, strict=True):
        flat[first:end] = [(-x, -y)] * (end - first)
        rest[first:end] = [(z, float(number))] * (end - first)
    return flat, rest


class Builder:
    def __init__(self):
        self.v, self.f, self.uv, self.mat, self.nrm = [], [], [], [], []
        self.parts = []  # (first point, number, joint) of each part of a tree, in the order they were made

    def part(self, number, joint=(0, 0, 0)):
        """What is made from here on belongs to this part: 1 the trunk, 2 and up its limbs, each turning at its joint
        (IdukkiTreeShape.hlsl)."""
        self.parts.append((len(self.v), number, tuple(joint)))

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
        for name_, pairs in zip(("Joint", "Limb"), joints(self.parts, len(self.v)), strict=True) if self.parts else ():
            layer = me.uv_layers.new(name=name_)
            for loop in me.loops:
                layer.data[loop.index].uv = pairs[loop.vertex_index]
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


def lump(B, at, r, h, spot=("PepperLeaves", 0.85, 0.6)):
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


def light(R, heart, squash, p):
    n = p - heart
    n.z = n.z / squash + R * 0.22
    return n.normalized()


def spray(B, R, droop, field, heart, near, rnd, squash, p, d, length, flat=0.52):
    n = light(R, heart, squash, p + d * length * 0.5)
    d = (
        d - n * d.dot(n) * rnd.uniform(0.25, 0.7) + Vector((rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25), rnd.uniform(-0.15, 0.2)))
    ).normalized()
    face = (n * flat + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * (1 - flat)).normalized()
    right = d.cross(face).normalized()
    k = 3 if near else 1
    line, q = [p - d * length * 0.12], d
    for _i in range(k):
        line.append(line[-1] + q * length / k)
        q = (q + Vector((0, 0, -droop * 2 / k)) - n * 0.10).normalized()
    ribbon(B, field, line, right, [length * 1.0] * (k + 1), partial(light, R, heart, squash))


def at(pts, segs, top, h):
    along = max(0.0, min(0.999, (h + 0.5) / (top + 0.5))) * segs
    k = min(int(along), segs - 1)
    return pts[k].lerp(pts[k + 1], along - k)
