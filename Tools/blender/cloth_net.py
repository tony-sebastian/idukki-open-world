"""An even net of squares drawn tight over a body and what is worn on it."""

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from wearing import new_object


def even(E, deg, Y, w):
    A = np.zeros_like(Y)
    np.add.at(A, E[:, 0], Y[E[:, 1]])
    np.add.at(A, E[:, 1], Y[E[:, 0]])
    return Y + w * (A / deg - Y)


def outward(E, Q, deg, Y):
    c = np.cross(Y[Q[:, 2]] - Y[Q[:, 0]], Y[Q[:, 3]] - Y[Q[:, 1]])
    n = np.zeros_like(Y)
    [np.add.at(n, Q[:, k], c) for k in range(4)]
    for _ in range(4):
        n = even(E, deg, n, 0.6)
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]


def clear(E, Q, deg, off, skin, Y, ease=0):
    n = outward(E, Q, deg, Y)
    need = np.zeros(len(Y))
    for i, (q, d) in enumerate(zip(Y, n, strict=False)):
        hit, no, _, far = skin.ray_cast(Vector(q + d * 0.07), Vector(-d), 0.09)
        if hit is not None and no.dot(Vector(d)) > 0.1:
            need[i] = off - (far - 0.07)
    need = np.maximum(need, 0)
    lift = need.copy()
    for _ in range(ease):
        lift = np.maximum(
            even(E, deg, lift[:, None], 0.8)[:, 0], need
        )  # raised softly round about too: point by point it would be dented wherever it touches
    return Y + n * lift[:, None]


def keep_the_biggest(bm, low, high, reach, waist):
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
    keep_the_biggest(bm, low, high, reach, waist)
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    X = np.array([v.co for v in bm.verts])
    E = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges])
    deg = np.maximum(np.bincount(E.ravel(), minlength=len(X)), 1).astype(float)[:, None]
    rim = np.array([v.is_boundary for v in bm.verts])
    Q = np.array([[v.index for v in f.verts] if len(f.verts) == 4 else [v.index for v in f.verts] + [f.verts[-1].index] for f in bm.faces])

    X = clear(E, Q, deg, off, skin, X)
    held = X.copy()
    for _k in range(pulls):
        for _ in range(3):
            X = even(E, deg, X, 0.6)
        X[rim] = held[rim]
        X = clear(E, Q, deg, off, skin, X)
    X = clear(E, Q, deg, off, skin, even(E, deg, X, 0.4), 14)
    X = clear(E, Q, deg, off, skin, even(E, deg, even(E, deg, X, 0.5), 0.5), 14)
    n = outward(E, Q, deg, X)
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
