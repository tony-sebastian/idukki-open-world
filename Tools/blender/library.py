"""A person of the Rocketbox library brought into our frame and our bone names."""

import json
import math
import os
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own

argv = sys.argv[sys.argv.index("--") + 1 :]
ROCKETBOX, WORK = argv[0], argv[1]
STAGE = argv[2] if len(argv) > 2 else "body"
WHO = os.environ.get("IDUKKI_BODY", "Professions/Sports_Male_01")
SRC = os.path.join(ROCKETBOX, "Assets", "Avatars", WHO)
P = "mixamorig:"
HEIGHT = float(os.environ.get("IDUKKI_HEIGHT", "1.71"))
KNEE_UP = 0.56  # metres above the ground: between her knees and her innerwear, where a skirt is closed inside (garments.close_inside)


def names():
    n = {
        "Bip01 Pelvis": "Hips",
        "Bip01 Spine": "Spine",
        "Bip01 Spine1": "Spine1",
        "Bip01 Spine2": "Spine2",
        "Bip01 Neck": "Neck",
        "Bip01 Head": "Head",
        "Bip01 LEye": "LeftEye",
        "Bip01 REye": "RightEye",
    }
    for s, side in (("L", "Left"), ("R", "Right")):
        n.update(
            {
                f"Bip01 {s} Clavicle": side + "Shoulder",
                f"Bip01 {s} UpperArm": side + "Arm",
                f"Bip01 {s} Forearm": side + "ForeArm",
                f"Bip01 {s} Hand": side + "Hand",
                f"Bip01 {s} Thigh": side + "UpLeg",
                f"Bip01 {s} Calf": side + "Leg",
                f"Bip01 {s} Foot": side + "Foot",
                f"Bip01 {s} Toe0": side + "ToeBase",
            }
        )
        for i, finger in enumerate(("Thumb", "Index", "Middle", "Ring", "Pinky")):
            for j, tail in enumerate(("", "1", "2")):
                n[f"Bip01 {s} Finger{i}{tail}"] = f"{side}Hand{finger}{j + 1}"
    return {k: P + v for k, v in n.items()}


def set_our_bones(rig):
    as_made = {b.name: b.matrix_local.to_3x3() for b in rig.data.bones}
    bpy.ops.object.mode_set(mode="EDIT")
    e = rig.data.edit_bones
    for b in e:
        b.use_connect = False
    for side in ("Left", "Right"):
        e[P + side + "UpLeg"].parent = e[P + "Hips"]
        e[P + side + "Shoulder"].parent = e[P + "Spine2"]
    # Each limb bone from its joint to the next one; the last of a chain carries on as the one before it went.
    to = {"Hips": "Spine", "Spine": "Spine1", "Spine1": "Spine2", "Spine2": "Neck", "Neck": "Head"}
    for side in ("Left", "Right"):
        to.update(
            {
                side + a: side + b
                for a, b in (
                    ("Shoulder", "Arm"),
                    ("Arm", "ForeArm"),
                    ("ForeArm", "Hand"),
                    ("Hand", "HandMiddle1"),
                    ("UpLeg", "Leg"),
                    ("Leg", "Foot"),
                    ("Foot", "ToeBase"),
                )
            }
        )
        for finger in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
            to.update({f"{side}Hand{finger}{j}": f"{side}Hand{finger}{j + 1}" for j in (1, 2)})
    heads = {b.name: b.head.copy() for b in e}
    # A root over the hips that only travels: Unity hangs every part's box on it and measures a clip's going from it. Without one the
    # hips bone is the top, its box is tilted with the pelvis, and the clips' files no longer match the character's.
    root = e.new(P + "Root")
    root.head = heads[P + "Hips"]
    root.tail = Vector((0, 0.025, 0.02))
    root.use_deform = True
    e[P + "Hips"].parent = root
    for a, b in to.items():
        e[P + a].tail = heads[P + b]
    e[P + "Head"].tail = heads[P + "Head"] + Vector((0, 0, 0.17))
    for side in ("Left", "Right"):
        e[P + side + "ToeBase"].tail = heads[P + side + "ToeBase"] + Vector((0, -0.07, 0))
        for finger in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
            a, b = heads[f"{P}{side}Hand{finger}2"], heads[f"{P}{side}Hand{finger}3"]
            e[f"{P}{side}Hand{finger}3"].tail = b + (b - a) * 0.8
    for b in e:
        if b.name.startswith(P):
            b.align_roll(Vector((0, 0, 1)) if "ToeBase" in b.name or "Foot" in b.name else Vector((0, -1, 0)))
    bpy.ops.object.mode_set(mode="OBJECT")
    return as_made


def loose_from_its_file(before):
    came = [o for o in bpy.context.scene.objects if o not in before]
    rig = next(o for o in came if o.type == "ARMATURE")
    body = max((o for o in came if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    for o in came:
        if o not in (rig, body):
            bpy.data.objects.remove(o, do_unlink=True)
    # One plain frame for both.
    bpy.context.view_layer.update()
    world = body.matrix_world.copy()
    print(
        "MAN as it came: skeleton scale",
        tuple(round(x, 3) for x in rig.matrix_world.to_scale()),
        "skin scale",
        tuple(round(x, 3) for x in world.to_scale()),
        "skin parent",
        body.parent.name if body.parent else None,
    )
    body.parent = None
    body.matrix_parent_inverse.identity()
    body.matrix_world = world
    return body, rig


def bring_in(who=None):
    """One of the library's people in our frame and names. `who` given: brought in beside what is already there (to take a garment
    from), from the plain file without face shapes."""
    if who is None:
        bpy.ops.wm.read_factory_settings(use_empty=True)
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(
        filepath=os.path.join(ROCKETBOX, "Assets", "Avatars", who, "Export", os.path.basename(who) + ".fbx")
        if who
        else os.path.join(SRC, "Export", os.path.basename(WHO) + "_facial.fbx")
    )
    body, rig = loose_from_its_file(before)
    bpy.context.view_layer.update()
    # The file carries a one-frame take that holds the skeleton in its Max frame; left in, it undoes the change below.
    # One at a time: applied together, Blender puts the skeleton's frame into the skin a second time.
    for o in (body, rig):
        o.animation_data_clear()
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # A man of Kerala's height. The library's man is 1.80 m; the jeep's seat, the doors and the eye of the camera are set for about 1.71.
    tall = max(v.co.z for v in body.data.vertices) - min(v.co.z for v in body.data.vertices)
    k = HEIGHT / tall
    for o in (body, rig):
        o.scale = (k, k, k)
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.context.view_layer.objects.active = rig
    body.parent = rig
    body.matrix_parent_inverse.identity()
    for m in body.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
    # Names, then the two places where the Max biped hangs a limb from the wrong bone.
    table = names()
    for b in rig.data.bones:
        if b.name in table:
            b.name = table[b.name]
    as_made = set_our_bones(rig)
    rig.name = "Human_A" if who is None else "Donor"
    body.name = (
        "Body" if who is None else "DonorBody"
    )  # the name every file of his carries; "Armature" is what half the world calls theirs; bpy.context.view_layer.update()
    # How each bone was turned from the way the library made it: the library's movements are told in the library's bone frames.
    rig["turned"] = json.dumps(
        {b.name: [list(r) for r in (as_made[b.name].inverted() @ b.matrix_local.to_3x3())] for b in rig.data.bones if b.name in as_made}
    )
    return rig, body


def check(rig, body):
    """He stands on the ground, faces -Y, is a man's height, and his skin follows his bones."""
    pts = [body.matrix_world @ v.co for v in body.data.vertices]
    top = max(p.z for p in pts)
    low = min(p.z for p in pts)
    assert abs(top - low - HEIGHT) < 0.01 and abs(low) < 0.02, (top, low)
    head = rig.data.bones[P + "Head"].head_local
    assert 0.84 * HEIGHT < head.z < 0.92 * HEIGHT, head
    nose = min((p for p in pts if p.z > head.z), key=lambda p: p.y)
    assert nose.y < head.y - 0.05, "he must face -Y"
    assert rig.data.bones[P + "LeftArm"].head_local.x > 0.1, "his left arm must be at +X"
    # Bend an elbow: the hand's skin must go with it.
    g = body.vertex_groups[P + "LeftHand"].index
    hand = [v.index for v in body.data.vertices if any(w.group == g and w.weight > 0.9 for w in v.groups)]
    before = [body.matrix_world @ body.data.vertices[i].co for i in hand]
    rig.pose.bones[P + "LeftForeArm"].rotation_mode = "XYZ"
    rig.pose.bones[P + "LeftForeArm"].rotation_euler = (0, 0, math.radians(60))
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    ev = body.evaluated_get(dg)
    me = ev.to_mesh()
    moved = sum((ev.matrix_world @ me.vertices[i].co - before[k]).length for k, i in enumerate(hand)) / len(hand)
    ev.to_mesh_clear()
    rig.pose.bones[P + "LeftForeArm"].rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()
    assert 0.08 < moved < 0.5, moved
    print(
        f"MAN height {top - low:.3f} m, {len(rig.data.bones)} bones, {sum(len(p.vertices) - 2 for p in body.data.polygons)} triangles, "
        f"{len(body.data.shape_keys.key_blocks) - 1 if body.data.shape_keys else 0} face shapes, hand moved {moved:.2f} m with the elbow"
    )


def skeleton_file(rig):
    """The skeleton as numbers (Tools/blender/data/human_a_rig.json): the movement scripts rebuild it from these and need no body."""
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bones = [
        {
            "name": b.name,
            "parent": b.parent.name if b.parent else None,
            "head": [round(c, 6) for c in b.head],
            "tail": [round(c, 6) for c in b.tail],
            "roll": round(b.roll, 6),
            "connect": False,
            "deform": b.use_deform,
        }
        for b in rig.data.edit_bones
    ]
    bpy.ops.object.mode_set(mode="OBJECT")
    Path(os.path.join(WORK, "human_a_rig.json")).write_text(
        json.dumps(
            {
                "name": rig.name,
                "source": "Microsoft Rocketbox " + WHO + " (MIT)",
                "bones": bones,
                "turned": json.loads(rig["turned"]),
                "library_names": {v: k for k, v in names().items()},
            },
            indent=0,
        ),
        encoding="utf-8",
    )


OUT = os.path.join(WORK, "out")
EXPORT = {
    "apply_scale_options": "FBX_SCALE_UNITS",
    "bake_space_transform": False,
    "axis_forward": "-Z",
    "axis_up": "Y",
    "add_leaf_bones": False,
    "use_armature_deform_only": True,
}


def pose_becomes_rest(rig, body):
    """Makes the pose the skeleton is in its rest, and the body's shape in that pose its own shape, face shapes included. The
    tailoring of make_people.py cuts cloth on the body as it rests, and was made for arms that hang half way down."""

    keys = body.data.shape_keys.key_blocks
    n = len(body.data.vertices)

    def shown():
        bpy.context.view_layer.update()
        a = np.empty(n * 3, np.float32)
        body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.vertices.foreach_get("co", a)
        return a

    for k in keys:
        k.value = 0.0
    got = [shown()]
    for k in keys[1:]:
        k.value = 1.0
        got.append(shown())
        k.value = 0.0
    for k, a in zip(keys, got, strict=False):
        k.data.foreach_set("co", a)
    body.data.vertices.foreach_set("co", got[0])
    body.data.update()
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()
