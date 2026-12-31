"""The saree, laid as it is worn, over the blouse and the pavada she already has on (docs/briefs/womens-dress.md).

One long cloth in the order she puts it on: once round her, tucked in (`first_round`); five to seven pleats at the navel, opening to her
left (`pleats`);
round her left hip and her back, its lower edge climbing, up under her right arm, across her front in folds to her left shoulder
(`last_pass`); and down
her back (`pallu`). The last pass is cut from an even form drawn tight over everything under it, as the blouse is: woven cloth pulled close
lies as one smooth
shell, and nothing under it can come through. (Thrown over her by the cloth solver it came down as a crumpled rag: PROBLEMS P-0048.)
Heights are metres above the ground; directions are degrees round from her front towards her left."""

import math

import bmesh
import bpy
import numpy as np
import poses
import press
import wearing
import womens_wear
from cloth_net import cut_out, tight_form
from mathutils import Vector, kdtree
from pallu import pallu
from poses import smooth
from saree_pleats import WIDE, Outline, curve, first_round, pleat_end, pleats, solid


def measures(bust, cy, hem, inner, low, outer, over, sx, sz, tie, two, up, c):
    """How far inside the cloth a point lies from its lower border and from its upper edge."""
    deg = math.degrees(math.atan2(c.x, -(c.y - cy)))
    z = c.z
    if (z > tie + 0.004 and c.y < cy + 0.0 and c.x > -0.75 * sx) or (
        z > sz - 0.06 and c.x > 0
    ):  # her front above the waist, and over the shoulder
        a, b = outer(z) - c.x, c.x - inner(z)
        side = float(smooth(0.108, 0.130, outer(z))) * (1 - float(smooth(bust + 0.02, bust + 0.07, z)))
        a -= (
            side * 0.7 * max(-0.05, c.y - (cy - 0.035))
        )  # at her side her form runs with the cut, not across it: there it is how far back it lies that counts
        if c.y >= cy:
            b = min(b, 9.0)
            return a, b, over - c.y if z > sz - 0.09 else z - sz
        w = float(smooth(-0.75 * sx, -0.35 * sx, c.x))
        turn = deg + 360
        return a, b * w + (1 - w) * min(up(turn) - z, 0.3), 1.0
    first = 60.0 if two else pleat_end(z, hem, tie) - 9.0
    turn = deg if deg > first else deg + 360
    return z - low(turn), up(turn) - z, (turn - first) * 0.003 if not two else (turn - 262) * 0.003


def path(cy, hem, tie, two, c):  # metres along the cloth
    deg = math.degrees(math.atan2(c.x, -(c.y - cy)))
    turn = deg if deg > (60.0 if two else pleat_end(c.z, hem, tie) - 9.5) and c.z < tie + 0.01 else deg + 360
    return math.radians(turn - 34) * 0.17 + (max(0.0, c.z - tie) * 0.8 if turn > 300 else 0.0)


def lower_edge(hem, hips, tie, two):
    low = curve(
        [
            (20, hem),
            (100, hem),
            (150, hem + 0.03),
            (190, hem + 0.12),
            (230, hem + 0.27),
            (270, hem + 0.45),
            (300, hips - 0.13),
            (325, hips + 0.02),
            (350, tie - 0.075),
            (372, tie - 0.03),
            (396, tie + 0.01),
        ]
    )  # the lower border: from the floor at her left, climbing round her, to her waist in front
    if two:
        low = curve(
            [
                (20, tie + 0.2),
                (262, tie - 0.02),
                (285, tie - 0.060),
                (310, tie - 0.092),
                (340, tie - 0.090),
                (368, tie - 0.045),
                (396, tie + 0.01),
            ]
        )
    return low


def edges_of_the_pass(hem, hips, tie, two, bust, sz, mx, hand, cy):
    low = lower_edge(hem, hips, tie, two)
    up = curve(
        [(20, tie + 0.013), (215, tie + 0.013), (238, tie + 0.045), (262, bust - 0.055), (285, bust), (300, bust + 0.012)]
    )  # the upper edge: tucked in at her waist, then up under her right arm
    rise = bust - tie
    outer = curve(
        [
            (tie - 0.02, 0.072),
            (tie + 0.30 * rise, 0.104),
            (tie + 0.65 * rise, 0.132),
            (bust, 0.150),
            (sz - 0.05, mx + hand + 0.004),
            (sz + 0.10, mx + hand),
        ]
    )  # in front, above her waist: how far to her left the lower border runs
    inner = curve(
        [
            (bust - 0.01, -0.200),
            (bust + 0.012, -0.130),
            (bust + 0.035, -0.060),
            (bust + 0.062, -0.005),
            (bust + 0.095, 0.028),
            (sz + 0.02, mx - hand + 0.004),
            (sz + 0.10, mx - hand),
        ]
    )  # and where its upper edge crosses her chest
    end, over = (
        sz + 0.012,
        cy + 0.040,
        # just behind the crest of her shoulder, all along it: a hand down her back the join was a square edge, and cut level it left a
        # notch at her sleeve (P-0063)
    )
    return end, inner, low, outer, over, up


def lay_the_folds(bm, bust, cy, hem, inner, low, outer, over, sx, sz, tie, two, up, folds, along, under, uv):
    moves = {}
    tex = {}
    for v in bm.verts:
        a, b, _ = measures(bust, cy, hem, inner, low, outer, over, sx, sz, tie, two, up, v.co)
        a, b = max(a, 0.0), max(b, 0.0)
        lie = math.sqrt(max(0.12, 1 - v.normal.x**2)) if v.co.z > tie + 0.004 and v.co.y < cy and v.co.x > 0 else 1.0
        a = a / lie
        s = a / max(a + b, 1e-6)
        deg = math.degrees(math.atan2(v.co.x, -(v.co.y - cy)))
        front = v.co.z > tie + 0.004 and (v.co.y < cy or v.co.z > sz - 0.06) and v.co.x > -0.75 * sx
        turn = deg + 360 if front or deg <= (60.0 if two else pleat_end(v.co.z, hem, tie) - 9.5) else deg
        much = 0.0055 * float(smooth(225, 330, turn)) * (0.55 + 0.45 * float(smooth(tie, sz, v.co.z)))
        q = (s * folds) % 1.0
        rise = q / 0.80 if q < 0.80 else (1 - q) / 0.20  # each fold rises slowly and ends in an edge, lying on the next
        moves[v] = v.normal * much * (float(smooth(0, 1, rise)) if s < 0.999 else 0.0)
        tight = WIDE * (1 - 0.58 * float(smooth(290, 350, turn)))
        tex[v] = (
            (along + path(cy, hem, tie, two, v.co)) / 0.5,
            a / tight if turn < 300 else min(a / tight, 0.5) if a < b else max(1 - b / tight, 0.5),
        )  # gathered to her shoulder, half of every border lies hidden in the folds
    for v, d in moves.items():
        v.co += d
        deg = math.degrees(math.atan2(v.co.x, -(v.co.y - cy)))
        past = deg - (pleat_end(v.co.z, hem, tie) - 9.0)
        if not two and v.co.z < tie + 0.005 and -1.0 < past < 14.0:  # its beginning lies under the last pleat, it is the same cloth
            f = float(smooth(4.0, 14.0, past))
            a = math.radians(deg)
            r_ = math.hypot(v.co.x, v.co.y - cy)
            r_ = r_ * f + (under.at(v.co.z, deg) + 0.0025) * (1 - f)
            v.co.x, v.co.y = r_ * math.sin(a), cy - r_ * math.cos(a)
    for f in bm.faces:
        us = [tex[loop.vert] for loop in f.loops]
        if max(u[1] for u in us) - min(u[1] for u in us) > 0.6:
            us = [
                (u, w if w < 0.5 else 1 - w) for u, w in us
            ]  # across the line where the two halves of the width meet: in the ground of the cloth
        if max(u[0] for u in us) - min(u[0] for u in us) > 0.8:
            m_ = min(u[0] for u in us)
            us = [(min(u, m_ + 0.1), w) for u, w in us]
        for loop, u in zip(f.loops, us, strict=False):
            loop[uv].uv = u
        f.smooth = True


def last_pass(man, form, bm, under, cy, floor, hem, tie, image, along, two=False):
    """From her left hip round her back, up under her right arm, across her front to her left shoulder and a hand down behind it.
    two: the neriyathu of a set-mundu, a second and narrower cloth: tucked in at the right of her waist, it hangs a little over the mundu in
    front and rises the same way."""
    S = man.at("LeftArm")
    sz, sx = float(S[2]), float(S[0])
    bust = sz - 0.115
    hand = 0.058
    mx = sx * 0.70
    hips = man.hips
    end, inner, low, outer, over, up = edges_of_the_pass(hem, hips, tie, two, bust, sz, mx, hand, cy)

    cut_out(bm, lambda c: min(measures(bust, cy, hem, inner, low, outer, over, sx, sz, tie, two, up, c)))
    near_top = [e for e in bm.edges if all(v.co.z > tie + 0.03 for v in e.verts)]
    bmesh.ops.subdivide_edges(bm, edges=near_top, cuts=1, use_grid_fill=True)
    bm.normal_update()  # finer where the folds lie close together
    folds = 7
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    lay_the_folds(bm, bust, cy, hem, inner, low, outer, over, sx, sz, tie, two, up, folds, along, under, uv)
    bm.to_mesh(form.data)
    bm.free()
    form.name = "Clothes"
    form.hide_render = False
    form.data.materials.clear()
    form.data.materials.append(image)
    return form, (mx, hand, end, sz, over)


def hang_the_saree(man, pts, skirt, kind, tie, ob):
    high = wearing.skin_weights(man, pts, womens_wear.TORSO)
    weights = []
    # Below her waist it goes exactly as the pavada under it goes, point for point: two cloths given their weights apart part in a stride,
    # and the lower one shows.
    names = {g.index: g.name.replace("mixamorig:", "") for g in skirt.vertex_groups}
    tree = kdtree.KDTree(len(skirt.data.vertices))
    own = []
    for v in skirt.data.vertices:
        tree.insert(skirt.matrix_world @ v.co, v.index)
        own.append({names[g.group]: g.weight for g in v.groups if names[g.group] in man.moved})
    tree.balance()
    order = kind if len(kind) == len(pts) else np.zeros(len(pts), int)
    for q, u, k in zip(pts, high, order, strict=False):
        c = float(smooth(tie - 0.02, tie + 0.08, q[2])) if k != 3 else float(smooth(tie + 0.02, tie + 0.20, q[2]))
        w = {}
        if c < 1:
            near = tree.find_n(Vector(q), 4)
            share = [1 / max(d, 0.002) for _, _, d in near]
            for (_, n, _), h in zip(near, share, strict=False):
                for bone, x in own[n].items():
                    w[bone] = w.get(bone, 0.0) + (1 - c) * x * h / sum(share)
        total = sum(u.values()) or 1.0
        for bone, x in u.items():
            w[bone] = w.get(bone, 0.0) + c * x / total
        weights.append(w)
    weights = wearing.blur(ob, weights, 6)
    wearing.follow(ob, man, weights)
    return weights


def hang_the_skirt(pts, skirt, weights):
    # And the pavada takes them back, softened as they now are: the two have the same, point for point, and cannot part.
    tree = kdtree.KDTree(len(pts))
    [tree.insert(Vector(q), i) for i, q in enumerate(pts)]
    tree.balance()
    at = [skirt.matrix_world @ v.co for v in skirt.data.vertices]
    skirt.vertex_groups.clear()
    groups = {}
    for i, q in enumerate(at):
        near = tree.find_n(q, 4)
        share = [1 / max(d, 0.002) for _, _, d in near]
        w = {}
        for (_, n, _), h in zip(near, share, strict=False):
            for bone, x in weights[n].items():
                w[bone] = w.get(bone, 0.0) + x * h / sum(share)
        for bone, x in w.items():
            if x < 0.002:
                continue
            if bone not in groups:
                groups[bone] = skirt.vertex_groups.new(name=poses.P + bone)
            groups[bone].add([i], x, "REPLACE")


def join_and_thin(one, folded, three, four, image):
    bpy.ops.object.select_all(action="DESELECT")
    for o in (one, folded, three, four):
        o.select_set(True)
    kind = np.concatenate([np.full(len(o.data.vertices), k) for k, o in enumerate((three, one, folded, four))])
    bpy.context.view_layer.objects.active = three
    bpy.ops.object.join()
    ob = three
    ob.data.materials.clear()
    ob.data.materials.append(image)
    m = ob.modifiers.new("Lighter", "DECIMATE")
    m.ratio = 0.58
    bpy.context.view_layer.objects.active = ob
    before = np.array([v.co for v in ob.data.vertices])
    bpy.ops.object.modifier_apply(modifier=m.name)  # an even net has as many points where the cloth is flat as in its folds

    was = kdtree.KDTree(len(before))
    [was.insert(q, i) for i, q in enumerate(before)]
    was.balance()
    kind = np.array([kind[was.find(v.co)[1]] for v in ob.data.vertices])
    for p in ob.data.polygons:
        p.material_index = 0
        p.use_smooth = True
    return kdtree, kind, ob


def drape(man, body, rig, worn, image, two=False):
    """worn: her brassiere, brief, pavada (with its bow) and blouse. Returns the saree, one object bound to her skeleton, and the height it
    is tied at."""
    floor, tie = man.floor, man.waist + 0.012
    hem = floor + 0.042
    skirt, top = worn["pavada"], worn["blouse"]
    cy = float(np.mean([(skirt.matrix_world @ v.co).y for v in skirt.data.vertices]))
    pav = Outline([skirt], cy, floor + 0.01, tie + 0.03)
    one, along = first_round(pav, floor, hem, tie, image)
    under = Outline([skirt, one], cy, floor + 0.01, tie + 0.03)
    folded, along = pleats(under, hem, tie, image, along, 4 if two else 6)
    all_ = Outline([skirt, one, folded], cy, floor + 0.01, tie + 0.03, even=8)
    block = solid(all_, floor + 0.030, tie + 0.012)
    her = body.data.copy()
    shape = bpy.data.objects.new("Shape", her)
    shape.matrix_world = body.matrix_world
    bpy.context.collection.objects.link(shape)
    if her.shape_keys:
        shape.shape_key_clear()
    form, bm, _ = tight_form([shape, block, top], floor + 0.024, man.neck + 0.02, abs(float(man.at("LeftArm")[0])) * 1.25, tie + 0.06)
    three, where = last_pass(man, form, bm, under, cy, floor, hem, tie, image, along, two)
    four = pallu(man, [shape, top, skirt, one, three], [shape, top], cy, floor, tie, image, along + 1.6, where)
    for o in (shape, block):
        bpy.data.objects.remove(o)
    # The pavada gives way under it: nobody sees it but at her ankle, and in a long stride two cloths half a centimetre apart would show
    # each other.
    seat = man.hips - 0.03
    for v in skirt.data.vertices:
        q = skirt.matrix_world @ v.co
        far = math.hypot(q.x, q.y - cy)
        by = 0.015 * float(smooth(seat + 0.03, seat - 0.12, q.z)) / max(far, 0.05)
        q = Vector((q.x * (1 - by), cy + (q.y - cy) * (1 - by), q.z))
        v.co = skirt.matrix_world.inverted() @ q
    skirt.data.update()
    counts = [len(o.data.polygons) for o in (one, folded, three, four)]
    _kdtree, kind, ob = join_and_thin(one, folded, three, four, image)
    pts = np.array([ob.matrix_world @ v.co for v in ob.data.vertices])
    weights = hang_the_saree(man, pts, skirt, kind, tie, ob)
    hang_the_skirt(pts, skirt, weights)
    m = skirt.modifiers.new("Lighter", "DECIMATE")
    m.ratio = 0.45
    skirt.modifiers.move(len(skirt.modifiers) - 1, 0)
    bpy.context.view_layer.objects.active = skirt
    bpy.ops.object.modifier_apply(modifier=m.name)
    press.press_until_clear(
        skirt, ob, rig, rounds=12, most=0.070
    )  # tried on in every movement: where the pavada stands out through the saree, it is the pavada that gives way
    press.press_until_clear(body, skirt, rig, most=0.030)
    ob["laid"] = 1
    first, pleated, last, hanging = counts
    triangles = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    print(f"WOMEN saree: first round {first}, pleats {pleated}, last pass {last}, pallu {hanging} faces; {triangles} triangles")
    return ob, tie
