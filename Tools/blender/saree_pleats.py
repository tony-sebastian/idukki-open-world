"""The saree's first round and its pleats."""

import math

import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from poses import smooth
from wearing import new_object

WIDE = 1.10  # metres of cloth from border to border


def curve(points):
    """A smooth line through (place, value) pairs, the places growing and well apart."""
    x, y = np.array(points, float).T
    assert (np.diff(x) > 0.004 * (x[-1] - x[0])).all(), points
    slope = np.gradient(y, x)

    def at(q):
        q = float(np.clip(q, x[0], x[-1]))
        i = min(int(np.searchsorted(x, q, side="right")) - 1, len(x) - 2)
        h = x[i + 1] - x[i]
        t = (q - x[i]) / h
        return (
            (2 * t**3 - 3 * t**2 + 1) * y[i]
            + (t**3 - 2 * t**2 + t) * h * slope[i]
            + (-2 * t**3 + 3 * t**2) * y[i + 1]
            + (t**3 - t**2) * h * slope[i + 1]
        )

    return at


class Outline:
    """How far what she has on stands from her middle line, at each height and in each direction, evened so that cloth laid on it has no
    corners."""

    def __init__(self, obs, cy, low, top, step=0.01, ways=180, even=3):
        points, faces = [], []
        for o in obs:
            n = len(points)
            points += [o.matrix_world @ v.co for v in o.data.vertices]
            faces += [tuple(i + n for i in p.vertices) for p in o.data.polygons]
        tree = BVHTree.FromPolygons(points, faces)
        self.cy, self.zs, self.ways = cy, np.arange(low, top + step, step), ways
        R = np.zeros((len(self.zs), ways))
        for k, z in enumerate(self.zs):
            for i in range(ways):
                a = math.radians(i * 360 / ways)
                d = Vector((math.sin(a), -math.cos(a), 0))
                hit = tree.ray_cast(Vector((0, cy, z)) + d * 0.6, -d, 0.6)[0]
                R[k, i] = 0.0 if hit is None else math.hypot(hit.x, hit.y - cy)
        for k in range(1, len(R)):
            R[k] = np.where(R[k] > 0, R[k], R[k - 1])
        for k in range(len(R) - 2, -1, -1):
            R[k] = np.where(R[k] > 0, R[k], R[k + 1])
        soft = R.copy()
        for _ in range(even):
            soft = np.maximum(R, 0.25 * np.roll(soft, 1, 1) + 0.5 * soft + 0.25 * np.roll(soft, -1, 1))
            soft[1:-1] = np.maximum(R[1:-1], 0.25 * soft[:-2] + 0.5 * soft[1:-1] + 0.25 * soft[2:])
        self.r = soft

    def at(self, z, deg):
        k = float(np.clip((z - self.zs[0]) / (self.zs[1] - self.zs[0]), 0, len(self.zs) - 1.001))
        k0 = int(k)
        f = k - k0
        w = (deg % 360) / 360 * self.ways
        i0 = int(w) % self.ways
        i1 = (i0 + 1) % self.ways
        g = w - int(w)

        def row(q):
            return self.r[q][i0] * (1 - g) + self.r[q][i1] * g

        return row(k0) * (1 - f) + row(k0 + 1) * f

    def put(self, z, deg, off):
        r = self.at(z, deg) + off
        a = math.radians(deg)
        return (r * math.sin(a), self.cy - r * math.cos(a), z)


def sheet(rows, uvs, name, image):
    """A cloth given as lines across it (each from its lower edge to its upper). Its outer side faces out where the lines go on to her
    left."""
    n, m = len(rows), len(rows[0])
    verts = [p for r in rows for p in r]
    faces = [(j * m + i, (j + 1) * m + i, (j + 1) * m + i + 1, j * m + i + 1) for j in range(n - 1) for i in range(m - 1)]
    ob = new_object(name, verts, faces, [t for r in uvs for t in r])
    ob.data.materials.append(image)
    return ob


def first_round(pav, floor, hem, tie, image):
    rows, uvs, along = [], [], 0.0
    rng = np.random.default_rng(5)
    ph = rng.uniform(0, 6.28, 3)
    zs = np.linspace(hem, tie + 0.004, 24)
    for deg in np.arange(-34, 358.1, 5.2):
        fold = 0.6 * math.sin(math.radians(deg) * 9 + ph[0]) + 0.4 * math.sin(math.radians(deg) * 5 + ph[1])
        rows.append([pav.put(z, deg, 0.0055 + (0.0045 + 0.0045 * fold) * float(smooth(tie - 0.12, hem, z))) for z in zs])
        uvs.append([(along / 0.5, (z - hem) / WIDE) for z in zs])
        along += math.radians(5.2) * 0.17
    return sheet(rows, uvs, "Clothes", image), along


def pleat_end(z, hem, tie, count=6):
    """How far round to her left the pleats reach at a height, in degrees: a hand's width at her waist, fanned out at the floor."""
    return 10.0 + 30.0 * float(smooth(tie + 0.02, hem, z)) ** 0.8


def pleats(under, hem, tie, image, along, count=6):
    """Folded one on another at the navel and tucked in there: each lies over the next to her left, a finger apart at her waist, a hand
    apart at the floor.
    Across, every pleat goes to its edge on her left, turns under and comes back to where the next begins."""
    zs = np.linspace(hem + 0.003, tie + 0.010, 32)
    rows, uvs = [], []
    begin = -24.0
    line = []
    for k in range(count):
        line += [
            (k, 0.0, 1.0),
            (k, 0.35, 1.0),
            (k, 0.7, 1.0),
            (k, 1.0, 1.0),
            (k, 1.04, 0.45),
            (k, 0.72, 0.0),
        ]  # (which pleat, how far to its edge, on top or turned under)
    for k, part, top in line:
        pts = []
        for z in zs:
            f = float(smooth(tie + 0.02, hem, z))
            end = pleat_end(z, hem, tie)
            step = (end - begin * (1 - 0.25 * f)) / (count + 0.6)
            first = begin * (1 - 0.25 * f) + k * step
            deg = first + part * step * 1.6
            stack = (count - k) * (0.0013 + 0.0004 * f)
            bend = 0.004 * f * math.sin(math.pi * min(part, 1.0))
            pts.append(under.put(z, deg, 0.003 + stack + top * (0.0022 + 0.0045 * f) + bend * top))
        rows.append(pts)
        uvs.append([(along / 0.5, (z - hem) / WIDE) for z in zs])
        along += 0.03
    return sheet(rows, uvs, "Clothes", image), along


def solid(outline, low, top, name="Solid"):
    """What is under the last pass below her waist, as one closed block for the form to be drawn over."""
    zs = np.arange(low, top + 0.001, 0.012)
    n = 120
    verts = [outline.put(z, i * 360 / n, 0.0) for z in zs for i in range(n)] + [(0, outline.cy, zs[0]), (0, outline.cy, zs[-1])]
    m = len(zs)
    a, b = len(verts) - 2, len(verts) - 1
    faces = (
        [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(m - 1) for i in range(n)]
        + [((i + 1) % n, i, a) for i in range(n)]
        + [((m - 1) * n + i, (m - 1) * n + (i + 1) % n, b) for i in range(n)]
    )
    ob = new_object(name, verts, faces)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob
