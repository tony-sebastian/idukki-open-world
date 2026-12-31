"""How tight cloth is made on a skin: an even form drawn over her, a piece cut out of it, and its picture."""

import bmesh
import bpy
import cloth_sides
import numpy as np
import poses
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree
from poses import P, smooth


def even(E, deg, Y, w):
    A = np.zeros_like(Y)
    np.add.at(A, E[:, 0], Y[E[:, 1]])
    np.add.at(A, E[:, 1], Y[E[:, 0]])
    return Y + w * (A / np.maximum(deg, 1).reshape((-1,) + (1,) * (Y.ndim - 1)) - Y)


def outward(E, Q, deg, Y):
    c = np.cross(Y[Q[:, 2]] - Y[Q[:, 0]], Y[Q[:, 3]] - Y[Q[:, 1]])
    n = np.zeros_like(Y)
    [np.add.at(n, Q[:, k], c) for k in range(4)]
    for _ in range(4):
        n = even(E, deg, n, 0.6)
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]


def clear(E, Q, deg, dressed, off, room, skin, Y):
    """Clear of the outermost of her along the cloth's own outward direction. (Clear of the nearest of her was tried: in a fold of her
    surface the nearest side changes from point to point, and the cloth puckered there.)"""
    n = outward(E, Q, deg, Y)
    need = np.zeros(len(Y))
    for i, (q, d) in enumerate(zip(Y, n, strict=False)):
        hit, no, _, far = skin.ray_cast(Vector(q + d * 0.022), Vector(-d), 0.034)
        if hit is not None and no.dot(Vector(d)) > 0.15:
            need[i] = off - (far - 0.022)
        for worn in dressed:
            hit, no, _, far = worn.ray_cast(Vector(q + d * 0.022), Vector(-d), 0.034)
            if hit is not None and no.dot(Vector(d)) > 0.15:
                need[i] = max(need[i], room - (far - 0.022))
    return Y + n * np.maximum(need, 0)[:, None]


def draw_taut(taut, X, E, deg):
    # (from height, to height, how far to either side, before which y): woven cloth is drawn straight across the hollow between her breasts,
    # it does not go down into it
    if taut:
        z0, z1, wide, y0 = taut
        mine = np.nonzero((X[:, 1] < y0) & (np.abs(X[:, 0]) < wide) & (X[:, 2] > z0 - 0.03) & (X[:, 2] < z1 + 0.03))[0]
        new = X.copy()
        for i in mine:
            x, _, z = X[i]
            row = mine[np.abs(X[mine, 2] - z) < 0.005]
            length, r_ = row[X[row, 0] <= x], row[X[row, 0] > x]
            if not len(length) or not len(r_):
                continue
            xl, yl, xr, yr = X[length, 0][:, None], X[length, 1][:, None], X[r_, 0][None], X[r_, 1][None]
            line_ = yl + (yr - yl) * (x - xl) / np.maximum(xr - xl, 1e-6)
            share = 0.85 * float(smooth(z0 - 0.03, z0, z)) * float(smooth(z1 + 0.03, z1, z))
            new[i, 1] = min(X[i, 1], X[i, 1] + (float(line_.min()) - X[i, 1]) * share)
        X = new
        soft = np.zeros(len(X))
        soft[mine] = [
            float(smooth(z0 - 0.02, z0, X[i, 2])) * float(smooth(z1 + 0.02, z1, X[i, 2])) * float(smooth(wide, wide * 0.6, abs(X[i, 0])))
            for i in mine
        ]
        for k in range(70):
            X = (
                X + (even(E, deg, X, 0.5) - X) * (soft * (np.abs(X[:, 0]) < (0.2 if k < 12 else 0.035)))[:, None]
            )  # (longest in the middle, where the squares had crowded together)
    return X


def one_closed_surface(b, cell):
    me = b.ob.data.copy()
    ob = bpy.data.objects.new("Form", me)
    ob.matrix_world = b.ob.matrix_world
    bpy.context.collection.objects.link(ob)
    if me.shape_keys:
        ob.shape_key_clear()
    bm = bmesh.new()
    bm.from_mesh(me)
    todo = set(bm.verts)
    biggest = []
    while todo:  # her eyes are pieces of their own: only her one closed surface is wanted
        piece = [todo.pop()]
        for v in piece:
            for e in v.link_edges:
                u = e.other_vert(v)
                if u in todo:
                    todo.discard(u)
                    piece.append(u)
        biggest = max(biggest, piece, key=len)
    bmesh.ops.delete(bm, geom=list(set(bm.verts) - set(biggest)), context="VERTS")
    bm.transform(ob.matrix_world)
    bm.normal_update()
    skin = BVHTree.FromBMesh(bm)
    bm.to_mesh(me)
    bm.free()
    ob.matrix_world.identity()
    m = ob.modifiers.new("Even", "REMESH")
    m.mode = "VOXEL"
    m.voxel_size = cell
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.modifier_apply(modifier=m.name)
    return ob, skin


def cloth_form(b, low, high, cell=0.0065, off=0.0032, pulls=40, reach=0.26, over=(), room=0.0030, taut=None):
    """What stretch cloth makes of her: an even skin of small squares over her trunk between two heights, drawn tight again and
    again and each time kept `off` clear of her. So it runs straight across a hollow (between the breasts, down the spine) and
    has no trace of the large flat faces she is made of. Every tight piece is cut from this, never from her own surface.
    over: what she has on already; the cloth is kept `room` clear of that as well."""

    ob, skin = one_closed_surface(b, cell)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not low - 0.03 < v.co.z < high + 0.03 or abs(v.co.x) > reach], context="VERTS")
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    X = np.array([v.co for v in bm.verts])
    E = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges])
    deg = np.bincount(E.ravel(), minlength=len(X)).astype(float)
    rim = np.array([v.is_boundary for v in bm.verts])
    F = [[v.index for v in f.verts] for f in bm.faces]
    Q = np.array([f if len(f) == 4 else f + f[-1:] for f in F])

    dressed = [
        BVHTree.FromPolygons([o.matrix_world @ v.co for v in o.data.vertices], [tuple(p_.vertices) for p_ in o.data.polygons]) for o in over
    ]

    X = clear(E, Q, deg, dressed, off, room, skin, X)
    held = X.copy()
    for _ in range(pulls):
        X = even(E, deg, X, 0.6)
        X[rim] = held[rim]
        X = clear(E, Q, deg, dressed, off, room, skin, X)
    for _ in range(3):
        X = even(E, deg, X, 0.5)
        X[rim] = held[rim]
    X = clear(E, Q, deg, dressed, off, room, skin, X)
    X = draw_taut(taut, X, E, deg)
    for v, q in zip(bm.verts, X, strict=False):
        v.co = q
    bm.to_mesh(ob.data)
    bm.free()
    ob.hide_render = True
    print(f"WOMEN form: {len(X)} points")
    return ob, skin


def try_move(rig, aims, body, ob, least, need, f0, v0, homes):
    poses.rest(rig)
    for bone, child, to in aims:
        poses.aim(rig, P + bone, P + child, to)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    ev = body.evaluated_get(dg)
    W = body.matrix_world
    now = [W @ v.co for v in ev.data.vertices]
    tree = BVHTree.FromPolygons(now, [tuple(p_.vertices) for p_ in ev.data.polygons])
    eo = ob.evaluated_get(dg)
    for i, v in enumerate(eo.data.vertices):
        q = ob.matrix_world @ v.co
        loc, no, _, dist = tree.find_nearest(q, 0.05)
        if loc is None:
            continue
        d = (q - loc).dot(no)
        if d < least and dist >= least:
            d = -dist if cloth_sides.inside(tree, q) else dist
        if (
            d < least
            and tree.ray_cast(loc + no * 0.0008, no, 0.03)[0] is None
            and not (d < 0 and cloth_sides.pressed(tree, now, homes[i], q, f0, v0))
        ):
            need[i] = max(need[i], min(least + 0.0004 - d, 0.004))  # (in a crease of her, nothing)
    cloth = BVHTree.FromPolygons([ob.matrix_world @ v.co for v in eo.data.vertices], [tuple(p_.vertices) for p_ in eo.data.polygons])
    R = W.to_3x3().normalized()
    for v in ev.data.vertices:  # and her points that stand out between the cloth's
        q, no = W @ v.co, R @ v.normal
        hit, cn, fi, far = cloth.ray_cast(q + no * least, -no, 0.012)
        if (
            hit is None
            or abs(cn.dot(no)) < 0.4
            or tree.ray_cast(q + no * 0.0008, no, 0.03)[0] is not None
            or not cloth_sides.inside(tree, (q + hit) / 2)
        ):
            continue
        for i in ob.data.polygons[fi].vertices:
            need[i] = max(need[i], min(far + 0.0004, 0.004))


def fits_in_every_move(body, rig, ob, least=0.0009, rounds=3, most=0.0008, say="piece"):
    """Tight cloth is tried on her in every one of poses.MOVES, and wherever she would come through it the cloth is let out
    there by what was missing, until she does not. (Cloth and skin with the same weights still part by a millimetre or two in a
    bent joint: the cloth has points where her skin has none.)"""

    poses.rest(rig)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    d0 = body.evaluated_get(dg).data
    v0 = [body.matrix_world @ v.co for v in d0.vertices]
    f0 = [tuple(p_.vertices) for p_ in d0.polygons]
    t0 = BVHTree.FromPolygons(v0, f0)
    homes = [cloth_sides.own_place(t0, f0, v0, ob.matrix_world @ v.co) for v in ob.data.vertices]
    given = np.zeros(
        len(ob.data.vertices)
    )  # never more than `most` in all: cloth let out further stands off her as a frill (the brief's front, 2026-12-30)
    for r in range(rounds):
        need = np.zeros(len(ob.data.vertices))
        for aims in poses.MOVES.values():
            try_move(rig, aims, body, ob, least, need, f0, v0, homes)
        poses.rest(rig)
        if not need.any():
            break
        me = ob.data
        near = [[] for _ in me.vertices]
        for e in me.edges:
            a, c = e.vertices
            near[a].append(c)
            near[c].append(a)
        give = need.copy()
        for _ in range(5):
            give = np.maximum(
                give, [0.80 * max([give[j] for j in nb], default=0) for nb in near]
            )  # let out softly round about, not in a point
        give = np.minimum(give, most - given)
        given += give
        no = [v.normal.copy() for v in me.vertices]
        for v, g, n_ in zip(me.vertices, give, no, strict=False):
            v.co += n_ * float(g)
        me.update()
        print(f"WOMEN {say} let out for her moves, round {int(r + 1)}: {int((need > 0).sum())} points, up to {1000 * need.max():.1f} mm")


def lined(ob, thick=0.0014, seen=0.030):
    """Gives cloth its thickness, and an inside: the cut edge as wide as the cloth is thick, and within `seen` of every edge a
    face on the inner side too, turned inwards, so whoever looks up a leg opening or down a neck sees cloth lit as cloth (the
    owner, 2026-12-30: both sides). Further in nobody can look, and nothing is built there. Done last, after the fitting."""

    bm = bmesh.new()
    bm.from_mesh(ob.data)
    mark = bm.faces.layers.int.new("lining")
    bm.normal_update()
    rim = [e.verts[0].co.lerp(e.verts[1].co, k / 4) for e in bm.edges if e.is_boundary for k in range(4)]
    tree = kdtree.KDTree(len(rim))
    [tree.insert(c, i) for i, c in enumerate(rim)]
    tree.balance()
    near = [f for f in bm.faces if min(tree.find(v.co)[2] for v in f.verts) < seen]
    outer = [e for e in bm.edges if e.is_boundary]
    # which faces are not the cloth's outer side, written on the faces: their order changes when they are cut into triangles
    ours = set(bm.faces)
    made = bmesh.ops.duplicate(bm, geom=near + list({v for f in near for v in f.verts}) + list({e for f in near for e in f.edges}))
    twin = made["vert_map"]
    for v in list({v for f in near for v in f.verts}):
        twin[v].co = v.co - v.normal * thick
    inner = [g for g in made["geom"] if isinstance(g, bmesh.types.BMFace)]
    bmesh.ops.reverse_faces(bm, faces=inner)
    uv = bm.loops.layers.uv.active
    for e in outer:
        a, c = e.verts
        f = e.link_faces[0]
        first = next(loop for loop in f.loops if loop.edge == e)
        a, c = first.vert, first.link_loop_next.vert
        ua, uc = first[uv].uv.copy(), first.link_loop_next[uv].uv.copy()
        q = bm.faces.new((c, a, twin[a], twin[c]))
        q.smooth = True
        q.material_index = f.material_index
        for loop, u in zip(q.loops, (uc, ua, ua, uc), strict=False):
            loop[uv].uv = u
        e.smooth = False
        for x in q.edges:
            if x.verts[0] in (twin[a], twin[c]) and x.verts[1] in (twin[a], twin[c]):
                x.smooth = False
    for f in inner:
        f.smooth = True
    for f in bm.faces:
        f[mark] = int(f not in ours)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def line(d, wide=0.0011, dark=0.80):
    """A seam drawn on cloth: dark along the line where d (metres from it) is zero, a hair of light beside it where the cloth rises."""
    return 1 - (1 - dark) * np.clip(1.5 - np.abs(d) / (wide / 2), 0, 1) + 0.03 * np.clip(1.5 - np.abs(d - wide * 1.3) / (wide / 2), 0, 1)


def stitches(d, s, wide=0.0008, each=0.0032, dark=0.74):
    """A row of stitches: along the line where d is zero, a stitch every `each` metres of s (how far along the line a point is)."""
    return 1 - (1 - dark) * np.clip(1.5 - np.abs(d) / (wide / 2), 0, 1) * ((s / each) % 1.0 < 0.68)
