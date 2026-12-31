"""A piece cut out of an even form along a line, with her weights and a picture of its own."""

import math

import bmesh
import bpy
import cloth_pictures
import numpy as np
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree
from mathutils.interpolate import poly_3d_calc
from poses import smooth


def skin_bone(main, skin, q):
    return main[skin.find_nearest(q)[2]]


def value(level, main, mw, skin, v):
    return level(mw @ v.co, main[skin.find_nearest(v.co)[2]])


def cut_at_the_line(level, main, mw, skin, bm):
    vals = {v: value(level, main, mw, skin, v) for v in bm.verts}
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if any(vals[v] > 0 for v in f.verts) and any(vals[v] <= 0 for v in f.verts)])
    # Cut along the line where the level is nought, exactly: a point is set on every side the line crosses, and what lies beyond is taken
    # off.
    for v in bm.verts:
        if abs(vals[v]) < 0.0006:
            vals[v] = 0.0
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
    beside = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in bm.verts if v.is_boundary}
    beside = {v: n for v, n in beside.items() if len(n) == 2}
    for step_ in [0.5, -0.52] * 10:
        to = {v: v.co + ((n[0].co + n[1].co) * 0.5 - v.co) * step_ for v, n in beside.items()}
        [setattr(v, "co", c) for v, c in to.items()]
    bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary], dist=0.0012)
    bmesh.ops.dissolve_degenerate(bm, dist=0.0003, edges=bm.edges[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])


def drop_crumbs(bm):
    todo = set(bm.verts)
    pieces = []  # a crumb cut off by the line is no part of it
    while todo:
        piece = [todo.pop()]
        for v in piece:
            for e in v.link_edges:
                u = e.other_vert(v)
                if u in todo:
                    todo.discard(u)
                    piece.append(u)
        pieces.append(piece)
    bmesh.ops.delete(bm, geom=[v for q in pieces if len(q) < 0.1 * max(map(len, pieces)) for v in q], context="VERTS")


def across_(cy, q):
    return (math.atan2(q.x, -(q.y - cy)) / (2 * math.pi)) % 1.0  # 0 at her front, growing to her left, right round


def paint_face(cy, pts, f, chart, arms, uv, share_, W, H, edge, z1, z0, P, R):
    us = [across_(cy, pts[loop.vert]) for loop in f.loops]
    if max(us) - min(us) > 0.5:
        us = [u + 1.0 if u < 0.5 else u for u in us]  # a face across the line at her front
    tri = []
    high = {}
    if f in chart:
        k = chart[f]
        o, d = arms[0][k], arms[1][k]
        over = (Vector((0, 0, 1)) - d * d.z).normalized()
        fore = d.cross(over)
        us = []
        for loop in f.loops:
            q = pts[loop.vert] - o
            h = q.dot(d)
            q = q - d * h
            us.append((math.atan2(q.dot(fore), q.dot(over)) / (2 * math.pi) + 0.5) % 1.0)
            high[loop] = 0.01 + 0.25 * min(1.0, max(0.0, (h + 0.03) / (arms[2] + 0.04)))  # the seam is under the arm
        if max(us) - min(us) > 0.5:
            us = [u + 1.0 if u < 0.5 else u for u in us]
        us = [0.01 + 0.5 * k + 0.44 * u for u in us]
    for loop, u in zip(f.loops, us, strict=False):
        vv = high[loop] if high else 1 - share_ + share_ * (pts[loop.vert].z - z0) / (z1 - z0)
        loop[uv].uv = (u, vv)
        tri.append((u * W, (1 - vv) * H, pts[loop.vert], edge[loop.vert]))
    (x0, y0, p0, e0), (x1, y1, p1, e1), (x2, y2, p2, e2) = tri
    den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
    if abs(den) < 1e-9:
        return
    xa, xb, ya, yb = (
        int(min(x0, x1, x2)) - 1,
        int(max(x0, x1, x2)) + 2,
        max(int(min(y0, y1, y2)) - 1, 0),
        min(int(max(y0, y1, y2)) + 2, H),
    )
    gy, gx = np.mgrid[ya:yb, xa:xb]
    l0 = ((y1 - y2) * (gx + 0.5 - x2) + (x2 - x1) * (gy + 0.5 - y2)) / den
    l1 = ((y2 - y0) * (gx + 0.5 - x2) + (x0 - x2) * (gy + 0.5 - y2)) / den
    l2 = 1 - l0 - l1
    ok = (l0 >= -0.08) & (l1 >= -0.08) & (l2 >= -0.08)  # (a little over the face's own edge, so no texel between two faces is left bare)
    for c in range(3):
        P[gy[ok], gx[ok] % W, c] = (l0 * p0[c] + l1 * p1[c] + l2 * p2[c])[ok]
    R[gy[ok], gx[ok] % W] = (l0 * e0 + l1 * e1 + l2 * e2)[ok]


def colour_the_piece(P, sewn, R, dyed, colour, W, H, title, ob, share_, z1, z0, cy, pts):
    bare = np.isnan(P[..., 0])
    P = np.nan_to_num(P)
    grain = (
        np.sin(P[..., 0] * 9123.0 + P[..., 1] * 7411.0 + P[..., 2] * 8377.0) * 43758.5453
    ) % 1.0  # the grain of knitted cotton, the same size everywhere on her
    tone = np.where(bare, 1.0, sewn(P, R) * (0.985 + 0.03 * grain))
    ground = (
        np.array(colour, np.float32) if dyed is None else np.where(bare[..., None], np.array(colour, np.float32), dyed(P, R))
    )  # dyed: a colour for every place (a print, a border)
    img = bpy.data.images.new("T_" + title, W, H)
    px = np.ones((H, W, 4), np.float32)
    px[..., :3] = np.clip(ground * tone[..., None], 0, 1)[::-1]
    img.pixels.foreach_set(px.ravel())
    ob.data.materials.clear()
    ob.data.materials.append(cloth_pictures.material("M_" + title, img))
    cotton_look(ob.data.materials[0], 2 * math.pi * float(np.mean([math.hypot(q.x, q.y - cy) for q in pts.values()])), (z1 - z0) / share_)


def rounded_edge(bm, scale, band):
    rim = [e.verts[0].co.lerp(e.verts[1].co, k / 4) for e in bm.edges if e.is_boundary for k in range(4)]
    tree = kdtree.KDTree(len(rim))
    [tree.insert(c, i) for i, c in enumerate(rim)]
    tree.balance()
    edge = {v: tree.find(v.co)[2] / scale for v in bm.verts}
    for v, n in [(v, v.normal.copy()) for v in bm.verts]:
        v.co += n * 0.0007 * float(smooth(band, band * 0.55, edge[v])) * scale  # the elastic along every edge stands a little prouder
    return edge


def weights_from_her(bm, skin, her, deform, her_deform):
    for v in bm.verts:
        loc, _, fi, _ = skin.find_nearest(v.co)
        f = her.faces[fi]
        share = poly_3d_calc([q.co for q in f.verts], loc)
        w = {}
        for q, s_ in zip(f.verts, share, strict=False):
            for g, x in q[her_deform].items():
                w[g] = w.get(g, 0.0) + x * s_
        v[deform].clear()
        for g, x in w.items():
            if x > 0.002:
                v[deform][g] = x


def paint_the_piece(size, mw, bm, chart, arms, share_, edge, ob):
    # its own picture, laid round her
    W, H = size
    pts = {v: mw @ v.co for v in bm.verts}
    zs = [q.z for q in pts.values()]
    z0, z1 = min(zs) - 0.004, max(zs) + 0.004
    cy = float(np.mean([q.y for q in pts.values()]))

    uv = bm.loops.layers.uv.verify()
    P = np.full((H, W, 3), np.nan, np.float32)
    R = np.zeros((H, W), np.float32)
    for f in bm.faces:
        paint_face(cy, pts, f, chart, arms, uv, share_, W, H, edge, z1, z0, P, R)
    bm.to_mesh(ob.data)
    bm.free()
    return H, P, R, W, cy, pts, z0, z1


def chart_of_her(arms, bm, mw, main, skin):
    share_ = 0.72 if arms else 1.0
    chart = {}
    for f in bm.faces:
        q = mw @ f.calc_center_median()
        bone = skin_bone(main, skin, f.calc_center_median())
        k = 0 if q.x > 0 else 1
        if arms and bone in ("LeftArm", "RightArm") and (q - arms[0][k]).dot(arms[1][k]) > 0.0:
            chart[f] = k
    return chart, share_


def close_piece(b, form, name, title, colour, level, sewn, band=0.010, size=(2048, 768), arms=None, dyed=None):
    """A piece worn tight on the skin (an inner): the part of her surface where level(point, bone) is above zero, made finer,
    cut along the line where it is zero (points are moved onto that line, so the edge is a clean curve and not the zigzag of
    her skin's faces), moved off her skin and never nearer to it than that, with an elastic's width along every edge standing a
    little prouder, and with edges that have thickness. It follows her bones exactly as the skin under it does.
    Its picture is its own: laid round her (across: the direction round her upright line; up: height), and `sewn(P, rim)` says
    how light or dark every point of it is, from where the point is on her (P, metres) and how far it is from the piece's edge:
    that is where its seams, stitches and fastenings are drawn, tone on tone, in the one colour it is made of.
    arms: (where her left and right arm begin, which way each goes, how far the sleeves reach): then each sleeve has a part of the picture
    of its own, below the
    trunk's, laid round the arm (a sleeve and her side below it lie in the same direction from her middle and would share one place)."""

    ob = b.ob.copy()
    ob.data = b.ob.data.copy()
    bpy.context.collection.objects.link(ob)
    ob.name = name
    if ob.data.shape_keys:
        ob.shape_key_clear()  # (the copy of her skin brought her face's shapes with it)
    for m in list(ob.modifiers):
        if m.type != "ARMATURE":
            ob.modifiers.remove(m)
    names = {g.index: g.name.replace("mixamorig:", "") for g in ob.vertex_groups}
    mw = ob.matrix_world
    inv = mw.inverted()
    her = bmesh.new()
    her.from_mesh(ob.data)
    her.faces.ensure_lookup_table()
    her_deform = her.verts.layers.deform.verify()
    skin = BVHTree.FromBMesh(her)
    main = {
        f.index: names.get(max(((g, x) for v in f.verts for g, x in v[her_deform].items()), key=lambda kv: kv[1], default=(None, 0))[0], "")
        for f in her.faces
    }

    bm = bmesh.new()
    bm.from_mesh(form.data)
    bm.transform(inv)
    deform = bm.verts.layers.deform.verify()

    cut_at_the_line(level, main, mw, skin, bm)
    drop_crumbs(bm)
    bm.normal_update()
    scale = 1 / mw.to_scale().x
    edge = rounded_edge(bm, scale, band)
    # It goes exactly as the skin under it goes: every point takes the weights of the skin nearest to where it has come to lie.

    weights_from_her(bm, skin, her, deform, her_deform)
    chart, share_ = chart_of_her(arms, bm, mw, main, skin)
    her.free()
    H, P, R, W, cy, pts, z0, z1 = paint_the_piece(size, mw, bm, chart, arms, share_, edge, ob)
    colour_the_piece(P, sewn, R, dyed, colour, W, H, title, ob, share_, z1, z0, cy, pts)
    for poly in ob.data.polygons:
        poly.use_smooth = True
        poly.material_index = 0
    ob["laid"] = 1  # it lies on her skin and is not let out; what is worn over it clears her skin by more than it stands off it
    return ob


def knit(name="T_knit", size=256, wales=16, courses=22):
    """The relief of knitted cotton (what innerwear is made of: cotton jersey with a little elastic yarn), as a normal map that repeats:
    upright rows of stitches, each a small V. One repeat is 16 mm of cloth."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    u = (x * wales) % 1.0
    arm = np.abs(u - 0.5) * 2
    h = 0.75 * np.abs(np.sin(math.pi * u)) ** 0.7 + 0.45 * (0.5 + 0.5 * np.cos(2 * math.pi * (y * courses - 0.55 * arm)))
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.8
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.8
    n = np.stack([-dx, dy, np.ones_like(dx)], 2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    px = np.ones((size, size, 4), np.float32)
    px[..., :3] = n * 0.5 + 0.5
    img = bpy.data.images.new(name, size, size)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(px[::-1].ravel())
    return img


def cotton_look(mat, round_her, high, relief=0.55):
    """Cotton jersey: its knit felt as relief, no gloss, and the soft light along its edges that fine fibres give (sheen)."""
    t = mat.node_tree
    n = t.nodes
    p = n["Principled BSDF"]
    p.inputs["Roughness"].default_value = 0.88
    p.inputs["Sheen Weight"].default_value = 0.25
    p.inputs["Sheen Roughness"].default_value = 0.5
    c, m, i, b = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeMapping"), n.new("ShaderNodeTexImage"), n.new("ShaderNodeNormalMap")
    i.image = bpy.data.images.get("T_knit") or knit()
    m.inputs["Scale"].default_value = (round(round_her / 0.016), high / 0.016, 1)
    b.inputs[0].default_value = relief
    t.links.new(c.outputs["UV"], m.inputs["Vector"])
    t.links.new(m.outputs["Vector"], i.inputs["Vector"])
    t.links.new(i.outputs[0], b.inputs["Color"])
    t.links.new(b.outputs[0], p.inputs["Normal"])
    mat["fine"] = 1
    mat["knit"] = [round(round_her / 0.016), high / 0.016]
