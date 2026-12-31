"""The clothes of a finished person put on another body: body_match.py's numbers for Blender's meshes. Nothing is cut or sewn anew; what
the owner has approved keeps its folds, its layers and its pictures."""

import os

import body_match
import bpy
import garments
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

P = "mixamorig:"
# By what a bone's length and girth are told: the bone and the joint at its end.
LIMBS = [("Hips", "Spine"), ("Spine", "Spine1"), ("Spine1", "Spine2"), ("Spine2", "Neck"), ("Neck", "Head")]
for _side in ("Left", "Right"):
    LIMBS += [
        (_side + a, _side + b)
        for a, b in (
            ("Shoulder", "Arm"),
            ("Arm", "ForeArm"),
            ("ForeArm", "Hand"),
            ("Hand", "HandMiddle1"),
            ("UpLeg", "Leg"),
            ("Leg", "Foot"),
            ("Foot", "ToeBase"),
        )
    ]
NAMES = [a for a, _ in LIMBS]
OWN = ("Hand", "Head", "Foot", "ToeBase")  # hands, head and feet bend as the model's maker had them; the rest as our clothes do


def limb_of(group):
    """The limb a bone belongs to: a finger to the hand, the toes to the foot, the eyes to the neck."""
    name = group[len(P) :] if group.startswith(P) else group
    if name in NAMES:
        return NAMES.index(name)
    for s in ("Left", "Right"):
        if name.startswith(s + "Hand"):
            return NAMES.index(s + "Hand")
        if name.startswith(s + "Toe"):
            return NAMES.index(s + "Foot")
    return NAMES.index("Hips" if name == "Root" else "Neck")


def shares(ob):
    """How much each point follows each limb."""
    to = [limb_of(g.name) for g in ob.vertex_groups]
    out = np.zeros((len(ob.data.vertices), len(NAMES)))
    for v in ob.data.vertices:
        for g in v.groups:
            out[v.index, to[g.group]] += g.weight
    return out / np.maximum(out.sum(1, keepdims=True), 1e-9)


def points_of(ob):
    a = np.empty(len(ob.data.vertices) * 3, np.float32)
    ob.data.vertices.foreach_get("co", a)
    return a.reshape(-1, 3).astype(float)


def triangles_of(ob):
    ob.data.calc_loop_triangles()
    return np.array([t.vertices[:] for t in ob.data.loop_triangles])


def one_skin(parts):
    """Body and head as one surface: where they meet their points lie in the same places."""
    points = np.concatenate([points_of(o) for o in parts])
    weights = np.concatenate([shares(o) for o in parts])
    start = np.cumsum([0] + [len(o.data.vertices) for o in parts])
    faces = np.concatenate([triangles_of(o) + s for o, s in zip(parts, start, strict=False)])
    first, which = body_match.same_place(points, 2e-5)
    faces = which[faces]
    faces = faces[(faces[:, 0] != faces[:, 1]) & (faces[:, 1] != faces[:, 2]) & (faces[:, 0] != faces[:, 2])]
    return points[first], weights[first], faces


def nearest_on(points, faces):
    tree = BVHTree.FromPolygons([Vector(p) for p in points], faces.tolist())
    normals = body_match.normals_of(points, faces)

    def nearest(asked):
        place, way = np.empty_like(asked), np.empty_like(asked)
        for i, q in enumerate(asked):
            at, _, f, _ = tree.find_nearest(Vector(q))
            corners = faces[f]
            near = 1 / (np.linalg.norm(points[corners] - np.array(at), axis=1) + 1e-6)
            n = (normals[corners] * near[:, None]).sum(0)
            place[i], way[i] = at, n / (np.linalg.norm(n) + 1e-12)
        return place, way

    return nearest


def joints(rig):
    at = {b.name[len(P) :]: np.array(b.head_local) for b in rig.data.bones if b.name.startswith(P)}
    return [(at[a], at[b]) for a, b in LIMBS]


# The pieces of a body as a blade or a fist meets them (Runtime/People/PersonParts/BodyShape), and the limbs each is made of.
PIECES = {
    "neck": ("Neck",),
    "chest": ("Spine1", "Spine2"),
    "belly": ("Hips", "Spine"),
    "upperArm": ("LeftArm", "RightArm"),
    "lowerArm": ("LeftForeArm", "RightForeArm"),
    "thigh": ("LeftUpLeg", "RightUpLeg"),
    "calf": ("LeftLeg", "RightLeg"),
}
LONG = ("Neck", "Spine", "Spine1", "Spine2", "Hips", "LeftUpLeg", "LeftLeg")  # by which the game tells how big somebody is


class OldSkin:
    """The skin the clothes were made on: points, faces, and how each point follows limbs and bones."""

    def __init__(self, parts, whole):
        if whole and os.path.exists(whole):  # a finished villager's own is pressed thin under her clothes
            kept = np.load(whole)
            self.points, self.limbs, self.faces = kept["points"].astype(float), kept["limbs"].astype(float), kept["faces"]
            self.bones, self.share = [str(b) for b in kept["bones"]], kept["share"].astype(float)
            return
        self.points, self.limbs, self.faces = one_skin(parts)
        table = [
            {o.vertex_groups[g.group].name: g.weight for g in v.groups if o.vertex_groups[g.group].name.startswith(P)}
            for o in parts
            for v in o.data.vertices
        ]
        first, _ = body_match.same_place(np.concatenate([points_of(o) for o in parts]), 2e-5)
        self.bones = sorted({n for t in table for n in t})
        self.share = np.array([[table[i].get(n, 0.0) for n in self.bones] for i in first])


class Fit:
    """What is known once the old skin lies on the new one; puts one piece of cloth after another on it."""

    def __init__(self, ours, our_skin, rig, skin):
        self.skin = our_skin
        self.old, self.old_weights, self.old_faces = our_skin.points, our_skin.limbs, our_skin.faces
        new, new_weights, new_faces = one_skin(skin)
        bones = [(*was, *now) for was, now in zip(joints(ours), joints(rig), strict=True)]
        self.bones, self.new = bones, new
        thicker = body_match.girths(self.old, self.old_weights, new, new_weights, bones)
        self.on_old, self.on_new = nearest_on(self.old, self.old_faces), nearest_on(new, new_faces)
        edges = np.unique(np.sort(np.r_[self.old_faces[:, :2], self.old_faces[:, 1:], self.old_faces[:, ::2]], axis=1), axis=0)
        first = body_match.by_bones(self.old, self.old_weights, bones, thicker)
        self.laid, sure = body_match.settle(first, self.old_faces, edges, self.on_new)
        off = np.linalg.norm(self.laid - self.on_new(self.laid)[0], axis=1)
        covered = self.old_weights[:, [NAMES.index(n) for n in ("Neck", "LeftHand", "RightHand", "LeftFoot", "RightFoot")]].sum(1) < 0.5
        print(
            "FIT girths",
            {n: round(float(t), 2) for n, t in zip(NAMES, thicker, strict=True)},
            f"; the old skin lies on the new within {np.percentile(off[covered], 95) * 1000:.1f} mm for 95 of 100 points under clothes, "
            f"{sure.mean():.0%} found their place",
        )

    def how_thick(self):
        """How much thicker than the first man he is in each piece, beyond being bigger."""
        length = {n: np.linalg.norm(b - a) for n, (a, b, _, _) in zip(NAMES, self.bones, strict=True)}
        now = {n: np.linalg.norm(d - c) for n, (_, _, c, d) in zip(NAMES, self.bones, strict=True)}
        size = sum(now[n] for n in LONG) / sum(length[n] for n in LONG)
        broad = []  # a head is as thick as it is broad over the ears
        for points, k in ((self.old, 1), (self.new, 3)):
            joint = self.bones[NAMES.index("Neck")][k][2]
            broad.append(np.ptp(points[points[:, 2] > joint + 0.45 * (points[:, 2].max() - joint), 0]))
        out = {"head": round(float(np.clip(broad[1] / broad[0] / size, 0.6, 1.8)), 3)}
        for piece, limbs in PIECES.items():
            was, is_ = [], []
            for n in limbs:
                k = NAMES.index(n)
                a, b, c, d = self.bones[k]
                mine = self.old_weights[:, k] > 0.5
                was.append(body_match.round_its_middle(self.old[mine], a, (b - a) / length[n]))
                is_.append(body_match.round_its_middle(self.laid[mine], c, (d - c) / now[n]))
            out[piece] = round(float(np.clip(np.mean(is_) / np.mean(was) / size, 0.6, 1.8)), 3)
        return out

    def put_on(self, ob):
        cloth, weights = points_of(ob), shares(ob)
        edges = np.array([e.vertices[:] for e in ob.data.edges])
        was, _ = body_match.distance(cloth, self.on_old)
        out = body_match.carried(cloth, weights, self.old, self.old_weights, self.laid - self.old)
        out = body_match.same_distance(out, edges, was, self.on_new)
        now, _ = body_match.distance(out, self.on_new)
        close = np.abs(was) < 0.02
        ob.data.vertices.foreach_set("co", out.astype(np.float32).ravel())
        ob.data.update()
        print(
            f"FIT {ob.name}: from the skin {np.median(was[close]) * 1000:.1f} mm before, {np.median(now[close]) * 1000:.1f} after; "
            f"{int((now < 0).sum())} of {len(now)} points in him (before: {int((was < 0).sum())})"
        )

    def put_on_his_feet(self, shoes, skin):
        """A sole stays flat and whole: it is laid under his foot, turned out as the foot is, as long and as broad."""
        cloth, weights = points_of(shoes), shares(shoes)
        new, new_weights, _ = one_skin(skin)
        for side in ("Left", "Right"):
            foot = NAMES.index(side + "Foot")
            mine = weights[:, foot] + weights[:, NAMES.index(side + "Leg")] > 0.5
            was = body_match.footprint(self.old[(self.old_weights[:, foot] > 0.5) & (self.old[:, 2] < 0.06)])
            now = body_match.footprint(new[(new_weights[:, foot] > 0.5) & (new[:, 2] < 0.06)])
            under_him = body_match.top_of_a_sole(cloth[mine], was)
            cloth[mine] = body_match.on_footprint(cloth[mine], (*was[:5], *under_him), now)
        shoes.data.vertices.foreach_set("co", cloth.astype(np.float32).ravel())
        shoes.data.update()

    def bend_like_the_clothes(self, skin):
        """The new skin's trunk and limbs take the shares of the bones our own skin has at the same spot: skin and cloth then bend alike."""
        kept = [k for k, n in enumerate(self.skin.bones) if not n[len(P) :].replace("Left", "").replace("Right", "").startswith(OWN)]
        share = self.skin.share[:, kept] / np.maximum(self.skin.share[:, kept].sum(1, keepdims=True), 1e-9)
        on_laid = nearest_on(self.laid, self.old_faces)
        for o in skin:
            place, _ = on_laid(points_of(o))
            self.reweigh(o, place, [self.skin.bones[k] for k in kept], share)

    def reweigh(self, o, place, names, share):
        own = {g.index: g.name for g in o.vertex_groups}
        got = []
        for i in range(0, len(place), 512):
            d = np.linalg.norm(place[i : i + 512, None] - self.laid[None], axis=2)
            k = np.argpartition(d, 6, axis=1)[:, :6]
            w = 1 / (np.take_along_axis(d, k, 1) + 0.002) ** 2
            got.append((w[..., None] * share[k]).sum(1) / w.sum(1, keepdims=True))
        ours = np.concatenate(got)
        kept = []
        for v in o.data.vertices:
            mine = {own[g.group]: g.weight for g in v.groups}
            kept.append({n: w for n, w in mine.items() if n[len(P) :].replace("Left", "").replace("Right", "").startswith(OWN)})
        o.vertex_groups.clear()
        groups = {n: o.vertex_groups.new(name=n) for n in sorted(set(names) | {n for t in kept for n in t})}
        for i, t in enumerate(kept):
            left = max(0.0, 1.0 - sum(t.values()))
            for n, w in t.items():
                groups[n].add([i], w, "REPLACE")
            for j in np.flatnonzero(ours[i] * left > 1e-3):
                groups[names[j]].add([i], float(ours[i, j] * left), "REPLACE")


# How he can be dressed, and what then lies over skin and boxer (his_clothes.try_every_way, Runtime/People/Mundu).
HIS_WAYS = {
    "MunduAndShirt": ("MunduDown", "Clothes"),
    "ShirtAndMunduUp": ("ClothesTucked", "MunduOverShirt"),
    "Mundu": ("MunduBare",),
    "MunduUp": ("Mundu",),
    "Shirt": ("Clothes",),
}


def plain_copy(ob):
    c = ob.copy()
    c.data = ob.data.copy()
    bpy.context.scene.collection.objects.link(c)
    c.shape_key_clear()
    return c


def press_in(rig, body, boxer, worn):
    """For each way he can be dressed, skin and boxer have a shape pressed in under those clothes, tried in every movement."""
    for way, names in HIS_WAYS.items():
        clothes = [o for n in names for o in worn if o.name == n]
        if len(clothes) < len(names):
            continue
        skin, inner = plain_copy(body), plain_copy(boxer)
        garments.press_layers(rig, [skin, inner, *clothes], deep=(inner,))
        for ob, pressed in ((body, skin), (boxer, inner)):
            if not ob.data.shape_keys:
                ob.shape_key_add(name="Basis", from_mix=False)
            key = ob.shape_key_add(name="Worn_" + way, from_mix=False)
            key.data.foreach_set("co", points_of(pressed).astype(np.float32).ravel())
            key.value = 0.0
            bpy.data.objects.remove(pressed)
        print("FIT pressed in under", way)


def press_under_all(rig, body, clothes):
    """Somebody who never changes: what the clothes cover of the skin is pressed in for good."""
    garments.press_layers(rig, [body, *clothes])
    body.shape_key_clear()


def keep_whole(body, path):
    """The body somebody's clothes were made on, before they pressed it in: what new people are measured against."""
    points, weights, faces = one_skin([body])
    names = sorted({g.name for g in body.vertex_groups if g.name.startswith(P)})
    share = np.zeros((len(body.data.vertices), len(names)))
    for v in body.data.vertices:
        for g in v.groups:
            if body.vertex_groups[g.group].name in names:
                share[v.index, names.index(body.vertex_groups[g.group].name)] += g.weight
    first, _ = body_match.same_place(points_of(body), 2e-5)
    np.savez_compressed(
        path,
        points=points.astype(np.float32),
        limbs=weights.astype(np.float32),
        faces=faces,
        bones=names,
        share=share[first].astype(np.float32),
    )
    print("FIT whole body kept in", path, len(points))
