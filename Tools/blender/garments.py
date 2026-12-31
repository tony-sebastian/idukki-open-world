"""Clothes made as cloth, for the people built by make_human.py and make_people.py.

Each garment starts as the shape the cloth would hang in (the outline of the body above it, with ease), is let fall by Blender's
cloth solver against the body, and is then given its edges, its picture and the bones it follows.

Blender space: Z up, the man faces -Y, his left is +X, metres. The body is in its rest pose (arms lowered, legs a little apart).
Nothing here needs MPFB.  docs/CHARACTERS.md says how the result is judged.
"""

import itertools
import math
import os
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

P = "mixamorig:"
ARM = ("Arm", "ForeArm", "Hand", "Shoulder")


# Where the mundu is tied, over the hip joints, in metres. It was 0.110: from behind, with the shirt off, the band of the boxer showed
# over the cloth (film of 2026-12-30). A mundu is tied at the navel, over what is worn under it.
WAIST = 0.140


def smooth(a, b, x):
    t = np.clip((np.asarray(x, dtype=np.float64) - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def aim(rig, name, child, target):
    """Turns a bone about its head so that its child's head lies in the direction asked for."""
    from mathutils import Matrix

    if name == P + "*":
        return as_in_the_game(rig, target)
    R = rig.matrix_world
    h = R @ rig.pose.bones[name].head
    c = R @ rig.pose.bones[child].head
    q = (c - h).normalized().rotation_difference(Vector(target).normalized())
    pb = rig.pose.bones[name]
    pb.matrix = R.inverted() @ (Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ (R @ pb.matrix))
    bpy.context.view_layer.update()
    return None


def stand(rig, arms=None):
    """Legs under him as he stands. Clothes are made on a standing man: made on the rest pose, with its legs apart, a mundu comes
    out a tent. `arms`: degrees his upper arms are held out from straight down, for a body that rests with its arms half raised; a
    sleeve cut on a raised arm stands off the shoulder like a box once the arm hangs."""
    for side, s in (("Left", 1), ("Right", -1)):
        aim(rig, P + side + "UpLeg", P + side + "Leg", (s * 0.045, -0.02, -1))
        aim(rig, P + side + "Leg", P + side + "Foot", (s * 0.02, 0.03, -1))
        if arms is not None:
            t = math.tan(math.radians(arms))
            aim(rig, P + side + "Arm", P + side + "ForeArm", (s * t, 0.0, -1))
            aim(rig, P + side + "ForeArm", P + side + "Hand", (s * t * 0.8, -0.06, -1))


def rest(rig):
    for pb in rig.pose.bones:
        pb.matrix_basis.identity()
    bpy.context.view_layer.update()


# Ways a person stands and moves that clothes must survive (the owner, 2026-12-30: "skin can be seen through the dress in some
# places; with the mundu and shirt too"; and no skin is taken away under clothes any more: "it should not be something hollow").
# Each is a list of (bone, its child, the direction the child lies in from it): -Y is forward, +X her left, Z up.
MOVES = {
    "standing": [],
    "stride, left leg forward": [
        ("LeftUpLeg", "LeftLeg", (0.04, -0.60, -1)),
        ("LeftLeg", "LeftFoot", (0.02, -0.15, -1)),
        ("RightUpLeg", "RightLeg", (-0.04, 0.38, -1)),
        ("RightLeg", "RightFoot", (-0.02, 0.75, -1)),
    ],
    "stride, right leg forward": [
        ("RightUpLeg", "RightLeg", (-0.04, -0.60, -1)),
        ("RightLeg", "RightFoot", (-0.02, -0.15, -1)),
        ("LeftUpLeg", "LeftLeg", (0.04, 0.38, -1)),
        ("LeftLeg", "LeftFoot", (0.02, 0.75, -1)),
    ],
    "a high step": [("LeftUpLeg", "LeftLeg", (0.05, -1.0, -0.55)), ("LeftLeg", "LeftFoot", (0.02, 0.10, -1))],
    "sitting": [
        ("LeftUpLeg", "LeftLeg", (0.09, -1.0, -0.06)),
        ("LeftLeg", "LeftFoot", (0.02, -0.05, -1)),
        ("RightUpLeg", "RightLeg", (-0.09, -1.0, -0.06)),
        ("RightLeg", "RightFoot", (-0.02, -0.05, -1)),
    ],
    "arms down": [
        ("LeftArm", "LeftForeArm", (0.14, 0.0, -1)),
        ("LeftForeArm", "LeftHand", (0.10, -0.10, -1)),
        ("RightArm", "RightForeArm", (-0.14, 0.0, -1)),
        ("RightForeArm", "RightHand", (-0.10, -0.10, -1)),
    ],
    "arms forward": [("LeftArm", "LeftForeArm", (0.10, -1.0, -0.15)), ("RightArm", "RightForeArm", (-0.10, -1.0, -0.15))],
    "arms up": [("LeftArm", "LeftForeArm", (0.35, 0.0, 1)), ("RightArm", "RightForeArm", (-0.35, 0.0, 1))],
}


def weigh(ob, weights, share):
    """Gives points of `ob` other weights by share(point), 0 to 1. weights(points) -> one dict of bone -> weight each. Where one garment
    lies on another they are given the same: then they cannot part in any movement."""
    W = ob.matrix_world
    pts = np.array([W @ v.co for v in ob.data.vertices])
    new = weights(pts)
    for v, q, w in zip(ob.data.vertices, pts, new, strict=False):
        k = float(share(q))
        if k <= 0:
            continue
        total = sum(w.values()) or 1.0
        mix = {ob.vertex_groups[g.group].name: g.weight * (1 - k) for g in v.groups}
        for b, x in w.items():
            mix[P + b] = mix.get(P + b, 0.0) + x / total * k
        best = sorted(mix.items(), key=lambda kv: -kv[1])[:4]
        whole = sum(x for _, x in best)
        for g in list(v.groups):
            ob.vertex_groups[g.group].remove([v.index])
        for b, x in best:
            if x > 0.002 * whole:
                (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add([v.index], x / whole, "REPLACE")


def halves(ob):
    """A cloth folded over itself (a mundu folded up) as two: the half that hangs, and the half lifted over it. Each knows its points'
    numbers in the whole."""
    base = int(ob["lifted_from"])
    two = []
    for name, wanted in (("hanging half", lambda i: i < base), ("lifted half", lambda i: i >= base)):
        part = ob.copy()
        part.data = ob.data.copy()
        part.name = ob.name + " " + name
        bpy.context.scene.collection.objects.link(part)
        del part["lifted_from"]
        bm = bmesh.new()
        bm.from_mesh(part.data)
        tag = bm.verts.layers.int.new("whole")
        bm.verts.ensure_lookup_table()
        for v in bm.verts:
            v[tag] = v.index
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not wanted(v.index)], context="VERTS")
        bm.verts.ensure_lookup_table()
        part_of = [v[tag] for v in bm.verts]
        bm.to_mesh(part.data)
        bm.free()
        two.append((part, part_of))
    return two


def hidden_under(ob, cloth, rig, margin=0.015):
    """Which points of a garment are wholly covered by the one over it as he stands, `margin` and more in from that one's edges. Only these
    may be pressed: a garment pressed where it is seen is torn (the shirt's button line and the mundu's pleats, 2026-12-30)."""
    from mathutils import kdtree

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


def close_inside(ob, like, height, wide, spokes=40):
    """Closes a skirt inside, at a height, with its own cloth: who looks up from her hem (she lies on the ground) sees petticoat with her
    legs in it, and
    never her innerwear. `like`: the skirt whose shape and movement it takes, whole; the faces are added to `ob`."""
    at = [like.matrix_world @ v.co for v in like.data.vertices]
    band = [i for i, q in enumerate(at) if abs(q.z - height) < 0.03]
    mid = sum((at[i] for i in band), Vector()) / len(band)
    ring = []
    for k in range(spokes):
        way = 2 * math.pi * k / spokes
        d = Vector((math.cos(way), math.sin(way), 0))
        near = max(band, key=lambda i: (at[i] - mid).normalized().dot(d) - 0.2 * abs(at[i].z - height))
        far = (at[near] - mid).dot(d)
        ring.append(
            (
                Vector((mid.x, mid.y, height)) + d * far * wide,
                {like.vertex_groups[g.group].name: g.weight for g in like.data.vertices[near].groups if g.weight > 0.001},
            )
        )
    centre = {}
    for _, w in ring:
        for bone, x in w.items():
            centre[bone] = centre.get(bone, 0.0) + x / spokes
    names = {g.name: g.index for g in ob.vertex_groups}
    for bone in centre:
        if bone not in names:
            names[bone] = ob.vertex_groups.new(name=bone).index
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    weights = bm.verts.layers.deform.verify()
    uv = bm.loops.layers.uv.active
    bm.faces.ensure_lookup_table()
    one = bm.faces[0].loops[0][uv].uv.copy() if uv else None
    back = ob.matrix_world.inverted()

    def point(q, w):
        v = bm.verts.new(back @ q)
        for bone, x in w.items():
            v[weights][names[bone]] = x
        for key in bm.verts.layers.shape.values():
            v[key] = v.co
        return v

    rim = [point(q, w) for q, w in ring]
    heart = point(Vector((mid.x, mid.y, height)), centre)
    for a, b in zip(rim, rim[1:] + rim[:1], strict=False):
        f = bm.faces.new((b, a, heart))
        f.smooth = True  # it looks down, to where one can look in
        if uv:
            for loop in f.loops:
                loop[uv].uv = one
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    print(f"GARMENT {ob.name} is closed inside at {height:.2f} m")


def leave_out_unseen(ob, cloth, rig, margin=None, hem=0.0, round_her=False):
    """Takes away what of a garment (or of her skin) is covered for good by the one over it: what is never seen can only come through
    (P-0059).
    Two kinds of faces go. With a `margin`: all that is covered as she stands and lies further than that (never nearer than 12 mm) from any
    edge of the upper cloth
    that is seen itself (the end of a saree that lies under its own next round is none). And always: what comes through in one of MOVES
    and is covered as she stands. Of a skirt the lowest `hem` metres stay, for whoever sees in there. `round_her`: the upper cloth
    goes round her without an opening, so all of the skirt above its hem goes, but for the two centimetres at the waist."""
    from mathutils import kdtree

    def stand():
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

    rest(rig)
    at, facing, cv, tree, b = stand()
    mid = sum(cv, Vector()) / len(cv)
    used = {}
    for p in outside(b):
        for k in p.edge_keys:
            used[k] = used.get(k, 0) + 1

    def covered(q, way, start):  # by the cloth, whichever way one looks at it from outside
        up = Vector((0, 0, 1))
        side = way.cross(up)
        return all(
            tree.ray_cast(q + d.normalized() * start, d.normalized(), 0.25)[0] is not None
            for d in (way, way + side * 0.5, way - side * 0.5, way + up * 0.4, way - up * 0.4)
        )

    def out_from(q):
        d = Vector((q.x - mid.x, q.y - mid.y, 0))
        return d.normalized() if d.length > 1e-4 else Vector((0, -1, 0))

    ends = [cv[i] for k, n in used.items() if n == 1 for i in k]
    ends = [q for q in ends if not covered(q, out_from(q), 0.003)]
    edge = kdtree.KDTree(max(1, len(ends)))
    [edge.insert(q, i) for i, q in enumerate(ends)]
    edge.balance()
    low = min(q.z for q in at)
    under = np.array(
        [q.z > low + hem and covered(q, n if n.dot(out_from(q)) > 0 else -n, -0.006) for q, n in zip(at, facing, strict=False)]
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
        now, _, _, over, _ = stand()
        for i in np.nonzero(under & ~deep & ~through)[0]:
            loc, no, _, _far = over.find_nearest(now[i], 0.06)
            if loc is not None and (now[i] - loc).dot(no) > -0.0015:
                through[i] = True
    rest(rig)
    sit(rig, 0.0)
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
    print(
        f"GARMENT {ob.name} under {cloth.name}: {len(gone)} of {int(had)} faces are never seen and are left out ({int(through.sum())} "
        "points came through)"
    )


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
    if points is not None:
        first = min(points)
        at = now.copy()
        lay_over_lap(at, now, rest0, first, trees[0], joint, [tuple(p.vertices) for p in me.polygons if all(i < first for i in p.vertices)])
    if not me.shape_keys:
        ob.shape_key_add(name="Basis")
    key = ob.shape_key_add(name=name, from_mix=False)
    Wi = np.array(W.inverted())[:3, :3]
    for v in me.vertices:
        d = at[v.index] - now[v.index]
        if np.linalg.norm(d) < 1e-5:
            continue
        total = sum(g.weight for g in v.groups if names[g.group] in turn) or 1.0
        M = sum(turn[names[g.group]] * (g.weight / total) for g in v.groups if names[g.group] in turn)
        key.data[v.index].co = v.co + Vector(Wi @ np.linalg.solve(M + 1e-3 * np.eye(3), d))
    key.value = 0.0
    rest(rig)
    print(f"GARMENT {ob.name} rises over the lap as he sits: up to {1000 * np.linalg.norm(at - now, axis=1).max():.0f} mm")
    return key


def press_layers(rig, layers, deep=()):
    """Everything that is worn, given from the skin outwards. Between garments: what lies over rises as he sits (`rises_as_he_sits`), and
    in the other moves the one under it is pressed in, a few millimetres and only where it is wholly covered (`deep`: an inner, which
    may be pressed as the skin is: under a mundu nobody sees its cloth close). Then the skin is pressed in by all of them, until nothing
    comes through. A shape "Sits" that a garment already has is kept."""
    still = [m for m in MOVES if m != "sitting"]

    def has(o):
        return bool(o.data.shape_keys and "Sits" in o.data.shape_keys.key_blocks)

    for ob in layers[1:]:
        if "lifted_from" in ob and not has(ob):
            (low, ids), (up, _) = halves(ob)
            press_until_clear(low, up, rig, most=0.004, moves=still, only=hidden_under(low, up, rig))
            for i, j in enumerate(ids):
                ob.data.vertices[j].co = low.data.vertices[i].co
            ob.data.update()
            base = int(ob["lifted_from"])
            rises_as_he_sits(ob, [low], rig, points=range(base, len(ob.data.vertices)))
            bpy.data.objects.remove(low)
            bpy.data.objects.remove(up)
    for k in range(len(layers) - 2, 0, -1):
        under = layers[k]
        inner = under in deep
        for over in layers[k + 1 :]:
            if inner:
                press_under(under, over, deep=0.004, through=0.012, reach=0.03)
                press_until_clear(under, over, rig, most=0.007)  # (there is about 9 mm of room under a boxer)
            else:
                press_until_clear(under, over, rig, most=0.008, moves=still, only=hidden_under(under, over, rig))
                if "lifted_from" not in over and not has(over):
                    rises_as_he_sits(over, [under], rig)
    for over in layers[1:]:
        if over not in deep:
            press_under(layers[0], over, deep=0.010, through=0.016, reach=0.03)
    for over in layers[1:]:
        press_until_clear(layers[0], over, rig, most=0.030)


def as_in_the_game(rig, bones):
    """The whole skeleton as Unity poses it (data/game_poses.json, written by LayersPreview.Poses): each bone carries the body from its rest
    by a matrix."""
    from mathutils import Matrix

    R = rig.matrix_world
    Ri = R.inverted()
    carried = {}
    for pb in rig.pose.bones:
        short = pb.name.replace(P, "")
        above = carried.get(pb.parent.name, Matrix.Identity(4)) if pb.parent else Matrix.Identity(4)
        S = above
        if short in bones:
            m = bones[short]
            S = Ri @ Matrix((m[0:4], m[4:8], m[8:12], (0, 0, 0, 1))) @ R
        carried[pb.name] = S
        at = pb.bone.matrix_local
        pb.matrix_basis = at.inverted() @ above.inverted() @ S @ at
    bpy.context.view_layer.update()


def moves_of_the_game():
    """Her clothes are tried on in the poses the game really puts her in, besides our own: seated on a bench with her knees apart, two
    layers parted that never did here (P-0057)."""
    import json

    for name, bones in json.loads(
        Path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "data", "game_poses.json")).read_text(encoding="utf-8")
    ).items():
        MOVES[name] = [("*", "", bones)]


def sit(rig, on=1.0):
    """The shapes that belong to sitting, on or off, on everything he wears."""
    for o in bpy.data.objects:
        if o.type == "MESH" and o.data.shape_keys and "Sits" in o.data.shape_keys.key_blocks:
            o.data.shape_keys.key_blocks["Sits"].value = on


def go_with_skin(cloth, body, rig, reach=0.045, angle=35.0, keep=None):
    """Weights for loose cloth (a shirt, a blouse): copied from her or his skin, point for point, only where the cloth lies on it
    (within `reach`, facing the same way within `angle` degrees); every other point (under an arm, a sleeve's hanging side, a loose
    front) is filled so that it is the mean of its neighbours over the cloth. The nearest skin of a sleeve's underside is the trunk:
    copied there too, the sleeve tore and the arm came out of it. (Abdrashitov and others, 2023, "Robust skin weights transfer via
    weight inpainting"; seen at work in MeshTailor.) keep(point): points whose own weights stay as they are."""
    from mathutils.interpolate import poly_3d_calc

    W, B = cloth.matrix_world, body.matrix_world
    bv = [B @ v.co for v in body.data.vertices]
    bf = [tuple(p.vertices) for p in body.data.polygons]
    tree = BVHTree.FromPolygons(bv, bf)
    me = cloth.data
    n = len(me.vertices)
    bones = [b.name for b in rig.data.bones]
    col = {b: i for i, b in enumerate(bones)}
    hers = {g.index: col[g.name] for g in body.vertex_groups if g.name in col}
    own = {g.index: col[g.name] for g in cloth.vertex_groups if g.name in col}
    M = np.zeros((n, len(bones)))
    known = np.zeros(n, bool)
    near = math.cos(math.radians(angle))
    me.update()
    for v in me.vertices:
        q = W @ v.co
        loc, no, f, d = tree.find_nearest(q)
        for i, x in zip(bf[f], poly_3d_calc([bv[i] for i in bf[f]], loc), strict=False):
            for g in body.data.vertices[i].groups:
                if g.group in hers:
                    M[v.index, hers[g.group]] += g.weight * x
        known[v.index] = d < reach and (W.to_3x3() @ v.normal).normalized().dot(no) > near
        if keep and keep(q):
            M[v.index] = 0
            known[v.index] = True
            for g in v.groups:
                if g.group in own:
                    M[v.index, own[g.group]] = g.weight
    where = {}
    home = np.array(
        [where.setdefault(tuple(round(c, 5) for c in v.co), v.index) for v in me.vertices]
    )  # points at one place (a seam in the picture) are one point of the cloth
    L = np.zeros((n, n), np.float32)
    for e in me.edges:
        a, b = home[e.vertices[0]], home[e.vertices[1]]
        L[a, b] = L[b, a] = 1.0 if a != b else 0.0
    reps = np.unique(home)
    free = reps[~known[reps]]
    held = reps[known[reps]]
    if len(free) and len(held):
        A = np.diag(np.maximum(L[free].sum(1), 1e-6)) - L[np.ix_(free, free)] + 1e-6 * np.eye(len(free))
        M[free] = np.clip(np.linalg.solve(A, L[np.ix_(free, held)] @ M[held]), 0, None)
    M = M[home]
    cloth.vertex_groups.clear()
    groups = {}
    for i in range(n):
        best = np.argsort(-M[i])[:4]
        whole = M[i, best].sum()
        for j in best:
            if whole > 0 and M[i, j] > 0.004 * whole:
                groups.setdefault(j, cloth.vertex_groups.get(bones[j]) or cloth.vertex_groups.new(name=bones[j])).add(
                    [i], float(M[i, j] / whole), "REPLACE"
                )
    print(f"GARMENT {cloth.name} goes with the skin: {len(held)} of {len(reps)} points copied, {len(free)} filled between them")
    return len(free)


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
    from mathutils import kdtree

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
    from mathutils import kdtree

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
    from mathutils import kdtree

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
    rim = [pts[a].lerp(pts[b], k / 4) for (a, b), n in used.items() if n == 1 for k in range(4)]
    edge = kdtree.KDTree(max(len(rim), 1))
    [edge.insert(q, i) for i, q in enumerate(rim)]
    edge.balance()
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
    if layer:
        layer.value = 1.0
    elif not pairs:
        unfold(me, before)
    me.update()
    say = f"{int((go > 0).sum())} points of {under.name} pressed in under {cloth.name}, up to {1000 * go.max():.0f} mm"
    print("GARMENT " + say)
    return int((go > 0).sum())


def press_until_clear(under, cloth, rig, rounds=8, most=0.028, spare=0.002, edge_free=0.004, moves=None, only=None):
    """After press_under: the cloth is tried on in every one of MOVES, and wherever skin still comes through, that skin is pressed in
    by what was missing (and the skin round it a little less, so no dent), until none does or `most` is reached. The cloth is never moved:
    moved
    cloth stands off as a frill (P-0031)."""
    from mathutils import kdtree

    if "press" in os.environ.get("IDUKKI_BREAK", ""):
        return
    me = under.data
    B = under.matrix_world
    Bi = B.inverted().to_3x3()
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
    ends = [cloth.matrix_world @ cloth.data.vertices[i].co for k, n in used.items() if n == 1 for i in k]
    edge = kdtree.KDTree(max(1, len(ends)))
    [edge.insert(q, i) for i, q in enumerate(ends)]
    edge.balance()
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
            if moves and move not in moves:
                continue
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
                if (
                    d is None
                    or tree.ray_cast(loc + no * 0.0008, no, 0.03)[0] is not None
                    or (d > 0 and pressed(tree, now, homes[i], q, f0, v0))
                ):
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
        rest(rig)
        for j in np.nonzero(need)[0]:
            if ends and edge.find(v0[j])[2] < edge_free:
                need[j] = 0  # at the very edge it would be seen as a dent
        need[palm] = 0
        if only is not None:
            need[~only] = 0
        if not need.any():
            break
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
        me.update()
    print(f"GARMENT {under.name} pressed until clear of {cloth.name}: {tried} rounds, at most {1000 * total.max():.0f} mm")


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
    from mathutils.interpolate import poly_3d_calc

    loc, _, f, _ = tree.find_nearest(q)
    return polys[f], poly_3d_calc([verts[i] for i in polys[f]], loc), loc


def pressed(tree, verts, place, q, polys, stood):
    """Is cloth at q shut in between flesh and flesh? In a bent joint belly and thigh meet as she sits, and the cloth in the
    crease is pressed by the other side of it: that is flesh against cloth, as on anybody, and nothing is seen through
    anything. It is so when her own skin under that cloth is itself inside her, or when what the cloth has gone into is a part
    of her that lies more than 2 cm from the cloth's own place when she stands (`stood`: her points then)."""
    from mathutils.interpolate import poly_3d_calc

    ids, w, home = place
    own = sum((verts[i] * x for i, x in zip(ids, w, strict=False)), Vector())
    no = tree.find_nearest(own)[1]
    if inside(tree, own + no * 0.001):
        return True
    loc, _, f, _ = tree.find_nearest(q)
    there = sum((stood[i] * x for i, x in zip(polys[f], poly_3d_calc([verts[i] for i in polys[f]], loc), strict=False)), Vector())
    return (there - home).length > 0.02


def through(rig, body, layers, least=0.0005, say=print):
    """Where does anything come through what is worn over it? `layers`: (name, objects) from her skin outwards; every layer is
    looked at against her body and against every layer under it, in every one of MOVES, both ways: points of the cloth that lie
    under the surface they should cover (or nearer than `least` over it), and points of that surface that stand out through the
    cloth between the cloth's own points. Returns {(layer, move): (points through, deepest)}."""
    from mathutils.bvhtree import BVHTree

    made = []
    split = []  # a garment folded over itself is two layers: its own fold must not sink into it
    for name, obs in layers:
        folded = [o for o in obs if "lifted_from" in o]
        if not folded:
            split.append((name, obs))
            continue
        low, up = zip(*[[h[0] for h in halves(o)] for o in folded], strict=False)
        made += low + up
        split += [(name, [o for o in obs if o not in folded] + list(low)), (name + "'s lifted half", list(up))]
    layers = split
    found = {}
    touched = {}
    palm = hands(body)
    rest(rig)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    ev = body.evaluated_get(dg).data
    v0 = [body.matrix_world @ v.co for v in ev.vertices]
    f0 = [tuple(p.vertices) for p in ev.polygons]
    t0 = BVHTree.FromPolygons(v0, f0)
    gaps = {o.name: between(o.data) for _, obs in layers for o in obs}
    places = {}
    for name, obs in layers:
        places[name] = []
        for o in obs:
            at = [o.matrix_world @ v.co for v in o.evaluated_get(dg).data.vertices]
            places[name].append([own_place(t0, f0, v0, q) for q in at + middle(at, gaps[o.name])])
    for move, aims in MOVES.items():
        rest(rig)
        for bone, child, to in aims:
            aim(rig, P + bone, P + child, to)
        sit(rig, float(move == "sitting"))
        dg = bpy.context.evaluated_depsgraph_get()
        dg.update()

        def shape(ob, dg=dg):
            ev = ob.evaluated_get(dg)
            W = ob.matrix_world
            R = W.to_3x3().normalized()
            v = [W @ v.co for v in ev.data.vertices]
            f = outer(ob, ev.data)
            shown = {i for g in f for i in g}
            return (
                v,
                BVHTree.FromPolygons(v, f),
                [R @ v.normal if v.index in shown else None for v in ev.data.vertices],
                open_edge(ev.data, v),
            )

        under = [("her body", [shape(body)])]
        for name, obs in layers:
            mine = [shape(o) for o in obs]
            n = 0
            deep = 0.0

            def bad(q, d, how, move=move, name=name):
                nonlocal n, deep
                n += 1
                deep = max(deep, d)
                if os.environ.get("IDUKKI_THROUGH") and (n % 8 == 1 or os.environ["IDUKKI_THROUGH"] == "all"):
                    say(f"  through: {move}, {name}, {how} at ({q.x:.3f}, {q.y:.3f}, {q.z:.3f}), {1000 * d:.1f} mm")

            for below, shapes in under:
                for verts, tree, normals, beyond in shapes:
                    hers = below == "her body"
                    for (pts, cloth, faces, _), place, o in zip(mine, places[name], obs, strict=False):
                        sets = gaps[o.name]
                        ways = [
                            None if any(faces[i] is None for i in k) else sum((faces[i] for i in k), Vector()).normalized() for k in sets
                        ]
                        for q, home, way in zip(pts + middle(pts, sets), place, faces + ways, strict=False):
                            loc, no, f, dist = tree.find_nearest(q, 0.05)
                            if loc is None or way is None:
                                continue  # (nothing near; or a point of its lining, which is not seen)
                            if not hers and dist > 0.003 and beyond(loc):
                                continue
                            if way.dot(no) < -0.2:
                                continue  # the cloth's own inner side, which faces her: what is seen is its outer side
                            d = (q - loc).dot(no)
                            if not hers and d < 0 and dist > 0.0008 and abs((q - loc).normalized().dot(no)) < 0.5:
                                continue  # past the edge of an open piece: beside it, not under it
                            if hers and d < least and dist >= least:
                                d = -dist if inside(tree, q) else dist
                            if d >= least or tree.ray_cast(loc + no * 0.0008, no, 0.03)[0] is not None:
                                # (under a fold of what is below, the crease of her hip as she sits: nobody can see in there, and no cloth
                                # could lie anywhere else)
                                continue
                            if hers and d < 0 and pressed(tree, verts, home, q, f0, v0):
                                continue
                            if hers and palm[f0[f][0]]:
                                touched[(name, move)] = max(touched.get((name, move), 0.0), -d)
                                continue
                            bad(q, -d, "under " + below)
                        for at, (q, no) in enumerate(zip(verts, normals, strict=False)):
                            if no is None or (hers and palm[at]):
                                continue
                            hit, cn, _, far = cloth.ray_cast(q - no * 0.0002, -no, 0.012)
                            if hit is None or abs(cn.dot(no)) < 0.4 or tree.ray_cast(q + no * 0.0008, no, 0.03)[0] is not None:
                                continue
                            if hers and not inside(tree, (q + hit) / 2):
                                # (between a point that stands out and the cloth under it there is flesh; if there is none, the point only
                                # faces the wrong way, in a fold)
                                continue
                            bad(q, far, below + " standing out through it")
            found[(name, move)] = (n, deep)
            under.append((name, mine))
    rest(rig)
    sit(rig, 0.0)
    worst = {}
    [bpy.data.objects.remove(o) for o in made]
    for (name, move), (n, deep) in found.items():
        if n:
            worst.setdefault(name, []).append(f"{move} {int(n)} ({1000 * deep:.0f} mm)")
    for name, _ in layers:
        say(
            "GARMENT through: {}: {}".format(
                name, "; ".join(worst[name]) if name in worst else f"nothing comes through it, in any of {len(MOVES)} moves"
            )
        )
    for (name, move), deep in touched.items():
        say(
            f"GARMENT through: her hand goes {1000 * deep:.0f} mm into the {name}, {move} (a matter of how the arm is held, not of the "
            "cloth)"
        )
    return found


def layers_pictures(rig, layers, folder, size=(300, 560), high=0.80, span=1.75):
    """Everything she wears in a flat colour of its own, from eight sides in every one of MOVES: what `Tools/dev/layers_islands.py` reads.
    through() counts points and
    can be led astray by skin that has folded over itself; a picture cannot. `layers`: (name, objects), her body first."""
    import json

    tints = [
        (0.51, 0.35, 0.24),
        (0.95, 0.95, 0.95),
        (0.05, 0.05, 0.05),
        (0.90, 0.16, 0.16),
        (0.24, 0.43, 0.90),
        (0.98, 0.63, 0.16),
        (0.24, 0.86, 0.30),
        (0.60, 0.20, 0.80),
    ]
    table = {"air": (0.5, 0.5, 0.5)}
    os.makedirs(folder, exist_ok=True)
    was = {}
    for (name, obs), tint in zip(layers, tints, strict=False):
        table[name] = tint
        m = bpy.data.materials.new("Flat " + name)
        m.use_nodes = True
        nodes = m.node_tree
        nodes.nodes.clear()
        glow, end = nodes.nodes.new("ShaderNodeEmission"), nodes.nodes.new("ShaderNodeOutputMaterial")
        glow.inputs[0].default_value = (*tint, 1)
        nodes.links.new(glow.outputs[0], end.inputs[0])
        for o in obs:
            was[o] = [x.material for x in o.material_slots]
            [setattr(x, "material", m) for x in o.material_slots]
    Path(os.path.join(folder, "layers.json")).write_text(
        json.dumps({k: [round(255 * c) for c in v] for k, v in table.items()}), encoding="utf-8"
    )
    scene = bpy.context.scene
    hidden = [o for o in scene.objects if o.type == "MESH" and o not in was and not o.hide_render]
    [setattr(o, "hide_render", True) for o in hidden]
    w = bpy.data.worlds.new("flat")
    w.color = (0.5, 0.5, 0.5)
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.5, 0.5, 1)
    old_world, scene.world = scene.world, w
    cam = bpy.data.objects.new("flat", bpy.data.cameras.new("flat"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = span
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 0
    scene.cycles.filter_width = 0.01
    scene.view_settings.view_transform = "Raw"
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.image_settings.file_format = "PNG"
    for move, aims in MOVES.items():
        rest(rig)
        for bone, child, to in aims:
            aim(rig, P + bone, P + child, to)
        sit(rig, float(move == "sitting"))
        for k in range(8):
            turn = k * math.pi / 4
            tilt = -0.12 if k % 2 else 0.12
            cam.location = (math.sin(turn) * 6 * math.cos(tilt), -math.cos(turn) * 6 * math.cos(tilt), high + 6 * math.sin(tilt))
            cam.rotation_euler = (math.pi / 2 - tilt, 0, turn)
            scene.render.filepath = os.path.join(folder, f"layer_{move.replace(',', '').replace(' ', '_')}_{int(k)}.png")
            bpy.ops.render.render(write_still=True)
    rest(rig)
    sit(rig, 0.0)
    scene.world = old_world
    bpy.data.objects.remove(cam)
    scene.cycles.max_bounces = 12
    scene.cycles.filter_width = 1.5
    scene.view_settings.view_transform = "Standard"
    [setattr(o, "hide_render", False) for o in hidden]
    for o, old in was.items():
        [setattr(x, "material", m) for x, m in zip(o.material_slots, old, strict=False)]


def bare(man, hidden):
    """Removes skin that clothes cover for good: `hidden(point, bone)` says which. Skin left under cloth pokes through it the moment he
    moves."""
    gone = np.array([bool(hidden(p, m)) for p, m in zip(man.co, man.main, strict=False)])
    bm = bmesh.new()
    bm.from_mesh(man.body.data)
    bm.verts.ensure_lookup_table()
    born = bm.verts.layers.int["born"]
    faces = [f for f in bm.faces if all(gone[v[born]] for v in f.verts)]
    n = len(bm.faces)
    bmesh.ops.delete(bm, geom=faces, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(man.body.data)
    bm.free()
    man.body.data.update()
    print(f"GARMENT skin: {len(faces)} of {n} faces are under cloth and removed")


def part(man, name, belongs):
    """Takes the skin for which `belongs(point, bone)` holds out of the body into a part of its own, bound like the body."""
    body = man.body
    take = np.array([bool(belongs(p, m)) for p, m in zip(man.co, man.main, strict=False)])

    def keep(me, wanted):
        bm = bmesh.new()
        bm.from_mesh(me)
        born = bm.verts.layers.int["born"]
        gone = [f for f in bm.faces if all(take[v[born]] for v in f.verts) != wanted]
        bmesh.ops.delete(bm, geom=gone, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
        bm.free()
        me.update()

    made = body.copy()
    made.data = body.data.copy()
    made.name = name
    bpy.context.scene.collection.objects.link(made)
    keep(made.data, True)
    keep(body.data, False)
    print(f"GARMENT {name}: {len(made.data.vertices)} points of the skin are a part of their own")
    return made


class Man:
    """The body as numbers: where its points are, which bone each mostly follows, and the heights that clothes are cut by."""

    def __init__(self, body, rig):
        # The body as it stands now: clothes are made on a standing man and taken back to the rest pose by follow().
        self.body, self.rig = body, rig
        me = body.data
        W = body.matrix_world
        dg = bpy.context.evaluated_depsgraph_get()
        posed = body.evaluated_get(dg).data
        self.co = np.array([W @ v.co for v in posed.vertices])
        bones = {b.name for b in rig.data.bones}
        names = {
            g.index: (g.name.replace(P, "") if g.name.startswith(P) else "Head") for g in body.vertex_groups if g.name in bones
        }  # MPFB adds groups that are not bones; a face's own bones (jaw, lids, lips) are his head
        self.main = [max(((g.weight, names[g.group]) for g in v.groups if g.group in names), default=(0, ""))[1] for v in me.vertices]
        self.arm = np.array([any(k in m for k in ARM) for m in self.main])
        self.head = np.array([m in ("Head", "Neck") for m in self.main])
        self.floor = self.co[:, 2].min()
        self.top = self.co[:, 2].max()
        self.H = self.top - self.floor
        bm = bmesh.new()
        bm.from_mesh(me)
        born = bm.verts.layers.int.get("born") or bm.verts.layers.int.new(
            "born"
        )  # the number each point has now: bare() and part() remove points, and what was measured here goes by these numbers
        for v in bm.verts:
            v[born] = v.index
        bm.to_mesh(me)
        bm.free()

        def at(n):
            return rig.matrix_world @ rig.pose.bones[P + n].head

        R = rig.matrix_world
        self.moved = {
            b.name.replace(P, ""): np.array(R @ rig.pose.bones[b.name].matrix @ b.matrix_local.inverted() @ R.inverted())
            for b in rig.data.bones
        }  # where each bone has carried its flesh
        self.at = at
        self.hips = at("Hips").z
        self.knee = at("LeftLeg").z
        self.neck = at("Neck").z
        self.shoulder = at("LeftArm")
        self.elbow = at("LeftForeArm")
        trunk = self.co[~self.arm & ~self.head]

        def band(z):
            return trunk[np.abs(trunk[:, 2] - z) < 0.012]

        zs = np.arange(self.hips + 0.03, self.hips + 0.22, 0.01)
        widths = [np.ptp(band(z)[:, 0]) if len(band(z)) else 9 for z in zs]
        self.waist = float(zs[int(np.argmin(widths))])  # where the trunk is narrowest
        self.tree = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
        print(
            f"GARMENT man: height {self.H:.3f}, hips {self.hips - self.floor:.3f}, waist {self.waist - self.floor:.3f}, knee "
            f"{self.knee - self.floor:.3f} above the floor"
        )

    def outline(self, z, keep, angles, half=0.012):
        """How far the body reaches from its middle line at height z, in each direction: its convex outline, so cloth bridges the
        hollows."""
        pts = self.co[keep & (np.abs(self.co[:, 2] - z) < half)][:, :2]
        if len(pts) < 6:
            return None, None
        hull = convex(pts)
        c = np.array([0.0, (hull[:, 1].min() + hull[:, 1].max()) / 2])
        return rays(hull, c, angles), c


def convex(pts):
    pts = np.unique(np.round(pts, 5), axis=0)
    pts = pts[np.lexsort((pts[:, 1], pts[:, 0]))]

    def half(seq):
        out = []
        for p in seq:
            while len(out) >= 2 and np.cross(out[-1] - out[-2], p - out[-2]) <= 0:
                out.pop()
            out.append(p)
        return out

    lo, hi = half(pts), half(pts[::-1])
    return np.array(lo[:-1] + hi[:-1])


def rays(hull, c, angles):
    """Distance from c to the outline along each angle."""
    a, b = hull, np.roll(hull, -1, axis=0)
    out = np.zeros(len(angles))
    for i, t in enumerate(angles):
        d = np.array([math.cos(t), math.sin(t)])
        e = b - a
        den = d[0] * e[:, 1] - d[1] * e[:, 0]
        den = np.where(np.abs(den) < 1e-12, 1e-12, den)
        s = ((a[:, 0] - c[0]) * e[:, 1] - (a[:, 1] - c[1]) * e[:, 0]) / den
        u = ((a[:, 0] - c[0]) * d[1] - (a[:, 1] - c[1]) * d[0]) / den
        ok = (s > 0) & (u >= -1e-6) & (u <= 1 + 1e-6)
        out[i] = s[ok].max() if ok.any() else 0.0
    return out


def by_length(r, c, angles, n, start):
    """n points evenly spaced along the closed curve r(angle) about c, the first where the curve crosses the direction `start`."""
    k0 = int(np.argmin(np.abs(((angles - start + math.pi) % (2 * math.pi)) - math.pi)))
    order = np.roll(np.arange(len(angles)), -k0)
    pts = np.stack([c[0] + r[order] * np.cos(angles[order]), c[1] + r[order] * np.sin(angles[order])], 1)
    closed = np.vstack([pts, pts[:1]])
    seg = np.linalg.norm(np.diff(closed, axis=0), axis=1)
    s = np.concatenate([[0], np.cumsum(seg)])
    want = np.linspace(0, s[-1], n, endpoint=False)
    return np.stack([np.interp(want, s, closed[:, 0]), np.interp(want, s, closed[:, 1])], 1), s[-1]


def settle(
    ob,
    man,
    pinned,
    frames=45,
    moves=None,
    weight=0.22,
    bend=0.6,
    stiff=18.0,
    selfc=False,
    quality=10,
    flat=None,
    squeeze=None,
    apart=0.004,
    held=None,
    carried=None,
):
    """Lets the cloth fall against the body. `pinned` are vertex numbers that stay where they are (or follow `moves`, a list of
    (vertex numbers, offset) reached by the middle of the run: how cloth is pulled tight or tucked).
    `flat`: where every vertex lies when the cloth is spread on a table. The cloth then keeps the lengths it has there, not the
    lengths it was laid with: what was laid gathered opens into folds, and its picture is never stretched (the cloth skill's
    first rule). `squeeze`: how hard it resists being pushed together (cloth buckles far more easily than it stretches).
    `held`: {vertex number: 0..1} for places held only partly (the transition between what is tucked and what hangs free)."""
    scene = bpy.context.scene
    body = man.body
    g = ob.vertex_groups.new(name="pin")
    g.add([int(i) for i in pinned], 1.0, "REPLACE")
    for i, w in (held or {}).items():
        g.add([int(i)], float(w), "REPLACE")
    if flat is not None or moves or carried:
        ob.shape_key_add(name="Basis")
    if flat is not None:
        table = ob.shape_key_add(name="table", from_mix=False)
        table.value = 0.0
        for d, q in zip(table.data, flat, strict=False):
            d.co = Vector([float(x) for x in q])
    for f0, f1, idx, offs in carried or []:  # what is held is carried somewhere between two frames, as a hand carries the end of a cloth
        k_ = ob.shape_key_add(name="carry", from_mix=False)
        k_.value = 0.0  # (from the cloth as it lies, not from what the keys before it add up to: that carried it twice as far)
        for i, o in zip(idx, offs, strict=False):
            k_.data[int(i)].co = k_.data[int(i)].co + Vector([float(x) for x in o])
        k_.keyframe_insert("value", frame=f0)
        k_.value = 1.0
        k_.keyframe_insert("value", frame=f1)
        k_.value = 0.0
    if moves:
        key = ob.shape_key_add(name="pull")
        for idx, off in moves:
            for i, o in zip(idx, off if np.ndim(off) == 2 else [off] * len(idx), strict=False):
                key.data[int(i)].co = key.data[int(i)].co + Vector([float(x) for x in o])
        key.value = 0.0
        key.keyframe_insert("value", frame=1)
        key.value = 1.0
        key.keyframe_insert("value", frame=max(2, frames // 2))
    if not any(m.type == "COLLISION" for m in body.modifiers):
        body.modifiers.new("Collision", "COLLISION")
    body.collision.thickness_outer = 0.006
    body.collision.thickness_inner = 0.02
    body.collision.cloth_friction = 12.0
    body.collision.damping = 0.3
    m = ob.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality = quality
    s.mass = weight
    s.tension_stiffness = stiff
    s.compression_stiffness = stiff if squeeze is None else squeeze
    s.shear_stiffness = stiff * 0.4
    s.bending_stiffness = bend
    s.tension_damping = 8
    s.compression_damping = 8
    s.shear_damping = 8
    s.bending_damping = 0.8
    s.air_damping = 2.0
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    if flat is not None:
        s.rest_shape_key = table
    c = m.collision_settings
    c.use_collision = True
    c.collision_quality = 4
    c.distance_min = 0.005
    c.use_self_collision = selfc
    c.self_distance_min = apart
    m.point_cache.frame_start = 1
    m.point_cache.frame_end = frames
    scene.frame_start = 1
    scene.frame_end = frames
    for f in range(1, frames + 1):
        scene.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    out = np.array([ob.matrix_world @ v.co for v in ev.data.vertices])
    ob.modifiers.remove(m)
    scene.frame_set(1)
    if ob.data.shape_keys:
        ob.animation_data_clear()
        if ob.data.shape_keys.animation_data:
            ob.data.shape_keys.animation_data_clear()
        ob.shape_key_clear()
    ob.vertex_groups.remove(g)
    for v, p in zip(ob.data.vertices, out, strict=False):
        v.co = ob.matrix_world.inverted() @ Vector(p)
    ob.data.update()
    return out


def new_object(name, verts, faces, uvs=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(map(float, v)) for v in verts], [], [tuple(f) for f in faces])
    me.update()
    if uvs is not None:
        layer = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li, vi in zip(poly.loop_indices, poly.vertices, strict=False):
                layer.data[li].uv = (float(uvs[vi][0]), float(uvs[vi][1]))
    for p in me.polygons:
        p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def blur(ob, weights, passes=3):
    """Weights shared with the neighbours, so no seam shows where one bone hands over to the next."""
    near = [[] for _ in ob.data.vertices]
    for e in ob.data.edges:
        a, b = e.vertices
        near[a].append(b)
        near[b].append(a)
    for _ in range(passes):
        new = []
        for i, w in enumerate(weights):
            acc = dict(w)
            for j in near[i]:
                for bone, x in weights[j].items():
                    acc[bone] = acc.get(bone, 0.0) + x / max(1, len(near[i]))
            total = sum(acc.values()) or 1.0
            new.append({b: x / total for b, x in acc.items()})
        weights = new
    return weights


def follow(ob, man, weights, shapes=None):
    """Binds the cloth to the skeleton: weights is a list, one dict of bone -> weight for every vertex. The cloth was made on him as he
    stands; every point is taken back to the rest pose through the bones it follows. `shapes` are other ways the same cloth can lie
    (name -> points, as he stands), kept as shape keys."""
    groups = {}
    inv = np.array(ob.matrix_world.inverted())
    W = ob.matrix_world
    back = []
    for i, w in enumerate(weights):
        total = sum(w.values()) or 1.0
        M = sum(man.moved[bone] * (x / total) for bone, x in w.items())
        back.append(np.linalg.inv(M))
        v = ob.data.vertices[i]
        v.co = Vector((inv @ (back[i] @ np.append(np.array(W @ v.co), 1.0)))[:3])
        for bone, x in w.items():
            if x <= 0.001:
                continue
            if bone not in groups:
                groups[bone] = ob.vertex_groups.new(name=P + bone)
            groups[bone].add([i], x / total, "REPLACE")
    if shapes:
        ob.shape_key_add(name="Basis")
        for name, points in shapes.items():
            key = ob.shape_key_add(name=name, from_mix=False)
            for i, q in enumerate(points):
                key.data[i].co = Vector((inv @ (back[i] @ np.append(np.array(q), 1.0)))[:3])
    ob.parent = man.rig
    ob.matrix_parent_inverse = man.rig.matrix_world.inverted()
    m = ob.modifiers.new("Armature", "ARMATURE")
    m.object = man.rig


def skin_weights(man, pts, allow, blur=2):
    """The body's own weights at the nearest skin to each point, kept to the bones in `allow` (name -> name it counts as)."""
    me = man.body.data
    bones = {b.name for b in man.rig.data.bones}
    names = {g.index: g.name.replace(P, "") for g in man.body.vertex_groups if g.name in bones}
    inv = man.body.matrix_world.inverted()
    out = []
    for p in pts:
        loc, _, fi, _ = man.tree.find_nearest(Vector(p))
        w = {}
        if fi is None:
            out.append({"Hips": 1.0})
            continue
        poly = me.polygons[fi]
        local = inv @ loc
        d = [1.0 / ((me.vertices[v].co - local).length + 1e-4) for v in poly.vertices]
        for v, dv in zip(poly.vertices, d, strict=False):
            for g in me.vertices[v].groups:
                n = allow.get(names.get(g.group, ""))
                if n:
                    w[n] = w.get(n, 0.0) + g.weight * dv
        out.append(w or {"Hips": 1.0})
    return out


# ------------------------------------------------------------------------------------------------ the mundu
# How it is worn (the owner, 2026-12-29): one big rectangle of cloth. One end is brought round the body to the front on his left and
# held at the hip; the part that comes round to his right is gathered into pleats (njurukku) and tucked in at the waist on the right.
# It then hangs like a full skirt to the ankle, the pleats showing, the kara along the bottom and down the outer end. Madakki kuthu:
# the lower half is lifted and tucked at the waist OVER the shirt, so the tail of the shirt is under it. Let down, it falls back.
def curve(r, c, angles, start):
    """The closed curve r(angle) about c as a line of points, going clockwise seen from above (front, his right, back, his left) from
    the direction `start`; and the distance along it to each point."""
    k0 = int(np.argmin(np.abs(((angles - start + math.pi) % (2 * math.pi)) - math.pi)))
    order = np.roll(np.arange(len(angles))[::-1], -(len(angles) - 1 - k0))
    pts = np.stack([c[0] + r[order] * np.cos(angles[order]), c[1] + r[order] * np.sin(angles[order])], 1)
    closed = np.vstack([pts, pts[:1]])
    return closed, np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(closed, axis=0), axis=1))])


def at(closed, s, c, want):
    """Points at the distances `want` along such a curve (on past a full turn), and the outward direction at each."""
    w = np.asarray(want) % s[-1]
    xy = np.stack([np.interp(w, s, closed[:, 0]), np.interp(w, s, closed[:, 1])], 1)
    out = xy - c
    out /= np.linalg.norm(out, axis=1)[:, None]
    return xy, out


def mundu(man, image, folded=True, name="Mundu", step=0.0085, lap=0.10, gather=0.16):
    """The mundu, let down (to the ankle) or folded up (to the knee, the lifted half lying over it with the kara at its top)."""
    if folded:
        return mundu_folded(man, image, name)
    top = man.hips + WAIST
    low = man.knee + 0.020 if folded else man.floor + 0.065
    rows = round((top - low) / 0.0105)
    angles = np.linspace(-math.pi, math.pi, 240, endpoint=False)
    keep = ~man.arm
    zs = np.linspace(top, low, rows + 1)
    raw = [man.outline(z, keep, angles, half=0.02) for z in zs]
    hang, centres = [], []
    for k in range(len(raw)):  # a height with too few points of the body in it (the shin) takes the outline above
        if raw[k][0] is None:
            raw[k] = raw[k - 1]
    for k, z in enumerate(zs):  # cloth hangs from what is above it, drawn in a little as it goes down: it is wrapped, not a bell
        best = np.zeros(len(angles))
        c = raw[k][1]
        for j in range(k + 1):
            rj, cj = raw[j]
            best = np.maximum(best, (rj + (cj[1] - c[1]) * np.sin(angles)) * (1 - 0.18 * (zs[j] - z)))
        hang.append(np.maximum(best, raw[k][0]) + (0.011 if folded else 0.006))
        centres.append(c)  # folded up, it lies over the shirt tucked under it
    start = (
        -math.pi / 2 + 0.75
    )  # the cloth begins on his left at the front, goes round by his right and his back, and ends past a full turn on his right
    lines = [curve(hang[k], centres[k], angles, start) for k in range(rows + 1)]
    girths = [length[1][-1] for length in lines]
    girth = max(g for g, z in zip(girths, zs, strict=False) if z > man.hips - 0.13)
    # A mundu is a rectangle: every row is the same length (the girth of the seat, the lap, and what is gathered into the pleats).
    # Where the body is narrower the cloth laps further over itself.
    n = round((girth + lap + gather) / step)
    G = round((gather + 0.06) / step)
    rng = np.random.default_rng(5)
    col = np.arange(n)
    wave = np.cumsum(rng.normal(0, 1, n))
    wave = np.convolve(wave - wave.mean(), np.ones(9) / 9, "same")
    wave *= 0.004 / (np.abs(wave).max() + 1e-9)
    verts, turns = [], []
    for k, z in enumerate(zs):
        closed, s = lines[k]
        xy, out = at(closed, s, centres[k], col * step)
        turn = s[-1] / step
        turns.append(turn)
        lift = (
            0.0075 * smooth(turn - 12, turn + 2, col) - 0.002 * (1 - smooth(6, 20, col)) + wave * smooth(0.03, 0.15, top - z)
        )  # the outer end lies on top of the start; cloth is never dead flat
        verts.extend((xy[i, 0] + out[i, 0] * lift[i], xy[i, 1] + out[i, 1] * lift[i], z) for i in range(n))
    faces = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(rows) for i in range(n - 1)]
    ob = new_object(name, verts, faces, None)
    V = np.array(verts)
    pinned = list(range(3 * n))
    tight = []
    for i in pinned:
        # Tied at the waist: a hand's width is held to the body. The last stretch of the cloth is the njurukku: gathered into a third of
        # its length, in and out, and tucked at the waist on his right, so pleats fan down from there.
        k, c_ = i // n, i % n
        closed, s = lines[k]
        distance = c_ * step
        if c_ >= n - G:
            t = (c_ - (n - G)) / (G - 1)
            distance = (n - G) * step + t * (G * step) * 0.34
        xy, out = at(closed, s, centres[k], [distance])
        loc, no, _, _ = man.tree.find_nearest(Vector((xy[0][0], xy[0][1], zs[k])))
        layer = (
            (0.008 if folded else 0.004)
            + 0.006 * float(smooth(turns[k] - 12, turns[k] + 2, c_))
            + (0.004 * (1 if (c_ // 2) % 2 else -0.2) if c_ >= n - G else 0.0)
        )
        tight.append(np.array(loc) + np.array(no) * layer - V[i])
    out = settle(
        ob, man, pinned, frames=80, moves=[(pinned, np.array(tight))], weight=0.30, bend=0.45 if folded else 0.25, stiff=15.0, selfc=False
    )
    out = calm(ob, n, rows + 1, V, turns, passes=3 if folded else 1)
    print(
        f"GARMENT mundu ({'folded up' if folded else 'let down'}): {len(verts)} points ({n} x {rows + 1}), girth {min(girths):.3f} to "
        f"{girth:.3f}, top {top - man.floor:.3f} low {low - man.floor:.3f} above the floor; moved {np.abs(out - V).max():.3f} at most"
    )
    return finish_mundu(ob, man, n, rows, image, folded)


def calm(ob, n, rows, before, turns, passes=3):
    """After the fall: the small crumples a solver leaves are taken out (cloth this stiff has none), and the outer end is kept
    clear of the cloth it lies on."""
    me = ob.data
    P_ = np.array([ob.matrix_world @ v.co for v in me.vertices]).reshape(rows, n, 3)
    for _ in range(passes):
        Q = P_.copy()
        Q[:, 1:-1] = 0.5 * P_[:, 1:-1] + 0.25 * (P_[:, :-2] + P_[:, 2:])
        R = Q.copy()
        R[3:-1] = 0.5 * Q[3:-1] + 0.25 * (Q[2:-2] + Q[4:])
        P_ = R  # the held rows at the waist stay
    for k in range(rows):
        turn = int(turns[k])
        for i in range(turn, n):  # this point of the outer end lies over point i - turn of the start
            j = i - turn
            if j >= n:
                continue
            c = P_[k].mean(0)
            under = P_[k, j]
            out = P_[k, i] - c
            out[2] = 0
            d = np.linalg.norm(out)
            out /= d + 1e-9
            need = np.linalg.norm((under - c)[:2]) + 0.006
            if np.linalg.norm((P_[k, i] - c)[:2]) < need:
                P_[k, i, :2] = c[:2] + out[:2] * need
    flat = P_.reshape(-1, 3)
    inv = ob.matrix_world.inverted()
    for v, q in zip(me.vertices, flat, strict=False):
        v.co = inv @ Vector(q)
    me.update()
    return flat


def finish_mundu(ob, man, n, rows, image, folded):
    me = ob.data
    W = ob.matrix_world
    P_ = np.array([W @ v.co for v in me.vertices]).reshape(rows + 1, n, 3)
    ks = sorted({*list(range(0, rows + 1, 2)), rows})
    cs = sorted({*list(range(0, n, 2)), n - 1})
    P_ = P_[ks][:, cs]
    rows, n = len(ks) - 1, len(cs)  # the solver needed twice as many points as the eye does
    top, low = P_[0, :, 2].mean(), P_[rows, :, 2].mean()
    verts = [tuple(p) for p in P_.reshape(-1, 3)]
    faces = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(rows) for i in range(n - 1)]
    # Pictures: the cloth's picture has the kara along its bottom and down its outer end. Let down, the whole cloth shows. Folded up,
    # what hangs from the waist is the upper half, and the lower half is turned up over it with the kara now at its top.
    uvs = [((i / (n - 1)), (1 - k / rows) if not folded else 0.95 - 0.50 * k / rows) for k in range(rows + 1) for i in range(n)]

    def grid(points, uv, r, close_to=None):
        base = len(verts)
        verts.extend(points)
        uvs.extend(uv)
        faces.extend(
            [
                (base + k * n + i, base + (k + 1) * n + i, base + (k + 1) * n + i + 1, base + k * n + i + 1)
                for k in range(r)
                for i in range(n - 1)
            ]
        )
        return base

    centre = P_.mean(1)  # the middle of every row

    def outward(k, i):
        d = P_[k, i] - centre[k]
        d[2] = 0
        return d / (np.linalg.norm(d) + 1e-9)

    if folded:
        # the lifted half: from the fold at the knee up to its hem, which is tucked at the waist in front and sags to the seat behind
        R = 26
        shell, suv = [], []
        for j in range(R + 1):
            t = j / R
            for i in range(n):
                front = math.atan2(P_[0, i, 0] - centre[0][0], -(P_[0, i, 1] - centre[0][1]))
                hem = top - 0.012 - 0.105 * float(smooth(0.35, 2.3, abs(front)))
                z = low + t * (hem - low)
                k = (top - z) / (top - low) * rows
                k0 = int(np.clip(math.floor(k), 0, rows - 1))
                f = k - k0
                p = P_[k0, i] * (1 - f) + P_[k0 + 1, i] * f
                shell.append(tuple(p + outward(k0, i) * (0.0015 + 0.0035 * float(smooth(0.0, 0.25, t)))))
                suv.append((i / (n - 1), 0.45 * (1 - t)))
        base = grid(shell, suv, R)
        fold = [tuple(P_[rows, i] + outward(rows, i) * 0.0008 - np.array([0, 0, 0.004])) for i in range(n)]
        fb = len(verts)
        verts.extend(fold)
        uvs.extend([(i / (n - 1), 0.45) for i in range(n)])  # the round of the fold
        for i in range(n - 1):
            faces.append((rows * n + i, fb + i, fb + i + 1, rows * n + i + 1))
            faces.append((fb + i, base + i, base + i + 1, fb + i + 1))
        edge = [tuple(np.array(verts[base + R * n + i]) - outward(0, i) * 0.003 - np.array([0, 0, 0.004])) for i in range(n)]
        eb = len(verts)
        verts.extend(edge)
        uvs.extend([(i / (n - 1), 0.0) for i in range(n)])  # the hem has a thickness
        faces.extend((base + R * n + i, eb + i, eb + i + 1, base + R * n + i + 1) for i in range(n - 1))
    else:
        hem = [tuple(P_[rows, i] - outward(rows, i) * 0.003 + np.array([0, 0, 0.012])) for i in range(n)]
        hb = len(verts)
        verts.extend(hem)
        uvs.extend([(i / (n - 1), 0.0) for i in range(n)])
        faces.extend((rows * n + i + 1, hb + i + 1, hb + i, rows * n + i) for i in range(n - 1))
    made = new_object(ob.name + "_", verts, faces, uvs)
    name = ob.name
    bpy.data.objects.remove(ob, do_unlink=True)
    made.name = name
    ob = made
    me = ob.data
    face_out(me, float(centre[:, 0].mean()), float(centre[:, 1].mean()))
    mat = bpy.data.materials.new("Human_" + name)
    mat.use_nodes = True
    nd = mat.node_tree.nodes
    t = nd.new("ShaderNodeTexImage")
    t.image = image
    mat.node_tree.links.new(t.outputs[0], nd["Principled BSDF"].inputs["Base Color"])
    nd["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    me.materials.append(mat)
    V = np.array(verts)
    weights = []
    knee = man.knee
    # the waist follows the hips; below the seat the cloth goes with the thighs, below the knee with the shins; each leg by the side it
    # hangs on
    for p in V:
        left = float(smooth(-0.075, 0.075, p[0]))
        hips = 1.0 - 0.96 * float(smooth(0.095, 0.215, top - p[2]))
        shin = float(smooth(knee + 0.04, knee - 0.12, p[2]))
        leg = 1 - hips
        weights.append(
            {
                "Hips": hips,
                "LeftUpLeg": leg * left * (1 - shin),
                "RightUpLeg": leg * (1 - left) * (1 - shin),
                "LeftLeg": leg * left * shin,
                "RightLeg": leg * (1 - left) * shin,
            }
        )
    follow(ob, man, weights)
    return ob


def face_out(me, cx, cy):
    """Every face looks away from the body's middle line. The cloth solver pushes other cloth to the side a face looks to: a mundu
    whose faces look inward pulls the shirt inside it."""
    bm = bmesh.new()
    bm.from_mesh(me)
    wrong = [f for f in bm.faces if (c := f.calc_center_median()) and f.normal.x * (c.x - cx) + f.normal.y * (c.y - cy) < 0]
    bmesh.ops.reverse_faces(bm, faces=wrong)
    bm.to_mesh(me)
    bm.free()
    me.update()


def mundu_folded(man, image, name="Mundu", around=84):
    """Madakki kuthu. What hangs from the waist to the knee is the upper half of the cloth; the lower half is turned up over it, its
    hem (with the kara) tucked in front, a little below the waist; behind, it comes up level with the top of the cloth it lies on
    (owner, 2026-12-30: "behind it can come up to the hip, with the old mundu; only in front it sits a little lower"; it used to sag
    to the seat behind, which is the wrong way round). The cloth is drawn toward the tuck. It lies over
    the shirt, which is tucked under it."""
    top = man.hips + WAIST
    low = man.knee + 0.020
    rows = round((top - low) / 0.017)
    angles = np.linspace(-math.pi, math.pi, 240, endpoint=False)
    zs = np.linspace(top, low, rows + 1)
    raw = [man.outline(z, ~man.arm, angles, half=0.02) for z in zs]
    n = around + 1
    start = -math.pi / 2 - 0.30  # the cloth's end, with its kara, comes down the front a little to his right
    P_ = np.zeros((rows + 1, n, 3))
    front = np.zeros(n)
    for k, z in enumerate(zs):
        best = np.zeros(len(angles))
        c = raw[k][1]
        for j in range(k + 1):
            rj, cj = raw[j]
            best = np.maximum(best, (rj + (cj[1] - c[1]) * np.sin(angles)) * (1 - 0.18 * (zs[j] - z)))
        r = np.maximum(best, raw[k][0]) + 0.011
        ring, _ = by_length(r, c, angles, around, start)
        for i in range(n):
            q = ring[i % around]
            th = math.atan2(q[1] - c[1], q[0] - c[0])
            fr = math.atan2(q[0] - c[0], -(q[1] - c[1]))  # fr: 0 in front, growing to his left, pi behind
            if k == 0:
                front[i] = fr
            g = sum(w_ * math.sin(n_ * th + p_ + q_ * z * 7.0) for n_, w_, p_, q_ in FOLDS) / 2.5
            out = np.array([math.cos(th), math.sin(th)])
            P_[k, i] = (
                q[0] + out[0] * 0.003 * g * float(smooth(0.03, 0.2, top - z)),
                q[1] + out[1] * 0.003 * g * float(smooth(0.03, 0.2, top - z)),
                z,
            )
    P_[:, -1] = P_[:, 0]
    centre = P_.mean(1)

    def outward(k, i):
        d = P_[k, i] - centre[k]
        d[2] = 0
        return d / (np.linalg.norm(d) + 1e-9)

    verts = [tuple(p) for p in P_.reshape(-1, 3)]
    uvs = [(i / around, 0.95 - 0.50 * k / rows) for k in range(rows + 1) for i in range(n)]
    faces = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(rows) for i in range(around)]
    R = 17
    base = len(verts)
    girth = float(np.linalg.norm(np.diff(P_[0], axis=0), axis=1).sum())

    # The kara of the hem shows in front, where the cloth is tucked. Round the sides and behind it is not wanted as a line across his
    # back (owner, 2026-12-30: "no need to see it behind; the feel of the tuck in front and the kara going down there is enough"):
    # there the hem's own strip of the picture is left out, as if turned in.
    def plain(i):
        return 0.070 * float(smooth(0.75, 1.35, abs(front[i])))

    for j in range(R + 1):
        t = j / R
        for i in range(n):
            hem = top - 0.006 - 0.045 * (1.0 - float(smooth(0.45, 1.6, abs(front[i]))))
            z = low + t * (hem - low)
            k = (top - z) / (top - low) * rows
            k0 = int(np.clip(math.floor(k), 0, rows - 1))
            f = k - k0
            p = P_[k0, i] * (1 - f) + P_[k0 + 1, i] * f
            # drawn toward the tuck: ridges that fan out from it, strongest near it
            along_, down_ = front[i] / math.pi * girth * 0.5, top - z
            reach = math.hypot(along_, down_)
            pulled = (
                0.0045
                * math.sin(9.0 * math.atan2(down_, along_ + 1e-6))
                * float(smooth(0.03, 0.10, reach))
                * float(smooth(0.42, 0.14, reach))
            )
            verts.append(tuple(p + outward(k0, i) * (0.0015 + 0.0050 * float(smooth(0.0, 0.25, t)) + max(-0.002, pulled) * t)))
            uvs.append(
                (i / around, max(0.45 * (1 - t), plain(i)))
            )  # (never nearer than 4 mm where it is tucked: at 1 mm it sank into the half under it as he sat)
    faces += [
        (base + j * n + i, base + (j + 1) * n + i, base + (j + 1) * n + i + 1, base + j * n + i + 1)
        for j in range(R)
        for i in range(around)
    ]
    fb = len(verts)
    verts.extend([tuple(P_[rows, i] + outward(rows, i) * 0.0008 - np.array([0, 0, 0.004])) for i in range(n)])
    uvs.extend([(i / around, 0.45) for i in range(n)])  # the round of the fold
    for i in range(around):
        faces.append((rows * n + i, fb + i, fb + i + 1, rows * n + i + 1))
        faces.append((fb + i, base + i, base + i + 1, fb + i + 1))
    eb = len(verts)
    verts.extend([tuple(np.array(verts[base + R * n + i]) - outward(0, i) * 0.0035 - np.array([0, 0, 0.004])) for i in range(n)])
    uvs.extend([(i / around, plain(i)) for i in range(n)])  # the hem has a thickness
    for i in range(around):
        faces.append((base + R * n + i, eb + i, eb + i + 1, base + R * n + i + 1))
    ob = new_object(name, verts, faces, uvs)
    ob["lifted_from"] = base
    me = ob.data
    face_out(me, float(centre[:, 0].mean()), float(centre[:, 1].mean()))
    mat = bpy.data.materials.new("Human_" + name)
    mat.use_nodes = True
    nd = mat.node_tree.nodes
    t_ = nd.new("ShaderNodeTexImage")
    t_.image = image
    mat.node_tree.links.new(t_.outputs[0], nd["Principled BSDF"].inputs["Base Color"])
    nd["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    me.materials.append(mat)
    follow(ob, man, mundu_weights(man, np.array(verts), top))
    print(f"GARMENT mundu (folded up): {len(verts)} points, top {top - man.floor:.3f} low {low - man.floor:.3f} above the floor")
    return ob


def mundu_tied(man, image, cloth, name="Mundu", keep=0.34, borne_as=None):
    """The mundu folded up exactly as the folding movement leaves it (docs/ANIMATION.md): `cloth` is its last picture, columns round him by
    rows from
    waist to hem, as he stands. So nothing jumps when the movement is over. Fewer points where it lies flat, all of them where it is
    folded; then the same again turned inside out, because a sheet is lit on one side only. `borne_as`: the same cloth as he stands in it,
    whose bones it goes by:
    for the cloth worked out on him sitting and carried back to standing (sit_cloth.py)."""
    n, m = cloth.shape[:2]
    pts = cloth.reshape(-1, 3)
    quads = [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(n - 1) for j in range(m - 1)]
    ob = new_object(name + "_", pts, quads, [(k // m / (n - 1), 1 - (k % m) / (m - 1)) for k in range(n * m)])
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    d = ob.modifiers.new("fewer", "DECIMATE")
    d.ratio = keep
    d.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="fewer")
    me = ob.data
    one = [tuple(v.co) for v in me.vertices]
    tris = [tuple(p.vertices) for p in me.polygons]
    uv = [None] * len(one)
    for loop in me.loops:
        uv[loop.vertex_index] = tuple(me.uv_layers.active.data[loop.index].uv)
    c = len(one)
    bpy.data.objects.remove(ob, do_unlink=True)
    # which way is out: at the back, where nothing is folded, away from him
    A = np.array(one)
    back = [t for t in tris if A[list(t), 1].min() > 0.06]
    turn = sum(float(np.cross(A[t[1]] - A[t[0]], A[t[2]] - A[t[0]])[1]) for t in back) < 0
    if turn:
        tris = [t[::-1] for t in tris]
    made = new_object(name, one + one, tris + [tuple(c + i for i in t[::-1]) for t in tris], uv + uv)
    mark = made.data.attributes.new("lining", "INT", "FACE")
    mark.data.foreach_set("value", [0] * len(tris) + [1] * len(tris))
    mat = bpy.data.materials.new("Human_" + name)
    mat.use_nodes = True
    nd = mat.node_tree.nodes
    t = nd.new("ShaderNodeTexImage")
    t.image = image
    mat.node_tree.links.new(t.outputs[0], nd["Principled BSDF"].inputs["Base Color"])
    nd["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    made.data.materials.append(mat)
    follow(
        made, man, mundu_weights(man, np.array(one + one) if borne_as is None else on_cloth(borne_as, np.array(uv + uv)), man.hips + WAIST)
    )
    print(f"GARMENT {name}: {int(c)} points a side, as the folding leaves it")
    return made


def on_cloth(cloth, uv):
    """Where the points of the cloth's picture lie on `cloth` (columns by rows)."""
    n, m = cloth.shape[:2]
    c = np.clip(uv[:, 0], 0, 1) * (n - 1)
    q = np.clip(1 - uv[:, 1], 0, 1) * (m - 1)
    i = np.minimum(c.astype(int), n - 2)
    j = np.minimum(q.astype(int), m - 2)
    s = (c - i)[:, None]
    t = (q - j)[:, None]
    return (cloth[i, j] * (1 - s) + cloth[i + 1, j] * s) * (1 - t) + (cloth[i, j + 1] * (1 - s) + cloth[i + 1, j + 1] * s) * t


def mundu_weights(man, V, top):
    """The waist and what is tucked at it stay with the hips down to where the thigh bends (its joint lies 16 cm below the cloth's top;
    begun at 4 cm, the lap came up over the tuck and its kara as he sat, 2026-12-30); below the seat the cloth goes with the thighs, below
    the knee with the shins; each leg by the side it hangs on."""
    weights = []
    for p in V:
        left = float(smooth(-0.075, 0.075, p[0]))
        hips = 1.0 - 0.92 * float(smooth(0.04, 0.24, top - p[2]))
        shin = float(smooth(man.knee + 0.04, man.knee - 0.12, p[2]))
        leg = 1 - hips
        weights.append(
            {
                "Hips": hips,
                "LeftUpLeg": leg * left * (1 - shin),
                "RightUpLeg": leg * (1 - left) * (1 - shin),
                "LeftLeg": leg * left * shin,
                "RightLeg": leg * (1 - left) * shin,
            }
        )
    return weights


def cotton(name, ground=(0.93, 0.92, 0.88), kara=((0.07, 0.25, 0.15), (0.78, 0.62, 0.22)), size=1024, band=0.030, end=0.018):
    """Mundu cloth: off-white cotton, slightly uneven, the kara along the bottom of the picture (the hem) and down the outer end."""
    rng = np.random.default_rng(11)
    px = np.ones((size, size, 4), np.float32)
    px[..., :3] = ground
    px[..., :3] *= (0.97 + 0.04 * soft_noise(rng, size, 48) + 0.012 * rng.random((size, size)))[..., None]
    y = np.arange(size)[:, None] / size
    x = np.arange(size)[None, :] / size  # y is 0 at the bottom of the picture
    main = ((y < band) & (y > band * 0.25)) | ((x > 1 - end) & (x < 1 - end * 0.2))
    thin = ((y < band * 1.45) & (y > band * 1.2)) | ((x > 1 - end * 1.45) & (x < 1 - end * 1.2))
    px[..., :3] = np.where(main[..., None], np.array(kara[0]), px[..., :3])
    px[..., :3] = np.where(thin[..., None] & ~main[..., None], np.array(kara[1]), px[..., :3])
    return picture(name, px)


def picture(name, px):
    """A picture made here, written to a file and read back: one that lives only in memory comes out black when Blender copies it."""
    import tempfile

    size = px.shape[0]
    image = bpy.data.images.new(name, size, size, alpha=False)
    image.pixels.foreach_set(px.astype(np.float32).ravel())
    path = os.path.join(tempfile.gettempdir(), name + ".png")
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    return bpy.data.images.load(path)


# ------------------------------------------------------------------------------------------------ the shirt
FOLDS = (
    (5, 1.0, 0.7, 0.9),
    (7, 0.7, 2.1, -1.3),
    (9, 0.5, 4.0, 0.6),
    (13, 0.3, 5.2, -0.4),
)  # how many round the body, how strong, where, how much they lean


def loops_of(bm):
    """The open edges of a mesh, as closed rings of vertices in order."""
    edges = {e for e in bm.edges if e.is_boundary}
    rings = []
    while edges:
        e = edges.pop()
        ring = [e.verts[0], e.verts[1]]
        while True:
            nxt = [x for x in ring[-1].link_edges if x in edges]
            if not nxt:
                break
            edges.discard(nxt[0])
            ring.append(nxt[0].other_vert(ring[-1]))
        if ring[0] == ring[-1]:
            ring.pop()
        rings.append(ring)
    return rings


def shirt(man, image, over=(), name="Shirt", sleeve=0.60, open_neck=0.085, tile=0.22, fine=False):
    """A half-sleeve cotton shirt worn out over the mundu: the skin of the trunk and upper arms, moved out to where a shirt hangs
    (straight down from the chest and the shoulder blades, the sleeves hanging from the top of the arm), let fall by the cloth
    solver, then given collar, placket, buttons, pocket and hems. `over` are things already worn that it must lie outside."""
    body = man.body
    me = body.data
    names = {g.index: g.name.replace(P, "") for g in body.vertex_groups if g.name in {b.name for b in man.rig.data.bones}}
    co = man.co
    hem = man.hips - 0.095
    split = man.hips + 0.01
    armpit = man.shoulder.z - 0.080
    collar = (
        man.neck + 0.012
        # the tail covers the seat; below `split` the body is two legs, so the cloth there is drawn straight down instead of taken from the
        # skin
    )
    armw = np.array(
        [
            sum(g.weight for g in v.groups if names.get(g.group, "").endswith(("Arm", "ForeArm")) or "Hand" in names.get(g.group, ""))
            for v in me.vertices
        ]
    )
    S = {1: np.array(man.at("LeftArm")), -1: np.array(man.at("RightArm"))}
    E = {1: np.array(man.at("LeftForeArm")), -1: np.array(man.at("RightForeArm"))}

    def along_arm(p):
        s = 1 if p[0] > 0 else -1
        d = E[s] - S[s]
        L = np.linalg.norm(d)
        d = d / L
        t = float((p - S[s]).dot(d)) / L
        return s, d, L, t

    inside = np.zeros(len(co), bool)
    for i, (p, m) in enumerate(zip(co, man.main, strict=False)):
        if "Hand" in m or m == "Head" or p[2] < split - 0.03:
            continue  # a little more than the shirt: it is trimmed square after it has fallen
        if m.endswith("Arm"):
            inside[i] = along_arm(p)[3] < sleeve + 0.12
        else:
            inside[i] = p[2] < collar + 0.05
    faces = [p for p in me.polygons if all(inside[v] for v in p.vertices)]
    used = sorted({v for p in faces for v in p.vertices})
    number = {v: k for k, v in enumerate(used)}
    # where a shirt hangs: the outline of the trunk (and of what is worn under it) at each height, and of everything above
    angles = np.linspace(-math.pi, math.pi, 240, endpoint=False)
    trunk = np.array(["Arm" not in m and "Hand" not in m for m in man.main])
    extra = (
        np.vstack(
            [np.array([o.matrix_world @ v.co for v in o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices]) for o in over]
        )
        if over
        else np.zeros((0, 3))
    )
    zs = np.arange(armpit + 0.04, hem - 0.06, -0.01)
    raw = []
    for z in zs:
        pts = np.vstack([co[trunk & (np.abs(co[:, 2] - z) < 0.012)], extra[np.abs(extra[:, 2] - z) < 0.012]])[:, :2]
        hull = convex(pts)
        c = np.array([0.0, (hull[:, 1].min() + hull[:, 1].max()) / 2])
        raw.append((rays(hull, c, angles), c))
    hang = []
    for k, z in enumerate(zs):
        best = np.zeros(len(angles))
        c = raw[k][1]
        for j in range(
            k + 1
        ):  # from the chest down: the shoulders are wider than the chest, and a shirt as wide as the shoulders all the way down is a box
            if zs[j] > armpit - 0.02 and j != k:
                continue
            rj, cj = raw[j]
            best = np.maximum(best, (rj + (cj[1] - c[1]) * np.sin(angles)) * (1 - 0.22 * (zs[j] - z)))
        hang.append(np.maximum(best, raw[k][0]) + 0.008 + 0.008 * smooth(0.0, 0.22, armpit - z))
    hang = np.array(hang)
    down = np.array([0, 0, -1.0])
    verts = []
    radius = {}  # how thick the arm is along its length
    for s in (1, -1):
        d = E[s] - S[s]
        L = np.linalg.norm(d)
        d /= L
        arm = co[(np.array([m.endswith("Arm") for m in man.main])) & (co[:, 0] * s > 0)]
        t = (arm - S[s]).dot(d) / L
        rho = np.linalg.norm((arm - S[s]) - np.outer((arm - S[s]).dot(d), d), axis=1)
        radius[s] = [
            float(np.percentile(rho[(t > a - 0.08) & (t < a + 0.08)], 85)) if ((t > a - 0.08) & (t < a + 0.08)).sum() > 3 else 0.05
            for a in np.linspace(0, 1, 11)
        ]
    for v in used:
        p = co[v]
        n = np.array(body.matrix_world.to_3x3() @ me.vertices[v].normal)
        n /= np.linalg.norm(n) + 1e-9
        # on the trunk
        k = (armpit + 0.04 - p[2]) / 0.01
        k0 = int(np.clip(math.floor(k), 0, len(zs) - 1))
        k1 = min(k0 + 1, len(zs) - 1)
        f = float(np.clip(k - k0, 0, 1))
        c = raw[k0][1] * (1 - f) + raw[k1][1] * f
        th = math.atan2(p[1] - c[1], p[0] - c[0])
        r = np.interp(th, angles, hang[k0] * (1 - f) + hang[k1] * f, period=2 * math.pi)
        hung = np.array([c[0] + r * math.cos(th), c[1] + r * math.sin(th), p[2]])
        hung = hung if np.linalg.norm(hung[:2] - c) > np.linalg.norm(p[:2] - c) + 0.004 else p + n * 0.008
        lying = p + n * 0.005
        g = sum(w_ * math.sin(n_ * th + p_ + q_ * p[2] * 7.0) for n_, w_, p_, q_ in FOLDS) / 2.5
        deep = 0.0065 * float(
            smooth(armpit - 0.03, armpit - 0.30, p[2])
        )  # cloth never hangs as a smooth barrel: soft folds, deeper toward the tail
        if np.linalg.norm(hung[:2] - c) > np.linalg.norm(p[:2] - c) + 0.004:
            hung = hung + np.array([math.cos(th), math.sin(th), 0.0]) * deep * (0.35 + g)
        on_trunk = lying + (hung - lying) * float(smooth(armpit + 0.045, armpit - 0.04, p[2]))
        # on the arm: a tube wider than the arm, hanging from its top
        s, d, L, t = along_arm(p)
        q = S[s] + d * (t * L)
        radial = p - q
        rho = np.linalg.norm(radial) + 1e-9
        ease = 0.004 + 0.018 * float(smooth(0.08, sleeve, t))
        R = float(np.interp(np.clip(t, 0, 1), np.linspace(0, 1, 11), radius[s])) + ease
        drop = down - d * down.dot(d)
        drop /= np.linalg.norm(drop) + 1e-9
        on_arm = q + drop * ease * 0.55 + radial / rho * R
        a = float(smooth(0.25, 0.75, armw[v])) * float(smooth(-0.02, 0.10, t))
        verts.append(on_trunk * (1 - a) + on_arm * a)  # the cap of the shoulder is trunk: the sleeve begins below it
    # Under the arm the skin is a deep fold, and cloth taken from it comes out crumpled. There the cloth is a plain membrane between
    # sleeve and side: every point goes to the middle of its neighbours until the patch is smooth.
    V = np.array(verts)
    near = [[] for _ in used]
    for p in faces:
        ids = [number[v] for v in p.vertices]
        for a_, b_ in zip(ids, ids[1:] + ids[:1], strict=False):
            near[a_].append(b_)
            near[b_].append(a_)
    for sx in (1, -1):
        pit = S[sx] + np.array([-sx * 0.015, 0.0, -0.085])
        zone = [i for i, q in enumerate(V) if np.linalg.norm((q - pit) * np.array([1, 0.7, 1])) < 0.095 and q[2] < pit[2] + 0.03]
        for _ in range(40):
            V[zone] = np.array([V[near[i]].mean(0) for i in zone])
        for i in zone:  # and never inside him
            loc, no, _, _ = man.tree.find_nearest(Vector(V[i]))
            gap = float((Vector(V[i]) - loc).dot(no))
            if gap < 0.006:
                V[i] = np.array(loc) + np.array(no) * 0.006
    verts = V
    ob = new_object(name, verts, [tuple(number[v] for v in p.vertices) for p in faces], None)
    V = np.array(verts)
    me2 = ob.data
    # finer, so the folds can be small; then the neck hole (higher at the back) and the open front are cut clean
    bm = bmesh.new()
    bm.from_mesh(me2)
    if fine:
        bmesh.ops.subdivide_edges(
            bm, edges=bm.edges[:], cuts=1, use_grid_fill=True
        )  # four times the triangles; only worth it for a close-up
    neck_y = float(np.mean([p[1] for p in V if p[2] > collar - 0.02]))
    tilt = Vector((0, -0.42, 1)).normalized()
    plane = Vector((0, neck_y, collar))
    near = [
        f for f in bm.faces if (c := f.calc_center_median()).x ** 2 + (c.y - neck_y) ** 2 < 0.105**2 and c.z > collar - 0.08
    ]  # the neck only: the same plane would also slice the tops of the shoulders
    bmesh.ops.bisect_plane(
        bm,
        geom=near + list({v for f in near for v in f.verts}) + list({e for f in near for e in f.edges}),
        plane_co=plane,
        plane_no=tilt,
        clear_outer=True,
    )
    # the tail: cut level where the trunk is still one, and drawn down from there to where it hangs
    bmesh.ops.bisect_plane(
        bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector((0, 0, split)), plane_no=Vector((0, 0, -1)), clear_outer=True
    )
    ring = min(loops_of(bm), key=lambda r: sum(v.co.z for v in r) / len(r))
    prev = ring

    def hung_at(x, y, z):
        k = (armpit + 0.04 - z) / 0.01
        k0 = int(np.clip(math.floor(k), 0, len(zs) - 1))
        k1 = min(k0 + 1, len(zs) - 1)
        f = float(np.clip(k - k0, 0, 1))
        c = raw[k0][1] * (1 - f) + raw[k1][1] * f
        th = math.atan2(y - c[1], x - c[0])
        r = float(np.interp(th, angles, hang[k0] * (1 - f) + hang[k1] * f, period=2 * math.pi))
        return Vector((c[0] + r * math.cos(th), c[1] + r * math.sin(th), z))

    for z in np.arange(split - (0.008 if fine else 0.014), hem - 0.035, -(0.008 if fine else 0.014)):
        row = [bm.verts.new(hung_at(v.co.x, v.co.y, z)) for v in ring]
        for i in range(len(ring)):
            f = bm.faces.new((prev[i], prev[(i + 1) % len(ring)], row[(i + 1) % len(ring)], row[i]))
            f.smooth = True
        prev = row
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    zt = collar - 0.42 * (min(v.co.y for v in bm.verts if v.co.z > collar - 0.06) - neck_y) * -1 * -1
    zt = max(v.co.z for v in bm.verts if v.co.y < neck_y - 0.03 and abs(v.co.x) < 0.02)
    zb = zt - open_neck
    wide = 0.036
    for sx in (1, -1):
        front = [f for f in bm.faces if (c := f.calc_center_median()).y < neck_y and c.z > zb - 0.02 and abs(c.x) < 0.07]
        geom = front + list({v for f in front for v in f.verts}) + list({e for f in front for e in f.edges})
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=Vector((0, 0, zb)), plane_no=Vector((sx * (zt - zb), 0, -wide)).normalized())
    gone = [f for f in bm.faces if (c := f.calc_center_median()).y < neck_y and c.z > zb and abs(c.x) < wide * (c.z - zb) / (zt - zb)]
    bmesh.ops.delete(bm, geom=gone, context="FACES")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0018)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0005)  # slivers left by the cuts make the solver blow up
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(me2)
    bm.free()
    me2.update()
    V = np.array([ob.matrix_world @ v.co for v in me2.vertices])

    # held at the collar and along the top of the shoulders; the rest falls
    def seam(p):  # the sleeves keep the shape they were cut in: between arm and ribs the solver only crumples them
        s_, d_, L_, t_ = along_arm(p)
        return (t_ > 0.03 and np.linalg.norm(p - S[s_] - d_ * t_ * L_) < 0.125 and abs(p[0]) > abs(S[1][0]) - 0.035) or (
            abs(p[0]) > abs(S[1][0]) - 0.065 and p[2] > armpit - 0.07
        )

    pinned = [
        i
        for i, p in enumerate(V)
        if p[2] > collar + 0.42 * (p[1] - neck_y) - 0.028 or (p[2] > armpit + 0.070 and abs(p[0]) < abs(S[1][0]) - 0.01) or seam(p)
    ]
    # What is worn under it is already inside the shape it was cut to; letting the solver also push against that cloth (the pleats of
    # a mundu) only crumples the shirt over them.
    out = settle(ob, man, pinned, frames=40, weight=0.20, bend=0.25, stiff=15.0, quality=6)
    assert np.abs(out - V).max() < 0.5, "the shirt flew apart in the cloth solver"
    if over:  # the tail stays outside what is worn under it: it was cut to hang there, and the solver knows only the body
        inv = ob.matrix_world.inverted()
        for v in me2.vertices:
            q = ob.matrix_world @ v.co
            if q.z > split + 0.12:
                continue
            want = hung_at(q.x, q.y, q.z)
            k = int(np.clip(round((armpit + 0.04 - q.z) / 0.01), 0, len(zs) - 1))
            c = raw[k][1]
            if math.hypot(q.x - c[0], q.y - c[1]) < math.hypot(want.x - c[0], want.y - c[1]) - 0.003:
                v.co = inv @ Vector((want.x, want.y, q.z))
        me2.update()
    # trimmed square: the tail level, each sleeve straight across the arm
    bm = bmesh.new()
    bm.from_mesh(me2)
    bmesh.ops.bisect_plane(
        bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector((0, 0, hem)), plane_no=Vector((0, 0, -1)), clear_outer=True
    )
    for sx in (1, -1):  # the sleeve only: the trunk below is also 'far along' a slanting arm
        d = E[sx] - S[sx]
        L = np.linalg.norm(d)
        d /= L
        far = [
            v
            for v in bm.verts
            if v.co.x * sx > 0
            and (t := (np.array(v.co) - S[sx]).dot(d) / L) > 0.42
            and np.linalg.norm(np.array(v.co) - S[sx] - d * t * L) < 0.10
        ]
        fs = {f for v in far for f in v.link_faces if all(x in set(far) for x in f.verts)}
        geom = list(fs) + list({v for f in fs for v in f.verts}) + list({e for f in fs for e in f.edges})
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=Vector(S[sx] + d * L * sleeve), plane_no=Vector(d), clear_outer=True)
    bm.to_mesh(me2)
    bm.free()
    me2.update()
    print(
        f"GARMENT shirt: {len(me2.vertices)} points, hem {hem - man.floor:.3f} armpit {armpit - man.floor:.3f} collar "
        f"{collar - man.floor:.3f} above the floor; {len(pinned)} held; moved {np.abs(out - V).max():.3f} at most"
    )
    dress_shirt(ob, man, image, collar, open_neck, hem, tile, S, E)
    return ob


def dress_shirt(ob, man, image, collar, open_neck, hem, tile, S, E):
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.normal_update()
    bm.loops.layers.uv.new("UVMap")
    rings = loops_of(bm)

    def mid(ring):
        return sum((v.co for v in ring), Vector()) / len(ring)

    neck = max(rings, key=lambda r: mid(r).z)
    bottom = min(rings, key=lambda r: mid(r).z)
    sleeves = [r for r in rings if r is not neck and r is not bottom and len(r) >= 12]

    def turn_in(ring, depth=0.012, back=0.004):
        c = mid(ring)
        a = ring
        for din, dout in ((0.0025, 0.002), (back, depth)):
            b = []
            for v in a:
                away = (v.co - c).normalized()
                b.append(
                    bm.verts.new(
                        v.co
                        - v.normal * din
                        - away * dout * (1 if ring is not bottom else 0)
                        + Vector((0, 0, dout if ring is bottom else 0))
                    )
                )
            for i in range(len(a)):
                try:
                    f = bm.faces.new((a[i], a[(i + 1) % len(a)], b[(i + 1) % len(a)], b[i]))
                    f.smooth = True
                except ValueError:
                    pass
            a = b

    for r in [bottom, *sleeves]:
        turn_in(r)
    bm.normal_update()
    # the collar: a band standing up the neck, turned over and falling outside it, longer toward its points at the open front
    c = mid(neck)
    high = max(v.co.z for v in neck)
    line = [v for v in neck if v.co.z > min(high, c.z) - 0.035 - 0.42 * max(0.0, c.y - v.co.y)]
    line = [v for v in line if not (v.co.y < c.y and abs(v.co.x) < 0.030)]
    line.sort(key=lambda v: math.atan2(v.co.x - c.x, v.co.y - c.y))
    n = len(line)
    rows = []  # from the front on his right, round the back, to the front on his left
    print(
        f"GARMENT collar: {len(rings)} open edges of {[len(r) for r in rings]} points at heights {[round(mid(r).z, 2) for r in rings]}; "
        f"neck ring {len(neck)}, collar line {len(line)}, centre {tuple(round(x, 3) for x in c)}, top {high:.3f}"
    )
    for v in line:
        out = Vector((v.co.x - c.x, v.co.y - c.y, 0)).normalized()
        front = float(smooth(0.0, 1.0, (c.y - v.co.y) / 0.075))
        stand = 0.027 - 0.007 * front
        fall = 0.034 + 0.030 * front
        up = v.co + Vector((0, 0, stand)) - out * 0.007
        fold = up + out * 0.005 + Vector((0, 0, 0.002))
        half = fold + out * 0.011 - Vector((0, 0, fall * 0.5))
        tip = fold + out * (0.019 - 0.004 * front) - Vector((0, 0, fall))
        rows.append([v] + [bm.verts.new(q) for q in (up, fold, half, tip)])
    for i in range(n - 1):
        for k in range(4):
            a, b_, c_, d_ = rows[i][k], rows[i + 1][k], rows[i + 1][k + 1], rows[i][k + 1]
            try:
                f = bm.faces.new((a, b_, c_, d_))
                f.smooth = True
            except ValueError:
                continue
    bm.normal_update()
    inner = [f for f in bm.faces if any(v in {x for r in rows for x in r[1:]} for v in f.verts)]
    back = bmesh.ops.duplicate(bm, geom=inner)["geom"]
    bf = [g for g in back if isinstance(g, bmesh.types.BMFace)]
    bmesh.ops.reverse_faces(bm, faces=bf)  # cloth has two sides, and both sides of a collar are seen
    for v in {v for f in bf for v in f.verts}:
        v.co += v.normal * 0.0012
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    me.update()
    # placket, buttons and pocket lie on the cloth
    tree = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    W = ob.matrix_world
    add_v, add_f = [], []

    def on_cloth(x, z, lift):
        hit = tree.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
        return None if hit[0] is None else np.array(hit[0]) + np.array(hit[1]) * lift

    def patch(xs, zs, lift):
        grid = [[on_cloth(x, z, lift) for x in xs] for z in zs]
        if any(g is None for row in grid for g in row):
            return
        base = len(add_v)

        def edge(i, j):
            return i in (0, len(zs) - 1) or j in (0, len(xs) - 1)

        for i, row in enumerate(grid):
            for j, g in enumerate(row):
                add_v.append(g - (np.array([0, -1, 0]) * (lift * 0.9) if edge(i, j) else 0))
        wide = len(xs)
        corners = [base + i * wide + j for i in range(len(zs) - 1) for j in range(wide - 1)]
        add_f.extend((c, c + 1, c + wide + 1, c + wide) for c in corners)

    top = collar - open_neck - 0.004
    patch(np.linspace(-0.016, 0.016, 5), np.arange(top, hem + 0.004, -0.02), 0.0016)
    chest = man.shoulder.z - 0.125
    patch(np.linspace(0.048, 0.138, 7), np.linspace(chest, chest - 0.115, 8), 0.0018)  # the pocket, on his left
    for z in np.arange(top - 0.012, hem + 0.03, -0.088):  # buttons
        g = on_cloth(0.0, z, 0.0034)
        if g is None:
            continue
        base = len(add_v)
        add_v.append(g + np.array([0, -0.0012, 0]))
        for k in range(10):
            a = k * math.pi / 5
            add_v.append(g + np.array([math.cos(a) * 0.0055, 0, math.sin(a) * 0.0055]))
        add_f.extend((base, base + 1 + k, base + 1 + (k + 1) % 10) for k in range(10))
    if add_v:
        bm = bmesh.new()
        bm.from_mesh(me)
        inv = W.inverted()
        made = [bm.verts.new(inv @ Vector(v)) for v in add_v]
        for f in add_f:
            face = bm.faces.new([made[i] for i in f])
            face.smooth = True
        bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if any(v in set(made) for v in f.verts)])
        bm.to_mesh(me)
        bm.free()
        me.update()
    # woven cotton, by the metre: the picture repeats every `tile` metres round the body and down it
    V = np.array([W @ v.co for v in me.vertices])
    layer = me.uv_layers["UVMap"]
    c = V[:, :2].mean(0)
    for poly in me.polygons:
        ps = V[list(poly.vertices)]
        nrm = np.array(poly.normal)
        side = abs(nrm[0]) > abs(nrm[1])
        mid_ = ps.mean(0)
        sx = 1 if mid_[0] > 0 else -1
        d = E[sx] - S[sx]
        L = np.linalg.norm(d)
        d = d / L
        t = float((mid_ - S[sx]).dot(d)) / L
        off = np.linalg.norm(mid_ - S[sx] - d * t * L)
        sleeve = t > 0.10 and off < 0.11 and abs(mid_[0]) > abs(S[sx][0]) - 0.01  # on a sleeve the cloth runs along the arm
        if sleeve:
            e1 = np.cross(d, [0, 1, 0])
            e1 /= np.linalg.norm(e1)
            e2 = np.cross(d, e1)
        for li, vi in zip(poly.loop_indices, poly.vertices, strict=False):
            p = V[vi]
            if sleeve:
                r = p - S[sx]
                layer.data[li].uv = (math.atan2(float(r.dot(e2)), float(r.dot(e1))) * 0.06 / tile, float(r.dot(d)) / tile)
            else:
                layer.data[li].uv = ((p[1] if side else p[0]) / tile, p[2] / tile)
    mat = bpy.data.materials.new("Human_" + ob.name)
    mat.use_nodes = True
    nd = mat.node_tree.nodes
    t = nd.new("ShaderNodeTexImage")
    t.image = image
    mat.node_tree.links.new(t.outputs[0], nd["Principled BSDF"].inputs["Base Color"])
    nd["Principled BSDF"].inputs["Roughness"].default_value = 0.8
    me.materials.append(mat)
    w = nd.new("ShaderNodeTexImage")
    w.image = weave("T_weave")
    w.image.colorspace_settings.name = "Non-Color"
    nm = nd.new("ShaderNodeNormalMap")
    nm.inputs[0].default_value = 0.7
    mat.node_tree.links.new(w.outputs[0], nm.inputs["Color"])
    mat.node_tree.links.new(nm.outputs[0], nd["Principled BSDF"].inputs["Normal"])
    for p in me.polygons:
        p.use_smooth = True
    allow = {b: b for b in ("Hips", "Spine", "Spine1", "Spine2", "LeftShoulder", "RightShoulder", "LeftArm", "RightArm")}
    allow.update(
        Neck="Spine2", Head="Spine2", LeftForeArm="LeftArm", RightForeArm="RightArm", LeftUpLeg="LeftUpLeg", RightUpLeg="RightUpLeg"
    )
    weights = skin_weights(man, V, allow)
    for i, w in enumerate(weights):  # the tail of a shirt hangs from the hips: following the thighs it tears at the back when he leans
        if V[i][2] < man.hips + 0.01:
            weights[i] = {"Hips": 1.0}
            continue
        for leg in ("LeftUpLeg", "RightUpLeg"):
            if leg in w:
                w["Hips"] = w.get("Hips", 0.0) + w.pop(leg)
    # Tucked: how the same shirt lies when the mundu is folded up over it. From a hand above the waist down it is drawn in to the
    # body, its tail flat against him under the mundu.
    line = man.hips + WAIST
    tucked = V.copy()
    angles = np.linspace(-math.pi, math.pi, 240, endpoint=False)
    heights = np.arange(line + 0.24, hem - 0.03, -0.01)
    rings = [man.outline(z, ~man.arm, angles, half=0.02) for z in heights]
    for i, q in enumerate(
        V
        # closer to him from the ribs down, a little full above the waist, flat against him at it; what is below the waist is gathered up
        # under
        # the mundu, where the thighs cannot push it out
    ):
        if q[2] > line + 0.22:
            continue
        k = int(np.clip(round((line + 0.24 - q[2]) / 0.01), 0, len(heights) - 1))
        r, c = rings[k]
        th = math.atan2(q[1] - c[1], q[0] - c[0])
        want = float(np.interp(th, angles, r, period=2 * math.pi)) + 0.003 + 0.020 * float(smooth(line + 0.01, line + 0.18, q[2]))
        b_ = float(smooth(line + 0.22, line + 0.03, q[2]))
        now = math.hypot(q[0] - c[0], q[1] - c[1])
        to = now + (min(now, want) - now) * b_
        tucked[i] = (c[0] + to * math.cos(th), c[1] + to * math.sin(th), max(q[2], line - 0.035))
    follow(ob, man, blur(ob, weights, 4), shapes={"Tucked": tucked})


def soft_noise(rng, size, cell):
    """Noise without edges: random values every `cell` pixels, blended between."""
    n = size // cell + 2
    g = rng.random((n, n))
    x = np.arange(size) / cell
    i = x.astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    rows = g[:, i] * (1 - f) + g[:, i + 1] * f
    return rows[i, :] * (1 - f)[:, None] + rows[i + 1, :] * f[:, None]


def shirting(name, ground=(0.78, 0.84, 0.90), lines=((0.30, 0.42, 0.62), (0.95, 0.96, 0.97)), size=512, check=32):
    """Woven cotton in small checks, the shirt of every second man in Kerala; it repeats. Threads a little uneven, so it is cloth and not
    paint."""
    rng = np.random.default_rng(3)
    warp = 0.985 + 0.03 * rng.random(size)[None, :]
    weft = 0.985 + 0.03 * rng.random(size)[:, None]
    y, x = np.mgrid[0:size, 0:size]
    px = np.ones((size, size, 4), np.float32)
    px[..., :3] = np.array(ground)
    for _k, (colour, at, wide) in enumerate(((lines[0], 0, 3), (lines[1], check // 2, 2), (lines[0], 6, 1))):
        on = ((x - at) % check < wide) | ((y - at) % check < wide)
        both = ((x - at) % check < wide) & ((y - at) % check < wide)
        px[..., :3] = np.where(on[..., None], px[..., :3] * 0.45 + np.array(colour) * 0.55, px[..., :3])
        px[..., :3] = np.where(both[..., None], np.array(colour), px[..., :3])
    px[..., :3] *= (warp * weft)[..., None]
    return picture(name, px)


def weave(name, size=512, threads=170):
    """The relief of plain weave, as a normal map that repeats: threads going over and under."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    k = 2 * math.pi * threads / size
    h = 0.5 * np.sin(x * k) * np.sin(y * k) + 0.25 * np.sin(x * k * 0.5 + 1.3) + 0.25 * np.sin(y * k * 0.5 + 0.4)
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.9
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.9
    n = np.stack([-dx, -dy, np.ones_like(dx)], 2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    px = np.ones((size, size, 4), np.float32)
    px[..., :3] = n * 0.5 + 0.5
    return picture(name, px)


# ------------------------------------------------------------------------------------------------ chappals
def chappals(man, name="Shoes", sole=0.013, colour=(0.10, 0.17, 0.42), top=(0.90, 0.89, 0.84)):
    """Rubber chappals: a flat sole the shape of the foot, a post between the first two toes and a strap from it to each side."""
    # Left half of the picture: what the foot stands on. Right half: the rubber; its upper part is the tread, a sole's length of it, worn
    # pale at
    # heel and ball where he treads. Kept small: nobody sees it but from behind a lifted heel.
    N = 512
    px = np.ones((N, N, 4), np.float32)
    px[:, : N // 2, :3] = top
    px[:, N // 2 :, :3] = colour
    UT, UC = (0.25, 0.5), (0.75, 0.04)
    v, u = np.mgrid[0:N, 0 : N // 2] / float(N)
    tread = v > 0.1
    along = (v - 0.1) / 0.9
    across = u / 0.5
    wave = np.abs(((along * 34 + 0.35 * np.abs(((across * 6) % 1) * 2 - 1)) % 1) - 0.5) * 2
    groove = smooth(0.25, 0.45, wave)
    worn = np.exp(-(((along - 0.14) / 0.10) ** 2 + ((across - 0.5) / 0.30) ** 2)) + np.exp(
        -(((along - 0.72) / 0.13) ** 2 + ((across - 0.5) / 0.34) ** 2)
    )
    rubber = np.array(colour)[None, None] * (0.45 + 0.55 * np.maximum(groove, 0.8 * worn))[..., None]
    dust = np.array((0.36, 0.27, 0.20))
    mix = (0.30 + 0.30 * worn + 0.25 * (1 - groove))[..., None]
    px[:, N // 2 :, :3] = np.where(tread[..., None], rubber * (1 - mix) + dust * mix, px[:, N // 2 :, :3])
    image = picture("T_chappal", px)
    verts, faces, uvs, weights = [], [], [], []

    def add(pts, quads, uv, w):
        base = len(verts)
        verts.extend(pts)
        faces.extend([tuple(base + i for i in q) for q in quads])
        uvs.extend(uv if isinstance(uv, list) else [uv] * len(pts))
        weights.extend(w)

    for side, sgn in (("Left", 1), ("Right", -1)):
        foot = man.co[np.array([side in m and ("Foot" in m or "Toe" in m) for m in man.main])]
        floor = foot[:, 2].min()
        low = foot[foot[:, 2] < floor + 0.035]
        hull = convex(low[:, :2])
        centre = hull.mean(0)
        hull = centre + (hull - centre) * 1.0 + (hull - centre) / np.linalg.norm(hull - centre, axis=1)[:, None] * 0.008
        toe_y = float(np.array(man.at(side + "ToeBase"))[1])
        front = hull[:, 1].min()
        back = hull[:, 1].max()
        n = len(hull)

        def bone(y, side=side, toe_y=toe_y):
            return {
                side + "ToeBase": float(smooth(toe_y + 0.015, toe_y - 0.015, y)),
                side + "Foot": 1.0 - float(smooth(toe_y + 0.015, toe_y - 0.015, y)),
            }

        ring_top = [(p[0], p[1], floor - 0.0006) for p in hull]
        ring_low = [(p[0], p[1], floor - sole) for p in hull]
        mid_top = (centre[0], centre[1], floor - 0.0006)
        mid_low = (centre[0], centre[1], floor - sole)
        wide = max(1e-6, np.ptp(hull[:, 0]))
        under = [
            (0.51 + 0.48 * (p[0] - hull[:, 0].min()) / wide, 0.11 + 0.88 * (back - p[1]) / (back - front)) for p in [*ring_low, mid_low]
        ]
        add(
            [*ring_top, mid_top], [(i, (i + 1) % n, n) for i in range(n)], UT, [bone(p[1]) for p in ring_top] + [bone(centre[1])]
        )  # what the foot stands on
        add(
            [*ring_low, mid_low], [((i + 1) % n, i, n) for i in range(n)], under, [bone(p[1]) for p in ring_low] + [bone(centre[1])]
        )  # what the road sees
        add(
            ring_top + ring_low, [((i + 1) % n, i, n + i, n + (i + 1) % n) for i in range(n)], UC, [bone(p[1]) for p in ring_top + ring_low]
        )  # the edge
        toes = foot[foot[:, 1] < front + 0.045]
        inner = toes[:, 0].min() if sgn > 0 else toes[:, 0].max()
        outer = toes[:, 0].max() if sgn > 0 else toes[:, 0].min()
        post = np.array([inner + 0.30 * (outer - inner), front + 0.050])
        at_y = front + 0.56 * (back - front)

        def edge(y, s_, hull=hull, centre=centre):
            row = hull[np.abs(hull[:, 1] - y) < 0.03]
            return np.array([(row[:, 0].max() if s_ > 0 else row[:, 0].min()), y]) if len(row) else np.array([centre[0] + s_ * 0.04, y])

        def on_foot(xy, floor=floor):
            hit = man.tree.ray_cast(Vector((xy[0], xy[1], floor + 0.20)), Vector((0, 0, -1)))
            return (hit[0].z if hit[0] is not None else floor) + 0.0035

        for s_ in (1, -1):  # a strap to each side of the sole
            a = edge(at_y, s_) - np.array([s_ * 0.004, 0])
            pts = [a + (post - a) * t for t in np.linspace(0, 1, 9)]
            hs = [on_foot(q) for q in pts]
            hs[0] = floor
            tangent = (post - a) / np.linalg.norm(post - a)
            across = np.array([-tangent[1], tangent[0]]) * 0.0065
            strip = []
            for q, h in zip(pts, hs, strict=False):
                strip += [(q[0] + across[0], q[1] + across[1], h), (q[0] - across[0], q[1] - across[1], h)]
            quads = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(8)]
            add(strip, quads + [q[::-1] for q in quads], UC, [bone(p[1]) for p in strip])
        add(
            [
                (post[0] + dx, post[1] + dy, z)
                for z in (floor - 0.001, on_foot(post))
                for dx, dy in ((0.003, 0), (0, 0.003), (-0.003, 0), (0, -0.003))
            ],
            [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)],
            UC,
            [bone(post[1])] * 8,
        )  # the post between the toes
    ob = new_object(name, verts, faces, uvs)
    mat = bpy.data.materials.new("Human_" + name)
    mat.use_nodes = True
    nd = mat.node_tree.nodes
    t = nd.new("ShaderNodeTexImage")
    t.image = image
    mat.node_tree.links.new(t.outputs[0], nd["Principled BSDF"].inputs["Base Color"])
    nd["Principled BSDF"].inputs["Roughness"].default_value = 0.6
    ob.data.materials.append(mat)
    for p in ob.data.polygons:
        p.use_smooth = False
    follow(ob, man, weights)
    print(f"GARMENT chappals: {len(verts)} points")
    return ob
