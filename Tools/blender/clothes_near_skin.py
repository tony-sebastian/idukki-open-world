"""Clothes kept off his skin, and made to follow it."""

import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
import hull
import poses
from library import P


def outside(cloth, under, ease, below=None, rings=10):
    """Lets `cloth` out until it clears `under` by `ease`, the letting-out spread over its neighbours so a fold stays a fold."""

    tree = tree_of(under)
    me = cloth.data
    n = len(me.vertices)
    push = np.zeros((n, 3), np.float32)
    moved = 0
    for v in me.vertices:
        if below is not None and v.co.z > below:
            continue
        loc, normal, _, _dist = tree.find_nearest(v.co, 0.08)
        if loc is None:
            continue
        out = (v.co - loc).dot(normal)
        if out < ease:
            push[v.index] = np.array(normal * (ease - out))
            moved += 1
    near = [[] for _ in range(n)]
    for e in me.edges:
        a, b = e.vertices
        near[a].append(b)
        near[b].append(a)
    spread = push.copy()
    for _ in range(rings):
        avg = np.array([spread[k].mean(0) if k else spread[i] for i, k in enumerate(near)]) * 0.9
        bigger = (np.linalg.norm(avg, axis=1) > np.linalg.norm(spread, axis=1))[:, None]
        spread = np.where(bigger, avg, spread)
    # What lies together moves together: where one side of a shirt buttons over the other, the two layers are not joined, and let out
    # each by itself the under one comes out through the upper.
    from mathutils.kdtree import KDTree

    kd = KDTree(n)
    for v in me.vertices:
        kd.insert(v.co, v.index)
    kd.balance()
    even = np.array([np.mean([spread[i] for _, i, _ in kd.find_range(v.co, 0.035)], axis=0) for v in me.vertices])
    short = (np.linalg.norm(even, axis=1) < np.linalg.norm(push, axis=1))[:, None]
    even = np.where(short, push, even)
    for v in me.vertices:
        v.co += Vector(even[v.index])
    me.update()
    return moved


def tree_of(o):
    """The object's own points as they rest (its skeleton is at rest and it has no frame of its own), without asking Blender to work the
    scene out again."""

    return BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])


def covered(body, cloths, reach=0.09, rim=0.025):
    """Which faces of his skin lie under cloth: a ray from the middle of each face, outward, meets the cloth (or inward, within a
    finger's breadth: where he is broader than the man a garment was made on, his skin stands out between the garment's few points).
    Skin within `rim` of an open edge of the cloth (a hem, a cuff, a collar) counts as seen, so one still looks into a sleeve at an arm."""
    from mathutils.kdtree import KDTree

    trees = [tree_of(c) for c in cloths]
    edge = []
    for c in cloths:
        bm = bmesh.new()
        bm.from_mesh(c.data)
        edge += [(e.verts[0].co + e.verts[1].co) / 2 for e in bm.edges if len(e.link_faces) == 1] + [
            v.co.copy() for e in bm.edges if len(e.link_faces) == 1 for v in e.verts
        ]
        bm.free()
    # The front of a shirt, where one side buttons over the other, is an open edge of the mesh but not an opening onto him.
    low = min(q.z for q in edge)
    high = max(q.z for q in edge)
    edge = [q for q in edge if not (abs(q.x) < 0.04 and q.y < 0 and low + 0.05 < q.z < high - 0.11)]
    kd = KDTree(len(edge))
    for i, q in enumerate(edge):
        kd.insert(q, i)
    kd.balance()
    under = []
    for p in body.data.polygons:
        c, n = p.center, p.normal
        behind = any(t.ray_cast(c + n * 0.0005, n, reach)[0] is not None for t in trees)
        through = any(
            t.ray_cast(q - m * 0.0005, -m, 0.03)[0] is not None
            for t in trees
            for q, m in [(c, n)] + [(body.data.vertices[v].co, body.data.vertices[v].normal) for v in p.vertices]
        )
        under.append(through or (behind and kd.find(c)[2] > rim))  # what stands out through the cloth is never "seen at the hem"
    return under


def take(body, name, faces):
    """Faces of his skin as a part of their own, hidden while the cloth over them is worn and shown when it is taken off. The normals
    along the cut are kept, so no line shows where the parts meet."""
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.faces.ensure_lookup_table()
    wanted = [bm.faces[i] for i in faces]
    for f in bm.faces:
        f.select = False
    for f in wanted:
        f.select = True
    bm.select_mode = {"FACE"}
    bm.select_flush_mode()
    bm.to_mesh(body.data)
    bm.free()
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    before = set(bpy.context.scene.objects)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    part = next(o for o in bpy.context.scene.objects if o not in before)
    part.name = name
    part.data.name = name
    return part


def at_waist(rig):
    return rig.data.bones[P + "Hips"].head_local.z + 0.140  # poses.WAIST: where the mundu is tied


def as_his_skin(cloth, fine, rig, share):
    """Gives points of `cloth` the weights of his own skin nearest them, so that they move exactly as what they lie on. `share(z)` says
    how far for a point at that height: 0 and under keeps the cloth's own weights, 1 and over is his skin's alone, eased between."""
    names = {g.index: g.name for g in fine.vertex_groups if g.name in rig.data.bones}
    skin = tree_of(fine)
    done = 0
    for v in cloth.data.vertices:
        k = min(1.0, max(0.0, share(v.co.z)))
        k = k * k * (3 - 2 * k)
        if k <= 0:
            continue
        loc, _, fi, _ = skin.find_nearest(v.co)
        if fi is None:
            continue
        his = {}
        for i in fine.data.polygons[fi].vertices:
            near = 1.0 / ((fine.data.vertices[i].co - loc).length + 1e-4)
            for g in fine.data.vertices[i].groups:
                if g.group in names:
                    his[names[g.group]] = his.get(names[g.group], 0.0) + g.weight * near
        total = sum(his.values())
        if total <= 0:
            continue
        mix = {cloth.vertex_groups[g.group].name: g.weight * (1 - k) for g in v.groups}
        for n, w in his.items():
            mix[n] = mix.get(n, 0.0) + w / total * k
        for g in list(v.groups):
            cloth.vertex_groups[g.group].remove([v.index])
        for n, w in mix.items():
            if w > 0.001:
                (cloth.vertex_groups.get(n) or cloth.vertex_groups.new(name=n)).add([v.index], w, "REPLACE")
        done += 1
    return done


def points(o):
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    c = np.empty(len(e.vertices) * 3)
    e.vertices.foreach_get("co", c)
    return c.reshape(-1, 3)


def shift(shirt, step):
    for i in np.nonzero(np.linalg.norm(step, axis=1) > 1e-5)[0]:
        for block in [shirt.data.vertices] + ([key.data for key in shirt.data.shape_keys.key_blocks] if shirt.data.shape_keys else []):
            block[int(i)].co += Vector(step[i])
    shirt.data.update()


def tuck_the_hem(low, way, out, n, d, at, shirt):
    turned = low & ((out[:, :2] * way).sum(1) < -0.2)
    outer = np.nonzero(low & ((out[:, :2] * way).sum(1) > 0.2))[0]
    step = np.zeros((n, 3))
    tucked_in = 0
    for i in np.nonzero(turned)[0]:
        near_ = outer[np.linalg.norm(at[outer] - at[i], axis=1) < 0.03]
        if len(near_) and d[i] > d[near_].min() - 0.0014:
            step[i, :2] = way[i] * (d[near_].min() - 0.0014 - d[i])
            tucked_in += 1
    shift(shirt, step)
    print(f"MAN {shirt.name}: {int(tucked_in)} points of the hem's inner layer put back inside")


def roomy(shirt, body, boxer, rig, waist, held=False):
    """From his waist down the shirt keeps its distance from the band round him (hull.py): his boxer and the first part of his mundu lie
    between, always under it (the
    owner, 2026-12-31 01:51). Measured on him standing, for that is how he is seen; let out softly over its neighbours, not in dents."""

    n = len(shirt.data.vertices)
    near = [[] for _ in range(n)]
    for e in shirt.data.edges:
        a, b = e.vertices
        near[a].append(b)
        near[b].append(a)

    poses.stand(rig)
    bpy.context.view_layer.update()
    skin = hull.trunk(points(body))
    band = hull.Bands(np.concatenate([skin, points(boxer)]), 0.45, 1.04)
    moved = 0

    if held:  # the fold holds the tail to him: drawn in, each layer of its hem keeping its order, never all to one thickness (P-0040)
        for _ in range(2):
            bpy.context.view_layer.update()
            at = points(shirt)
            d, way = band.off(at)
            k = np.clip((waist + 0.05 - at[:, 2]) / 0.06, 0, 1) * (np.abs(at[:, 0]) < 0.24)
            base = hull.LAYERS["shirt"]
            pull = np.where(d > base, (base + (d - base) * 0.35) - d, 0) * k
            shift(shirt, np.concatenate([way * pull[:, None], np.zeros((n, 1))], 1))
    for _ in range(3):
        bpy.context.view_layer.update()
        at = points(shirt)
        d, way = band.off(at)
        k = np.clip((waist + 0.06 - at[:, 2]) / 0.06, 0, 1)
        push = np.maximum(0, hull.LAYERS["shirt"] - d) * k * (np.abs(at[:, 0]) < 0.24)
        soft = push.copy()
        for _ in range(6):
            soft = np.maximum(push, np.array([np.mean([soft[j] for j in near[i]] or [0.0]) for i in range(n)]))
        # The hem is two layers thick: what lies together goes out together, or the inside comes through the outside.
        for i in np.nonzero(push > 1e-4)[0]:
            soft = np.where(np.linalg.norm(at - at[i], axis=1) < 0.022, np.maximum(soft, push[i]), soft)
        moved = max(moved, int((push > 1e-4).sum()))
        for i in np.nonzero(soft > 1e-4)[0]:
            step = Vector((way[i][0] * soft[i], way[i][1] * soft[i], 0))
            for block in [shirt.data.vertices] + ([key.data for key in shirt.data.shape_keys.key_blocks] if shirt.data.shape_keys else []):
                block[int(i)].co += step
        shirt.data.update()
    # The turned-in layer of the hem stays inside the outer one: at the sides, where the tail curves up, it had come through (the layers
    # test, P-0040).
    bpy.context.view_layer.update()
    at = points(shirt)
    d, way = band.off(at)
    faces = shirt.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    out = np.empty(n * 3)
    faces.vertices.foreach_get("normal", out)
    out = out.reshape(-1, 3)
    low = at[:, 2] < at[:, 2].min() + 0.12
    tuck_the_hem(low, way, out, n, d, at, shirt)
    poses.rest(rig)
    return moved


def plain_copy(ob):
    """The object as it is now, without its shapes, to be tried on and changed."""
    c = ob.copy()
    c.data = ob.data.copy()
    bpy.context.scene.collection.objects.link(c)
    if c.data.shape_keys:
        c.shape_key_clear()
    return c
