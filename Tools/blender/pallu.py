"""The end of the saree over her shoulder and down her back."""

import math

import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from poses import smooth
from wearing import new_object


def top(mx, sz, which, x, y, start):  # how high a cloth lies at a place on her shoulder; beyond its border, as at its border
    for k in range(13):
        hit = which.ray_cast(Vector((x + (mx - x) * k / 12, y, start)), Vector((0, 0, -1)), 0.2)[0]
        if hit is not None:
            return hit.z
    return sz


def behind(cy, x, z, which, other):
    hit = which.ray_cast(Vector((x, cy + 0.6, z)), Vector((0, -1, 0)), 0.75)[0]
    return hit.y if hit is not None else other


def one_line(folds, s, zs, hand, sz, end, foot, mx, over, cloth, inner, along, back, cy, tree, rows, uvs):
    k = min(int(s * folds), folds - 1)
    q = s * folds - k
    pts, tx = [], []
    for n, z in enumerate(zs):
        f = float(smooth(end, foot, z))
        w = hand * (1.0 + 1.05 * f)
        hang = z + f**3 * (0.045 * (s - 0.5) + 0.004 * math.sin(math.pi * 2 * q))
        x = mx + w - 2 * w * ((k + (q / 0.78 if q < 0.78 else 1.0 - (q - 0.78) / 0.22 * 0.35)) / folds) * 1.0
        if n == 0:
            shoulder = sz
        # Its first rows go forward under the cloth over her shoulder, the next turn over the crest with it, and then it falls.
        if n < 4:
            lie = over - 0.002 - (z - end)
            hang = top(mx, sz, cloth, x, lie, sz + 0.12) - 0.003
        elif n < 8:
            lie = over + end - z
            hang = shoulder = top(mx, sz, inner, x, lie, top(mx, sz, cloth, x, over - 0.004, sz + 0.12) + 0.02) + 0.005
        else:
            near_ = float(smooth(end - 0.17, end - 0.034, z))
            hang += near_ * (shoulder - (end - 0.024))
            lie = back[n] * (1 - near_) + near_ * max(behind(cy, x, hang, tree, over + 0.024), over + 0.026)
        lift = (
            (0.0035 + 0.0125 * f)
            * float(smooth(end + 0.004, end - 0.03, z))
            * (float(smooth(0, 0.78, q)) if q < 0.78 else 1 - (q - 0.78) / 0.22)
        )
        sway = 0.012 * f * math.sin(6.3 * s + 1.1)
        pts.append((x + 0.010 * f * math.sin(3 * z), lie + (0.0093 + lift if n > 7 else 0.0) + sway, hang + (lift if 3 < n < 8 else 0.0)))
        tx.append(
            (
                (along + (sz + 0.03 - z)) / 0.5,
                min(max(s, 0.03), 0.97)
                if z - foot > 0.13
                else min(max(s, 0.03), 0.5, (z - foot) / 0.13 * 0.10 + 0.002)
                if s < 0.5
                else max(s if s < 0.97 else 0.97, 0.5, 1 - ((z - foot) / 0.13 * 0.10 + 0.002)),
            )
        )
    rows.append(pts)
    uvs.append(tx)


def line_of_her_back(near, zs, tree, end, mx, cy):
    back = []
    points, faces = [], []
    for o in near:
        n = len(points)
        points += [o.matrix_world @ v.co for v in o.data.vertices]
        faces += [tuple(i + n for i in p.vertices) for p in o.data.polygons]
    inner = BVHTree.FromPolygons(points, faces)  # (above the end of the last pass it lies under it)
    for z in zs:  # it hangs from her shoulder blade straight down, touching her seat
        hits = [
            (inner if z > end else tree).ray_cast(Vector((mx + dx, cy + 0.6, z)), Vector((0, -1, 0)), 0.75)[0] for dx in (-0.05, 0.0, 0.05)
        ]
        back.append(max([h.y for h in hits if h is not None], default=None) if any(h is not None for h in hits) else None)
    for k in range(len(back)):
        back[k] = back[k] if back[k] is not None else back[k - 1] if k else cy + 0.05
    for k in range(1, len(back)):
        back[k] = max(back[k], back[k - 1] - 0.0025 if zs[k] < end else back[k])
    for _ in range(6):
        back = [back[0]] + [max(back[k], (back[k - 1] + back[k + 1]) / 2) for k in range(1, len(back) - 1)] + [back[-1]]
    return back, inner


def pallu(man, worn, near, cy, floor, tie, image, along, where):
    """Down her back from the shoulder to below her knee: the folds pinned on the shoulder, hanging, sliding out a little from under one
    another."""
    mx, hand, end, sz, over = where
    points, faces = [], []
    for o in worn:
        n = len(points)
        points += [o.matrix_world @ v.co for v in o.data.vertices]
        faces += [tuple(i + n for i in p.vertices) for p in o.data.polygons]
    tree = BVHTree.FromPolygons(points, faces)
    foot = man.knee - 0.06
    zs = np.concatenate(
        [
            np.linspace(end + 0.018, end, 4),
            np.linspace(end - 0.006, end - 0.024, 4),
            np.linspace(end - 0.034, end - 0.11, 8),
            np.linspace(end - 0.14, foot, 22),
        ]
    )
    folds, per = 7, 8
    back, inner = line_of_her_back(near, zs, tree, end, mx, cy)
    rows, uvs = [], []
    far = np.linspace(0, 1, folds * per + 1)
    last = worn[-1]
    cloth = BVHTree.FromPolygons([last.matrix_world @ v.co for v in last.data.vertices], [tuple(p.vertices) for p in last.data.polygons])

    for s in far:
        one_line(folds, s, zs, hand, sz, end, foot, mx, over, cloth, inner, along, back, cy, tree, rows, uvs)
    m = len(zs)
    verts = [p for r in rows for p in r]
    faces = [(j * m + i, j * m + i + 1, (j + 1) * m + i + 1, (j + 1) * m + i) for j in range(len(rows) - 1) for i in range(m - 1)]
    ob = new_object("Clothes", verts, faces, [t for r in uvs for t in r])
    ob.data.materials.append(image)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.normal_update()
    if sum(f.normal.y * f.calc_area() for f in bm.faces) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.to_mesh(ob.data)
    bm.free()
    return ob
