"""A body made anywhere (FBX, GLB, glTF or .blend, with a skeleton of any names) brought into our frame: metres, on the ground, facing -Y,
standing as our clothes were made to be put on, on our own skeleton. Used by new_person.py; what the model must be like is in
docs/CHARACTERS.md, "A new person"."""

import itertools
import math
import os
from typing import Any

import body_match
import bone_names
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

P = "mixamorig:"
NEXT = {"Arm": "ForeArm", "ForeArm": "Hand", "UpLeg": "Leg", "Leg": "Foot"}
FINGERS = ("Thumb", "Index", "Middle", "Ring", "Pinky")


def objects_in(path):
    library: Any = bpy.data.libraries
    with library.load(path) as (there, _here):
        return list(there.objects)


def load(path):
    """What the file holds: its skeleton and its meshes, nothing else kept."""
    before = set(bpy.data.objects)
    kind = os.path.splitext(path)[1].lower()
    if kind == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    elif kind in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=path)
    elif kind == ".blend":
        bpy.ops.wm.append(directory=os.path.join(path, "Object"), files=[{"name": n} for n in objects_in(path)])
    else:
        raise ValueError(f"{kind}: a person comes as FBX, GLB, glTF or .blend")
    came = [o for o in bpy.data.objects if o not in before]
    rigs = [o for o in came if o.type == "ARMATURE"]
    if not rigs:
        raise ValueError(
            "The model has no skeleton. Have it given one where it was made, or by Mixamo's auto-rigger, and save it again with it."
        )
    rig = max(rigs, key=lambda o: len(o.data.bones))
    skins = [o for o in came if o.type == "MESH" and any(m.type == "ARMATURE" for m in o.modifiers) and o.vertex_groups]
    if not skins:
        raise ValueError("No mesh in the file hangs on its skeleton.")
    for o in came:
        if o is not rig and o not in skins:
            bpy.data.objects.remove(o, do_unlink=True)
    return rig, skins


def plain_frame(rig, skins):
    """No scale, turn or parent left on anything: every point and joint where it is seen."""
    bpy.context.view_layer.update()
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    rig.data.pose_position = "REST"
    for o in [*skins, rig]:
        world = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = world
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*skins, rig]:
        o.select_set(True)
        if o.data.users > 1:
            o.data = o.data.copy()
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    rig.data.pose_position = "POSE"
    for b in rig.pose.bones:
        b.matrix_basis = Matrix()
        for c in list(b.constraints):
            b.constraints.remove(c)


def apply_to_all(rig, skins, matrix):
    for o in [*skins, rig]:
        o.data.transform(matrix, **({"shape_keys": True} if o.type == "MESH" else {}))
        o.data.update() if o.type == "MESH" else None


def upright(rig, skins, found, height):
    """Turned to face -Y with his left hand at +X, on the ground, of the height asked for (none: his own, if it is a person's)."""
    at = {k: rig.data.bones[v].head_local for k, v in found.items()}
    up = (at["Neck"] - at["Hips"]).normalized()
    left = at["LeftArm"] - at["RightArm"]
    left = (left - up * left.dot(up)).normalized()
    turn = Matrix((left, up.cross(left), up)).to_4x4()  # his left to +X, his back to +Y
    apply_to_all(rig, skins, turn)
    points = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in skins])
    low, tall = points[:, 2].min(), np.ptp(points[:, 2])
    if height is None:
        if not 1.4 < tall < 2.1:
            raise ValueError(f"The model is {tall:.2f} tall: say how tall he or she is in metres (--height 1.70)")
        height = tall
    hips = turn @ at["Hips"]
    k = height / tall
    apply_to_all(rig, skins, Matrix.Scale(k, 4) @ Matrix.Translation(Vector((-hips.x, -hips.y, -low))))
    foot, toe = (rig.data.bones[found[n]].head_local for n in ("LeftFoot", "LeftToeBase" if "LeftToeBase" in found else "LeftFoot"))
    if "LeftToeBase" in found and toe.y > foot.y:
        raise ValueError("Its toes point backwards or its left and right are changed over: the bones' names do not fit the body.")
    return height


def turn_bone(rig, name, turn):
    """Turns a posed bone in the world about its own joint, everything below it with it."""
    b = rig.pose.bones[name]
    at = b.matrix.to_translation()
    b.matrix = Matrix.Translation(at) @ turn.to_matrix().to_4x4() @ Matrix.Translation(-at) @ b.matrix
    bpy.context.view_layer.update()


def joint(rig, name):
    return rig.pose.bones[name].head.copy()


def across_the_hand(at, side):
    return (at(side + "HandPinky1") - at(side + "HandIndex1")).normalized()


def stand_like(rig, found, ours):
    """His limbs brought into the pose our own skeleton rests in: the clothes were made on a body that stands so."""

    def mine(name):
        return joint(rig, found[name])

    def theirs(name):
        return ours.data.bones[P + name].head_local

    def line_up(name, end):
        if end in found and name in found:
            now, want = mine(end) - mine(name), theirs(end) - theirs(name)
            turn_bone(rig, found[name], now.rotation_difference(want))

    for side in ("Left", "Right"):
        foot = side + "Foot"
        flat = mine(side + "ToeBase") - mine(foot) if side + "ToeBase" in found else None
        for part in ("Arm", "ForeArm", "UpLeg", "Leg"):
            line_up(side + part, side + NEXT[part])
        if side + "HandIndex1" in found and side + "HandPinky1" in found:
            line_up(side + "Hand", side + "HandMiddle1")
            along = (theirs(side + "HandMiddle1") - theirs(side + "Hand")).normalized()
            now, want = across_the_hand(mine, side), across_the_hand(theirs, side)
            angle = math.atan2(along.dot(now.cross(want)), now.dot(want) - along.dot(now) * along.dot(want))
            turn_bone(rig, found[side + "ForeArm"], Quaternion(along, angle / 2))
            turn_bone(rig, found[side + "Hand"], Quaternion(along, angle / 2))
            line_up(side + "Hand", side + "HandMiddle1")
        for finger in FINGERS:
            for k in (1, 2):
                line_up(f"{side}Hand{finger}{k}", f"{side}Hand{finger}{k + 1}")
        if flat:  # the leg was turned and the foot with it: flat on the ground again, turned out as ours is
            now, want = mine(side + "ToeBase") - mine(foot), theirs(side + "ToeBase") - theirs(foot)
            level = Vector((want.x, want.y, 0)).normalized() * Vector((flat.x, flat.y)).length + Vector((0, 0, flat.z))
            turn_bone(rig, found[foot], now.rotation_difference(level))


def soles_flat(rig, skins, found):
    """Each foot turned about its ankle until heel and ball stand on one level: a shoe is flat, and so is the ground."""
    body = max(skins, key=lambda o: len(o.data.vertices))
    names = {g.index: g.name for g in body.vertex_groups}
    for side in ("Left", "Right"):
        his = {found[side + n] for n in ("Foot", "ToeBase") if side + n in found}
        his |= {b.name for n in list(his) for b in rig.data.bones[n].children_recursive}
        foot = [v.index for v in body.data.vertices if sum(g.weight for g in v.groups if names[g.group] in his) > 0.5]
        for _ in range(2):
            seen = body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices
            points = np.array([seen[i].co for i in foot])
            print_ = body_match.footprint(points[points[:, 2] < points[:, 2].min() + 0.06])
            slope = math.atan2(print_[6], print_[3])
            beside = Vector((*print_[2], 0.0))
            turn_bone(rig, found[side + "Foot"], Quaternion(beside, slope))


def joints_lie_in_him(rig, skins, found):
    """A skeleton that was made for another body bends him in the wrong places. That is said here, not seen in the game."""
    body = max(skins, key=lambda o: len(o.data.vertices))
    tree = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
    outside = []
    for name in (s + n for s in ("Left", "Right") for n in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")):
        at = joint(rig, found[name])
        place, way, _, _ = tree.find_nearest(at)
        if (at - place).dot(way) > 0.01:
            outside.append(f"{name} ({(at - place).length * 100:.0f} cm)")
    if outside:
        raise ValueError("The skeleton does not fit the body. These joints lie outside it: " + ", ".join(outside))


def keep_the_pose(rig, skins):
    """The pose he has been brought into becomes the one he rests in; gives his joints."""
    joints = {b.name: b.head.copy() for b in rig.pose.bones}
    for o in skins:
        bpy.context.view_layer.objects.active = o
        if o.data.shape_keys:
            posed_with_its_shapes(o)
            continue
        for m in [m.name for m in o.modifiers]:
            bpy.ops.object.modifier_apply(modifier=m)
    return joints


def posed_with_its_shapes(o):
    """A mesh with face shapes: Blender applies no skeleton to it, so each shape is posed for itself."""
    keys = o.data.shape_keys.key_blocks
    posed = {}
    for k in keys:
        for q in keys:
            q.value = 1.0 if q is k else 0.0
        bpy.context.view_layer.update()
        seen = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        posed[k.name] = np.array([v.co for v in seen.data.vertices], np.float32).ravel()
    o.modifiers.clear()
    for k in keys:
        k.value = 0.0
        k.data.foreach_set("co", posed[k.name])
    o.data.vertices.foreach_set("co", posed[keys[0].name])
    o.data.update()


def spine_joints(joints, found, spine, ours):
    """Our three bones of the back laid along his, at the same share of the way from hips to neck as in our own skeleton."""
    line = [joints[found["Hips"]], *(joints[b] for b in spine), joints[found["Neck"]]]
    way = np.r_[0, np.cumsum([(b - a).length for a, b in itertools.pairwise(line)])]
    own = [ours.data.bones[P + n].head_local for n in ("Hips", "Spine", "Spine1", "Spine2", "Neck")]
    share = np.r_[0, np.cumsum([(b - a).length for a, b in itertools.pairwise(own)])]
    share /= share[-1]
    at = [Vector([np.interp(s * way[-1], way, [p[i] for p in line]) for i in range(3)]) for s in share[1:4]]
    return dict(zip(("Spine", "Spine1", "Spine2"), at, strict=True)), share, way / way[-1]


def our_skeleton_in_him(ours, joints, found, spine):
    """A copy of our skeleton with its joints where his are. What he has no bone for keeps its place in the bone it hangs from."""
    rig = ours.copy()
    rig.data = ours.data.copy()
    bpy.context.scene.collection.objects.link(rig)
    at = {n: joints[b] for n, b in found.items()}
    back, share, way = spine_joints(joints, found, spine, ours)
    at.update(back)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    was = {b.name: (b.head.copy(), b.tail.copy()) for b in rig.data.edit_bones}
    lengths = {n: k for n, k in ((n, scale_of(n, at, was)) for n in at) if k}
    for b in [b for b in rig.data.edit_bones if not b.name.startswith(P)]:
        rig.data.edit_bones.remove(b)  # the library's own bones of the face
    order = [b for b in rig.data.edit_bones if b.parent is None]
    while order:
        b = order.pop(0)
        order += list(b.children)
        name, (head, tail) = b.name[len(P) :], was[b.name]
        above = b.parent
        if name in at:
            b.head = at[name]
        elif name == "Root":
            b.head = at["Hips"]
        else:  # follows the bone it hangs from
            b.head = above.head + (head - was[above.name][0]) * lengths.get(above.name[len(P) :], 1.0)
        b.tail = Vector((0, 0.025, 0.02)) if name == "Root" else b.head + (tail - head) * lengths.get(name, 1.0)
    for a, b in ours_ends(rig):
        rig.data.edit_bones[P + a].tail = rig.data.edit_bones[P + b].head
    for b in rig.data.edit_bones:
        b.align_roll(Vector((0, 0, 1)) if "ToeBase" in b.name or "Foot" in b.name else Vector((0, -1, 0)))
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig, share, way


def ours_ends(rig):
    """Every limb's bone and the one its end lies on."""
    pairs = [("Hips", "Spine"), ("Spine", "Spine1"), ("Spine1", "Spine2"), ("Spine2", "Neck"), ("Neck", "Head")]
    for s in ("Left", "Right"):
        pairs += [(s + "Shoulder", s + "Arm"), (s + "Hand", s + "HandMiddle1"), (s + "Foot", s + "ToeBase")]
        pairs += [(s + a, s + b) for a, b in NEXT.items()]
        pairs += [(f"{s}Hand{f}{k}", f"{s}Hand{f}{k + 1}") for f in FINGERS for k in (1, 2)]
    return [(a, b) for a, b in pairs if P + a in rig.data.edit_bones and P + b in rig.data.edit_bones]


def scale_of(name, at, was):
    """How much longer this limb of his is than ours."""
    ends = dict(ends_of_limbs())
    end = ends.get(name)
    if end not in at or P + name not in was:
        return None
    return (at[end] - at[name]).length / max(1e-6, (was[P + end][0] - was[P + name][0]).length)


def ends_of_limbs():
    yield from (("Hips", "Spine"), ("Spine2", "Neck"), ("Neck", "Head"))
    for s in ("Left", "Right"):
        yield from ((s + a, s + b) for a, b in NEXT.items())
        yield from ((s + "Shoulder", s + "Arm"), (s + "Hand", s + "HandMiddle1"), (s + "Foot", s + "ToeBase"))
        yield from ((f"{s}Hand{f}{k}", f"{s}Hand{f}{k + 1}") for f in FINGERS for k in (1, 2))


def rename_the_weights(skins, theirs, found, spine, share, way):
    """The skin's shares of his bones told in ours: a helper's go to the bone above it, those of the back are dealt out by height."""
    parents = {b.name: b.parent.name if b.parent else None for b in theirs.data.bones}
    known = {b: n for n, b in found.items()}
    line = [found["Hips"], *spine]
    for k, b in enumerate(line):
        middle = (way[k] + way[k + 1]) / 2
        known[b] = ("Hips", "Spine", "Spine1", "Spine2")[int(np.searchsorted(share, middle, side="right")) - 1] if k else "Hips"
    for o in skins:
        goes = {g.index: bone_names.owner(g.name, known, parents) if g.name in parents else None for g in o.vertex_groups}
        kept = [[(goes[g.group], g.weight) for g in v.groups if goes.get(g.group) and g.weight > 1e-4] for v in o.data.vertices]
        o.vertex_groups.clear()
        groups = {}
        for i, shares in enumerate(kept):
            together = {}
            for n, w in shares:
                together[n] = together.get(n, 0.0) + w
            total = sum(together.values()) or 1.0
            for n, w in together.items():
                if n not in groups:
                    groups[n] = o.vertex_groups.new(name=P + n)
                groups[n].add([i], w / total, "REPLACE")


def bring(path, ours, height=None):
    """Gives the new person's skeleton (ours, with his joints) and his meshes hung on it."""
    theirs, skins = load(path)
    plain_frame(theirs, skins)
    found, spine = bone_names.match({b.name: b.parent.name if b.parent else None for b in theirs.data.bones})
    height = upright(theirs, skins, found, height)
    joints_lie_in_him(theirs, skins, found)
    stand_like(theirs, found, ours)
    soles_flat(theirs, skins, found)
    joints = keep_the_pose(theirs, skins)
    rig, share, way = our_skeleton_in_him(ours, joints, found, spine)
    rename_the_weights(skins, theirs, found, spine, share, way)
    low = min(v.co.z for o in skins for v in o.data.vertices)
    apply_to_all(rig, skins, Matrix.Translation((0, 0, -low)))
    for o in skins:
        o.modifiers.clear()
        o.modifiers.new("Skeleton", "ARMATURE").object = rig
        o.parent = rig
    bpy.data.objects.remove(theirs, do_unlink=True)
    print(
        f"PERSON {os.path.basename(path)}: {len(found)} of its bones known, {len(spine)} in the back, {height:.2f} m, {len(skins)} meshes"
    )
    return rig, skins
