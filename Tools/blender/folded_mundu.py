"""The mundu folded up to the knee, and tied as his hands leave it."""

import math

import bmesh
import bpy
import numpy as np
from poses import WAIST, smooth
from wearing import follow, mundu_weights, new_object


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


def outward(P_, centre, k, i):
    d = P_[k, i] - centre[k]
    d[2] = 0
    return d / (np.linalg.norm(d) + 1e-9)


def cotton_material(name, image, me):
    mat = bpy.data.materials.new("Human_" + name)
    mat.use_nodes = True
    nd = mat.node_tree.nodes
    t = nd.new("ShaderNodeTexImage")
    t.image = image
    mat.node_tree.links.new(t.outputs[0], nd["Principled BSDF"].inputs["Base Color"])
    nd["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    me.materials.append(mat)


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


# The kara of the hem shows in front, where the cloth is tucked. Round the sides and behind it is not wanted as a line across his
# back (owner, 2026-12-30: "no need to see it behind; the feel of the tuck in front and the kara going down there is enough"):
# there the hem's own strip of the picture is left out, as if turned in.
def plain(front, i):
    return 0.070 * float(smooth(0.75, 1.35, abs(front[i])))


def form_of_the_fold(n, rows, zs, angles, around, start, raw, top):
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
    return P_, front


def away_from_him(P_, centre, k, i):
    d = P_[k, i] - centre[k]
    d[2] = 0
    return d / (np.linalg.norm(d) + 1e-9)


def lay_the_fold(R, n, low, rows, top, verts, uvs, P_, girth, around, front, centre):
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
            verts.append(
                tuple(p + away_from_him(P_, centre, k0, i) * (0.0015 + 0.0050 * float(smooth(0.0, 0.25, t)) + max(-0.002, pulled) * t))
            )
            uvs.append(
                (i / around, max(0.45 * (1 - t), plain(front, i)))
            )  # (never nearer than 4 mm where it is tucked: at 1 mm it sank into the half under it as he sat)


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
    P_, front = form_of_the_fold(n, rows, zs, angles, around, start, raw, top)
    centre = P_.mean(1)

    verts = [tuple(p) for p in P_.reshape(-1, 3)]
    uvs = [(i / around, 0.95 - 0.50 * k / rows) for k in range(rows + 1) for i in range(n)]
    faces = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(rows) for i in range(around)]
    R = 17
    base = len(verts)
    girth = float(np.linalg.norm(np.diff(P_[0], axis=0), axis=1).sum())

    lay_the_fold(R, n, low, rows, top, verts, uvs, P_, girth, around, front, centre)
    faces += [
        (base + j * n + i, base + (j + 1) * n + i, base + (j + 1) * n + i + 1, base + j * n + i + 1)
        for j in range(R)
        for i in range(around)
    ]
    fb = len(verts)
    verts.extend([tuple(P_[rows, i] + away_from_him(P_, centre, rows, i) * 0.0008 - np.array([0, 0, 0.004])) for i in range(n)])
    uvs.extend([(i / around, 0.45) for i in range(n)])  # the round of the fold
    for i in range(around):
        faces.append((rows * n + i, fb + i, fb + i + 1, rows * n + i + 1))
        faces.append((fb + i, base + i, base + i + 1, fb + i + 1))
    eb = len(verts)
    verts.extend(
        [tuple(np.array(verts[base + R * n + i]) - away_from_him(P_, centre, 0, i) * 0.0035 - np.array([0, 0, 0.004])) for i in range(n)]
    )
    uvs.extend([(i / around, plain(front, i)) for i in range(n)])  # the hem has a thickness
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


# ------------------------------------------------------------------------------------------------ the shirt
FOLDS = (
    (5, 1.0, 0.7, 0.9),
    (7, 0.7, 2.1, -1.3),
    (9, 0.5, 4.0, 0.6),
    (13, 0.3, 5.2, -0.4),
)  # how many round the body, how strong, where, how much they lean
