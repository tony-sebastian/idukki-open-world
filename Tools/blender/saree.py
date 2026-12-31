"""The saree, laid as it is worn, over the blouse and the pavada she already has on (docs/briefs/womens-dress.md).

One long cloth in the order she puts it on: once round her, tucked in (`first_round`); five to seven pleats at the navel, opening to her
left (`pleats`);
round her left hip and her back, its lower edge climbing, up under her right arm, across her front in folds to her left shoulder
(`last_pass`); and down
her back (`pallu`). The last pass is cut from an even form drawn tight over everything under it, as the blouse is: woven cloth pulled close
lies as one smooth
shell, and nothing under it can come through. (Thrown over her by the cloth solver it came down as a crumpled rag: PROBLEMS P-0048.)
Heights are metres above the ground; directions are degrees round from her front towards her left."""

import math

import bmesh
import bpy
import garments
import numpy as np
import womens_wear
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from womens_wear import new_object, smooth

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


def tight_form(parts, low, high, reach, waist, off=0.0045, cell=0.0085, pulls=45):
    """A net of small squares over everything in `parts` (closed shapes), drawn tight and kept clear of it, as cloth pulled close lies:
    straight across every hollow."""
    points, faces = [], []
    for o in parts:
        n = len(points)
        points += [o.matrix_world @ v.co for v in o.data.vertices]
        faces += [tuple(i + n for i in p.vertices) for p in o.data.polygons]
    skin = BVHTree.FromPolygons(points, faces)
    ob = new_object("Form", points, faces)
    m = ob.modifiers.new("Even", "REMESH")
    m.mode = "VOXEL"
    m.voxel_size = cell
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.modifier_apply(modifier=m.name)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    todo = set(bm.verts)
    biggest = []
    while todo:
        piece = [todo.pop()]
        for v in piece:
            for e in v.link_edges:
                u = e.other_vert(v)
                if u in todo:
                    todo.discard(u)
                    piece.append(u)
        biggest = max(biggest, piece, key=len)
    keep = set(biggest)
    bmesh.ops.delete(
        bm,
        geom=[v for v in bm.verts if v not in keep or not low < v.co.z < high or (abs(v.co.x) > reach and v.co.z > waist)],
        context="VERTS",
    )
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    X = np.array([v.co for v in bm.verts])
    E = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges])
    deg = np.maximum(np.bincount(E.ravel(), minlength=len(X)), 1).astype(float)[:, None]
    rim = np.array([v.is_boundary for v in bm.verts])
    Q = np.array([[v.index for v in f.verts] if len(f.verts) == 4 else [v.index for v in f.verts] + [f.verts[-1].index] for f in bm.faces])

    def even(Y, w):
        A = np.zeros_like(Y)
        np.add.at(A, E[:, 0], Y[E[:, 1]])
        np.add.at(A, E[:, 1], Y[E[:, 0]])
        return Y + w * (A / deg - Y)

    def outward(Y):
        c = np.cross(Y[Q[:, 2]] - Y[Q[:, 0]], Y[Q[:, 3]] - Y[Q[:, 1]])
        n = np.zeros_like(Y)
        [np.add.at(n, Q[:, k], c) for k in range(4)]
        for _ in range(4):
            n = even(n, 0.6)
        return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]

    def clear(Y, ease=0):
        n = outward(Y)
        need = np.zeros(len(Y))
        for i, (q, d) in enumerate(zip(Y, n, strict=False)):
            hit, no, _, far = skin.ray_cast(Vector(q + d * 0.07), Vector(-d), 0.09)
            if hit is not None and no.dot(Vector(d)) > 0.1:
                need[i] = off - (far - 0.07)
        need = np.maximum(need, 0)
        lift = need.copy()
        for _ in range(ease):
            lift = np.maximum(
                even(lift[:, None], 0.8)[:, 0], need
            )  # raised softly round about too: point by point it would be dented wherever it touches
        return Y + n * lift[:, None]

    X = clear(X)
    held = X.copy()
    for _k in range(pulls):
        for _ in range(3):
            X = even(X, 0.6)
        X[rim] = held[rim]
        X = clear(X)
    X = clear(even(X, 0.4), 14)
    X = clear(even(even(X, 0.5), 0.5), 14)
    n = outward(X)
    for v, q in zip(bm.verts, X, strict=False):
        v.co = q
    bm.normal_update()
    print(f"SAREE form: {len(X)} points")
    return ob, bm, n


def cut_out(bm, level):
    """What of a form lies inside level(point) > 0: cut exactly along the line where it is nought, one piece, its edge an even curve."""
    vals = {v: level(v.co) for v in bm.verts}
    for v in bm.verts:
        if abs(vals[v]) < 0.0008:
            vals[v] = 0.0
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if min(vals[v] for v in f.verts) < 0 < max(vals[v] for v in f.verts)])
    for e in [e for e in bm.edges if vals[e.verts[0]] * vals[e.verts[1]] < 0]:
        a, c = e.verts
        t = vals[a] / (vals[a] - vals[c])
        _, n = bmesh.utils.edge_split(e, a, t)
        vals[n] = 0.0
    for f in [f for f in bm.faces if min(vals[v] for v in f.verts) < 0 < max(vals[v] for v in f.verts)]:
        on = [v for v in f.verts if vals[v] == 0.0]
        if len(on) == 2 and not any(e.other_vert(on[0]) is on[1] for e in on[0].link_edges):
            bmesh.utils.face_split(f, *on)
    bmesh.ops.delete(
        bm, geom=[f for f in bm.faces if min(vals[v] for v in f.verts) < 0 or max(vals[v] for v in f.verts) == 0.0], context="FACES"
    )
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    todo = set(bm.verts)
    pieces = []
    while todo:
        piece = [todo.pop()]
        for v in piece:
            for e in v.link_edges:
                u = e.other_vert(v)
                if u in todo:
                    todo.discard(u)
                    piece.append(u)
        pieces.append(piece)
    pieces.sort(key=len)
    print("SAREE last pass: pieces of", [len(p) for p in pieces])
    bmesh.ops.delete(bm, geom=[v for p in pieces[:-1] for v in p], context="VERTS")
    beside = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in bm.verts if v.is_boundary}
    beside = {v: n for v, n in beside.items() if len(n) == 2}
    for step in [0.5, -0.52] * 12:
        to = {v: v.co + ((n[0].co + n[1].co) * 0.5 - v.co) * step for v, n in beside.items()}
        [setattr(v, "co", c) for v, c in to.items()]
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])


def last_pass(man, form, bm, under, cy, floor, hem, tie, image, along, two=False):
    """From her left hip round her back, up under her right arm, across her front to her left shoulder and a hand down behind it.
    two: the neriyathu of a set-mundu, a second and narrower cloth: tucked in at the right of her waist, it hangs a little over the mundu in
    front and rises the same way."""
    S = man.at("LeftArm")
    sz, sx = float(S[2]), float(S[0])
    bust = sz - 0.115
    hand = 0.058
    mx = sx * 0.70
    hips = man.hips
    low = curve(
        [
            (20, hem),
            (100, hem),
            (150, hem + 0.03),
            (190, hem + 0.12),
            (230, hem + 0.27),
            (270, hem + 0.45),
            (300, hips - 0.13),
            (325, hips + 0.02),
            (350, tie - 0.075),
            (372, tie - 0.03),
            (396, tie + 0.01),
        ]
    )  # the lower border: from the floor at her left, climbing round her, to her waist in front
    if two:
        low = curve(
            [
                (20, tie + 0.2),
                (262, tie - 0.02),
                (285, tie - 0.060),
                (310, tie - 0.092),
                (340, tie - 0.090),
                (368, tie - 0.045),
                (396, tie + 0.01),
            ]
        )
    up = curve(
        [(20, tie + 0.013), (215, tie + 0.013), (238, tie + 0.045), (262, bust - 0.055), (285, bust), (300, bust + 0.012)]
    )  # the upper edge: tucked in at her waist, then up under her right arm
    rise = bust - tie
    outer = curve(
        [
            (tie - 0.02, 0.072),
            (tie + 0.30 * rise, 0.104),
            (tie + 0.65 * rise, 0.132),
            (bust, 0.150),
            (sz - 0.05, mx + hand + 0.004),
            (sz + 0.10, mx + hand),
        ]
    )  # in front, above her waist: how far to her left the lower border runs
    inner = curve(
        [
            (bust - 0.01, -0.200),
            (bust + 0.012, -0.130),
            (bust + 0.035, -0.060),
            (bust + 0.062, -0.005),
            (bust + 0.095, 0.028),
            (sz + 0.02, mx - hand + 0.004),
            (sz + 0.10, mx - hand),
        ]
    )  # and where its upper edge crosses her chest
    end, over = (
        sz + 0.012,
        cy + 0.040,
        # just behind the crest of her shoulder, all along it: a hand down her back the join was a square edge, and cut level it left a
        # notch at
        # her sleeve (P-0063)
    )

    def measures(c):
        """How far inside the cloth a point lies from its lower border and from its upper edge."""
        deg = math.degrees(math.atan2(c.x, -(c.y - cy)))
        z = c.z
        if (z > tie + 0.004 and c.y < cy + 0.0 and c.x > -0.75 * sx) or (
            z > sz - 0.06 and c.x > 0
        ):  # her front above the waist, and over the shoulder
            a, b = outer(z) - c.x, c.x - inner(z)
            side = float(smooth(0.108, 0.130, outer(z))) * (1 - float(smooth(bust + 0.02, bust + 0.07, z)))
            a -= (
                side * 0.7 * max(-0.05, c.y - (cy - 0.035))
            )  # at her side her form runs with the cut, not across it: there it is how far back it lies that counts
            if c.y >= cy:
                b = min(b, 9.0)
                return a, b, over - c.y if z > sz - 0.09 else z - sz
            w = float(smooth(-0.75 * sx, -0.35 * sx, c.x))
            turn = deg + 360
            return a, b * w + (1 - w) * min(up(turn) - z, 0.3), 1.0
        first = 60.0 if two else pleat_end(z, hem, tie) - 9.0
        turn = deg if deg > first else deg + 360
        return z - low(turn), up(turn) - z, (turn - first) * 0.003 if not two else (turn - 262) * 0.003

    def path(c):  # metres along the cloth
        deg = math.degrees(math.atan2(c.x, -(c.y - cy)))
        turn = deg if deg > (60.0 if two else pleat_end(c.z, hem, tie) - 9.5) and c.z < tie + 0.01 else deg + 360
        return math.radians(turn - 34) * 0.17 + (max(0.0, c.z - tie) * 0.8 if turn > 300 else 0.0)

    cut_out(bm, lambda c: min(measures(c)))
    near_top = [e for e in bm.edges if all(v.co.z > tie + 0.03 for v in e.verts)]
    bmesh.ops.subdivide_edges(bm, edges=near_top, cuts=1, use_grid_fill=True)
    bm.normal_update()  # finer where the folds lie close together
    folds = 7
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    moves = {}
    tex = {}
    for v in bm.verts:
        a, b, _ = measures(v.co)
        a, b = max(a, 0.0), max(b, 0.0)
        lie = math.sqrt(max(0.12, 1 - v.normal.x**2)) if v.co.z > tie + 0.004 and v.co.y < cy and v.co.x > 0 else 1.0
        a = a / lie
        s = a / max(a + b, 1e-6)
        deg = math.degrees(math.atan2(v.co.x, -(v.co.y - cy)))
        front = v.co.z > tie + 0.004 and (v.co.y < cy or v.co.z > sz - 0.06) and v.co.x > -0.75 * sx
        turn = deg + 360 if front or deg <= (60.0 if two else pleat_end(v.co.z, hem, tie) - 9.5) else deg
        much = 0.0055 * float(smooth(225, 330, turn)) * (0.55 + 0.45 * float(smooth(tie, sz, v.co.z)))
        q = (s * folds) % 1.0
        rise = q / 0.80 if q < 0.80 else (1 - q) / 0.20  # each fold rises slowly and ends in an edge, lying on the next
        moves[v] = v.normal * much * (float(smooth(0, 1, rise)) if s < 0.999 else 0.0)
        tight = WIDE * (1 - 0.58 * float(smooth(290, 350, turn)))
        tex[v] = (
            (along + path(v.co)) / 0.5,
            a / tight if turn < 300 else min(a / tight, 0.5) if a < b else max(1 - b / tight, 0.5),
        )  # gathered to her shoulder, half of every border lies hidden in the folds
    for v, d in moves.items():
        v.co += d
        deg = math.degrees(math.atan2(v.co.x, -(v.co.y - cy)))
        past = deg - (pleat_end(v.co.z, hem, tie) - 9.0)
        if not two and v.co.z < tie + 0.005 and -1.0 < past < 14.0:  # its beginning lies under the last pleat, it is the same cloth
            f = float(smooth(4.0, 14.0, past))
            a = math.radians(deg)
            r_ = math.hypot(v.co.x, v.co.y - cy)
            r_ = r_ * f + (under.at(v.co.z, deg) + 0.0025) * (1 - f)
            v.co.x, v.co.y = r_ * math.sin(a), cy - r_ * math.cos(a)
    for f in bm.faces:
        us = [tex[loop.vert] for loop in f.loops]
        if max(u[1] for u in us) - min(u[1] for u in us) > 0.6:
            us = [
                (u, w if w < 0.5 else 1 - w) for u, w in us
            ]  # across the line where the two halves of the width meet: in the ground of the cloth
        if max(u[0] for u in us) - min(u[0] for u in us) > 0.8:
            m_ = min(u[0] for u in us)
            us = [(min(u, m_ + 0.1), w) for u, w in us]
        for loop, u in zip(f.loops, us, strict=False):
            loop[uv].uv = u
        f.smooth = True
    bm.to_mesh(form.data)
    bm.free()
    form.name = "Clothes"
    form.hide_render = False
    form.data.materials.clear()
    form.data.materials.append(image)
    return form, (mx, hand, end, sz, over)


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
    rows, uvs = [], []
    far = np.linspace(0, 1, folds * per + 1)
    last = worn[-1]
    cloth = BVHTree.FromPolygons([last.matrix_world @ v.co for v in last.data.vertices], [tuple(p.vertices) for p in last.data.polygons])

    def top(which, x, y, start):  # how high a cloth lies at a place on her shoulder; beyond its border, as at its border
        for k in range(13):
            hit = which.ray_cast(Vector((x + (mx - x) * k / 12, y, start)), Vector((0, 0, -1)), 0.2)[0]
            if hit is not None:
                return hit.z
        return sz

    def behind(x, z, which, other):
        hit = which.ray_cast(Vector((x, cy + 0.6, z)), Vector((0, -1, 0)), 0.75)[0]
        return hit.y if hit is not None else other

    for s in far:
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
                hang = top(cloth, x, lie, sz + 0.12) - 0.003
            elif n < 8:
                lie = over + end - z
                hang = shoulder = top(inner, x, lie, top(cloth, x, over - 0.004, sz + 0.12) + 0.02) + 0.005
            else:
                near_ = float(smooth(end - 0.17, end - 0.034, z))
                hang += near_ * (shoulder - (end - 0.024))
                lie = back[n] * (1 - near_) + near_ * max(behind(x, hang, tree, over + 0.024), over + 0.026)
            lift = (
                (0.0035 + 0.0125 * f)
                * float(smooth(end + 0.004, end - 0.03, z))
                * (float(smooth(0, 0.78, q)) if q < 0.78 else 1 - (q - 0.78) / 0.22)
            )
            sway = 0.012 * f * math.sin(6.3 * s + 1.1)
            pts.append(
                (x + 0.010 * f * math.sin(3 * z), lie + (0.0093 + lift if n > 7 else 0.0) + sway, hang + (lift if 3 < n < 8 else 0.0))
            )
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


def drape(man, body, rig, worn, image, two=False):
    """worn: her brassiere, brief, pavada (with its bow) and blouse. Returns the saree, one object bound to her skeleton, and the height it
    is tied at."""
    floor, tie = man.floor, man.waist + 0.012
    hem = floor + 0.042
    skirt, top = worn["pavada"], worn["blouse"]
    cy = float(np.mean([(skirt.matrix_world @ v.co).y for v in skirt.data.vertices]))
    pav = Outline([skirt], cy, floor + 0.01, tie + 0.03)
    one, along = first_round(pav, floor, hem, tie, image)
    under = Outline([skirt, one], cy, floor + 0.01, tie + 0.03)
    folded, along = pleats(under, hem, tie, image, along, 4 if two else 6)
    all_ = Outline([skirt, one, folded], cy, floor + 0.01, tie + 0.03, even=8)
    block = solid(all_, floor + 0.030, tie + 0.012)
    her = body.data.copy()
    shape = bpy.data.objects.new("Shape", her)
    shape.matrix_world = body.matrix_world
    bpy.context.collection.objects.link(shape)
    if her.shape_keys:
        shape.shape_key_clear()
    form, bm, _ = tight_form([shape, block, top], floor + 0.024, man.neck + 0.02, abs(float(man.at("LeftArm")[0])) * 1.25, tie + 0.06)
    three, where = last_pass(man, form, bm, under, cy, floor, hem, tie, image, along, two)
    four = pallu(man, [shape, top, skirt, one, three], [shape, top], cy, floor, tie, image, along + 1.6, where)
    for o in (shape, block):
        bpy.data.objects.remove(o)
    # The pavada gives way under it: nobody sees it but at her ankle, and in a long stride two cloths half a centimetre apart would show
    # each other.
    seat = man.hips - 0.03
    for v in skirt.data.vertices:
        q = skirt.matrix_world @ v.co
        far = math.hypot(q.x, q.y - cy)
        by = 0.015 * float(smooth(seat + 0.03, seat - 0.12, q.z)) / max(far, 0.05)
        q = Vector((q.x * (1 - by), cy + (q.y - cy) * (1 - by), q.z))
        v.co = skirt.matrix_world.inverted() @ q
    skirt.data.update()
    counts = [len(o.data.polygons) for o in (one, folded, three, four)]
    bpy.ops.object.select_all(action="DESELECT")
    for o in (one, folded, three, four):
        o.select_set(True)
    kind = np.concatenate([np.full(len(o.data.vertices), k) for k, o in enumerate((three, one, folded, four))])
    bpy.context.view_layer.objects.active = three
    bpy.ops.object.join()
    ob = three
    ob.data.materials.clear()
    ob.data.materials.append(image)
    m = ob.modifiers.new("Lighter", "DECIMATE")
    m.ratio = 0.58
    bpy.context.view_layer.objects.active = ob
    before = np.array([v.co for v in ob.data.vertices])
    bpy.ops.object.modifier_apply(modifier=m.name)  # an even net has as many points where the cloth is flat as in its folds
    from mathutils import kdtree

    was = kdtree.KDTree(len(before))
    [was.insert(q, i) for i, q in enumerate(before)]
    was.balance()
    kind = np.array([kind[was.find(v.co)[1]] for v in ob.data.vertices])
    for p in ob.data.polygons:
        p.material_index = 0
        p.use_smooth = True
    pts = np.array([ob.matrix_world @ v.co for v in ob.data.vertices])
    high = garments.skin_weights(man, pts, womens_wear.TORSO)
    weights = []
    # Below her waist it goes exactly as the pavada under it goes, point for point: two cloths given their weights apart part in a stride,
    # and the lower one shows.
    names = {g.index: g.name.replace("mixamorig:", "") for g in skirt.vertex_groups}
    tree = kdtree.KDTree(len(skirt.data.vertices))
    own = []
    for v in skirt.data.vertices:
        tree.insert(skirt.matrix_world @ v.co, v.index)
        own.append({names[g.group]: g.weight for g in v.groups if names[g.group] in man.moved})
    tree.balance()
    order = kind if len(kind) == len(pts) else np.zeros(len(pts), int)
    for q, u, k in zip(pts, high, order, strict=False):
        c = float(smooth(tie - 0.02, tie + 0.08, q[2])) if k != 3 else float(smooth(tie + 0.02, tie + 0.20, q[2]))
        w = {}
        if c < 1:
            near = tree.find_n(Vector(q), 4)
            share = [1 / max(d, 0.002) for _, _, d in near]
            for (_, n, _), h in zip(near, share, strict=False):
                for bone, x in own[n].items():
                    w[bone] = w.get(bone, 0.0) + (1 - c) * x * h / sum(share)
        total = sum(u.values()) or 1.0
        for bone, x in u.items():
            w[bone] = w.get(bone, 0.0) + c * x / total
        weights.append(w)
    weights = garments.blur(ob, weights, 6)
    garments.follow(ob, man, weights)
    # And the pavada takes them back, softened as they now are: the two have the same, point for point, and cannot part.
    tree = kdtree.KDTree(len(pts))
    [tree.insert(Vector(q), i) for i, q in enumerate(pts)]
    tree.balance()
    at = [skirt.matrix_world @ v.co for v in skirt.data.vertices]
    skirt.vertex_groups.clear()
    groups = {}
    for i, q in enumerate(at):
        near = tree.find_n(q, 4)
        share = [1 / max(d, 0.002) for _, _, d in near]
        w = {}
        for (_, n, _), h in zip(near, share, strict=False):
            for bone, x in weights[n].items():
                w[bone] = w.get(bone, 0.0) + x * h / sum(share)
        for bone, x in w.items():
            if x < 0.002:
                continue
            if bone not in groups:
                groups[bone] = skirt.vertex_groups.new(name=garments.P + bone)
            groups[bone].add([i], x, "REPLACE")
    m = skirt.modifiers.new("Lighter", "DECIMATE")
    m.ratio = 0.45
    skirt.modifiers.move(len(skirt.modifiers) - 1, 0)
    bpy.context.view_layer.objects.active = skirt
    bpy.ops.object.modifier_apply(modifier=m.name)
    garments.press_until_clear(
        skirt, ob, rig, rounds=12, most=0.070
    )  # tried on in every movement: where the pavada stands out through the saree, it is the pavada that gives way
    garments.press_until_clear(body, skirt, rig, most=0.030)
    ob["laid"] = 1
    first, pleated, last, hanging = counts
    triangles = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    print(f"WOMEN saree: first round {first}, pleats {pleated}, last pass {last}, pallu {hanging} faces; {triangles} triangles")
    return ob, tie
