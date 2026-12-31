"""What is mended on the library's woman before she is dressed: the strings of her swimsuit and the weights of her hips."""

import os

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from poses import P, smooth


def strings_drawn_in(free):
    # even: the bend of the surface made as small as it can be over the strings, the skin round them held where it is
    rows = set(free) | {e.other_vert(v) for v in free for e in v.link_edges}
    everyone = {}
    [everyone.setdefault(u, len(everyone)) for v in rows for u in [v] + [e.other_vert(v) for e in v.link_edges]]
    A = np.zeros((len(rows), len(everyone)))
    X = np.zeros((len(everyone), 3))
    for u, k in everyone.items():
        X[k] = u.co
    for r, v in enumerate(rows):
        nb = [(e.other_vert(v), 1.0 / max(e.calc_length(), 0.002)) for e in v.link_edges]
        whole = sum(w for _, w in nb)
        A[r, everyone[v]] += 1.0
        for u, w in nb:
            A[r, everyone[u]] -= (
                w / whole
            )  # (a near neighbour counts more: else the points slide along her towards where the faces are small)
    fi = [everyone[v] for v in free]
    held = [k for k in range(len(everyone)) if k not in set(fi)]
    Y = np.linalg.lstsq(np.vstack([A[:, fi], 0.02 * np.eye(len(fi))]), np.vstack([-A[:, held] @ X[held], 0.02 * X[fi]]), rcond=None)[0]
    return {v.index: Vector(Y[i] - X[fi[i]]) for i, v in enumerate(free)}


def skin_over_the_strips(sheet, string, own, uv, move):
    # the picture: each string face takes the place in her picture of the skin beside it
    strips = [f for f in sheet if sum(v in string for v in f.verts) >= 2]
    side_uv = {}
    for v in string:
        got = [loop[uv].uv.copy() for loop in v.link_loops if loop.face not in sheet and loop.face.material_index == own]
        if got:
            side_uv[v] = got[0]
    for f in strips:
        c = f.calc_center_median()
        near = sorted(side_uv, key=lambda v: (v.co - c).length_squared)[:1]
        if not near:
            continue
        base = near[0]
        skin = min(
            (g for g in base.link_faces if g not in sheet and g.material_index == own),
            key=lambda g: (g.calc_center_median() - c).length_squared,
        )
        L = list(skin.loops)
        # the skin face's own way of lying in the picture, carried on over the string beside it and folded back, so that it stays on skin
        o, a, d = L[0].vert.co, L[1].vert.co, L[2].vert.co
        ua, ud, uo = L[1][uv].uv - L[0][uv].uv, L[2][uv].uv - L[0][uv].uv, L[0][uv].uv
        e1, e2 = a - o, d - o
        g11, g12, g22 = e1.dot(e1), e1.dot(e2), e2.dot(e2)
        det = g11 * g22 - g12 * g12
        centre = sum((loop[uv].uv for loop in L), Vector((0, 0))) / len(L)
        for loop in f.loops:
            q = loop.vert.co + move.get(loop.vert.index, Vector()) - o
            b1, b2 = q.dot(e1), q.dot(e2)
            s1, s2 = (g22 * b1 - g12 * b2) / det, (g11 * b2 - g12 * b1) / det
            to = uo + ua * s1 + ud * s2
            to = side_uv[loop.vert] if loop.vert in side_uv and (side_uv[loop.vert] - to).length < 0.03 else centre + (to - centre) * 0.6
            loop[uv].uv = to
    for f in sheet:
        f.smooth = True
        for e in f.edges:
            e.smooth = True  # (the swimsuit's outline is marked as a hard edge: it broke the light in a line on her skin)


def find_the_strings(W, bm, own, uv):
    at = [W @ v.co for v in bm.verts]
    sheet = {
        f for f in bm.faces if f.material_index == own and all(0.25 < loop[uv].uv.x < 0.75 and loop[uv].uv.y < 0.25 for loop in f.loops)
    }
    on = {v for f in sheet for v in f.verts}
    ys = [at[v.index].y for v in on]
    front = min(ys)
    cups = [at[v.index] for v in on if at[v.index].y < front + 0.05]
    # a string is narrow: every point of it is near skin on both sides. Going over the sheet from the cups' tips, all that is above them or
    # behind them.
    tip = [min((q for q in cups if q.x * side > 0), key=lambda q: q.y) for side in (1, -1)]
    top = tip[0].z + 0.058
    string = {v for v in on if at[v.index].z > top or at[v.index].y > tip[0].y + 0.115}
    string |= {
        v for v in on if abs(at[v.index].x) < 0.024 and at[v.index].y < tip[0].y + 0.09
    }  # and the knot between the cups: laid as a hollow, from cup to cup
    return at, on, sheet, string, tip


def flush_strings(body):
    """The library woman's swimsuit top is part of her own surface, and its strings (up from the cups round her neck, and the
    band across her back) stand up from it as ridges. They showed at her neck beside her clothes, and every piece cut from her
    surface took the ridge with it: a creased band, ragged straps, skin coming through (PROBLEMS P-0032). Only the strings are
    touched: their points are laid even with the skin on either side of them and take that skin's place in her picture. Her
    shape and the cups, which her inners cover, stay as they are."""

    me = body.data
    own = next(i for i, m in enumerate(body.material_slots) if "ody" in m.material.name)
    W = body.matrix_world
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    uv = bm.loops.layers.uv.active
    at, on, sheet, string, tip = find_the_strings(W, bm, own, uv)
    free = list(string)
    move = strings_drawn_in(free)
    for v in on:  # the knot between the cups is pressed back a little: it stood out through whatever is worn over it
        q = at[v.index]
        if abs(q.x) < 0.022 and q.y < tip[0].y + 0.09 and v.index not in move:
            move[v.index] = Vector((0, 0.009 * (1 - abs(q.x) / 0.022) ** 0.5, 0))
    if os.environ.get("IDUKKI_THROUGH"):
        print(
            "  strings:",
            [
                (round(at[i].x, 2), round(at[i].y, 2), round(at[i].z, 2), round(1000 * d.length))
                for i, d in move.items()
                if d.length > 0.008
            ],
        )
    skin_over_the_strips(sheet, string, own, uv, move)
    bm.to_mesh(me)
    bm.free()
    for k in me.shape_keys.key_blocks if me.shape_keys else []:
        for i, d in move.items():
            k.data[i].co += d
    for i, d in move.items():
        me.vertices[i].co += d
    if me.has_custom_normals:
        bpy.context.view_layer.objects.active = body
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    me.update()
    print(
        f"WOMEN strings laid even with her skin: {len(move)} points, moved {1000 * np.mean([d.length for d in move.values()]):.1f} mm on "
        f"the whole, {1000 * max(d.length for d in move.values()):.1f} at most"
    )


def hip_shares(z, x, hip, bm, bones, deform, body):
    share = np.array(
        [
            float(smooth(hip.z - 0.10, hip.z - 0.02, a) * smooth(hip.z + 0.24, hip.z + 0.14, a)) if b_ < 0.21 else 0.0
            for a, b_ in zip(z, x, strict=False)
        ]
    )[:, None]
    hands = np.array(
        [
            any(
                "Arm" in body.vertex_groups[g].name or "Hand" in body.vertex_groups[g].name
                for g, w in v[deform].items()
                if g in bones and w > 0.05
            )
            for v in bm.verts
        ]
    )
    share[hands] = 0
    return share


def even_hips(body, rig, times=10):
    """How much of her hip goes with her thigh changes in steps on the library's body, from one of its large faces to the next:
    as she sat, her hip and the elastic lying on it went in stairs. It is evened in her own weights, round her hips only, and
    the cloth takes hers as before. (Evening the cloth alone was tried: cloth and skin parted and she came through it in five
    places as she sat, 2026-12-30. Cloth and skin must have one and the same weights.)"""

    if "weights" in os.environ.get("IDUKKI_BREAK", ""):
        return
    W = body.matrix_world
    hip = rig.matrix_world @ rig.data.bones[P + "LeftUpLeg"].head_local
    bones = {g.index for g in body.vertex_groups if g.name in rig.data.bones}
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    deform = bm.verts.layers.deform.verify()
    z = np.array([(W @ v.co).z for v in bm.verts])
    x = np.array([abs((W @ v.co).x) for v in bm.verts])
    share = hip_shares(z, x, hip, bm, bones, deform, body)
    kinds = sorted({g for v in bm.verts for g in dict(v[deform].items()) if g in bones})
    col = {g: i for i, g in enumerate(kinds)}
    M = np.zeros((len(bm.verts), len(kinds)))
    for v in bm.verts:
        for g, w in v[deform].items():
            if g in col:
                M[v.index, col[g]] = w
    ends = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges])
    count = np.maximum(np.bincount(ends.ravel(), minlength=len(M)), 1)[:, None]
    for _ in range(times):
        A = np.zeros_like(M)
        np.add.at(A, ends[:, 0], M[ends[:, 1]])
        np.add.at(A, ends[:, 1], M[ends[:, 0]])
        M = M + share * 0.6 * (A / count - M)
    for v in bm.verts:
        if share[v.index, 0] <= 0:
            continue
        row = M[v.index]
        best = np.argsort(-row)[:4]
        whole = row[best].sum()  # (four bones to a point, as the game reads them)
        for g in [g for g in dict(v[deform].items()) if g in col]:
            del v[deform][g]
        for i in best:
            if row[i] > 0.004 * whole:
                v[deform][kinds[i]] = float(row[i] / whole)
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()
    print(f"WOMEN hips evened: {int((share > 0).sum())} points")
