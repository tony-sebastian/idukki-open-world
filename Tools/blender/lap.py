"""A cloth over his lap rises as he sits."""

import itertools
import math

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from poses import MOVES, P, aim, rest, smooth


def lay_over_lap(at, now, stood, first, lap, joint, faces):
    """The front of a folded mundu as he sits. Both its halves lie together like a taut string from the waist straight over the fold of
    his lap and on along his thighs; every line of the cloth keeps its length, and every layer its place over the one under it. (Bent
    into the fold the border came out crumpled; smoothed, it shrank to a cord; with only the upper half laid, a ledge stood where it met
    the lower: all seen on 2026-12-30.) `stood`: the points as he stands; `first`: the number of the lifted half's first point."""
    H = stood[:first]
    waist = H[H[:, 1] < joint[1] + 0.010, 2].max()
    tops = np.nonzero((H[:, 1] < joint[1] + 0.010) & (H[:, 2] > waist - 0.012))[0]
    outer_ = BVHTree.FromPolygons([Vector(q) for q in H], faces)
    front = smooth(joint[1] + 0.045, joint[1] - 0.045, stood[:, 1])
    wide = 0.72 * np.abs(H[tops, 0]).max()
    known = np.abs(stood[:, 0]) <= wide
    done = np.zeros(len(stood), bool)
    for i in np.nonzero((front > 0) & known)[0]:
        x0, y0, z0 = stood[i]
        w = np.exp(-(((H[tops, 0] - x0) / 0.012) ** 2)) + 1e-9
        w /= w.sum()
        start = (now[tops] * w[:, None]).sum(0)
        far = max(0.0, float((H[tops, 2] * w).sum() - z0))
        hit = outer_.ray_cast(Vector((x0, y0 - 0.10, min(z0, waist - 0.012))), Vector((0, 1, 0)), 0.16)[0]
        off = float(np.clip(hit.y - y0, -0.012, 0.014)) if hit is not None else 0.0  # which layer it is
        x = float(now[i][0])
        line = [(0.0, float(start[2]))]  # (how far in front of the waist, how high): the lap under this line
        for step in np.arange(0.004, 0.50, 0.004):
            hit = lap.ray_cast(Vector((x, float(start[1]) - step, float(start[2]) + 0.10)), Vector((0, 0, -1)), 0.30)[0]
            if hit is not None:
                line.append((float(step), hit.z))
        if len(line) < 3:
            continue  # beside his thigh: there is no lap under it
        hull = []  # the string: the upper hull of the line
        for q in line:
            while (
                len(hull) > 1
                and (hull[-1][0] - hull[-2][0]) * (q[1] - hull[-2][1]) - (hull[-1][1] - hull[-2][1]) * (q[0] - hull[-2][0]) >= 0
            ):
                hull.pop()
            hull.append(q)
        for a, b in itertools.pairwise(hull):
            long = math.hypot(b[0] - a[0], b[1] - a[1])
            if far <= long:
                break
            if b is not hull[-1]:
                far -= long  # (past the end of the lap it goes on the way it was going)
        t = far / max(long, 1e-6)
        n = ((a[1] - b[1]) / max(long, 1e-6), (b[0] - a[0]) / max(long, 1e-6))
        to = np.array([x, start[1] - (a[0] + (b[0] - a[0]) * t + n[0] * off), a[1] + (b[1] - a[1]) * t + n[1] * off])
        at[i] = to
        done[i] = True
    # Round the outside of his thighs there is no lap to measure: the cloth there goes the way its neighbours nearer the middle go, less and
    # less.
    shift = at - now
    for i in np.nonzero((front > 0) & ~known)[0]:
        near = np.nonzero(
            done & (stood[:, 0] * stood[i, 0] > 0) & (np.abs(stood[:, 0]) > wide - 0.030) & (np.abs(stood[:, 2] - stood[i, 2]) < 0.03)
        )[0]
        if not len(near):
            continue
        w = np.exp(-(((stood[near, 2] - stood[i, 2]) / 0.010) ** 2)) + 1e-9
        at[i] = now[i] + front[i] * (shift[near] * w[:, None]).sum(0) / w.sum()


def near_the_lap(rest0, joint, may):
    near_lap = np.array(
        [
            float(
                smooth(joint[1] - 0.005, joint[1] - 0.045, q[1])
                * smooth(joint[2] - 0.05, joint[2] + 0.02, q[2])
                * smooth(joint[2] + 0.24, joint[2] + 0.16, q[2])
            )
            for q in rest0
        ]
    )
    may &= near_lap > 0.02
    return may, near_lap


def lift_clear(at, trees, now, n, may, ends, up, most, gap, count, near_lap):
    for r in range(30):
        moved = 0
        want = np.zeros((n, 3))
        for i in np.nonzero(may)[0]:
            q = Vector(at[i])
            for t in trees:  # what is over him there: the highest thing found looking down on the point from in front and above
                hit, no, _, _far = t.ray_cast(q + up * most, -up, most + gap)
                if hit is not None and no.dot(up) > -0.2 and (hit + up * gap - q).dot(up) > 1e-4:
                    want[i] += np.array(hit + up * gap - q)
                    q = hit + up * gap
                    moved += 1
        at += want
        shift = at - now
        if r < 26:
            A = np.zeros_like(shift)
            np.add.at(A, ends[:, 0], shift[ends[:, 1]])
            np.add.at(A, ends[:, 1], shift[ends[:, 0]])
            shift = np.where(may[:, None], 0.6 * shift + 0.4 * A / count, 0) * np.minimum(1, near_lap * 2.5)[:, None]
            at = now + shift
        if not moved:
            break
    return at


def remember_shape(ob, name, W, me, at, now, turn, names):
    key = ob.shape_key_add(name=name, from_mix=False)
    Wi = np.array(W.inverted())[:3, :3]
    for v in me.vertices:
        d = at[v.index] - now[v.index]
        if np.linalg.norm(d) < 1e-5:
            continue
        total = sum(g.weight for g in v.groups if names[g.group] in turn) or 1.0
        M = sum(turn[names[g.group]] * (g.weight / total) for g in v.groups if names[g.group] in turn)
        key.data[v.index].co = v.co + Vector(Wi @ np.linalg.solve(M + 1e-3 * np.eye(3), d))
    return key


def rises_as_he_sits(ob, unders, rig, points=None, gap=0.004, most=0.06, name="Sits"):
    """As he sits the lap comes up, and whatever lies over it (a shirt's tail, the lifted half of a folded mundu) lies on top of it and does
    not sink in. That is a shape of the garment, worked out in the sitting pose and carried back through the bones; the game brings it in
    as his hips bend (0 standing, 1 with the thighs level). `points`: only these numbers may move."""
    rest(rig)
    me = ob.data
    n = len(me.vertices)
    may = np.zeros(n, bool)
    may[list(points) if points is not None else slice(None)] = True
    # Only in front, where the lap meets the belly: beside and behind him the lap does not rise, and there is always something "over" a
    # point.
    rest0 = np.array([ob.matrix_world @ v.co for v in me.vertices])
    joint = np.array(rig.matrix_world @ rig.data.bones[P + "LeftUpLeg"].head_local)
    may, near_lap = near_the_lap(rest0, joint, may)
    for bone, child, to in MOVES["sitting"]:
        aim(rig, P + bone, P + child, to)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    W = ob.matrix_world
    now = np.array([W @ v.co for v in ob.evaluated_get(dg).data.vertices])
    trees = []
    for u in unders:
        ev = u.evaluated_get(dg).data
        trees.append(BVHTree.FromPolygons([u.matrix_world @ v.co for v in ev.vertices], [tuple(p.vertices) for p in ev.polygons]))
    G = rig.matrix_world
    turn = {b.name: np.array(G @ rig.pose.bones[b.name].matrix @ b.matrix_local.inverted() @ G.inverted())[:3, :3] for b in rig.data.bones}
    names = {g.index: g.name for g in ob.vertex_groups}
    ends = np.array([e.vertices[:] for e in me.edges])
    count = np.maximum(np.bincount(ends.ravel(), minlength=n), 1)[:, None]
    at = now.copy()
    up = Vector((0, -0.35, 1)).normalized()
    at = lift_clear(at, trees, now, n, may, ends, up, most, gap, count, near_lap)
    if points is not None:
        first = min(points)
        at = now.copy()
        lay_over_lap(at, now, rest0, first, trees[0], joint, [tuple(p.vertices) for p in me.polygons if all(i < first for i in p.vertices)])
    if not me.shape_keys:
        ob.shape_key_add(name="Basis")
    key = remember_shape(ob, name, W, me, at, now, turn, names)
    key.value = 0.0
    rest(rig)
    print(f"GARMENT {ob.name} rises over the lap as he sits: up to {1000 * np.linalg.norm(at - now, axis=1).max():.0f} mm")
    return key
