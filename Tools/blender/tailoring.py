"""Cloth cut from a body's own skin or hung round it, its pictures and its places on her."""

import math
import random

import bmesh
import bpy
import numpy as np
from cloth_pictures import material
from mathutils import Vector


# ------------------------------------------------------------------ garments
class Body:
    """The finished body and what the tailor needs to know of it. It faces -Y; +X is its left."""

    def __init__(self, ob, rig):
        self.ob, self.rig = ob, rig
        self.at = lambda bone: rig.matrix_world @ rig.data.bones["mixamorig:" + bone].head_local
        me = ob.data
        self.co = np.array([ob.matrix_world @ v.co for v in me.vertices])
        names = {g.index: g.name.replace("mixamorig:", "") for g in ob.vertex_groups if g.name.startswith("mixamorig:")}

        def follows(v):
            own = [g for g in v.groups if g.group in names]
            return names[max(own, key=lambda g: g.weight).group] if own else ""

        self.main = [follows(v) for v in me.vertices]
        self.limb = np.array([("Arm" in m or "Hand" in m) for m in self.main])
        self.head = np.array([m in ("Head", "HeadTop_End", "Neck") for m in self.main])
        self.top = self.co[:, 2].max()
        self.hip, self.knee, self.waist, self.neck = (
            self.at("LeftUpLeg").z,
            self.at("LeftLeg").z,
            self.at("Spine").z + 0.02 * self.top,
            self.at("Neck").z,
        )


def outline(points, centre, angles):
    """Distance from the centre to the convex outline of the points, in every direction."""
    p = points[:, :2] - centre
    order = np.lexsort((p[:, 1], p[:, 0]))
    q = p[order]

    def half(seq):
        h = []
        for c in seq:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (c[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (c[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(c)
        return h

    hull = np.array(half(q)[:-1] + half(q[::-1])[:-1])
    r = np.zeros(len(angles))
    for i, a in enumerate(angles):
        d = np.array((math.cos(a), math.sin(a)))
        for k in range(len(hull)):
            a0, b0 = hull[k], hull[(k + 1) % len(hull)]
            e = b0 - a0
            det = d[0] * -e[1] + d[1] * e[0]
            if abs(det) < 1e-12:
                continue
            s = (a0[0] * -e[1] + a0[1] * e[0]) / det
            u = (d[0] * a0[1] - d[1] * a0[0]) / det
            if s > 0 and -1e-6 <= u <= 1 + 1e-6:
                r[i] = max(r[i], s)
    return r


def finish(name, verts, faces, uvs, weights, image, b, smooth=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    layer = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        poly.use_smooth = smooth
        for li, c in zip(poly.loop_indices, uvs[poly.index], strict=False):
            layer.data[li].uv = c
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    me.materials.append(material(name, image))
    groups = {}
    for i, w in enumerate(weights):
        total = sum(w.values())
        for bone, v in w.items():
            if v <= 0.001:
                continue
            g = groups.get(bone) or groups.setdefault(bone, ob.vertex_groups.new(name="mixamorig:" + bone))
            g.add([i], v / total, "REPLACE")
    m = ob.modifiers.new("Armature", "ARMATURE")
    m.object = b.rig
    return ob


def ease(a, b_, x):
    t = min(1.0, max(0.0, (x - a) / (b_ - a)))
    return t * t * (3 - 2 * t)


def ring_of_cloth(co, z, off, centre, ang, prev, zs, chest, k, fall, b, flare, top, hem, folds, phase, pleat, around, verts, legs, weights):
    slab = co[np.abs(co[:, 2] - z) < 0.028]
    r = outline(slab, centre, ang) + off if len(slab) > 6 else prev.copy()
    r = (np.roll(r, 1) + r * 2 + np.roll(r, -1)) / 4
    if prev is not None:
        step = zs[k - 1] - z
        r = np.maximum(r, prev - fall * step) if z < b.hip + 0.12 or chest else np.maximum(r, prev - 1.2 * step)
        r = np.maximum(r, prev + flare * step) if z < b.hip + 0.05 else r
    prev = r.copy()
    t = (top - z) / (top - hem)
    amp = folds[1] * ease(0.12, 0.85, t)
    wave = np.sin(ang * folds[0] + phase[0] + t * 0.7) * 0.6 + np.sin(ang * (folds[0] * 2 + 1) + phase[1]) * 0.4
    rr = r + amp * (wave + 0.5)
    if pleat:
        front = np.exp(-(((np.angle(np.exp(1j * (ang + math.pi / 2 - 0.12)))) / 0.30) ** 2))
        rr += front * (pleat * ease(0.02, 0.3, t) + 0.010 * np.sin(ang * 42) * ease(0.0, 0.2, t))  # the fall of pleats in front
    for i in range(around):
        x, y = centre[0] + math.cos(ang[i]) * rr[i], centre[1] + math.sin(ang[i]) * rr[i]
        x, y = (
            (centre[0] + math.cos(ang[i]) * (r[i] - off + 0.001), centre[1] + math.sin(ang[i]) * (r[i] - off + 0.001)) if k == 0 else (x, y)
        )
        verts.append((x, y, z))
        left = ease(-0.09, 0.09, x)
        leg = legs * ease(b.hip + 0.03, b.hip - 0.26, z) if z < b.hip + 0.03 else 0.0
        low = ease(b.knee + 0.10, b.knee - 0.12, z)
        up = ease(b.waist - 0.02, b.waist + 0.10, z)
        chest_ = ease(b.at("Spine1").z, b.at("Spine2").z + 0.03, z)
        w = {"Hips": (1 - leg) * (1 - up), "Spine": up * (1 - chest_), "Spine2": up * chest_}
        for side, share in (("Left", left), ("Right", 1 - left)):
            w[side + "UpLeg"] = leg * share * (1 - low)
            w[side + "Leg"] = leg * share * low
        weights.append(w)
    return prev


def wrap(
    b,
    name,
    image,
    top,
    hem,
    off=0.014,
    fall=0.10,
    folds=(9, 0.010),
    pleat=0.0,
    seed=1,
    flare=0.0,
    legs=0.82,
    around=72,
    rows=30,
    chest=False,
):
    """A cloth that goes round the body from one height down to another. fall: how fast it may draw in below the hips, in metres per metre;
    flare: how fast it widens."""
    rnd = random.Random(seed)
    ang = np.linspace(0, 2 * math.pi, around, endpoint=False)
    zs = np.linspace(top, hem, rows)
    keep = ~b.limb & ~b.head
    co = b.co[keep]
    centre = co[np.abs(co[:, 2] - b.hip) < 0.05][:, :2].mean(0)
    prev = None
    verts, uvs, faces, weights = [], [], [], []
    phase = [rnd.random() * 6.3 for _ in range(4)]
    for k, z in enumerate(zs):
        prev = ring_of_cloth(
            co, z, off, centre, ang, prev, zs, chest, k, fall, b, flare, top, hem, folds, phase, pleat, around, verts, legs, weights
        )
    girth = 2 * math.pi * prev.mean()
    turns = max(2, round(girth / 0.5))
    for k in range(rows - 1):
        for i in range(around):
            j = (i + 1) % around
            faces.append((k * around + i, (k + 1) * around + i, (k + 1) * around + j, k * around + j))
            u0, u1 = i / around * turns, (i + 1) / around * turns
            v0, v1 = 1 - k / (rows - 1), 1 - (k + 1) / (rows - 1)
            uvs.append(((u0, v0), (u0, v1), (u1, v1), (u1, v0)))
    return finish(name, verts, faces, uvs, weights, image, b)


def round_arm(E, S, p):
    s_ = 1 if p.x > 0 else -1
    s0 = Vector((s_ * S.x, S.y, S.z))
    d = Vector((s_ * (E.x - S.x), E.y - S.y, E.z - S.z)).normalized()
    q = p - s0
    t = q.dot(d)
    r = q - d * t
    side = d.cross(Vector((0, 1, 0))).normalized()
    return math.atan2(r.dot(side), r.y), t


def stand_off(bm, mw, off, puff, smooth):
    normals = {v: v.normal.copy() for v in bm.verts}
    scale = 1 / mw.to_scale().x
    for v in bm.verts:
        v.co += normals[v] * (off + puff) * scale
    rim = {v for v in bm.verts if v.is_boundary}
    for _ in range(smooth):
        bmesh.ops.smooth_vert(
            bm, verts=[v for v in bm.verts if v not in rim], factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True
        )
    # The rims follow the edges of the skin's faces and are ragged; evened out along themselves without drawing the opening together.
    beside = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in rim}
    beside = {v: n for v, n in beside.items() if len(n) == 2}
    for step in [0.5, -0.52] * 10:
        to = {v: v.co + ((n[0].co + n[1].co) * 0.5 - v.co) * step for v, n in beside.items()}
        [setattr(v, "co", c) for v, c in to.items()]
    for _ in range(2):
        bmesh.ops.smooth_vert(
            bm,
            verts=[v for v in bm.verts if v not in rim and any(e.other_vert(v) in rim for e in v.link_edges)],
            factor=0.5,
            use_axis_x=True,
            use_axis_y=True,
            use_axis_z=True,
        )


def lay_the_cloth(me, b, pts, low, high):
    layer = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    for other in [loop for loop in me.uv_layers if loop != layer]:
        me.uv_layers.remove(other)
    # The picture goes round her and up her. A sleeve is cut from the same cloth and sewn on: its picture goes round the arm and along
    # it, at the same size. (Laid round the body's upright line, as the rest is, a print smeared into stripes along the sleeve.)
    S, E = b.at("LeftArm"), b.at("LeftForeArm")

    def on_sleeve(c):
        return abs(c.x) > S.x - 0.005 and c.z > E.z - 0.10

    for poly in me.polygons:
        poly.use_smooth = True
        centre = sum((pts[i] for i in poly.vertices), Vector()) / len(poly.vertices)
        if on_sleeve(centre):
            a = [round_arm(E, S, pts[i]) for i in poly.vertices]
            angs = [x[0] for x in a]
            angs = [x + 2 * math.pi if x < 0 and max(angs) - min(angs) > math.pi else x for x in angs]
            for li, ang, (_, t) in zip(poly.loop_indices, angs, a, strict=False):
                layer.data[li].uv = (ang / (2 * math.pi) * 0.67, (S.z - low - t) / (high - low))
            continue
        a = [math.atan2(pts[i].y, pts[i].x) for i in poly.vertices]
        a = [x + 2 * math.pi if x < 0 and max(a) - min(a) > math.pi else x for x in a]
        for li, i, ang in zip(poly.loop_indices, poly.vertices, a, strict=False):
            layer.data[li].uv = (ang / (2 * math.pi) * 2, (pts[i].z - low) / (high - low))


def sew(b, name, image, inside, off=0.010, smooth=6, cuts=(), low=None, high=None, puff=0.0):
    """The part of the body's surface for which inside(vertex position, bone) holds, moved outwards and smoothed. cuts: planes (point,
    normal) that trim the hems straight."""
    ob = b.ob.copy()
    ob.data = b.ob.data.copy()
    bpy.context.collection.objects.link(ob)
    ob.name = name
    for m in list(ob.modifiers):
        if m.type != "ARMATURE":
            ob.modifiers.remove(m)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    mw = ob.matrix_world
    good = {v for v in bm.verts if inside(mw @ v.co, b.main[v.index])}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(v in good for v in f.verts)], context="FACES")
    for point, normal in cuts:
        near = list(list(bm.verts) + list(bm.edges) + list(bm.faces))
        inv = mw.inverted()
        bmesh.ops.bisect_plane(
            bm, geom=near, plane_co=inv @ Vector(point), plane_no=(inv.to_3x3() @ Vector(normal)).normalized(), clear_outer=True
        )
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.normal_update()
    stand_off(bm, mw, off, puff, smooth)
    bm.to_mesh(ob.data)
    bm.free()
    me = ob.data
    pts = [mw @ v.co for v in me.vertices]
    low = min(p.z for p in pts) if low is None else low
    high = max(p.z for p in pts) if high is None else high
    lay_the_cloth(me, b, pts, low, high)
    me.materials.clear()
    me.materials.append(material(name, image))
    for poly in me.polygons:
        poly.material_index = 0
    return ob


def drape(b, name, image, x0, x1, front, back, off=0.022, columns=9, seed=2, end_behind=False):
    """A long cloth over the left shoulder: it hangs from the shoulder in front down to one height and behind down to another (None: only
    that side)."""
    keep = ~b.head & np.array([not ("ForeArm" in m or "Hand" in m) for m in b.main]) & (b.co[:, 2] < b.neck + 0.012)
    co = b.co[keep]
    rnd = random.Random(seed)
    phase = rnd.random() * 6
    grid = []

    def edge(x, z, sign):
        near = co[(np.abs(co[:, 0] - x) < 0.030) & (np.abs(co[:, 2] - z) < 0.030)]
        return (near[:, 1].max() if sign > 0 else near[:, 1].min()) if len(near) else None

    for i in range(columns):
        x = x0 + (x1 - x0) * i / (columns - 1)
        column = co[np.abs(co[:, 0] - x) < 0.030]
        ridge = column[np.argmax(column[:, 2])]
        top = (x, ridge[1], ridge[2] + off)
        fold = 0.007 * math.sin(i * 2.3 + phase)
        line = [top]

        def side(sign, low, ridge=ridge, x=x, fold=fold):
            out, y, zs = [], None, np.linspace(ridge[2] - 0.025, low, 22)
            for k, z in enumerate(zs):
                e = edge(x, z, sign)
                step = zs[0] - zs[1]
                want = None if e is None else e + sign * (off + fold * min(1, k / 6))
                if y is None:
                    y = want if want is not None else ridge[1] + sign * 0.05
                else:
                    y = y - sign * step * 0.06 if want is None else (max(want, y - step * 0.10) if sign > 0 else min(want, y + step * 0.10))
                out.append((x, y, z))
            return out

        grid.append((side(-1, front)[::-1] if front is not None else []) + line + (side(1, back) if back is not None else []))
    rows = len(grid[0])
    long_ = [0.0]
    for k in range(1, rows):
        long_.append(long_[-1] + math.dist(grid[4][k], grid[4][k - 1]))
    for _ in range(2):
        for i in range(columns):
            grid[i] = (
                [grid[i][0]]
                + [tuple((grid[i][k - 1][c] + 2 * grid[i][k][c] + grid[i][k + 1][c]) / 4 for c in range(3)) for k in range(1, rows - 1)]
                + [grid[i][-1]]
            )
    verts = [grid[i][k] for k in range(rows) for i in range(columns)]
    faces = [
        (k * columns + i, k * columns + i + 1, (k + 1) * columns + i + 1, (k + 1) * columns + i)
        for k in range(rows - 1)
        for i in range(columns - 1)
    ]
    uvs = [[((q % columns) / (columns - 1) * 0.45, long_[q // columns] / long_[-1]) for q in f] for f in faces]
    if front is None or end_behind:
        uvs = [[(u, 1 - v) for u, v in f] for f in uvs]
    s2, s1 = b.at("Spine2").z, b.at("Spine").z
    weights = [{"Spine2": ease(s1, s2, z), "Hips": (1 - ease(s1, s2, z)) * 0.7, "Spine": (1 - ease(s1, s2, z)) * 0.3} for _, _, z in verts]
    return finish(name, verts, faces, uvs, weights, image, b)


def points(body):
    return np.array([body.matrix_world @ v.co for v in body.data.vertices])
