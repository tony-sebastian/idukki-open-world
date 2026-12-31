"""The people of the hills: men and women, young and old, and children, dressed as they really dress here. One FBX and its textures for
each.

Run:  blender -b --python Tools/blender/make_people.py   (Blender 4.2 LTS with MPFB2, see docs/CHARACTERS.md) -- <mpfb user dir> <out dir>
[names, comma separated] [preview folder]

Bodies, skins, hair and some shirts are MakeHuman's (CC0). What MakeHuman does not have is made here from each body itself: the mundu and
lungi, saree, set-mundu, churidar,
nightie, school uniform, the towel on the shoulder and rubber slippers. A wrapped garment hangs from the widest line above it and falls in
folds; a sewn one is the body's own
surface, moved outwards and smoothed. Weights come from the body (sewn) or from the nearer leg (wrapped). All use the one skeleton, so every
movement plays on every body.
"""

import json
import math
import os
import random
import sys
from pathlib import Path

import addon_utils
import bmesh
import bpy
import numpy as np
from mathutils import Vector

# The tailoring below (cloth, Body, wrap, sew, drape, slippers, hide, dress, deliver, PEOPLE) is also used by make_man.py for people who
# stand on the library's body: it imports this file, and then nothing of MakeHuman is touched.
MAIN = __name__ == "__main__"
USER = OUT = ONLY = PREVIEW = DATA = TARGETS = None
if MAIN:
    args = sys.argv[sys.argv.index("--") + 1 :]
    USER, OUT = os.path.abspath(args[0]), os.path.abspath(args[1])
    ONLY = args[2].split(",") if len(args) > 2 and args[2] else None
    PREVIEW = os.path.abspath(args[3]) if len(args) > 3 else None
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import face_keys

    DATA = os.path.join(USER, "data")
    addon_utils.enable("bl_ext.user_default.mpfb", default_set=True)
    import bl_ext.user_default.mpfb as package
    from bl_ext.user_default.mpfb.services.humanservice import HumanService
    from bl_ext.user_default.mpfb.services.targetservice import TargetService

    TARGETS = os.path.join(os.path.dirname(package.__file__), "data", "targets")


# ------------------------------------------------------------------ cloth: pictures that repeat sideways every half metre and run once from
# hem (bottom) to top
def cloth(name, ground, border=None, pattern=None, seed=1, w=512, h=1024):
    """border: [(height above the hem 0..1, thickness, colour)]; pattern: ('checks'|'stripes'|'flowers'|'dots', colour, colour2)."""
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    up = 1 - (y + 0.5) / h
    a = np.ones((h, w, 3), np.float32) * np.array(ground, np.float32)
    u = x / w
    if pattern:
        kind, c1, c2 = pattern
        c1, c2 = np.array(c1, np.float32), np.array(c2, np.float32)
        if kind == "checks":
            for period, thick, c in ((8, 0.30, c1), (8, 0.07, c2)):
                on = (((u * period) % 1) < thick).astype(np.float32) * 0.55 + (((up * period * 2) % 1) < thick).astype(np.float32) * 0.55
                a = a * (1 - on[..., None].clip(0, 0.9)) + c * on[..., None].clip(0, 0.9)
        elif kind == "stripes":
            on = (((u * 14) % 1) < 0.22)[..., None]
            a = np.where(on, c1, a)
            on = (((u * 14 + 0.5) % 1) < 0.06)[..., None]
            a = np.where(on, c2, a)
        elif kind in ("flowers", "dots"):
            r0 = random.Random(seed)
            n = 70 if kind == "flowers" else 160
            for _ in range(n):
                cx, cy, r = r0.random() * w, r0.random() * h, (r0.uniform(16, 34) if kind == "flowers" else r0.uniform(5, 8))
                c = c1 if r0.random() < 0.6 else c2
                turn = r0.random() * 6.3
                for ox in (-w, 0, w):
                    x0, x1, y0, y1 = int(max(0, cx + ox - r)), int(min(w, cx + ox + r)), int(max(0, cy - r)), int(min(h, cy + r))
                    if x1 <= x0 or y1 <= y0:
                        continue
                    dx, dy = x[y0:y1, x0:x1] - cx - ox, y[y0:y1, x0:x1] - cy
                    d = np.hypot(dx, dy) / r
                    petals = 0.62 + 0.38 * np.cos(5 * np.arctan2(dy, dx) + turn) if kind == "flowers" else 1.0
                    on = (d < petals)[..., None]
                    part = a[y0:y1, x0:x1]
                    a[y0:y1, x0:x1] = np.where(on, c * (0.82 + 0.18 * d[..., None]), part)
                    if kind == "flowers":
                        a[y0:y1, x0:x1] = np.where((d < 0.2)[..., None], np.array((0.98, 0.85, 0.3)), a[y0:y1, x0:x1])
    for low, thick, c in border or []:
        a = np.where(((up >= low) & (up < low + thick))[..., None], np.array(c, np.float32), a)
    weave = 0.955 + 0.045 * np.sin(x * math.pi) * np.sin(y * math.pi / 2) + rng.normal(0, 0.012, (h, w))
    a *= weave[..., None]
    img = bpy.data.images.new(name, w, h)
    px = np.ones((h, w, 4), np.float32)
    px[..., :3] = np.clip(a, 0, 1)[::-1]
    img.pixels.foreach_set(px.ravel())
    return img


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


def material(name, image, alpha=False):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n = m.node_tree.nodes
    t = n.new("ShaderNodeTexImage")
    t.image = image
    m.node_tree.links.new(t.outputs["Color"], n["Principled BSDF"].inputs["Base Color"])
    n["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    return m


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
                (centre[0] + math.cos(ang[i]) * (r[i] - off + 0.001), centre[1] + math.sin(ang[i]) * (r[i] - off + 0.001))
                if k == 0
                else (x, y)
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
    bm.to_mesh(ob.data)
    bm.free()
    me = ob.data
    pts = [mw @ v.co for v in me.vertices]
    low = min(p.z for p in pts) if low is None else low
    high = max(p.z for p in pts) if high is None else high
    layer = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    for other in [loop for loop in me.uv_layers if loop != layer]:
        me.uv_layers.remove(other)
    # The picture goes round her and up her. A sleeve is cut from the same cloth and sewn on: its picture goes round the arm and along
    # it, at the same size. (Laid round the body's upright line, as the rest is, a print smeared into stripes along the sleeve.)
    S, E = b.at("LeftArm"), b.at("LeftForeArm")

    def on_sleeve(c):
        return abs(c.x) > S.x - 0.005 and c.z > E.z - 0.10

    def round_arm(p):
        s_ = 1 if p.x > 0 else -1
        s0 = Vector((s_ * S.x, S.y, S.z))
        d = Vector((s_ * (E.x - S.x), E.y - S.y, E.z - S.z)).normalized()
        q = p - s0
        t = q.dot(d)
        r = q - d * t
        side = d.cross(Vector((0, 1, 0))).normalized()
        return math.atan2(r.dot(side), r.y), t

    for poly in me.polygons:
        poly.use_smooth = True
        centre = sum((pts[i] for i in poly.vertices), Vector()) / len(poly.vertices)
        if on_sleeve(centre):
            a = [round_arm(pts[i]) for i in poly.vertices]
            angs = [x[0] for x in a]
            angs = [x + 2 * math.pi if x < 0 and max(angs) - min(angs) > math.pi else x for x in angs]
            for li, ang, (_, t) in zip(poly.loop_indices, angs, a, strict=False):
                layer.data[li].uv = (ang / (2 * math.pi) * 0.67, (S.z - low - t) / (high - low))
            continue
        a = [math.atan2(pts[i].y, pts[i].x) for i in poly.vertices]
        a = [x + 2 * math.pi if x < 0 and max(a) - min(a) > math.pi else x for x in a]
        for li, i, ang in zip(poly.loop_indices, poly.vertices, a, strict=False):
            layer.data[li].uv = (ang / (2 * math.pi) * 2, (pts[i].z - low) / (high - low))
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


def foot_top(b, side, floor):
    """How high the upper side of a foot is at a place: the first skin met from above, below the ankle."""
    from mathutils.bvhtree import BVHTree

    mine = [m.startswith(side) and ("Foot" in m or "Toe" in m) for m in b.main]
    faces = [tuple(p.vertices) for p in b.ob.data.polygons if all(mine[i] for i in p.vertices)]
    tree = BVHTree.FromPolygons([Vector(q) for q in b.co], faces)
    lid = b.at(side + "Foot").z + 0.03

    def top(x, y):
        hit = tree.ray_cast(Vector((x, y, lid)), Vector((0, 0, -1)), 0.3)[0]
        return hit.z if hit is not None else floor + 0.004

    return top


def slippers(b, colour, strap):
    """Rubber slippers: a sole cut to the foot and a strap from between the toes to both sides."""
    made = []
    img = cloth("T_rubber", colour)
    img2 = cloth("T_strap", strap)
    for side in ("Left", "Right"):
        pick = np.array([m.startswith(side) and ("Foot" in m or "Toe" in m) for m in b.main]) & (b.co[:, 2] < b.at(side + "Foot").z * 0.45)
        foot = b.co[pick]
        floor = foot[:, 2].min()
        c = foot[:, :2].mean(0)
        ang = np.linspace(0, 2 * math.pi, 28, endpoint=False)
        r = outline(foot, c, ang) + 0.005
        toe = b.at(side + "ToeBase").y
        verts = [(c[0] + math.cos(a) * d, c[1] + math.sin(a) * d, floor + z) for z in (-0.016, 0.001) for a, d in zip(ang, r, strict=False)]
        n = 28
        faces = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        uvs = [[(0.1, 0.5)] * len(f) for f in faces]

        def weigh(y, side=side, toe=toe):
            return {side + "Foot": ease(toe - 0.01, toe + 0.03, y), side + "ToeBase": 1 - ease(toe - 0.01, toe + 0.03, y)}

        made.append(finish("Shoes", verts, faces, uvs, [weigh(v[1]) for v in verts], img, b, False))
        s = 1 if side == "Left" else -1
        front = foot[:, 1].min()
        fork = Vector((c[0] - s * 0.012, front + 0.052, floor + 0.002))
        top = foot_top(b, side, floor)
        for edge in (-1, 1):
            sv, sf = [], []
            end = Vector((c[0] + edge * (abs(foot[:, 0] - c[0]).max() - 0.004), front + 0.150, floor + 0.004))
            # The strap lies on the foot: looked for from above at every place, then evened (point by point it went up and down like a saw).
            way = [(fork.x + (end.x - fork.x) * (i / 8) ** 0.8, fork.y + (end.y - fork.y) * i / 8) for i in range(9)]
            high = [top(x, y) for x, y in way]
            for _ in range(2):
                high = [high[0]] + [max(high[i], (high[i - 1] + high[i + 1]) / 2) for i in range(1, 8)] + [high[8]]
            for _ in range(2):
                high = [high[0]] + [max(high[i], 0.25 * high[i - 1] + 0.5 * high[i] + 0.25 * high[i + 1]) for i in range(1, 8)] + [high[8]]
            line = [(x, y, h + 0.003 if 0 < i < 8 else floor + 0.004) for i, ((x, y), h) in enumerate(zip(way, high, strict=False))]
            for i in range(9):
                x, y, z = line[i]
                d = 0.0065
                sv += [(x - d, y + d * 0.6, z), (x + d, y - d * 0.6, z), (x, y, z + 0.005)]
                if i:
                    o = (i - 1) * 3
                    sf += [(o, o + 3, o + 5, o + 2), (o + 2, o + 5, o + 4, o + 1), (o + 1, o + 4, o + 3, o)]
            made.append(finish("Shoes", sv, sf, [[(0.5, 0.5)] * 4 for _ in sf], [weigh(v[1]) for v in sv], img2, b, False))
    return made


def hide(b, gone):
    """Takes away skin that cloth covers, so that it cannot show through in movement."""
    bm = bmesh.new()
    bm.from_mesh(b.ob.data)
    bm.verts.ensure_lookup_table()
    mw = b.ob.matrix_world
    dead = {v for v in bm.verts if gone(mw @ v.co, b.main[v.index])}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(v in dead for v in f.verts)], context="FACES")
    bm.to_mesh(b.ob.data)
    bm.free()


def island(ob, upper):
    """Keeps the shirt (upper) or the trousers of a MakeHuman suit, whose two halves are separate pieces of one mesh."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    left = set(bm.verts)
    pieces = []
    while left:
        stack = [left.pop()]
        piece = set(stack)
        while stack:
            for e in stack.pop().link_edges:
                for v in e.verts:
                    if v in left:
                        left.discard(v)
                        piece.add(v)
                        stack.append(v)
        pieces.append(piece)
    mw = ob.matrix_world

    def mid(p):
        return sum((mw @ v.co).z for v in p) / len(p)

    split = (max(mid(p) for p in pieces) + min(mid(p) for p in pieces)) / 2
    print("PEOPLE pieces", [(len(p), round(mid(p), 2)) for p in pieces][:8])
    bmesh.ops.delete(bm, geom=[v for p in pieces if (mid(p) > split) != upper for v in p], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    return ob


# ------------------------------------------------------------------ who
SKIN = {
    "m_young": "young_asian_male",
    "m_mid": "middleage_asian_male",
    "m_old": "old_asian_male",
    "f_young": "young_asian_female",
    "f_mid": "middleage_asian_female",
    "f_old": "old_asian_female",
}
GOLD, CREAM, WHITE = (0.78, 0.58, 0.16), (0.93, 0.90, 0.80), (0.95, 0.95, 0.93)


def kara(c):
    return [(0.0, 0.035, c), (0.045, 0.006, c)]


PEOPLE = {
    # nobody looks like his neighbour: more builds and ages
    "Man_Stout": {
        "gender": 1.0,
        "age": 0.70,
        "muscle": 0.50,
        "weight": 0.86,
        "height": 0.40,
        "skin": "m_mid",
        "tint": (0.60, 0.52, 0.48),
        "hair": "short04",
        "grey": 0.35,
        "suit": "male_casualsuit03",
        "wear": ["mundu"],
        "cloth": (CREAM, kara((0.62, 0.42, 0.10)), None),
    },
    "Man_Thin": {
        "gender": 1.0,
        "age": 0.52,
        "muscle": 0.42,
        "weight": 0.30,
        "height": 0.60,
        "skin": "m_young",
        "tint": (0.52, 0.44, 0.40),
        "hair": "short01",
        "tee": (0.20, 0.42, 0.52),
        "wear": ["lungi"],
        "cloth": ((0.20, 0.30, 0.20), None, ("checks", (0.06, 0.12, 0.08), (0.80, 0.78, 0.55))),
    },
    "Woman_Stout": {
        "gender": 0.0,
        "age": 0.68,
        "muscle": 0.44,
        "weight": 0.82,
        "height": 0.38,
        "skin": "f_mid",
        "tint": (0.60, 0.51, 0.46),
        "hair": "ponytail01",
        "grey": 0.2,
        "wear": ["saree"],
        "cloth": ((0.12, 0.34, 0.30), [(0.0, 0.05, GOLD), (0.06, 0.008, (0.70, 0.16, 0.14))], ("dots", GOLD, (0.80, 0.86, 0.60))),
        "blouse": (0.62, 0.12, 0.14),
    },
    "Woman_Young": {
        "gender": 0.0,
        "age": 0.40,
        "muscle": 0.48,
        "weight": 0.38,
        "height": 0.52,
        "skin": "f_young",
        "tint": (0.66, 0.57, 0.52),
        "hair": "braid01",
        "wear": ["churidar"],
        "cloth": ((0.16, 0.44, 0.62), [(0.0, 0.05, (0.92, 0.86, 0.60))], ("flowers", (0.95, 0.92, 0.84), (0.90, 0.60, 0.20))),
        "second": (0.92, 0.88, 0.78),
    },
    "Man_Mundu": {
        "gender": 1.0,
        "age": 0.60,
        "muscle": 0.55,
        "weight": 0.58,
        "height": 0.42,
        "skin": "m_mid",
        "tint": (0.66, 0.58, 0.54),
        "hair": "short04",
        "suit": "male_casualsuit03",
        "wear": ["mundu"],
        "cloth": (WHITE, kara((0.10, 0.30, 0.22)), None),
    },
    "Man_Lungi_Home": {
        "gender": 1.0,
        "age": 0.64,
        "muscle": 0.50,
        "weight": 0.66,
        "height": 0.40,
        "skin": "m_mid",
        "tint": (0.56, 0.48, 0.44),
        "hair": "short01",
        "wear": ["lungi"],
        "cloth": ((0.16, 0.34, 0.62), None, ("checks", (0.08, 0.10, 0.30), (0.95, 0.80, 0.30))),
        "feet": None,
    },
    "Man_Young": {
        "gender": 1.0,
        "age": 0.47,
        "muscle": 0.56,
        "weight": 0.46,
        "height": 0.50,
        "skin": "m_young",
        "tint": (0.72, 0.64, 0.60),
        "hair": "short02",
        "tee": (0.93, 0.62, 0.16),
        "wear": ["lungi"],
        "cloth": ((0.62, 0.16, 0.18), None, ("checks", (0.30, 0.05, 0.10), (0.95, 0.90, 0.70))),
    },
    "Man_Old": {
        "gender": 1.0,
        "age": 0.92,
        "muscle": 0.36,
        "weight": 0.44,
        "height": 0.38,
        "skin": "m_old",
        "tint": (0.60, 0.52, 0.48),
        "hair": "short04",
        "grey": 0.85,
        "wear": ["mundu", "towel"],
        "cloth": (WHITE, kara((0.55, 0.10, 0.12)), None),
        "feet": None,
    },
    "Woman_Saree": {
        "gender": 0.0,
        "age": 0.58,
        "muscle": 0.46,
        "weight": 0.58,
        "height": 0.40,
        "skin": "f_mid",
        "tint": (0.70, 0.60, 0.55),
        "hair": "braid01",
        "wear": ["saree"],
        "cloth": ((0.70, 0.08, 0.30), [(0.0, 0.05, GOLD), (0.06, 0.008, GOLD)], ("dots", GOLD, (0.95, 0.60, 0.20))),
        "blouse": (0.08, 0.36, 0.30),
    },
    "Woman_SetMundu": {
        "gender": 0.0,
        "age": 0.86,
        "muscle": 0.40,
        "weight": 0.52,
        "height": 0.36,
        "skin": "f_old",
        "tint": (0.66, 0.57, 0.52),
        "hair": "ponytail01",
        "grey": 0.7,
        "wear": ["saree"],
        "cloth": (CREAM, [(0.0, 0.05, GOLD), (0.058, 0.007, (0.60, 0.10, 0.10))], None),
        "blouse": (0.52, 0.10, 0.12),
        "feet": None,
    },
    "Woman_Churidar": {
        "gender": 0.0,
        "age": 0.47,
        "muscle": 0.46,
        "weight": 0.46,
        "height": 0.46,
        "skin": "f_young",
        "tint": (0.74, 0.64, 0.58),
        "hair": "braid01",
        "wear": ["churidar"],
        "cloth": ((0.98, 0.72, 0.14), [(0.0, 0.05, (0.70, 0.10, 0.36))], ("flowers", (0.86, 0.16, 0.40), (0.10, 0.46, 0.44))),
        "second": (0.70, 0.10, 0.36),
    },
    "Woman_Nightie": {
        "gender": 0.0,
        "age": 0.62,
        "muscle": 0.44,
        "weight": 0.66,
        "height": 0.38,
        "skin": "f_mid",
        "tint": (0.62, 0.53, 0.48),
        "hair": "ponytail01",
        "wear": ["nightie"],
        "cloth": ((0.30, 0.44, 0.78), [(0.0, 0.03, (0.95, 0.92, 0.80))], ("flowers", (0.96, 0.92, 0.84), (0.95, 0.50, 0.60))),
    },
    "Boy_School": {
        "gender": 1.0,
        "age": 0.19,
        "muscle": 0.5,
        "weight": 0.44,
        "height": 0.5,
        "skin": "m_young",
        "tint": (0.72, 0.63, 0.58),
        "hair": "short01",
        "wear": ["uniform_boy"],
        "cloth": ((0.80, 0.88, 0.96), None, None),
        "second": (0.10, 0.14, 0.34),
    },
    "Girl_School": {
        "gender": 0.0,
        "age": 0.20,
        "muscle": 0.5,
        "weight": 0.44,
        "height": 0.5,
        "skin": "f_young",
        "tint": (0.72, 0.63, 0.58),
        "hair": "braid01",
        "wear": ["uniform_girl"],
        "cloth": ((0.96, 0.96, 0.94), None, None),
        "second": (0.42, 0.06, 0.14),
    },
    # The drum troupes of the festivals: bare chests, white mundu with a gold border.
    "Man_Drummer": {
        "gender": 1.0,
        "age": 0.55,
        "muscle": 0.62,
        "weight": 0.52,
        "height": 0.46,
        "skin": "m_mid",
        "tint": (0.60, 0.51, 0.47),
        "hair": "short02",
        "wear": ["mundu"],
        "cloth": (WHITE, kara(GOLD), None),
        "feet": None,
    },
    "Man_Drummer_Old": {
        "gender": 1.0,
        "age": 0.72,
        "muscle": 0.50,
        "weight": 0.70,
        "height": 0.40,
        "skin": "m_mid",
        "tint": (0.54, 0.46, 0.42),
        "hair": "short04",
        "grey": 0.45,
        "wear": ["mundu"],
        "cloth": (WHITE, kara(GOLD), None),
        "feet": None,
    },
    # The police here: khaki shirt and trousers, a broad belt with a buckle, a peaked cap with a dark blue band, dark shoes. No emblem and
    # no name of a real force.
    "Man_Police": {
        "gender": 1.0,
        "age": 0.55,
        "muscle": 0.66,
        "weight": 0.60,
        "height": 0.60,
        "skin": "m_mid",
        "tint": (0.66, 0.58, 0.54),
        "hair": "short02",
        "suit": "male_casualsuit01",
        "whole": (0.60, 0.48, 0.29),
        "wear": ["police"],
        "cloth": ((0.60, 0.49, 0.31), None, None),
        "feet": None,
        "shoes": "shoes04",
    },
    "Woman_Police": {
        "gender": 0.0,
        "age": 0.52,
        "muscle": 0.58,
        "weight": 0.50,
        "height": 0.56,
        "skin": "f_mid",
        "tint": (0.70, 0.60, 0.55),
        "hair": "short04",
        "suit": "male_casualsuit01",
        "whole": (0.60, 0.48, 0.29),
        "wear": ["police"],
        "cloth": ((0.60, 0.49, 0.31), None, None),
        "feet": None,
        "shoes": "shoes04",
    },
}


def dress(b, p):
    """Makes the clothes; returns them and the rule for skin that they hide."""
    ground, border, pattern = p["cloth"]
    image = cloth("T_cloth", ground, border, pattern, seed=len(p["hair"]) * 7 + int(p["age"] * 100))
    made, hidden = [], []
    T = b.top
    shoulder, elbow = b.at("LeftArm"), b.at("LeftForeArm")

    def arm(m):
        return "Arm" in m or "Hand" in m

    def torso(m):
        return m.startswith(("Spine", "Hips", "LeftShoulder", "RightShoulder", "LeftUpLeg", "RightUpLeg", "Neck"))

    def sleeve(length):  # trims both sleeves square to the arm
        out = []
        for s in (1, -1):
            d = Vector((s * (elbow.x - shoulder.x), elbow.y - shoulder.y, elbow.z - shoulder.z))
            out.append((Vector((s * shoulder.x, shoulder.y, shoulder.z)) + d * length, d.normalized()))
        return out

    def top(name, img, low, sleeves, neck, off=0.010, puff=0.0, smooth=6):
        def inside(c, m):
            if m in ("LeftArm", "RightArm"):
                return True
            if arm(m):
                return False
            return torso(m) and c.z > low - 0.11 and c.z < b.neck + 0.03 - neck * ease(0.12, 0.0, abs(c.x)) * (1.0 if c.y < 0.02 else 0.35)

        ob = sew(b, name, img, inside, off, smooth, [((0, 0, low), (0, 0, -1))], low=low, high=b.neck, puff=puff)
        arms = sleeve(sleeves)
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        inv = ob.matrix_world.inverted()
        for (pt, no), s in zip(arms, (1, -1), strict=False):

            def on_arm(c, s=s):
                return (
                    c.z > elbow.z - 0.05
                    and c.x * s > shoulder.x + (shoulder.z - c.z) * (elbow.x - shoulder.x) / (shoulder.z - elbow.z) - 0.036 * T
                )

            geom = [f for f in bm.faces if on_arm(ob.matrix_world @ f.calc_center_median())]
            geom += list({v for f in geom for v in f.verts}) + list({e for f in geom for e in f.edges})
            bmesh.ops.bisect_plane(bm, geom=geom, plane_co=inv @ pt, plane_no=(inv.to_3x3() @ no).normalized(), clear_outer=True)
        bm.to_mesh(ob.data)
        bm.free()
        behind = b.at("Spine2").y + 0.02  # behind this she is seen from the back, where a top reaches up to the neck
        # The arm under a sleeve, to a centimetre short of the sleeve's end: on the library's body it came through the cloth along its
        # underside, and with the arm hanging at the sleeve's end too.
        hidden.append(
            lambda c, m, cut=arms: (
                m in ("LeftArm", "RightArm") and (c - cut[0 if c.x > 0 else 1][0]).dot(cut[0 if c.x > 0 else 1][1]) < -0.01
            )
        )
        hidden.append(
            lambda c, m: (
                (torso(m) or m in ("LeftArm", "RightArm"))
                and low + 0.015 < c.z < (b.neck - 0.015 if c.y > behind else b.neck - neck - 0.05)
                and abs(c.x) < shoulder.x * 0.95
            )
        )
        return ob  # also what the upper arm's bone holds of the back (the library's body: its shoulder blades came through the cloth)

    if p.get("tee"):
        made.append(
            top(
                "Clothes",
                cloth("T_tee", p["tee"], [(0.0, 0.012, tuple(c * 0.7 for c in p["tee"]))]),
                b.waist - 0.11,
                0.66,
                0.03,
                0.016,
                0.004,
            )
        )
    for what in p["wear"]:
        if what in ("mundu", "lungi"):
            shirt = bool(p.get("suit") or p.get("tee"))
            made.append(
                wrap(
                    b,
                    "Clothes",
                    image,
                    b.waist + (-0.05 if shirt else 0.015),
                    0.075 * T / 1.7 if what == "mundu" else 0.13,
                    off=0.004 if shirt else 0.012,
                    fall=0.07,
                    folds=(7, 0.009),
                    pleat=0.012,
                    seed=3,
                    legs=0.93,
                )
            )
            w = b.waist
            hidden.append(lambda c, m, w=w: not arm(m) and 0.17 < c.z < w - 0.05)
            if not shirt:
                made.append(
                    wrap(b, "Clothes", image, b.waist + 0.032, b.waist - 0.055, off=0.018, folds=(5, 0.004), rows=5, seed=5)
                )  # rolled over at the waist
        if what == "towel":  # the thorthu over the left shoulder
            t = cloth(
                "T_towel",
                (0.94, 0.92, 0.86),
                [(0.0, 0.03, (0.70, 0.16, 0.14)), (0.045, 0.006, (0.70, 0.16, 0.14)), (0.97, 0.03, (0.70, 0.16, 0.14))],
            )
            made.append(
                drape(b, "Clothes", t, shoulder.x * 0.42, shoulder.x * 0.84, b.at("Spine1").z - 0.02, b.at("Spine1").z - 0.10, off=0.012)
            )
        if what == "blouse":  # the blouse alone: her saree is then laid on her as one cloth (womens_wear.py)
            blouse = cloth("T_blouse", p["blouse"], [(0.0, 0.02, GOLD)])
            made.append(top("Clothes", blouse, b.at("Spine1").z + 0.035, 0.62, 0.055, 0.006))
        if what == "saree":
            blouse = cloth("T_blouse", p["blouse"], [(0.0, 0.02, GOLD)])
            made.append(top("Clothes", blouse, b.at("Spine1").z + 0.035, 0.62, 0.055, 0.006))
            made.append(
                wrap(
                    b,
                    "Clothes",
                    image,
                    b.waist + 0.0,
                    0.035,
                    off=0.013,
                    fall=0.05,
                    folds=(8, 0.010),
                    pleat=0.030,
                    seed=8,
                    flare=0.02,
                    legs=0.92,
                )
            )
            w = b.waist
            hidden.append(lambda c, m, w=w: not arm(m) and 0.15 < c.z < w - 0.05)
            # From the right hip across the chest to the left shoulder, then down the back.
            spine = b.at("Spine1").y
            a0, a1 = Vector((-shoulder.x * 0.95, 0, b.waist - 0.03)), Vector((shoulder.x * 0.60, 0, b.neck - 0.015))
            along = (a1 - a0).normalized()
            across = Vector((-along.z, 0, along.x))
            half = 0.105
            made.append(
                sew(
                    b,
                    "Clothes",
                    image,
                    lambda c, m, spine=spine, a0=a0, across=across, half=half: (
                        torso(m)
                        and not m.startswith(("LeftUpLeg", "RightUpLeg"))
                        and c.y < spine + 0.09
                        and abs((c - a0).dot(across)) < half + 0.06
                        and c.z > b.waist - 0.14
                    ),
                    0.017,
                    12,
                    [
                        (a0 + across * half, across),
                        (a0 - across * half, -across),
                        ((0, 0, b.waist - 0.04), (0, 0, -1)),
                        ((0, spine + 0.02, 0), (0, 1, 0)),
                    ],
                    low=b.waist - 0.05,
                    high=b.neck + 0.08,
                )
            )
            made.append(
                drape(b, "Clothes", image, shoulder.x * 0.40, shoulder.x * 0.95, b.neck - 0.09, b.hip - 0.22, off=0.019, end_behind=True)
            )
        if what == "churidar":  # (the legs are sewn up to the hip: they are seen through the kameez's open side seams)
            second = cloth("T_second", p["second"])
            made.append(
                sew(
                    b,
                    "Clothes",
                    second,
                    lambda c, m: m.startswith(("LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg")) and 0.05 < c.z < b.hip + 0.02,
                    0.012,
                    5,
                    [((0, 0, 0.075), (0, 0, -1))],
                )
            )
            made.append(top("Clothes", image, b.waist - 0.02, 0.95, 0.045, 0.010, 0.004))
            made.append(
                wrap(
                    b,
                    "Clothes",
                    image,
                    b.waist + 0.03,
                    b.knee - 0.02,
                    off=0.016,
                    fall=0.02,
                    folds=(6, 0.010),
                    seed=4,
                    flare=0.12,
                    legs=0.72,
                )
            )
            hidden.append(lambda c, m: not arm(m) and 0.12 < c.z < b.waist)
            shawl = cloth("T_drape", p["second"], [(0.0, 0.03, GOLD), (0.97, 0.03, GOLD)])
            made.append(drape(b, "Clothes", shawl, shoulder.x * 0.42, shoulder.x * 0.88, b.waist + 0.01, b.hip - 0.10, off=0.028))
        if what == "nightie":
            made.append(top("Clothes", image, b.at("Spine1").z, 0.70, 0.04, 0.012, 0.010, 9))
            made.append(
                wrap(
                    b,
                    "Clothes",
                    image,
                    b.at("Spine2").z - 0.02,
                    0.09,
                    off=0.024,
                    fall=0.015,
                    folds=(8, 0.016),
                    seed=6,
                    flare=0.07,
                    legs=0.70,
                    chest=True,
                )
            )
            hidden.append(lambda c, m: not arm(m) and 0.17 < c.z < b.at("Spine2").z - 0.05)
        if what.startswith("uniform"):
            second = cloth("T_second", p["second"])
            made.append(top("Clothes", image, b.waist - (0.12 if what.endswith("boy") else 0.02), 0.62, 0.02, 0.014, 0.004))
            knee = b.knee
            if what.endswith("boy"):
                made.append(
                    wrap(b, "Clothes", second, b.waist - 0.01, b.hip - 0.07, off=0.005, fall=0.02, folds=(3, 0.0), rows=8, seed=7, legs=0.8)
                )  # the seat of the trousers
            if what.endswith("boy"):
                made.append(
                    sew(
                        b,
                        "Clothes",
                        second,
                        lambda c, m: (
                            m.startswith(("LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "Hips", "Spine")) and 0.05 < c.z < b.waist
                        ),
                        0.009,
                        7,
                        [((0, 0, 0.07), (0, 0, -1))],
                    )
                )
                hidden.append(lambda c, m: not arm(m) and 0.12 < c.z < b.waist - 0.02)
            else:
                made.append(
                    wrap(
                        b,
                        "Clothes",
                        second,
                        b.waist + 0.03,
                        knee - 0.02,
                        off=0.016,
                        fall=0.0,
                        folds=(16, 0.013),
                        seed=9,
                        flare=0.22,
                        legs=0.6,
                    )
                )
                hidden.append(lambda c, m, knee=knee: not arm(m) and knee + 0.03 < c.z < b.waist - 0.02)
        if what == "police":
            kit = cloth(
                "T_kit",
                (0.58, 0.47, 0.29),
                [
                    (0.0, 0.2, (0.20, 0.10, 0.05)),
                    (0.2, 0.2, (0.80, 0.62, 0.24)),
                    (0.4, 0.2, (0.07, 0.10, 0.26)),
                    (0.6, 0.2, (0.05, 0.05, 0.06)),
                ],
            )
            _leather, brass, band, black, khaki = (
                0.1,
                0.3,
                0.5,
                0.7,
                0.9,
            )  # one picture for all of it: each thing takes its colour from one height

            def dye(ob, v):
                for loop in ob.data.uv_layers.active.data:
                    loop.uv = (0.3 + (loop.uv[0] % 1) * 0.2, v)
                made.append(ob)

            def block(x0, x1, y0, y1, z0, z1, colour, bone, kit=kit):
                v = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
                f = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
                dye(finish("Clothes", v, f, [[(0, 0), (1, 0), (1, 1), (0, 1)]] * 6, [{bone: 1.0}] * 8, kit, b, False), colour)

            for s in (1, -1):
                p1 = b.at("LeftArm")
                near = b.co[(np.abs(b.co[:, 0] - s * p1.x * 0.66) < 0.02) & (b.co[:, 2] > p1.z - 0.06) & ~b.head]
                k = near[np.argmax(near[:, 2])]
                block(k[0] - 0.030, k[0] + 0.030, k[1] - 0.020, k[1] + 0.020, k[2] + 0.008, k[2] + 0.019, band, "Spine2")  # shoulder straps
            # The cap: a band round the brow, a crown wider than the head, a peak in front. All of it belongs to the head.
            head = b.co[b.head]
            top = head[:, 2].max()
            brow = top - 0.078
            ring = head[np.abs(head[:, 2] - brow) < 0.02]
            c = np.array([(ring[:, 0].min() + ring[:, 0].max()) / 2, (ring[:, 1].min() + ring[:, 1].max()) / 2])
            ang = np.linspace(0, 2 * math.pi, 40, endpoint=False)
            r = outline(ring, c, ang) + 0.014

            def shell(levels, colour, c=c, brow=brow, ang=ang, r=r, kit=kit):  # (height, wider by)
                v, u = [], []
                for h, wide in levels:
                    v += [
                        (
                            c[0] + math.cos(a) * max(0.0, q + wide),
                            c[1] + math.sin(a) * max(0.0, q + wide),
                            brow + h + (0.014 * -math.sin(a) if h > 0.05 else 0.0),
                        )
                        for a, q in zip(ang, r, strict=False)
                    ]
                f = [
                    (k * 40 + i, k * 40 + (i + 1) % 40, (k + 1) * 40 + (i + 1) % 40, (k + 1) * 40 + i)
                    for k in range(len(levels) - 1)
                    for i in range(40)
                ]
                u = [[(0, 0), (0.1, 0), (0.1, 0.1), (0, 0.1)]] * len(f)
                dye(finish("Clothes", v, f, u, [{"Head": 1.0}] * len(v), kit, b), colour)

            shell([(-0.004, 0.0), (0.034, 0.002)], band)
            shell([(0.034, 0.002), (0.060, 0.022), (0.074, 0.028), (0.086, 0.021), (0.096, -0.015), (0.104, -0.06), (0.106, -0.2)], khaki)
            v, f = [], []
            front_ = list(np.linspace(math.pi * 1.5 - 1.05, math.pi * 1.5 + 1.05, 15))
            for a in front_:
                q = float(np.interp(a % (2 * math.pi), np.append(ang, 2 * math.pi), np.append(r, r[0])))
                reach = 0.052 * math.cos((a - math.pi * 1.5) / 1.05 * math.pi / 2) ** 0.7
                for d, h in ((-0.002, 0.004), (reach, -0.020 * reach / 0.052), (reach, -0.020 * reach / 0.052 - 0.004), (-0.002, -0.002)):
                    v.append((c[0] + math.cos(a) * (q + d), c[1] + math.sin(a) * (q + d), brow + h))
            for i in range(14):
                f += [(i * 4 + k, i * 4 + 4 + k, i * 4 + 4 + (k + 1) % 4, i * 4 + (k + 1) % 4) for k in range(4)]
            dye(finish("Clothes", v, f, [[(0, 0), (0.1, 0), (0.1, 0.1), (0, 0.1)]] * len(f), [{"Head": 1.0}] * len(v), kit, b), black)
            block(
                c[0] - 0.014,
                c[0] + 0.014,
                c[1] - float(r[30]) - 0.012,
                c[1] - float(r[30]) + 0.004,
                brow + 0.012,
                brow + 0.040,
                brass,
                "Head",
            )
    return made, hidden


# MPFB gives every body the bones of an average man. The bones are moved here the way the flesh round them moved from the man they do fit
# (Human_A) to this body.
REFERENCE = {}


def shape(p, build=()):
    macro = TargetService.get_default_macro_info_dict()
    macro.update({k: p[k] for k in ("gender", "age", "muscle", "weight", "height")}, proportions=0.5)
    macro["race"] = {"asian": 0.34, "caucasian": 0.42, "african": 0.24}
    body = HumanService.create_human(
        mask_helpers=True, detailed_helpers=False, extra_vertex_groups=True, feet_on_ground=False, scale=0.1, macro_detail_dict=macro
    )
    body.name = "Body"
    bpy.context.view_layer.objects.active = body
    TargetService.bake_targets(body)
    rig = HumanService.add_builtin_rig(body, "mixamo_unity", import_weights=True)
    bpy.context.view_layer.update()
    return body, rig


def points(body):
    return np.array([body.matrix_world @ v.co for v in body.data.vertices])


def fit_bones(body, rig):
    here, there = REFERENCE["body"], points(body)
    moved = there - here
    skin = REFERENCE["skin"]
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    inv = rig.matrix_world.inverted()
    rolls = {b.name: b.roll for b in rig.data.edit_bones}

    def carry(q):
        d = np.linalg.norm(here[skin] - np.array(q), axis=1)
        near = np.argsort(d)[:90]
        w = 1 / (d[near] ** 2 + 1e-5)
        return Vector(np.array(q) + (moved[skin][near] * w[:, None]).sum(0) / w.sum())

    for b in rig.data.edit_bones:
        b.use_connect = False
    new = {b.name: (carry(rig.matrix_world @ b.head), carry(rig.matrix_world @ b.tail)) for b in rig.data.edit_bones}
    for b in rig.data.edit_bones:
        b.head, b.tail = inv @ new[b.name][0], inv @ new[b.name][1]
        b.roll = rolls[b.name]
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()


def deliver(name, p, parts, folder, suit=None, tint=None):
    """A person's pictures written out (skin tinted, hair greyed), clothes and slippers joined to one part each, and materials.json: what
    the game reads."""
    os.makedirs(folder, exist_ok=True)
    seen, table = {}, {}

    def save(image, title, cap, change=None):
        px = np.empty(image.size[0] * image.size[1] * 4, np.float32)
        image.pixels.foreach_get(px)
        own = bpy.data.images.new("save", image.size[0], image.size[1], alpha=True)
        own.pixels.foreach_set(px)
        image = own  # Image.copy() forgets pictures made in memory
        image.scale(min(image.size[0], cap), min(image.size[1], cap))
        px = np.empty(image.size[0] * image.size[1] * 4, np.float32)
        image.pixels.foreach_get(px)
        px = px.reshape(-1, 4)
        if change is not None:
            px[:, :3] = np.clip(change(px[:, :3]), 0, 1)
        image.pixels.foreach_set(px.ravel())
        image.filepath_raw = os.path.join(folder, title + ".png")
        image.file_format = "PNG"
        image.save()
        return image.filepath_raw

    for o in parts:
        for slot in o.material_slots:
            m = slot.material
            if not m or not m.use_nodes:
                continue
            tex = [n for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]
            tex = [n for n in tex if not any(link.to_node.type in ("NORMAL_MAP", "BUMP") for out in n.outputs for link in out.links)][:1]
            if not tex:
                continue
            key = tex[0].image.name.split(".")[0]
            if key not in seen:
                kind = o.name.split(".")[0]
                n = sum(1 for k in table if k.startswith(f"{name}_{kind}"))
                title = f"{name}_{kind}" + (str(n) if n else "")
                change = None
                if o.name == "Body":
                    t = np.array(tint if tint is not None else p["tint"])

                    def change(c, t=t):
                        return c * t

                if o.name == "Eyes":

                    def change(c):
                        return np.where(((c[:, 0] - c[:, 2]) > 0.12)[:, None], c.mean(1, keepdims=True) * np.array([0.62, 0.40, 0.27]), c)

                if o.name.startswith("Hair"):
                    g = p.get("grey", 0.0)

                    def change(c, g=g):
                        return (c.mean(1, keepdims=True) * np.array([0.42, 0.38, 0.36])) * (1 - g) + g * (
                            0.42 + c.mean(1, keepdims=True) * 1.2
                        ) * np.array([1.0, 0.99, 0.97])

                if o.name.startswith("Clothes") and suit and o == suit and p.get("whole"):
                    # the suit's blue dyed, its dark belt made brown
                    def change(c, dye=p["whole"]):
                        light = c.mean(1, keepdims=True)
                        belt = (light < 0.16) | (np.ptp(c, 1)[:, None] < 0.02) & (light < 0.24)
                        return np.where(belt, light * np.array([1.5, 0.95, 0.6]), np.array(dye) * np.clip(light / 0.33, 0.62, 1.16))

                seen[key] = title
                table[title] = "T_" + title + ".png"
                save(tex[0].image, "T_" + title, 1024 if o.name.startswith(("Body",)) or m.get("fine") else 512, change)
            m.name = "was"
            m["title"] = seen[key]

    # one object for all clothes, one for the slippers: fewer skins to move
    def join(kind):
        same = [o for o in parts if o.name.split(".")[0] == kind]
        if len(same) > 1:
            bpy.ops.object.select_all(action="DESELECT")
            for o in same:
                o.select_set(True)
            bpy.context.view_layer.objects.active = same[0]
            for o in same:
                for loop in list(o.data.uv_layers):
                    loop.name = "UVMap" if loop == o.data.uv_layers.active else loop.name
            bpy.ops.object.join()
            for o in same[1:]:
                parts.remove(o)
        if same:
            same[0].name = kind
            same[0].data.name = kind

    for kind in ("Clothes", "Shoes"):
        join(kind)
    names = {}
    for o in parts:  # slots with one and the same picture become one material
        for slot in o.material_slots:
            base = slot.material.get("title", slot.material.name)
            slot.material = names.setdefault(base, slot.material)
    for m in names.values():
        m.name = "x" + m.name
    for base, m in names.items():
        m.name = base
    for o in parts:  # and a mesh with several slots of one material gets one
        order = []
        [order.append(x.material) for x in o.material_slots if x.material not in order]
        index = [order.index(x.material) for x in o.material_slots]
        faces = [index[f.material_index] for f in o.data.polygons]
        o.data.materials.clear()
        [o.data.materials.append(m) for m in order]
        for f, i in zip(o.data.polygons, faces, strict=False):
            f.material_index = i
    Path(os.path.join(folder, "materials.json")).write_text(
        json.dumps({"parts": [{"part": o.name, "textures": ["T_" + m.name + ".png" for m in o.data.materials]} for o in parts]}, indent=1),
        encoding="utf-8",
    )  # in the order of the mesh's parts: Unity is not given the names
    return parts


def make(name, p):
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for store in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.armatures):
        for x in list(store):
            store.remove(x)
    if not REFERENCE:
        body, rig = shape({"gender": 1.0, "age": 0.56, "muscle": 0.60, "weight": 0.54, "height": 0.44})
        names = {g.index for g in body.vertex_groups if g.name.startswith("mixamorig:")}
        REFERENCE.update(
            body=points(body),
            skin=np.array(
                [i for i, v in enumerate(body.data.vertices) if any(g.group in names and g.weight > 0.05 for g in v.groups) and i < 13380]
            ),
        )  # the first 13,380 points are the body; the rest are MakeHuman's helpers
        for o in (body, rig):
            bpy.data.objects.remove(o, do_unlink=True)
    body, rig = shape(p)
    rig.name = name
    fit_bones(body, rig)
    face_keys.remember(body)
    skin = SKIN[p["skin"]]
    HumanService.set_character_skin(os.path.join(DATA, f"skins/{skin}/{skin}.mhmat"), body, skin_type="MAKESKIN", material_instances=False)

    def wear(kind, relative, title):
        before = set(bpy.data.objects)
        HumanService.add_mhclo_asset(
            os.path.join(DATA, relative),
            body,
            asset_type=kind,
            subdiv_levels=0,
            material_type="MAKESKIN",
            set_up_rigging=True,
            interpolate_weights=True,
            import_subrig=False,
            import_weights=False,
        )
        new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
        new[0].name = title
        return new[0]

    parts = [
        body,
        wear("Eyes", "eyes/low-poly/low-poly.mhclo", "Eyes"),
        wear(
            "Eyebrows", "eyebrows/eyebrow012/eyebrow012.mhclo" if p["gender"] > 0.5 else "eyebrows/eyebrow001/eyebrow001.mhclo", "Eyebrows"
        ),
        wear("Hair", f"hair/{p['hair']}/{p['hair']}.mhclo", "Hair"),
    ]
    if p.get("shoes"):
        parts.append(wear("Clothes", f"clothes/{p['shoes']}/{p['shoes']}.mhclo", "Shoes"))
    suit = wear("Clothes", f"clothes/{p['suit']}/{p['suit']}.mhclo", "Suit") if p.get("suit") else None
    bpy.context.view_layer.objects.active = body
    for o in parts + ([suit] if suit else []):
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            if m.type == "SUBSURF":
                o.modifiers.remove(m)
            elif m.type == "MASK":
                if suit and not p.get("whole") and o == body and "suit" in m.name.lower():
                    o.modifiers.remove(m)
                    continue  # the suit's trousers go: the legs under them stay
                try:
                    bpy.ops.object.modifier_apply(modifier=m.name)
                except Exception as e:
                    print("PEOPLE note:", m.name, str(e)[:60])
    bpy.context.view_layer.update()
    floor = min((o.matrix_world @ v.co).z for o in parts if o.name.startswith(("Body", "Shoes")) for v in o.data.vertices)
    rig.location.z -= floor
    bpy.context.view_layer.update()
    b = Body(body, rig)
    print(
        f"PEOPLE {name} body: feet {b.co[:, 2].min():.3f}, top {b.top:.3f}, ankle {b.at('LeftFoot').z:.3f}, knee {b.knee:.2f}, hip "
        f"{b.hip:.2f}, waist {b.waist:.2f}, neck {b.neck:.2f}"
    )
    made, hidden = dress(b, p)
    clothes = made + (([suit] if p.get("whole") else [island(suit, True)]) if suit else [])
    if suit and p.get("whole"):
        suit.name = "Clothes"
    elif suit:
        suit.name = "Clothes"
        low = min((suit.matrix_world @ v.co).z for v in suit.data.vertices)
        hidden.append(lambda c, m: m.startswith("Spine") and low + 0.05 < c.z < b.neck - 0.12)
    if p.get("feet", 1):
        made_feet = slippers(b, (0.14, 0.30, 0.62) if p["gender"] > 0.5 else (0.55, 0.12, 0.20), (0.94, 0.94, 0.90))
        clothes += made_feet
        rig.location.z += 0.016
        bpy.context.view_layer.update()
    for rule in hidden:
        b.__init__(body, rig)
        lifted = Vector((0, 0, rig.location.z + floor))
        hide(b, lambda c, m, rule=rule, lifted=lifted: rule(c - lifted, m))
    parts += clothes
    folder = os.path.join(OUT, name)
    parts = deliver(name, p, parts, folder, suit)
    # Passers-by, not portraits: half the skin's triangles go, none of them from the face.
    face = body.vertex_groups.get("mixamorig:Head")
    thin = body.modifiers.new("Thin", "DECIMATE")
    thin.ratio = 0.45
    thin.vertex_group = face.name
    thin.invert_vertex_group = True
    body.modifiers.move(len(body.modifiers) - 1, 0)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.modifier_apply(modifier=thin.name)
    face_keys.keys(body)
    for o in parts:
        world = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = world
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*parts, rig]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in parts:
        o.parent = rig
        o.matrix_parent_inverse.identity()
        arm_ = [m for m in o.modifiers if m.type == "ARMATURE"] or [o.modifiers.new("Armature", "ARMATURE")]
        for m in arm_:
            m.object = rig
    bpy.context.view_layer.update()
    tris = sum(sum(len(f.vertices) - 2 for f in o.data.polygons) for o in parts)
    height = max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
    hips = (rig.matrix_world @ rig.data.bones["mixamorig:Hips"].head_local).z
    print(f"PEOPLE {name}: {height:.2f} m, hips {hips:.2f}, {tris} triangles, {[(o.name, len(o.material_slots)) for o in parts]}")
    assert 0.48 * height < hips < 0.64 * height
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*parts, rig]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(folder, f"SM_Character_{name}.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        use_armature_deform_only=True,
        bake_anim=False,
        use_mesh_modifiers=True,
        path_mode="STRIP",
    )
    if PREVIEW:
        os.makedirs(PREVIEW, exist_ok=True)
        scene = bpy.context.scene
        scene.render.engine = "CYCLES"
        scene.cycles.samples = 12
        scene.render.resolution_x, scene.render.resolution_y = 900, 640
        world = bpy.data.worlds.new("w")
        scene.world = world
        world.use_nodes = True
        world.node_tree.nodes["Background"].inputs[0].default_value = (0.8, 0.85, 0.95, 1)
        sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
        sun.data.energy = 3
        sun.rotation_euler = (math.radians(50), 0, math.radians(35))
        scene.collection.objects.link(sun)
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
        scene.collection.objects.link(cam)
        scene.camera = cam
        cam.data.type = "ORTHO"
        cam.data.ortho_scale = 2.7
        for bone, turn in (("LeftUpLeg", -0.42), ("RightUpLeg", 0.38), ("RightLeg", 0.45)):
            pb = rig.pose.bones["mixamorig:" + bone]
            pb.rotation_mode = "XYZ"
            pb.rotation_euler.x = turn  # a stride: cloth must move with the legs
        for side, turn in (("front", 0.5), ("back", 3.5)):
            cam.location = (math.sin(turn) * 6, -math.cos(turn) * 6, 0.92)
            cam.rotation_euler = (math.radians(90), 0, turn)
            scene.render.filepath = os.path.join(PREVIEW, f"{name}_{side}.png")
            scene.render.resolution_x = 460
            cam.data.ortho_scale = 1.95
            bpy.ops.render.render(write_still=True)


if MAIN:
    for person, spec in PEOPLE.items():
        if ONLY and person not in ONLY:
            continue
        make(person, spec)
    print("PEOPLE_OK")
