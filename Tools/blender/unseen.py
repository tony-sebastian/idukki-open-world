"""What nobody can see under a cloth is left out."""

import bmesh
import bpy
import numpy as np
from cloth_sides import outer, outside
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree
from poses import MOVES, P, aim, rest, sit


def hidden_under(ob, cloth, rig, margin=0.015):
    """Which points of a garment are wholly covered by the one over it as he stands, `margin` and more in from that one's edges. Only these
    may be pressed: a garment pressed where it is seen is torn (the shirt's button line and the mundu's pleats, 2026-12-30)."""

    rest(rig)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    a, b = ob.evaluated_get(dg).data, cloth.evaluated_get(dg).data
    A, B = ob.matrix_world, cloth.matrix_world
    cv = [B @ v.co for v in b.vertices]
    tree = BVHTree.FromPolygons(cv, outer(cloth, b))
    used = {}
    for p in outside(b):
        for k in p.edge_keys:
            used[k] = used.get(k, 0) + 1
    ends = [cv[i] for k, n in used.items() if n == 1 for i in k]
    edge = kdtree.KDTree(max(1, len(ends)))
    [edge.insert(q, i) for i, q in enumerate(ends)]
    edge.balance()
    out = np.zeros(len(a.vertices), bool)
    for v in a.vertices:
        q, n = A @ v.co, (A.to_3x3() @ v.normal).normalized()
        hit = tree.ray_cast(q - n * 0.006, n, 0.05)[0]
        out[v.index] = hit is not None and (not ends or edge.find(hit)[2] > margin)
    return out


def covered(tree, q, way, start):  # by the cloth, whichever way one looks at it from outside
    up = Vector((0, 0, 1))
    side = way.cross(up)
    return all(
        tree.ray_cast(q + d.normalized() * start, d.normalized(), 0.25)[0] is not None
        for d in (way, way + side * 0.5, way - side * 0.5, way + up * 0.4, way - up * 0.4)
    )


def out_from(mid, q):
    d = Vector((q.x - mid.x, q.y - mid.y, 0))
    return d.normalized() if d.length > 1e-4 else Vector((0, -1, 0))


def cut_away(ob, under, through, deep, round_her, at, low, hem):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    had = len(bm.faces)
    gone = [
        f
        for f in bm.faces
        if all(under[v.index] for v in f.verts)
        and (all(deep[v.index] or through[v.index] for v in f.verts) or any(through[v.index] for v in f.verts))
    ]
    if round_her:
        high = max(q.z for q in at)
        gone = list(set(gone) | {f for f in bm.faces if all(low + hem < at[v.index].z < high - 0.02 for v in f.verts)})
    # Scraps that are left standing alone go too.
    left = set(bm.faces) - set(gone)
    while left:
        piece, more = set(), [left.pop()]
        while more:
            f = more.pop()
            piece.add(f)
            near = {g for e in f.edges for g in e.link_faces} & left
            left -= near
            more += near
        if len(piece) < had // 10 and all(under[v.index] for f in piece for v in f.verts):
            gone += piece
    bmesh.ops.delete(bm, geom=gone, context="FACES")
    bm.to_mesh(ob.data)
    bm.free()
    return gone, had


def as_it_stands(cloth, ob):
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    a, b = ob.evaluated_get(dg).data, cloth.evaluated_get(dg).data
    A, B = ob.matrix_world, cloth.matrix_world
    cv = [B @ v.co for v in b.vertices]
    return (
        [A @ v.co for v in a.vertices],
        [(A.to_3x3() @ v.normal).normalized() for v in a.vertices],
        cv,
        BVHTree.FromPolygons(cv, outer(cloth, b)),
        b,
    )


def leave_out_unseen(ob, cloth, rig, margin=None, hem=0.0, round_her=False):
    """Takes away what of a garment (or of her skin) is covered for good by the one over it: what is never seen can only come through
    (P-0059).
    Two kinds of faces go. With a `margin`: all that is covered as she stands and lies further than that (never nearer than 12 mm) from any
    edge of the upper cloth
    that is seen itself (the end of a saree that lies under its own next round is none). And always: what comes through in one of MOVES
    and is covered as she stands. Of a skirt the lowest `hem` metres stay, for whoever sees in there. `round_her`: the upper cloth
    goes round her without an opening, so all of the skirt above its hem goes, but for the two centimetres at the waist."""

    rest(rig)
    at, facing, cv, tree, b = as_it_stands(cloth, ob)
    mid = sum(cv, Vector()) / len(cv)
    used = {}
    for p in outside(b):
        for k in p.edge_keys:
            used[k] = used.get(k, 0) + 1

    ends = [cv[i] for k, n in used.items() if n == 1 for i in k]
    ends = [q for q in ends if not covered(tree, q, out_from(mid, q), 0.003)]
    edge = kdtree.KDTree(max(1, len(ends)))
    [edge.insert(q, i) for i, q in enumerate(ends)]
    edge.balance()
    low = min(q.z for q in at)
    under = np.array(
        [q.z > low + hem and covered(tree, q, n if n.dot(out_from(mid, q)) > 0 else -n, -0.006) for q, n in zip(at, facing, strict=False)]
    )
    inside = np.array([edge.find(q)[2] if ends else 9.0 for q in at])
    deep = under & (margin is not None and inside > margin)
    under &= inside > 0.012
    through = np.zeros(len(at), bool)
    for move, aims in MOVES.items():
        rest(rig)
        for bone, child, to in aims:
            aim(rig, P + bone, P + child, to)
        sit(rig, float(move == "sitting"))
        now, _, _, over, _ = as_it_stands(cloth, ob)
        for i in np.nonzero(under & ~deep & ~through)[0]:
            loc, no, _, _far = over.find_nearest(now[i], 0.06)
            if loc is not None and (now[i] - loc).dot(no) > -0.0015:
                through[i] = True
    rest(rig)
    sit(rig, 0.0)
    gone, had = cut_away(ob, under, through, deep, round_her, at, low, hem)
    print(
        f"GARMENT {ob.name} under {cloth.name}: {len(gone)} of {int(had)} faces are never seen and are left out ({int(through.sum())} "
        "points came through)"
    )
