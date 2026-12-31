"""Which side of a cloth is out, where its edges are, and what lies inside what."""

import numpy as np
from mathutils import Vector, kdtree
from mathutils.interpolate import poly_3d_calc


def outside(data):
    """The faces of the outer side of a piece of cloth. A lined piece (womens_wear.lined) has an inner side too, facing the other way: asked
    which side of the cloth a point is on, that side gives the wrong answer (every mundu over a lined boxer "came through" it by 5 cm).
    It is written on the faces ("lining"), because their order changes when they are cut into triangles."""
    mark = data.attributes.get("lining")
    return [p for p in data.polygons if not (mark and mark.data[p.index].value)]


def outer(ob, data):
    return [tuple(p.vertices) for p in outside(data)]


def open_edge(data, pts):
    """Is this place on the open edge of a piece of cloth? What lies beyond the edge is beside the cloth, neither over nor under it."""

    used = {}
    for p in outside(data):
        for k in p.edge_keys:
            used[k] = used.get(k, 0) + 1
    rim = [pts[a].lerp(pts[b], k / 6) for (a, b), n in used.items() if n == 1 for k in range(6)]
    tree = kdtree.KDTree(max(1, len(rim)))
    [tree.insert(q, n) for n, q in enumerate(rim)]
    tree.balance()
    return (lambda q: tree.find(q)[2] < 0.003) if rim else (lambda q: False)


def lining(ob, me):
    """Of a lined piece: for every point of its inner side and edge, the nearest point of its outer side. Pressed, both go together, or the
    lining would come out through the cloth. Empty for cloth without a lining and for skin."""

    if "lining" not in me.attributes:
        return {}
    out = sorted({i for f in outer(ob, me) for i in f})
    known = set(out)
    tree = kdtree.KDTree(len(out))
    [tree.insert(me.vertices[i].co, i) for i in out]
    tree.balance()
    return {v.index: tree.find(v.co)[1] for v in me.vertices if v.index not in known}


def between(me):
    """The middles of every edge and every face, as sets of points: skin can come out between a cloth's points and leave each of them clear
    (P-0045)."""
    return [tuple(e.vertices) for e in me.edges] + [tuple(p.vertices) for p in me.polygons]


def middle(points, sets):
    return [sum((points[i] for i in k), Vector()) / len(k) for k in sets]


def hands(ob):
    """Which points of a body are its hands (and fingers). Cloth never presses a hand in: a hand that touches a skirt is before it, not
    under it (P-0045)."""
    named = {g.index for g in ob.vertex_groups if "Hand" in g.name or "Finger" in g.name}
    out = np.zeros(len(ob.data.vertices), bool)
    for v in ob.data.vertices:
        total = sum(g.weight for g in v.groups) or 1.0
        out[v.index] = sum(g.weight for g in v.groups if g.group in named) > 0.3 * total
    return out


def facing(me):
    return [p.normal.copy() for p in me.polygons]


def unfold(me, before, rounds=40):
    """No face of a skin that is pressed may turn over (P-0045: in the hollow between her breasts points were pushed past each other, and a
    flap of skin turned inside out came out through
    two garments). Points of faces that have turned against `before` are drawn to the middle of their neighbours until none is turned."""
    near = [[] for _ in me.vertices]
    keys = me.shape_keys.key_blocks if me.shape_keys else []
    first = None
    for e in me.edges:
        a, c = e.vertices
        near[a].append(c)
        near[c].append(a)
    for r in range(rounds):
        me.update()
        bad = {i for p, n in zip(me.polygons, before, strict=False) if p.normal.dot(n) < 0.15 for i in p.vertices}
        first = len(bad) if first is None else first
        if not bad:
            break
        for i in bad:
            bad = bad | set(near[i]) if r > 12 else bad  # (a stubborn fold: its surroundings help)
        to = {i: sum((me.vertices[k].co for k in near[i]), Vector()) / len(near[i]) - me.vertices[i].co for i in bad}
        for i, d in to.items():
            me.vertices[i].co += d * 0.6
            for k in keys:
                k.data[i].co += d * 0.6
    if first:
        print(
            f"GARMENT {int(first)} points of {me.name} had folded over and were laid flat, in {int(r)} "
            f"rounds{f', {len(bad)} are left' if bad else ''}"
        )


def edge_of(pts, used):
    rim = [pts[a].lerp(pts[b], k / 4) for (a, b), n in used.items() if n == 1 for k in range(4)]
    edge = kdtree.KDTree(max(len(rim), 1))
    [edge.insert(q, i) for i, q in enumerate(rim)]
    edge.balance()
    return edge, rim


def inside(tree, q):
    """Is the point inside this closed surface? Counted by how many times a line out of it crosses the surface, in three
    directions, two of which must agree. (The side of the nearest face, used before, is wrong at a sharp fold.)"""
    odd = 0
    for way in (Vector((0.21, 0.93, 0.30)), Vector((-0.55, -0.80, 0.24)), Vector((0.88, -0.35, 0.33))):
        n, at, d = 0, q, way.normalized()
        while n < 40:
            hit = tree.ray_cast(at, d)[0]
            if hit is None:
                break
            n += 1
            at = hit + d * 1e-5
        odd += n % 2
    return odd >= 2


def own_place(tree, polys, verts, q):
    """The place on her that a point of cloth lies over as she stands: the face, how far each of its corners counts, and where it is."""

    loc, _, f, _ = tree.find_nearest(q)
    return polys[f], poly_3d_calc([verts[i] for i in polys[f]], loc), loc


def pressed(tree, verts, place, q, polys, stood):
    """Is cloth at q shut in between flesh and flesh? In a bent joint belly and thigh meet as she sits, and the cloth in the
    crease is pressed by the other side of it: that is flesh against cloth, as on anybody, and nothing is seen through
    anything. It is so when her own skin under that cloth is itself inside her, or when what the cloth has gone into is a part
    of her that lies more than 2 cm from the cloth's own place when she stands (`stood`: her points then)."""

    ids, w, home = place
    own = sum((verts[i] * x for i, x in zip(ids, w, strict=False)), Vector())
    no = tree.find_nearest(own)[1]
    if inside(tree, own + no * 0.001):
        return True
    loc, _, f, _ = tree.find_nearest(q)
    there = sum((stood[i] * x for i, x in zip(polys[f], poly_3d_calc([verts[i] for i in polys[f]], loc), strict=False)), Vector())
    return (there - home).length > 0.02
