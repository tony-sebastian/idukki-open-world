"""The person who is dressed, how cloth falls on him, and how it goes with him when he moves."""

import math

import bmesh
import bpy
import numpy as np
from hull import convex, rays
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.interpolate import poly_3d_calc
from poses import ARM, P, smooth


def spread_the_weights(n, me, home, known, M):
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
    return M, free, held, reps


def go_with_skin(cloth, body, rig, reach=0.045, angle=35.0, keep=None):
    """Weights for loose cloth (a shirt, a blouse): copied from her or his skin, point for point, only where the cloth lies on it
    (within `reach`, facing the same way within `angle` degrees); every other point (under an arm, a sleeve's hanging side, a loose
    front) is filled so that it is the mean of its neighbours over the cloth. The nearest skin of a sleeve's underside is the trunk:
    copied there too, the sleeve tore and the arm came out of it. (Abdrashitov and others, 2023, "Robust skin weights transfer via
    weight inpainting"; seen at work in MeshTailor.) keep(point): points whose own weights stay as they are."""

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
    M, free, held, reps = spread_the_weights(n, me, home, known, M)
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
