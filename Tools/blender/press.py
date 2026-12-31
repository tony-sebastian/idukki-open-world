"""What lies under a cloth gives way to it, as he stands and in every move."""

import os

import bpy
import numpy as np
from cloth_sides import between, edge_of, facing, hands, inside, lining, middle, open_edge, outer, outside, own_place, pressed, unfold
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree
from poses import MOVES, P, aim, rest, sit, smooth


def how_deep(me, B, seen, R, reach, deep, tree, through, begins, full, rim, edge, under):
    go = np.zeros(len(me.vertices))
    way = {}
    at = [B @ v.co for v in seen.vertices]
    no = [(R @ v.normal).normalized() for v in seen.vertices]
    for i, (q, n) in enumerate(zip(at, no, strict=False)):
        hit, cn, _, _ = tree.find_nearest(q, reach)
        if hit is not None and cn.dot(n) < -0.3 and (q - hit).length < reach:
            cn = -cn  # (loose cloth may face either way)
        if hit is None or (q - hit).dot(cn) > through or (abs(n.dot(cn)) < 0.3 and (q - hit).length > 0.006):
            continue  # (by the nearest cloth and the way the cloth faces, not her own point's way: a point in a fold faces anywhere)
        go[i] = deep * float(smooth(begins, full, edge.find(hit)[2] if rim else 1.0))
        way[i] = cn
    go[hands(under)] = 0.0
    return go, way


def press_points(go, layer, blocks, way, Bi, me, near):
    for i, g in enumerate(go):
        if g <= 0:
            continue
        n = way[i] + 0.6 * sum((way[j] for j in near[i] if j in way), Vector()) / max(sum(j in way for j in near[i]), 1)
        d = Bi.to_3x3() @ (n.normalized() * -float(g))
        if layer:
            layer.data[i].co += d
        else:
            for k in blocks:
                k.data[i].co += d
            me.vertices[i].co += d


def press_under(under, cloth, deep=0.006, begins=0.002, full=0.018, reach=0.020, through=0.004, key=None):
    """What lies under cloth is pressed in by it: every point of `under` (her skin, or a garment nearer to her) that `cloth`
    covers goes in by up to `deep`, nothing at the cloth's edge (where it would show as a dent) and all of it from `full`
    inwards. This is the rule that ends skin seen through clothes (PROBLEMS P-0031; the owner, 2026-12-30: "this should not
    happen, all the dresses so far have this issue"): two surfaces a few millimetres apart, carried by the same bones, still
    part by a millimetre or two in a bent joint, and a gap that small cannot be kept by letting cloth out, pose by pose. The
    body stays whole; nothing is taken away. key=None presses it for good (people who never undress); a name puts it into a
    shape of that name, which is worn with the garment and goes when it is taken off."""
    if "press" in os.environ.get("IDUKKI_BREAK", ""):
        return 0  # broken on purpose, to prove that through() sees it (tests are proved by breaking what they guard)

    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    W = cloth.matrix_world
    ev = cloth.evaluated_get(dg).data
    pts = [W @ v.co for v in ev.vertices]
    tree = BVHTree.FromPolygons(pts, outer(cloth, ev))
    used = {}
    for p in outside(ev):
        for e in p.edge_keys:
            used[e] = used.get(e, 0) + 1
    edge, rim = edge_of(pts, used)
    me = under.data
    B = under.matrix_world
    Bi = B.inverted()
    R = B.to_3x3().normalized()
    seen = under.evaluated_get(dg).data
    near = [[] for _ in me.vertices]
    for e in me.edges:
        a, c = e.vertices
        near[a].append(c)
        near[c].append(a)
    go, way = how_deep(me, B, seen, R, reach, deep, tree, through, begins, full, rim, edge, under)
    if key and not me.shape_keys:
        under.shape_key_add(name="Basis")
    layer = under.shape_key_add(name=key) if key else None
    blocks = me.shape_keys.key_blocks if me.shape_keys else []
    pairs = lining(under, me)
    for i, j in pairs.items():
        go[i] = go[j]
        way.pop(i, None)
        if j in way:
            way[i] = way[j]
    before = facing(me)
    press_points(go, layer, blocks, way, Bi, me, near)
    if layer:
        layer.value = 1.0
    elif not pairs:
        unfold(me, before)
    me.update()
    say = f"{int((go > 0).sum())} points of {under.name} pressed in under {cloth.name}, up to {1000 * go.max():.0f} mm"
    print("GARMENT " + say)
    return int((go > 0).sum())


def give_way(need, near, palm, only, most, total, me, pairs, Bi, B, before):
    soft = need.copy()
    for _ in range(2):
        soft = np.maximum(soft, [0.55 * max([soft[k] for k in nb], default=0) for nb in near])
    soft[palm] = 0
    if only is not None:
        soft[~only] = 0
    give = np.minimum(soft, most - total)
    total += give
    me.update()
    ns = [v.normal.copy() for v in me.vertices]
    keys = me.shape_keys.key_blocks if me.shape_keys else []
    for i, j in pairs.items():
        give[i] = give[j]
        ns[i] = ns[j]
    for j in np.nonzero(give > 0)[0]:
        d = Bi @ ((B.to_3x3() @ ns[j]).normalized() * -float(give[j]))
        me.vertices[j].co += d
        for k in keys:
            k.data[int(j)].co += d
    if not pairs:
        unfold(me, before)
    return total


def press_in_move(moves, move, rig, aims, dg, under, B, f0, cloth, me, closed, gaps, need, v0, spare, homes, pairs):
    if moves and move not in moves:
        return dg
    rest(rig)
    for bone, child, to in aims:
        aim(rig, P + bone, P + child, to)
    sit(rig, float(move == "sitting"))
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    ev = under.evaluated_get(dg).data
    now = [B @ v.co for v in ev.vertices]
    tree = BVHTree.FromPolygons(now, f0)
    ce = cloth.evaluated_get(dg).data
    cv = [cloth.matrix_world @ v.co for v in ce.vertices]
    ct = BVHTree.FromPolygons(cv, outer(cloth, ce))
    beyond = open_edge(me, now)
    R = B.to_3x3().normalized()
    for i, q in enumerate(cv + middle(cv, gaps)):
        loc, no, f, dist = tree.find_nearest(q, 0.05)
        if loc is None or (q - loc).dot(no) >= 0.0008:
            continue
        if not closed:
            if (dist > 0.003 and beyond(loc)) or tree.ray_cast(loc + no * 0.0008, no, 0.03)[0] is not None:
                continue  # (beside it; or in the crease of his hip as he sits: pressed for that, the boxer crumpled, 22 mm deep)
            if (dist < 0.03 and abs((q - loc).normalized().dot(no)) > 0.5) or dist < 0.0008:
                for j in f0[f]:
                    need[j] = max(need[j], -(q - loc).dot(no) + spare)
            continue
        d = dist if inside(tree, q) else (-dist if dist < 0.0008 else None)
        if d is None or tree.ray_cast(loc + no * 0.0008, no, 0.03)[0] is not None or (d > 0 and pressed(tree, now, homes[i], q, f0, v0)):
            continue
        for j in f0[f]:
            need[j] = max(need[j], d + spare)
    for j, v in enumerate(ev.vertices):
        if j in pairs:
            continue
        q, no = now[j], (R @ v.normal).normalized()
        hit, cn, _, far = ct.ray_cast(q - no * 0.0002, -no, 0.016)
        if (
            hit is None
            or abs(cn.dot(no)) < 0.4
            or tree.ray_cast(q + no * 0.0008, no, 0.03)[0] is not None
            or (closed and not inside(tree, (q + hit) / 2))
        ):
            continue
        need[j] = max(need[j], far + spare)
    return dg


def edge_of_the_cloth(cloth, used):
    ends = [cloth.matrix_world @ cloth.data.vertices[i].co for k, n in used.items() if n == 1 for i in k]
    edge = kdtree.KDTree(max(1, len(ends)))
    [edge.insert(q, i) for i, q in enumerate(ends)]
    edge.balance()
    return edge, ends


def sides_and_neighbours(me):
    near = [[] for _ in me.vertices]
    sides = {}
    for p in outside(me):
        for k in p.edge_keys:
            sides[k] = sides.get(k, 0) + 1
    closed = (
        sum(n == 1 for n in sides.values()) < 60
    )  # a body (her eyes and mouth have small openings); a garment is open, and has no inside to be in: there the side it faces decides
    for e in me.edges:
        a, c = e.vertices
        near[a].append(c)
        near[c].append(a)
    return closed, near


def press_until_clear(under, cloth, rig, rounds=8, most=0.028, spare=0.002, edge_free=0.004, moves=None, only=None):
    """After press_under: the cloth is tried on in every one of MOVES, and wherever skin still comes through, that skin is pressed in
    by what was missing (and the skin round it a little less, so no dent), until none does or `most` is reached. The cloth is never moved:
    moved
    cloth stands off as a frill (P-0031)."""

    if "press" in os.environ.get("IDUKKI_BREAK", ""):
        return
    me = under.data
    B = under.matrix_world
    Bi = B.inverted().to_3x3()
    closed, near = sides_and_neighbours(me)
    rest(rig)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    f0 = outer(under, me)
    total = np.zeros(len(me.vertices))
    used = {}
    pairs = lining(under, me)
    palm = hands(under)
    for p in outside(cloth.data):
        for k in p.edge_keys:
            used[k] = used.get(k, 0) + 1
    edge, ends = edge_of_the_cloth(cloth, used)
    before = facing(me)
    tried = 0
    while tried < rounds:
        tried += 1
        need = np.zeros(len(me.vertices))
        rest(rig)
        dg.update()
        v0 = [B @ v.co for v in under.evaluated_get(dg).data.vertices]
        t0 = BVHTree.FromPolygons(v0, f0)
        still = [cloth.matrix_world @ v.co for v in cloth.evaluated_get(dg).data.vertices]
        gaps = between(cloth.data)
        homes = [own_place(t0, f0, v0, q) for q in still + middle(still, gaps)]
        for move, aims in MOVES.items():
            dg = press_in_move(moves, move, rig, aims, dg, under, B, f0, cloth, me, closed, gaps, need, v0, spare, homes, pairs)
        rest(rig)
        for j in np.nonzero(need)[0]:
            if ends and edge.find(v0[j])[2] < edge_free:
                need[j] = 0  # at the very edge it would be seen as a dent
        need[palm] = 0
        if only is not None:
            need[~only] = 0
        if not need.any():
            break
        total = give_way(need, near, palm, only, most, total, me, pairs, Bi, B, before)
        me.update()
    print(f"GARMENT {under.name} pressed until clear of {cloth.name}: {tried} rounds, at most {1000 * total.max():.0f} mm")
