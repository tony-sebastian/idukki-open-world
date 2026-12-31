"""The man of the game, on the bare body of the Microsoft Rocketbox library (MIT).

    blender -b --python Tools/blender/make_man.py -- <Microsoft-Rocketbox clone> <work folder> <stage>
    python3 Tools/blender/skin_tone.py <clone>/Assets/Avatars/Professions/Sports_Male_01/Textures <work>/regions.json <work>/skin

Stages, in this order (skin_tone.py runs between "body" and "export"):
  body    the library's man in a boxer (Sports_Male_01) brought into our frame and our bone names: body.blend, regions.json for
          skin_tone.py, and the skeleton as numbers (human_a_rig.json) for the scripts that make his movements.
  export  his parts, face shapes and pictures as the game takes them: SM_Character_Human_A.fbx and T_Human_A_*.png in <work>/out.
  anims   the library's own movements (made for this very skeleton) put on him: ANIM_Human_*.fbx in <work>/out/Animations.
  person <name>   one of the village's people on this body, dressed by make_people.py's tailoring: <work>/people/<name> (see person()).
Decision 0008 says why this body.

What is changed from the library's file, and why:
  * Metres, Z up, facing -Y, no scale or turn left on the skeleton. The file comes from 3ds Max in centimetres on a turned root.
  * Bones renamed to the names the rest of this project uses (mixamorig:*), so garments.py and the Unity Humanoid setup need no
    second vocabulary. Face bones keep the library's names.
  * Thighs hang from the hips and collar bones from the chest. In the Max biped they hang from the lowest spine bone and the
    neck, which no retargeting understands. Rest positions do not move, so the skin is untouched.
  * Every limb bone points at the joint after it. Max bones point where Max likes; the scripts that carry captured movement
    over read a bone's own direction as the limb's.
"""

import json
import math
import os
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1 :]
ROCKETBOX, WORK = argv[0], argv[1]
STAGE = argv[2] if len(argv) > 2 else "body"
WHO = os.environ.get("IDUKKI_BODY", "Professions/Sports_Male_01")
SRC = os.path.join(ROCKETBOX, "Assets", "Avatars", WHO)
os.makedirs(WORK, exist_ok=True)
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


def regions(rig, body):
    """Which triangles of his skin pictures are palm, sole, eye and the inside of the mouth: skin_tone.py paints by these."""
    me = body.data
    uv = me.uv_layers.active.data
    groups = {g.index: g.name for g in body.vertex_groups}
    slot = {i: ("head" if "head" in s.material.name.lower() else "body") for i, s in enumerate(body.material_slots)}

    def main(v):
        w = max(v.groups, key=lambda g: g.weight, default=None)
        return groups[w.group] if w else ""

    bone = [main(v) for v in me.vertices]
    out = {"body": {"all": [], "palm": [], "sole": []}, "head": {"all": [], "eye": [], "inner": []}}
    palm = {}
    for side, sx in (("Left", 1.0), ("Right", -1.0)):
        b = rig.data.bones
        h = b[P + side + "Hand"].head_local
        n = (
            (b[P + side + "HandMiddle1"].head_local - h)
            .cross(b[P + side + "HandIndex1"].head_local - b[P + side + "HandPinky1"].head_local)
            .normalized()
        )
        palm[side] = n if n.dot(Vector((-sx, 0, -1))) > 0 else -n
    # Islands of the head's picture: the big one is face and scalp, the one the eye bones hold is the eye, the rest is inside the mouth.
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    layer = bm.loops.layers.uv.active
    seen = {}
    islands = []
    for f in bm.faces:
        if f.index in seen or slot[f.material_index] != "head":
            continue
        stack = [f]
        seen[f.index] = len(islands)
        isle = []
        while stack:
            a = stack.pop()
            isle.append(a.index)
            for loop in a.loops:
                for o in loop.edge.link_loops:
                    c = o.face
                    if c.index in seen or slot[c.material_index] != "head":
                        continue
                    # joined in the picture only if both ends of the shared edge have the same place there
                    here = {tuple(round(x, 4) for x in k[layer].uv) for k in a.loops if k.vert in loop.edge.verts}
                    there = {tuple(round(x, 4) for x in k[layer].uv) for k in c.loops if k.vert in loop.edge.verts}
                    if here == there:
                        seen[c.index] = len(islands)
                        stack.append(c)
        islands.append(isle)
    bm.free()

    def area(isle):
        return sum(me.polygons[i].area for i in isle)

    biggest = max(range(len(islands)), key=lambda i: area(islands[i]))
    kind = {}
    for i, isle in enumerate(islands):
        eyes = sum(1 for f in isle for v in me.polygons[f].vertices if bone[v] in (P + "LeftEye", P + "RightEye"))
        total = sum(len(me.polygons[f].vertices) for f in isle)
        kind[i] = "skin" if i == biggest else "eye" if eyes > 0.5 * total else "inner"
    print("MAN head islands:", {k: sum(1 for v in kind.values() if v == k) for k in ("skin", "eye", "inner")})
    for p in me.polygons:
        part = slot[p.material_index]
        corners = [tuple(uv[loop].uv) for loop in p.loop_indices]
        tris = [[corners[0], corners[i], corners[i + 1]] for i in range(1, len(corners) - 1)]
        out[part]["all"] += tris
        if part == "head":
            k = kind[seen[p.index]]
            if k != "skin":
                out["head"][k] += tris
            continue
        names_ = [bone[v] for v in p.vertices]
        for side in ("Left", "Right"):
            if all(n.startswith(P + side + "Hand") for n in names_) and p.normal.dot(palm[side]) > 0.25:
                out["body"]["palm"] += tris
            if all(n in (P + side + "Foot", P + side + "ToeBase") for n in names_) and p.normal.z < -0.45:
                out["body"]["sole"] += tris
    out["body"]["trunks_below"] = 0.17  # the trunks lie in the top sixth of the body's picture
    Path(os.path.join(WORK, "regions.json")).write_text(json.dumps(out), encoding="utf-8")
    print(
        f"MAN regions: palm {len(out['body']['palm'])}, sole {len(out['body']['sole'])}, eye {len(out['head']['eye'])}, inner mouth "
        f"{len(out['head']['inner'])} triangles"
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


def picture(path, name, data=False):
    im = bpy.data.images.load(path)
    im.name = name
    if data:
        im.colorspace_settings.name = "Non-Color"
    return im


def skin_material(name, color, normal):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, link = m.node_tree.nodes, m.node_tree.links
    b = n["Principled BSDF"]
    t = n.new("ShaderNodeTexImage")
    t.image = color
    link.new(t.outputs[0], b.inputs["Base Color"])
    t = n.new("ShaderNodeTexImage")
    t.image = normal
    k = n.new("ShaderNodeNormalMap")
    link.new(t.outputs[0], k.inputs["Color"])
    link.new(k.outputs[0], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 0.55
    return m


def face_shapes(head):
    """The four the game moves by name (People/Face), made from the library's 175."""
    keys = head.data.shape_keys.key_blocks
    n = len(head.data.vertices)
    import numpy as np

    def co(k):
        a = np.empty(n * 3, np.float32)
        k.data.foreach_get("co", a)
        return a

    base = co(keys[0])
    move = {k.name.split("_", 2)[-1]: co(k) - base for k in keys[1:]}
    mix = {
        "Blink": {"EyeBlinkLeft": 1, "EyeBlinkRight": 1},
        "Speak": {"JawOpen": 0.55, "MouthFunnel": 0.2},
        "Smile": {"MouthSmileLeft": 0.8, "MouthSmileRight": 0.8, "CheekSquintLeft": 0.5, "CheekSquintRight": 0.5},
        "Frown": {"MouthFrownLeft": 0.8, "MouthFrownRight": 0.8, "BrowDownLeft": 0.7, "BrowDownRight": 0.7},
    }
    made = {name: base + sum(move[k] * w for k, w in parts.items()) for name, parts in mix.items()}
    head.shape_key_clear()
    head.shape_key_add(name="Basis", from_mix=False)
    for name, a in made.items():
        head.shape_key_add(name=name, from_mix=False).data.foreach_set("co", a)


def library_shirt(rig, tailor, who="Adults/Male_Adult_11"):
    """The half-sleeve shirt an artist of the library made for another of its men, taken off him and put on ours. Same skeleton, so
    it comes across bone for bone; where our man is broader than the one it was made on it is let out until it clears his skin."""
    import glob

    import numpy as np

    donor_rig, donor = bring_in(who)
    me = donor.data
    slot = {i: ("head" if "head" in s.material.name.lower() else "body") for i, s in enumerate(donor.material_slots)}

    def pixels(kind):
        im = bpy.data.images.load(glob.glob(os.path.join(ROCKETBOX, "Assets", "Avatars", who, "Textures", f"*_{kind}_color.tga"))[0])
        w, h = im.size
        return np.array(im.pixels[:], np.float32).reshape(h, w, 4)[..., :3]

    px = {"body": pixels("body"), "head": pixels("head")}
    hips = donor_rig.data.bones[P + "Hips"].head_local.z

    def cloth(part, u, v, loose=False):
        a = px[part]
        h, w = a.shape[:2]
        r, g, b = a[min(h - 1, max(0, int(v * h))), min(w - 1, max(0, int(u * w)))]
        skin = r > g > b and r - b > 0.08 and max(r, g, b) > 0.40
        return (
            not skin and not (b > r * 1.08) and (loose or max(r, g, b) < 0.55)
        )  # not skin, not the blue of his jeans, and dark as this shirt is

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    layer = bm.loops.layers.uv.active

    def is_cloth(f, loose=False):
        if f.calc_center_median().z < hips - 0.16:
            return False
        part = slot[f.material_index]
        c = np.mean([loop[layer].uv for loop in f.loops], axis=0)
        return cloth(part, c[0], c[1], loose) and (loose or sum(cloth(part, *loop[layer].uv) for loop in f.loops) >= len(f.loops) - 1)

    kept = {f.index for f in bm.faces if is_cloth(f)}
    # buttons, a pocket's shine and the lightest folds fail the colour test: a face with shirt on two or more sides is shirt
    for _ in range(6):
        more = [
            f.index
            for f in bm.faces
            if f.index not in kept and sum(1 for e in f.edges for o in e.link_faces if o.index in kept) >= 2 and is_cloth(f, True)
        ]
        if not more:
            break
        kept.update(more)
    # a face shut in by shirt on every side is shirt whatever its colour: left out, it is a hole in the front of the shirt that one
    # sees the sky through (two were, beside the buttons, where a highlight reads as skin)
    for _ in range(3):
        more = [
            f.index
            for f in bm.faces
            if f.index not in kept and all(any(o.index in kept for o in e.link_faces if o is not f) for e in f.edges)
        ]
        if not more:
            break
        kept.update(more)
    gone = [f for f in bm.faces if f.index not in kept]
    bmesh.ops.delete(bm, geom=gone, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # loose scraps (a belt loop, a shoe's shadow) go: the shirt is the biggest piece
    seen = set()
    pieces = []
    for f in bm.faces:
        if f in seen:
            continue
        stack = [f]
        seen.add(f)
        piece = [f]
        while stack:
            for e in stack.pop().edges:
                for o in e.link_faces:
                    if o not in seen:
                        seen.add(o)
                        stack.append(o)
                        piece.append(o)
        pieces.append(piece)
    pieces.sort(key=len, reverse=True)
    for piece in pieces[1:]:
        bmesh.ops.delete(bm, geom=piece, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # Yoke and collar are drawn on his head's picture. They move to a corner of the body's picture that the shirt does not use (his
    # jeans were there), so the shirt has one picture; skin_tone.py copies the patch across.
    top = [f for f in bm.faces if slot[f.material_index] == "head"]
    rest_uv = [loop[layer].uv.copy() for f in bm.faces if slot[f.material_index] == "body" for loop in f.loops]
    atlas = None
    if top:
        us = [loop[layer].uv.x for f in top for loop in f.loops]
        vs = [loop[layer].uv.y for f in top for loop in f.loops]
        a = (min(us) - 0.01, min(vs) - 0.01, max(us) + 0.01, max(vs) + 0.01)
        for b in ((0.012, 0.615, 0.235, 0.988), (0.765, 0.615, 0.988, 0.988)):
            if not any(b[0] < q.x < b[2] and b[1] < q.y < b[3] for q in rest_uv):
                break
        else:
            raise RuntimeError("no free corner in the shirt's picture for its yoke and collar")
        k = min((b[2] - b[0]) / (a[2] - a[0]), (b[3] - b[1]) / (a[3] - a[1]))
        b = (b[0], b[1], b[0] + (a[2] - a[0]) * k, b[1] + (a[3] - a[1]) * k)
        for f in top:
            for loop in f.loops:
                loop[layer].uv = ((loop[layer].uv.x - a[0]) * k + b[0], (loop[layer].uv.y - a[1]) * k + b[1])
        atlas = {"from": a, "to": b}
    Path(os.path.join(WORK, "shirt_atlas.json")).write_text(json.dumps(atlas), encoding="utf-8")
    for f in bm.faces:
        f.material_index = 0
    shirt_me = bpy.data.meshes.new("Clothes")
    bm.to_mesh(shirt_me)
    bm.free()
    shirt = bpy.data.objects.new("Clothes", shirt_me)
    bpy.context.scene.collection.objects.link(shirt)
    for g in donor.vertex_groups:
        shirt.vertex_groups.new(name=g.name)
    # weights and places: copied by position from the donor's skin (the points are the same points)
    index = {tuple(round(c, 5) for c in v.co): v for v in me.vertices}
    names = {g.index: g.name for g in donor.vertex_groups}
    ours = {b.name: b.matrix_local for b in rig.data.bones}
    theirs = {b.name: b.matrix_local for b in donor_rig.data.bones}
    for v in shirt_me.vertices:
        src = index[tuple(round(c, 5) for c in v.co)]
        at = Vector((0, 0, 0))
        total = 0.0
        for g in src.groups:
            n = names[g.group]
            if n not in ours or g.weight <= 0:
                continue
            shirt.vertex_groups[n].add([v.index], g.weight, "REPLACE")
            at += (ours[n] @ theirs[n].inverted() @ src.co) * g.weight
            total += g.weight
        v.co = at / total
    for g in [g for g in shirt.vertex_groups if g.name not in ours]:
        shirt.vertex_groups.remove(g)
    shirt.parent = rig
    shirt_me.update()
    tight = outside(shirt, tailor, 0.007) + outside(shirt, bpy.data.objects["Body"], 0.006)
    # The library's shirt has a point every eight centimetres. Between two of them its cloth runs straight where he is round, and at
    # the side of the hip that is more than a centimetre inside the curve: the mundu under the tail stood out through it there
    # (film of 2026-12-30). Every face is divided once, flat as it was, which changes nothing to look at; then the new points of the
    # tail are let out round his hips. Above the waist they stay where they are: let out one by one there, the chest went lumpy and
    # the cuffs ragged.
    bpy.ops.object.select_all(action="DESELECT")
    shirt.select_set(True)
    bpy.context.view_layer.objects.active = shirt
    m = shirt.modifiers.new("finer", "SUBSURF")
    m.subdivision_type = "SIMPLE"
    m.levels = 1
    bpy.ops.object.modifier_apply(modifier="finer")
    shirt_me = shirt.data
    tight += outside(shirt, tailor, 0.007, below=at_waist(rig) + 0.10)
    n = len(shirt_me.vertices)
    m = shirt.modifiers.new("Armature", "ARMATURE")
    m.object = rig
    for p in shirt_me.polygons:
        p.use_smooth = True
    zs = [v.co.z for v in shirt_me.vertices]
    print(
        f"MAN shirt from {who}: {sum(len(p.vertices) - 2 for p in shirt_me.polygons)} triangles, from {min(zs):.2f} to {max(zs):.2f} m "
        f"above the floor; let out at {int(tight)} of {int(n)} points"
    )
    bpy.data.objects.remove(donor, do_unlink=True)
    bpy.data.objects.remove(donor_rig, do_unlink=True)
    import subprocess

    def tex(w_):
        return os.path.join(ROCKETBOX, "Assets", "Avatars", w_, "Textures")

    done = subprocess.run(
        [
            "python3",
            os.path.join(os.path.dirname(os.path.abspath(__file__)), "skin_tone.py"),
            tex(WHO),
            os.path.join(WORK, "regions.json"),
            os.path.join(WORK, "skin"),
            "--bare",
            "--shirt",
            tex(who),
            "--atlas",
            os.path.join(WORK, "shirt_atlas.json"),
        ],
        capture_output=True,
        check=False,
        text=True,
    )
    assert done.returncode == 0, done.stderr[-600:]
    shirt.data.materials.append(
        skin_material(
            "M_Shirt",
            picture(os.path.join(WORK, "skin", "shirt.png"), "T_shirt"),
            picture(os.path.join(WORK, "skin", "shirt_normal.png"), "T_shirt_n", True),
        )
    )
    return shirt


def outside(cloth, under, ease, below=None, rings=10):
    """Lets `cloth` out until it clears `under` by `ease`, the letting-out spread over its neighbours so a fold stays a fold."""
    import numpy as np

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
    from mathutils.bvhtree import BVHTree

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
    return rig.data.bones[P + "Hips"].head_local.z + 0.140  # garments.WAIST: where the mundu is tied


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


def roomy(shirt, body, boxer, rig, waist, held=False):
    """From his waist down the shirt keeps its distance from the band round him (hull.py): his boxer and the first part of his mundu lie
    between, always under it (the
    owner, 2026-12-31 01:51). Measured on him standing, for that is how he is seen; let out softly over its neighbours, not in dents."""
    import garments
    import hull
    import numpy as np

    n = len(shirt.data.vertices)
    near = [[] for _ in range(n)]
    for e in shirt.data.edges:
        a, b = e.vertices
        near[a].append(b)
        near[b].append(a)

    def points(o):
        e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
        c = np.empty(len(e.vertices) * 3)
        e.vertices.foreach_get("co", c)
        return c.reshape(-1, 3)

    garments.stand(rig)
    bpy.context.view_layer.update()
    skin = hull.trunk(points(body))
    band = hull.Bands(np.concatenate([skin, points(boxer)]), 0.45, 1.04)
    moved = 0

    def shift(step):
        for i in np.nonzero(np.linalg.norm(step, axis=1) > 1e-5)[0]:
            for block in [shirt.data.vertices] + ([key.data for key in shirt.data.shape_keys.key_blocks] if shirt.data.shape_keys else []):
                block[int(i)].co += Vector(step[i])
        shirt.data.update()

    if held:  # the fold holds the tail to him: drawn in, each layer of its hem keeping its order, never all to one thickness (P-0040)
        for _ in range(2):
            bpy.context.view_layer.update()
            at = points(shirt)
            d, way = band.off(at)
            k = np.clip((waist + 0.05 - at[:, 2]) / 0.06, 0, 1) * (np.abs(at[:, 0]) < 0.24)
            base = hull.LAYERS["shirt"]
            pull = np.where(d > base, (base + (d - base) * 0.35) - d, 0) * k
            shift(np.concatenate([way * pull[:, None], np.zeros((n, 1))], 1))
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
    turned = low & ((out[:, :2] * way).sum(1) < -0.2)
    outer = np.nonzero(low & ((out[:, :2] * way).sum(1) > 0.2))[0]
    step = np.zeros((n, 3))
    tucked_in = 0
    for i in np.nonzero(turned)[0]:
        near_ = outer[np.linalg.norm(at[outer] - at[i], axis=1) < 0.03]
        if len(near_) and d[i] > d[near_].min() - 0.0014:
            step[i, :2] = way[i] * (d[near_].min() - 0.0014 - d[i])
            tucked_in += 1
    shift(step)
    print(f"MAN {shirt.name}: {int(tucked_in)} points of the hem's inner layer put back inside")
    garments.rest(rig)
    return moved


def plain_copy(ob):
    """The object as it is now, without its shapes, to be tried on and changed."""
    c = ob.copy()
    c.data = ob.data.copy()
    bpy.context.scene.collection.objects.link(c)
    if c.data.shape_keys:
        c.shape_key_clear()
    return c


def boxer_of(rig, body, colour=(0.080, 0.110, 0.200)):
    """His boxer, a garment of its own and not paint (the owner, 2026-12-30: "for men the boxer only"): a plain knitted cotton trunk in one
    colour, broad elastic at the waist, a seam down each side, the front panel's two seams, and hems at the thigh sewn with two
    rows. It covers all of the swim trunks painted on the library's man."""
    import garments
    import make_people as tailor
    import numpy as np
    import womens_wear as wear

    b = tailor.Body(body, rig)
    hip = b.at("LeftUpLeg")
    uv = body.data.uv_layers.active.data
    own = [i for i, s in enumerate(body.material_slots) if "head" not in s.material.name.lower()]
    painted = [
        (body.matrix_world @ body.data.vertices[body.data.loops[loop].vertex_index].co).z
        for p in body.data.polygons
        if p.material_index in own
        for loop in p.loop_indices
        if uv[loop].uv.y > 1 - 0.17
    ]
    top, hem, mid = at_waist(rig) - 0.026, min(painted) - 0.012, float(hip.y)  # its waist lies under the mundu's
    print(f"MAN painted trunks from {min(painted):.2f} to {max(painted):.2f} m")

    def level(c, m):
        return -0.02 if not m.startswith(("Hips", "Spine", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg")) else min(top - c.z, c.z - hem)

    def sewn(P, rim):
        x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]
        front = y < mid
        round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.17
        band = z > top - 0.032
        t = np.where(
            band, 0.80 * wear.stitches(z - (top - 0.004), round_, dark=1.9) * wear.stitches(z - (top - 0.028), round_, dark=1.9), 1.0
        ) * np.where(band, 1 + 0.12 * np.sin(z * 2 * np.pi / 0.0030), 1.0)
        for up in (0.016, 0.019):
            t = t * np.where(z < hem + 0.03, wear.stitches(z - (hem + up), round_ * 2, dark=1.8), 1.0)
        t = t * np.where(~band, wear.line(y - (mid + 0.005), dark=0.35) * wear.stitches(y - (mid + 0.009), z, dark=1.7), 1.0)
        return t * np.where(
            front & ~band & (z > hip.z - 0.12), wear.line(x - 0.020 - 0.22 * np.clip(hip.z + 0.02 - z, 0, 0.2), dark=0.35), 1.0
        )

    form, _ = wear.cloth_form(b, hem - 0.02, top + 0.03, cell=0.010, pulls=18)
    boxer = wear.close_piece(tailor, b, form, "Boxer", "Boxer", colour, level, sewn, band=0.004)
    bpy.data.objects.remove(form)
    boxer.name = boxer.data.name = "Boxer"
    skin = tree_of(body)  # its elastic holds: the band lies close on him all round
    for v in boxer.data.vertices:
        k = float(garments.smooth(top - 0.055, top - 0.030, v.co.z))
        loc, no, _, _ = skin.find_nearest(v.co)
        if k > 0 and loc is not None:
            v.co = v.co.lerp(loc + no * 0.0022, k)
    boxer.data.update()
    garments.press_under(body, boxer)
    garments.press_until_clear(body, boxer, rig, most=0.014)
    wear.lined(boxer)
    print(f"MAN boxer from {hem:.2f} to {top:.2f} m, {sum(len(p.vertices) - 2 for p in boxer.data.polygons)} triangles")
    garments.through(rig, body, [("boxer", [boxer])])
    return boxer


def dress(rig, body):
    """His shirt (the library's, see library_shirt), his mundu both ways and his chappals (garments.py), and the skin they cover taken
    away."""
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import garments
    import numpy as np

    # The tailor works on a finer copy of him: the library's body has a point every few centimetres, too few to cut cloth by.
    fine = body.copy()
    fine.data = body.data.copy()
    fine.name = "Tailor"
    bpy.context.scene.collection.objects.link(fine)
    fine.shape_key_clear()
    bpy.ops.object.select_all(action="DESELECT")
    fine.select_set(True)
    bpy.context.view_layer.objects.active = fine
    m = fine.modifiers.new("fine", "SUBSURF")
    m.levels = 2
    m.boundary_smooth = "PRESERVE_CORNERS"
    bpy.ops.object.modifier_move_to_index(modifier="fine", index=0)
    bpy.ops.object.modifier_apply(modifier="fine")
    shirt = library_shirt(rig, fine)  # as he rests, arms as the library holds them: the shirt was made in that very pose
    bpy.context.view_layer.objects.active = rig
    garments.stand(rig)
    man = garments.Man(fine, rig)
    cloth = garments.cotton("T_mundu")
    down = garments.mundu(man, cloth, folded=False, name="MunduDown")
    mundu = garments.mundu(man, cloth, folded=True)
    slippers = garments.chappals(
        garments.Man(body, rig)
    )  # on his feet as they are: the finer copy is a little smaller wherever he is small, and toes are
    garments.rest(rig)
    # The shirt's tail hangs over his hips and over the mundu's top, a few millimetres off them. It came with the weights of the body it
    # was made on, which is not his: standing at ease, a hip comes through it (seen in the film of 2026-12-30). From the waist down
    # it follows his own skin, bone for bone, so that what lies under it moves exactly as it does.
    own = as_his_skin(shirt, fine, rig, lambda z: (at_waist(rig) + 0.08 - z) / 0.10)
    print(f"MAN shirt's tail follows his own skin at {int(own)} of {len(shirt.data.vertices)} points")
    for o in (fine, mundu, down):
        for m in [m for m in o.modifiers if m.type == "COLLISION"]:
            o.modifiers.remove(m)

    def at(n):
        return rig.data.bones[P + n].head_local

    waist = at_waist(rig)
    # Let down, the mundu is under the shirt, whose tail hangs outside it. Folded up, its lifted half lies over the shirt: for that the
    # shirt is a second part, drawn in to his body from the waist down, where the mundu holds it.
    tucked = shirt.copy()
    tucked.data = shirt.data.copy()
    tucked.name = "ClothesTucked"
    bpy.context.scene.collection.objects.link(tucked)

    # Three layers, always (the owner, 2026-12-31 01:51): the mundu's first part, from the waist down, under the shirt; the shirt outside
    # it, whole, never tucked
    # in; and only what is folded up over the shirt. So folded up, too, the shirt shows between his waist and the fold's edge. (While his
    # skin is
    # pressed in the tail lies closer, at 3 mm: what has to be cleared is the mundu under it.)
    over = {}
    tree = tree_of(fine)
    for v in tucked.data.vertices:
        k = min(1.0, max(0.0, (waist + 0.05 - v.co.z) / 0.06))
        if k > 0:
            loc, normal, _, _ = tree.find_nearest(v.co)
            if loc is None:
                continue
            over[v.index] = v.co.copy()
            v.co = v.co.lerp(loc + normal * 0.003, k * k * (3 - 2 * k))
    tucked.data.update()
    # Under the shirt the mundu's top is not seen. The bundle of its pleats, tucked in at the waist on his right, lies in under the
    # shirt and the shirt hangs as if nothing were there (owner: no bulge): the mundu is cut away a little above the shirt's hem and
    # what is left of it there is drawn in under the shirt. The shirt itself is not let out over it.
    # Without a shirt the whole of it is seen, tied at his waist: that is a part of its own, the mundu as the tailor made it.
    bare = down.copy()
    bare.data = down.data.copy()
    bare.name = "MunduBare"
    bare.data.name = "MunduBare"
    bpy.context.scene.collection.objects.link(bare)
    hem = min(v.co.z for v in shirt.data.vertices)
    bm = bmesh.new()
    bm.from_mesh(down.data)
    up = [
        f for f in bm.faces if all(v.co.z > hem + 0.10 for v in f.verts)
    ]  # (3 cm left his hip bare in the gap when the tail lifted as he sat, 8 cm showed the boxer there)
    bmesh.ops.delete(bm, geom=up, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(down.data)
    bm.free()
    down.data.update()
    body_tree = tree_of(fine)
    drawn = 0
    for v in down.data.vertices:
        k = min(1.0, max(0.0, (v.co.z - (hem - 0.07)) / 0.06))
        k = k * k * (3 - 2 * k)  # from a hand's breadth below the hem, fully just under it
        if k <= 0:
            continue
        skin, sn, _, _ = body_tree.find_nearest(v.co)
        if skin is None:
            continue
        off = (v.co - skin).dot(sn)
        if off > 0.006:
            v.co = v.co.lerp(skin + sn * 0.006, k)
            drawn += 1  # wrapped tight on his hips, pleats and all, as a mundu is
    # That band under the shirt's tail lies on his skin and follows it bone for bone, as the tail over it does: with weights of its
    # own it stood out through the shirt on the hip he rests his weight on (film of 2026-12-30).
    band = as_his_skin(down, fine, rig, lambda z: (z - (hem - 0.10)) / 0.08)
    down.data.update()
    eased = sum(outside(shirt, down, 0.006, below=hem + 0.14, rings=16) for _ in range(2))
    print(
        f"MAN shirt hem at {hem:.2f} m; the mundu's top laid close on him at {int(drawn)} points ({int(band)} follow his skin), the "
        f"shirt's tail eased over it at {int(eased)}"
    )
    # His body is whole under his clothes ("it should not be something hollow", the owner, 2026-12-30), and always in its boxer, a
    # garment of its own. So that nothing comes through (PROBLEMS P-0031), what lies under cloth is pressed in by it: for each way he can
    # be dressed his body and the boxer have a shape of their own ("Worn_..."), which the game puts on with those clothes.
    top = man.hips + garments.WAIST

    def hang(pts):
        return garments.mundu_weights(man, pts, top)

    boxer = boxer_of(rig, body)
    for s_ in (shirt, tucked):
        garments.go_with_skin(s_, body, rig)
    for m_ in (down, mundu, bare):
        garments.weigh(m_, hang, lambda q: 1.0)
    for s_ in (shirt, tucked):
        garments.weigh(
            s_, hang, lambda q: garments.smooth(top + 0.05, top - 0.01, q[2])
        )  # where one garment lies on another both go with him in the same way
    ways = [
        ("MunduAndShirt", (down, shirt)),
        ("ShirtAndMunduUp", (tucked, mundu)),
        ("Mundu", (bare,)),
        ("MunduUp", (mundu,)),
        ("Shirt", (shirt,)),
    ]
    chosen = os.environ.get("IDUKKI_WAYS")
    for way, clothes in ways:
        if chosen and way not in chosen.split(","):
            continue
        skin_, inner = plain_copy(body), plain_copy(boxer)
        garments.press_layers(rig, [skin_, inner, *clothes], deep=(inner,))
        lone = (
            way == "Shirt"
        )  # with nothing over his lap the tail hangs as it is: lifted for a mundu that is not there, it showed his belly
        if lone and shirt.data.shape_keys:
            shirt.data.shape_keys.key_blocks["Sits"].name = "Rises"
        print("== he wears", way)
        garments.through(rig, skin_, [("boxer", [inner])] + [(c.name, [c]) for c in clothes])
        if lone and shirt.data.shape_keys:
            shirt.data.shape_keys.key_blocks["Rises"].name = "Sits"
        for ob, pressed_ in ((body, skin_), (boxer, inner)):
            if not ob.data.shape_keys:
                ob.shape_key_add(name="Basis", from_mix=False)
            ob.data.shape_keys.key_blocks[0]
            key = ob.shape_key_add(name="Worn_" + way, from_mix=False)
            for v in pressed_.data.vertices:
                key.data[v.index].co = v.co
            key.value = 0.0
            bpy.data.objects.remove(pressed_)
    for i, q in over.items():
        tucked.data.vertices[i].co = q
    tucked.data.update()
    for s_ in (shirt, tucked):
        print(
            f"MAN {s_.name} let out over the first part of the mundu at {int(roomy(s_, body, boxer, rig, waist, held=s_ is tucked))} points"
        )
    # What rises over the lap as he sits is a part of its own, worn while he sits (Unity's Cloth starts from one shape).
    worn = [mundu, down, bare, shirt, tucked, slippers, boxer]
    garments.rest(rig)
    for ob in (mundu, shirt):
        if not (ob.data.shape_keys and "Sits" in ob.data.shape_keys.key_blocks):
            continue
        at_ = [k.co.copy() for k in ob.data.shape_keys.key_blocks["Sits"].data]
        sat = ob.copy()
        sat.data = ob.data.copy()
        sat.name = sat.data.name = ob.name.split(".")[0] + "Sits"
        bpy.context.scene.collection.objects.link(sat)
        sat.shape_key_clear()
        for v, q in zip(sat.data.vertices, at_, strict=False):
            v.co = q
        sat.data.update()
        ob.shape_key_clear()
        worn.append(sat)
    # Standing, the folded mundu is the one his own hands leave (docs/ANIMATION.md), over his skin or over his shirt; the one above served
    # to press him in
    # under it and to lie on his lap. The cloth's last pictures are kept locked with the movement; without them the one above stays.
    left = os.path.join(
        os.path.dirname(os.path.abspath(__file__)), "../../Game/Assets/_Project/Art/Characters/Licensed/Making~/mundu/tied.npz"
    )
    if os.path.exists(left):
        kept = np.load(left)
        worn.remove(mundu)
        bpy.data.objects.remove(mundu, do_unlink=True)
        for name, key_ in (("Mundu", "bare"), ("MunduOverShirt", "shirt")):
            if key_ in kept:
                worn.append(garments.mundu_tied(man, cloth, kept[key_], name=name))
        # Sitting, too, it is the same cloth, let down on his lap by the same solver (sit_pose.py, sit_cloth.py): the lap made by a formula
        # stood out before him like a board.
        sits = os.path.join(os.path.dirname(left), "sits.npz")
        if os.path.exists(sits):
            for o in [o for o in worn if o.name.startswith("MunduSits")]:
                worn.remove(o)
                bpy.data.objects.remove(o, do_unlink=True)
            worn.append(garments.mundu_tied(man, cloth, np.load(sits)["sits"], name="MunduSits", borne_as=kept["shirt"]))
        for way, named in (("MunduUp", ("Mundu",)), ("ShirtAndMunduUp", ("ClothesTucked", "MunduOverShirt"))):
            clothes = [o for o in worn if o.name in named]
            tried = []
            if (chosen and way not in chosen.split(",")) or len(clothes) < (2 if "Shirt" in way else 1):
                continue
            for ob in (body, boxer):
                c = plain_copy(ob)
                tried.append(c)
                for v, k in zip(c.data.vertices, ob.data.shape_keys.key_blocks["Worn_" + way].data, strict=False):
                    v.co = k.co
            moving = [m for m in garments.MOVES if m != "sitting"]  # (sitting, the one made for his lap is worn)
            if (
                way == "MunduUp"
                # (over the shirt he is pressed in enough already: pressed again, his boxer buckled and came through; by the numbers,
                # 2026-12-31)
            ):
                for c in tried[::-1]:
                    garments.press_until_clear(c, clothes[-1], rig, moves=moving)
                garments.press_until_clear(tried[0], tried[1], rig, moves=moving)
            garments.rest(rig)
            for ob, c in zip((body, boxer), tried, strict=False):
                for v, k in zip(c.data.vertices, ob.data.shape_keys.key_blocks["Worn_" + way].data, strict=False):
                    k.co = v.co
            print("== he wears", way, "as his hands left it")
            garments.through(rig, tried[0], [("boxer", [tried[1]])] + [(o.name, [o]) for o in clothes])
            for c in tried:
                bpy.data.objects.remove(c)
        garments.rest(rig)
    bpy.data.objects.remove(fine, do_unlink=True)
    skin = []
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, "dressed.blend"), copy=True)
    # Their pictures, as the game names them: both ways of wearing the mundu are one cloth and one picture; so are the two shirts.
    for o in worn:
        kind_of = "Mundu" if o.name.startswith("Mundu") else "Shirt" if o.name.startswith("Clothes") else o.name.split(".")[0]
        for slot in o.material_slots:
            for node in [n for n in slot.material.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]:
                kind = (
                    "Normal" if any(link.to_node.type in ("NORMAL_MAP", "BUMP") for out in node.outputs for link in out.links) else "Albedo"
                )
                path = os.path.join(OUT, f"T_Human_A_{kind_of}_{kind}.png")
                im = node.image.copy()
                im.scale(min(im.size[0], 2048), min(im.size[1], 2048))
                im.filepath_raw = path
                im.file_format = "PNG"
                im.save()
                node.image = bpy.data.images.load(path)
                if kind == "Normal":
                    node.image.colorspace_settings.name = "Non-Color"
    return skin, worn


def export():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, "body.blend"))
    rig = bpy.data.objects["Human_A"]
    body = bpy.data.objects["Body"]
    os.makedirs(OUT, exist_ok=True)
    import shutil

    skin, worn = dress(rig, body) if os.environ.get("IDUKKI_BARE") != "1" else ([], [])
    # Head and body as two parts, each with one picture, as the game's materials are one to a part. The normals they share along
    # the neck are kept (they came with the file), so no line shows there.
    {i: ("Head" if "head" in s.material.name.lower() else "Body") for i, s in enumerate(body.material_slots)}
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.separate(type="MATERIAL")
    bpy.ops.object.mode_set(mode="OBJECT")
    parts = [o for o in bpy.context.scene.objects if o.type == "MESH" and o not in worn and o not in skin]
    for o in parts:
        kind = "Head" if "head" in o.material_slots[o.data.polygons[0].material_index].material.name.lower() else "Body"
        o.name = kind
        o.data.name = kind
        color = os.path.join(WORK, "skin", kind.lower() + ".png")
        normal = os.path.join(OUT, f"T_Human_A_{kind}_Normal.png")
        shutil.copyfile(color, os.path.join(OUT, f"T_Human_A_{kind}_Albedo.png"))
        shutil.copyfile(os.path.join(WORK, "skin", kind.lower() + "_normal.png"), normal)
        o.data.materials.clear()
        o.data.materials.append(
            skin_material("M_" + kind, picture(os.path.join(OUT, f"T_Human_A_{kind}_Albedo.png"), kind), picture(normal, kind + "N", True))
        )
        pressed_ = {
            k.name: [q.co.copy() for q in k.data]
            for k in (o.data.shape_keys.key_blocks if o.data.shape_keys else [])
            if k.name.startswith("Worn_")
        }
        if kind == "Head":
            face_shapes(o)
        else:
            o.shape_key_clear()
        if pressed_ and not o.data.shape_keys:
            o.shape_key_add(name="Basis", from_mix=False)
        for name, pts in pressed_.items():
            key = o.shape_key_add(name=name, from_mix=False)
            for q, co in zip(key.data, pts, strict=False):
                q.co = co
        for g in [g for g in o.vertex_groups if g.name not in rig.data.bones]:
            o.vertex_groups.remove(g)
    print(
        "MAN parts",
        {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in parts},
        "face shapes",
        [k.name for k in bpy.data.objects["Head"].data.shape_keys.key_blocks[1:]],
    )
    # The parts of skin kept under cloth: each is all of one picture, or it is cut in two by picture as the body was.
    for o in skin:
        o.shape_key_clear()
        used = sorted({p.material_index for p in o.data.polygons})
        kinds = {i: ("Head" if "head" in o.material_slots[i].material.name.lower() else "Body") for i in used}
        if len(set(kinds.values())) > 1:  # the chest reaches up onto the head's picture (neck and collar bones)
            bpy.ops.object.select_all(action="DESELECT")
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            before = set(bpy.context.scene.objects)
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.mesh.separate(type="MATERIAL")
            bpy.ops.object.mode_set(mode="OBJECT")
            pieces = [o] + [q for q in bpy.context.scene.objects if q not in before]
        else:
            pieces = [o]
        for q in pieces:
            kind = "Head" if "head" in q.material_slots[q.data.polygons[0].material_index].material.name.lower() else "Body"
            q.name = o.name.split(".")[0] + ("Top" if kind == "Head" and len(pieces) > 1 else "")
            q.data.materials.clear()
            q.data.materials.append(bpy.data.objects[kind].data.materials[0])
            for g in [g for g in q.vertex_groups if g.name not in rig.data.bones]:
                q.vertex_groups.remove(g)
            parts.append(q)
    parts += worn
    bones = {b.name for b in rig.data.bones}
    for o in parts:
        index = {g.index: g.name for g in o.vertex_groups}

        def held(v, index=index):
            return sum(g.weight for g in v.groups if index.get(g.group) in bones) >= 0.01

        # A point the library left on no bone (two in the woman's hair) would stay behind when she moves: it follows whatever the
        # nearest point that is held follows.
        stray = [v for v in o.data.vertices if not held(v)]
        firm = [v for v in o.data.vertices if held(v)]
        for v in stray:
            near = min(firm, key=lambda f: (f.co - v.co).length_squared)
            for g in near.groups:
                if index.get(g.group) in bones:
                    o.vertex_groups[g.group].add([v.index], g.weight, "REPLACE")
        if stray:
            print(f"MAN {o.name}: {len(stray)} points on no bone now follow their neighbours")
        loose = sum(1 for v in o.data.vertices if not held(v))
        assert loose == 0, f"{o.name}: {loose} points follow no bone"
    print("MAN wears", {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in parts})
    skeleton_file(rig)
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*parts, rig]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, "SM_Character_Human_A.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        mesh_smooth_type="FACE",
        bake_anim=False,
        use_mesh_modifiers=True,
        path_mode="STRIP",
        **EXPORT,
    )
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, "man.blend"))
    print("MAN_EXPORT_OK")


# ---------------------------------------------------------------- the library's movements
# name in the game: (folder, file, first frame, last frame; None = the whole clip)
CLIPS = {
    "Walk": ("xy", "m_walk_neutral"),
    "Jog": ("xy", "m_run_neutral_02"),
    "Run": ("xy", "m_run_fast_01"),
    "Idle": ("static", "m_idle_neutral_01"),
}  # 1.33, 2.9 and 5.5 m/s on him: the game walks at 1.45 and runs at 4, between the last two


def build_person(rigfile):
    data = bpy.data.armatures.new(rigfile["name"])
    person = bpy.data.objects.new(rigfile["name"], data)
    bpy.context.scene.collection.objects.link(person)
    bpy.ops.object.select_all(action="DESELECT")
    person.select_set(True)
    bpy.context.view_layer.objects.active = person
    bpy.ops.object.mode_set(mode="EDIT")
    for b in rigfile["bones"]:
        e = data.edit_bones.new(b["name"])
        e.head, e.tail, e.roll = b["head"], b["tail"], b["roll"]
        e.use_deform = b["deform"]
    for b in rigfile["bones"]:
        if b["parent"]:
            data.edit_bones[b["name"]].parent = data.edit_bones[b["parent"]]
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in person.pose.bones:
        pb.rotation_mode = "QUATERNION"
    return person


def carry(rigfile, name, folder, file, first=None, last=None):
    """One of the library's movements on our skeleton: every bone turned in the world exactly as the library turns its own, the hips
    carried along. Lengths are our man's; the library's file knows only its own standard man's."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    bpy.ops.import_scene.fbx(
        filepath=os.path.join(ROCKETBOX, "Assets", "Animations", "all_animations_max_motextr_" + folder, file + ".max.fbx")
    )
    src = next(o for o in scene.objects if o.type == "ARMATURE")
    action = src.animation_data.action
    scene.render.fps = 30
    f0, f1 = int(action.frame_range[0]) if first is None else first, int(action.frame_range[1]) if last is None else last
    person = build_person(rigfile)
    bones = list(person.data.bones)
    rest = {b.name: b.matrix_local.copy() for b in bones}
    local = {b.name: (rest[b.parent.name].inverted() @ rest[b.name]) if b.parent else rest[b.name] for b in bones}
    turned = {k: Matrix(v) for k, v in rigfile["turned"].items()}
    theirs = rigfile["library_names"]

    def length(o, a, b, world):
        return ((world @ o.pose.bones[a].head) - (world @ o.pose.bones[b].head)).length

    scene.frame_set(f0)
    bpy.context.view_layer.update()
    legs = (length(person, P + "LeftUpLeg", P + "LeftLeg", Matrix()) + length(person, P + "LeftLeg", P + "LeftFoot", Matrix())) / (
        length(src, "Bip01 L Thigh", "Bip01 L Calf", src.matrix_world) + length(src, "Bip01 L Calf", "Bip01 L Foot", src.matrix_world)
    )
    turns = {b.name: [] for b in bones}
    places = []
    ground = []
    lead = []
    for f in range(f0, f1 + 1):
        scene.frame_set(f)
        bpy.context.view_layer.update()
        W = src.matrix_world
        pose = {}
        for b in bones:  # parents come first in a skeleton's own order
            their = theirs.get(b.name, b.name)
            parent = pose[b.parent.name] if b.parent else None
            if their in src.pose.bones:
                world = (W @ src.pose.bones[their].matrix).to_3x3().normalized() @ turned[b.name]
                at = (parent @ local[b.name]).to_translation()
                m = world.to_4x4()
                m.translation = at
            elif not b.parent:
                m = rest[b.name].copy()
                m.translation = (W @ src.pose.bones["Bip01 Pelvis"].head) * legs  # the root only travels
            else:
                m = parent @ local[b.name]
            pose[b.name] = m
            basis = (local[b.name].inverted() @ parent.inverted() @ m) if b.parent else (rest[b.name].inverted() @ m)
            q = basis.to_quaternion()
            if turns[b.name] and q.dot(turns[b.name][-1]) < 0:
                q.negate()
            turns[b.name].append(q)
            if not b.parent:
                places.append(basis.to_translation())
        ground.append(min(pose[P + s + "ToeBase"].translation.z for s in ("Left", "Right")))
        lead.append(pose[P + "RightFoot"].translation.y - pose[P + "LeftFoot"].translation.y)
    n = f1 - f0
    # Every clip of going on foot starts on the same step: his left foot farthest forward. The game blends walk into run by speed and
    # plays them in step with one another; two clips that start on different feet cancel each other's legs out, and he floats on tiptoe.
    if n > 4 and (places[-1] - places[0]).length > 0.3:
        start = max(range(n), key=lambda k: lead[k])
        whole = places[-1] - places[0]
        way = whole.normalized()
        order = [(start + k) % n for k in range(n + 1)]
        # Only his going forward is counted from the new first frame; his height and his sway are the frame's own, or he walks a hand's
        # breadth above the road (as he did: +4 cm at a walk, -5 at a run, by however the hips stood at the frame the clip now begins on).
        back = way * (places[start] - places[0]).dot(way)
        places = [places[i] + (whole if start + k >= n else Vector((0, 0, 0))) - back for k, i in enumerate(order)]
        for b in bones:
            q = [turns[b.name][i].copy() for i in order]
            for k in range(1, len(q)):
                if q[k].dot(q[k - 1]) < 0:
                    q[k].negate()
            turns[b.name] = q
        print(f"MAN clip {name}: begins {int(start)} frames into the library's clip, on the left foot's step")
    person.animation_data_create()
    act = bpy.data.actions.new("ANIM_Human_" + name)
    person.animation_data.action = act
    for pb in person.pose.bones:  # frame 0 is the resting skeleton, as in every file of his
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.keyframe_insert("rotation_quaternion", frame=0)
        if not pb.parent:
            pb.location = (0, 0, 0)
            pb.keyframe_insert("location", frame=0)
    for b in bones:
        for i in range(4):
            c = act.fcurves.find(f'pose.bones["{b.name}"].rotation_quaternion', index=i)
            for k, q in enumerate(turns[b.name]):
                c.keyframe_points.insert(1 + k, q[i], options={"FAST"})
        if not b.parent:
            for i in range(3):
                c = act.fcurves.find(f'pose.bones["{b.name}"].location', index=i)
                for k, v in enumerate(places):
                    c.keyframe_points.insert(1 + k, v[i], options={"FAST"})
    for c in act.fcurves:
        c.update()
    travel = (places[-1] - places[0]).length
    assert min(ground) > -0.02 and min(ground) < 0.03, f"{name}: his lower foot comes no nearer the floor than {min(ground):.3f} m"
    print(
        f"MAN clip {name}: {file}, {int(n)} frames ({n / 30:.2f} s), goes {travel:.2f} m ({travel / (n / 30) if n else 0:.2f} m/s), toes "
        f"between {min(ground):.3f} and {max(ground):.3f} m, legs {legs:.3f} of the library's"
    )
    os.makedirs(os.path.join(OUT, "Animations"), exist_ok=True)
    for o in bpy.data.objects:
        o.select_set(o == person)
    bpy.context.view_layer.objects.active = person
    scene.frame_start, scene.frame_end = 1, 1 + n
    scene.frame_set(0)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, "Animations", f"ANIM_Human_{name}.fbx"),
        use_selection=True,
        object_types={"ARMATURE"},
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1,
        bake_anim_simplify_factor=0.0,
        **EXPORT,
    )


def pose_becomes_rest(rig, body):
    """Makes the pose the skeleton is in its rest, and the body's shape in that pose its own shape, face shapes included. The
    tailoring of make_people.py cuts cloth on the body as it rests, and was made for arms that hang half way down."""
    import numpy as np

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


def person(who):
    """One of the village's people on the library's body, in the clothes make_people.py tailors (saree, set-mundu, churidar, nightie,
    uniforms): written as the game reads the people of make_people.py, into <work>/people/<who>. The body stage and skin_tone.py
    are run first, as for the man (the woman: IDUKKI_BODY=Professions/Sports_Female_01, a tone file with "fair": 1).
    IDUKKI_SKIN names the folder of <work> her skin pictures are in ("skin" if not given): each may have her own tone and grey."""

    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import make_people as tailor

    bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, "body.blend"))
    rig = bpy.data.objects["Human_A"]
    body = bpy.data.objects["Body"]
    p = tailor.PEOPLE[who]
    import garments

    face_shapes(body)
    bpy.context.view_layer.objects.active = rig
    garments.stand(rig, arms=44)
    pose_becomes_rest(rig, body)
    for slot in body.material_slots:
        kind = "Head" if "head" in slot.material.name.lower() else "Body"
        slot.material = skin_material(
            "M_" + kind,
            picture(os.path.join(WORK, os.environ.get("IDUKKI_SKIN", "skin"), kind.lower() + ".png"), kind),
            picture(os.path.join(WORK, os.environ.get("IDUKKI_SKIN", "skin"), kind.lower() + "_normal.png"), kind + "N", True),
        )
    assert not p.get("suit"), (
        who + " wears a MakeHuman suit (shirt, uniform), which this body cannot take: only what the tailoring makes itself"
    )
    # A saree is laid on her as it is worn, one cloth over blouse and pavada (womens_wear.py; docs/briefs/womens-dress.md). The
    # other clothes are still make_people.py's stand-ins until they are made as cloth too.
    as_worn = p["wear"] == ["saree"]
    set_mundu = as_worn and p["cloth"][0] == tailor.CREAM  # (the cream one is the set-mundu: two cloths)
    # She is dressed one piece at a time, each on a whole body (the owner, 2026-12-30: "3 pieces of clothes you need to design
    # right, one by one"; "inner should be there, always; it should not be something hollow"): inners, pavada, blouse, saree.
    # IDUKKI_UPTO=inners|pavada|blouse stops after that piece, to look at it alone.
    upto = os.environ.get("IDUKKI_UPTO", "")
    sewn = p["wear"] in (["churidar"], ["nightie"])  # cut and sewn: a gown (gown.py) over her inners
    if as_worn or sewn:
        import womens_wear

        garments.moves_of_the_game()
    if as_worn and os.environ.get("IDUKKI_UNSTRING"):
        womens_wear.unstring(
            body,
            rig,
            # parked (owner, 2026-12-30 20:31: "this is not reaching anywhere, skip it"): she keeps the library's body and always wears her
            # inners on it; PROBLEMS P-0032
        )
    if as_worn or sewn:
        womens_wear.flush_strings(body)
        womens_wear.even_hips(body, rig)
    b = tailor.Body(body, rig)
    if as_worn:
        made, hidden = (womens_wear.inners(tailor, b, rig) if upto != "body" else []), []
        ground = p["cloth"][0]
        if upto not in ("inners", "body"):
            woman = garments.Man(body, rig)
            tie = woman.waist + 0.005
            under_cloth = tuple(0.80 * c for c in ground)
            made += womens_wear.pavada(
                woman,
                tie,
                tailor.material(
                    "M_pavada", tailor.cloth("T_pavada", under_cloth, border=[(0.026, 0.004, tuple(0.82 * c for c in under_cloth))])
                ),
            )  # its hem's row of stitches
            garments.press_layers(
                rig, [body, made[1], made[2]], deep=(made[1],)
            )  # her brief and her skin give way under it, in every way she moves; the cloth is not let out
        if upto not in ("inners", "pavada", "body"):
            made += womens_wear.blouse(
                tailor, b, rig, made[0], p["blouse"]
            )  # hooked, darted, with set-in sleeves; her body stays whole under it
    elif sewn:
        import gown

        made, hidden = womens_wear.inners(tailor, b, rig), []
        woman = garments.Man(body, rig)
        if p["wear"] == ["churidar"]:
            made.append(gown.churidar(tailor, b, rig, made[1], p["second"]))
        made.append(gown.gown(tailor, b, woman, rig, list(made), p["cloth"], home=p["wear"] == ["nightie"]))
        if p["wear"] == ["churidar"]:
            made.append(gown.dupatta(tailor, b, woman, made[-1], p["second"], p["cloth"][1][0][2]))
    else:
        made, hidden = tailor.dress(b, p)
    if p["wear"] == ["churidar"] and not sewn:
        # What makes a churidar one (docs/briefs/womens-dress.md): the kameez's side seams are open from the hip down, and the legs
        # are cut longer than the leg, so the spare length gathers in rings above the ankle. Done here on the stand-in tailoring.
        legs, skirt = made[0], made[2]
        hip = rig.data.bones[P + "LeftUpLeg"].head_local
        bm = bmesh.new()
        bm.from_mesh(skirt.data)
        slit = [
            f
            for f in bm.faces
            if f.calc_center_median().z < hip.z - 0.03
            and abs(math.atan2(abs(f.calc_center_median().x), abs(f.calc_center_median().y - hip.y)) - math.pi / 2) < math.radians(4.5)
        ]
        bmesh.ops.delete(bm, geom=slit, context="FACES")
        bm.to_mesh(skirt.data)
        bm.free()
        ankle = rig.data.bones[P + "LeftFoot"].head_local
        bm = bmesh.new()
        bm.from_mesh(legs.data)
        low = [e for e in bm.edges if all(v.co.z < ankle.z + 0.17 for v in e.verts)]
        bmesh.ops.subdivide_edges(bm, edges=low, cuts=2, use_grid_fill=True)
        for v in bm.verts:
            up = v.co.z - (ankle.z + 0.015)
            if 0 < up < 0.13:
                side = 1 if v.co.x > 0 else -1
                out = Vector((v.co.x - side * ankle.x, v.co.y - ankle.y, 0))
                v.co += out.normalized() * (0.0035 + 0.0045 * math.sin(up / 0.026 * 2 * math.pi)) * min(1.0, (0.13 - up) / 0.03)
        bm.to_mesh(legs.data)
        bm.free()
        print(f"MAN churidar: side seams opened over {len(slit)} faces, rings gathered above the ankle")
    if as_worn and upto == "":
        ground, border, pattern = p["cloth"]
        woman = garments.Man(body, rig)
        border = list(border or []) + [
            (1.0 - w0 - w, w, c) for w0, w, c in (border or [])
        ]  # a saree has its border along both long edges: one is at the floor, the other is the line across her chest
        cloth = tailor.cloth("T_cloth", ground, border, pattern, seed=len(p["hair"]) * 7 + int(p["age"] * 100))
        image = tailor.material("M_saree", cloth)
        import saree

        worn, tie = saree.drape(
            woman, body, rig, {"pavada": made[2], "blouse": made[4]}, image, two=set_mundu
        )  # (the set-mundu: a mundu, and the neriyathu over it)
        made += [worn]
    # Sewn cloth is her own surface moved out and smoothed. On this body, which has shoulder blades and a spine, the smoothing takes
    # it in under the skin in places: every garment is let out until it clears her by four millimetres.
    eased = sum(outside(o, body, 0.004) for o in made if not o.get("laid") for _ in range(2))
    # And what is worn over something else clears that too: a pallu lies over a blouse, and the blouse came through it at the breast.
    for i in range(1, len(made)):
        for below in made[:i]:
            eased += (
                outside(made[i], below, 0.005) if not (made[i].get("laid") or below.get("laid")) else 0
            )  # (a pavada is laid inside the saree and stays there)
    if sewn:
        for o in made[:4]:  # (not the dupatta: its net is as coarse as it may be)
            m = o.modifiers.new("Lighter", "DECIMATE")
            m.ratio = 0.30 if o in made[:2] else 0.40
            o.modifiers.move(len(o.modifiers) - 1, 0)
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier=m.name)
        if len(made) == 3:
            garments.close_inside(made[2], made[2], KNEE_UP, 0.93)  # the house gown
        for below in made[:2]:
            garments.leave_out_unseen(below, made[3] if len(made) > 3 else made[2], rig, 0.012)  # (P-0059)
        print(f"MAN worn: {[sum(len(f.vertices) - 2 for f in o.data.polygons) for o in made]} triangles")
        garments.through(rig, body, [(o.data.materials[0].name, [o]) for o in made])
        if os.environ.get("IDUKKI_KEEP"):
            bpy.ops.wm.save_as_mainfile(filepath=os.environ["IDUKKI_KEEP"], copy=True)
        if os.environ.get("IDUKKI_LAYERS"):
            garments.layers_pictures(
                rig,
                [("skin", [body]), ("bra", made[:1]), ("brief", made[1:2])]
                + [
                    (n_, [o]) for n_, o in zip(("churidar", "kameez", "dupatta") if len(made) > 3 else ("nightie",), made[2:], strict=False)
                ],
                os.path.join(WORK, "layers_" + who),
            )
    if as_worn and upto == "":  # made fine so that they fit; worn, far fewer points say the same (what is wholly covered needs fewest)
        for o, share in zip(made, (0.30, 0.30, 1.0, 1.0, 0.45), strict=False):
            if share == 1.0:
                continue
            m = o.modifiers.new("Lighter", "DECIMATE")
            m.ratio = share
            o.modifiers.move(len(o.modifiers) - 1, 0)
            bpy.context.view_layer.objects.active = o
            if o.data.shape_keys:
                o.modifiers.remove(m)
                continue  # (a shape for sitting would be lost)
            bpy.ops.object.modifier_apply(modifier=m.name)
        print(f"MAN worn: {[sum(len(f.vertices) - 2 for f in o.data.polygons) for o in made]} triangles")
    # What lies wholly under something else and is never seen is left out: it could only come through (P-0059). Not the blouse under the
    # pallu: that hangs loose behind her, and from the side one sees in under it.
    if as_worn and upto == "":
        for below, over, whole in ((made[0], made[4], False), (made[1], made[2], False), (made[2], worn, True), (made[3], worn, True)):
            garments.leave_out_unseen(below, over, rig, 0.012, round_her=whole)
        garments.close_inside(made[2], worn, KNEE_UP, 0.985)  # as wide as the saree, so that nothing is seen past its edge
    if as_worn and made:  # what comes through what, in every way she moves (reported; docs/briefs/womens-dress.md)
        kinds_ = (
            [("inners", made[:2])]
            + ([("pavada", made[2:4])] if len(made) > 2 else [])
            + ([("what is over them", made[4:])] if len(made) > 4 else [])
        )
        garments.through(rig, body, kinds_)
        if os.environ.get("IDUKKI_KEEP"):
            bpy.ops.wm.save_as_mainfile(filepath=os.environ["IDUKKI_KEEP"], copy=True)  # dressed, to measure in
        if os.environ.get("IDUKKI_LAYERS"):
            worn_ = (
                [("skin", [body]), ("bra", made[:1]), ("brief", made[1:2])]
                + ([("pavada", made[2:4])] if len(made) > 2 else [])
                + ([("blouse", made[4:5])] if len(made) > 4 else [])
                + ([("saree", made[5:])] if len(made) > 5 else [])
            )
            garments.layers_pictures(rig, worn_, os.path.join(WORK, "layers_" + who))
    if p.get("feet", 1):
        made += tailor.slippers(b, (0.14, 0.30, 0.62) if p["gender"] > 0.5 else (0.55, 0.12, 0.20), (0.94, 0.94, 0.90))
    for rule in hidden:
        b.__init__(body, rig)
        tailor.hide(b, rule)  # skin under cloth is taken away: nobody but the player changes clothes
    for g in [g for g in body.vertex_groups if g.name not in rig.data.bones]:
        body.vertex_groups.remove(g)
    folder = os.path.join(WORK, "people", who)
    parts = tailor.deliver(who, p, [body, *made], folder, None, tint=(1.0, 1.0, 1.0))
    bones = {x.name for x in rig.data.bones}
    for o in parts:
        index = {g.index: g.name for g in o.vertex_groups}

        def held(v, index=index):
            return sum(g.weight for g in v.groups if index.get(g.group) in bones) >= 0.01

        stray = [v for v in o.data.vertices if not held(v)]
        firm = [v for v in o.data.vertices if held(v)]
        for v in stray:
            near = min(firm, key=lambda f: (f.co - v.co).length_squared)
            for g in near.groups:
                if index.get(g.group) in bones:
                    o.vertex_groups[g.group].add([v.index], g.weight, "REPLACE")
        world = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = world
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*parts, rig]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in parts:
        o.parent = rig
        o.matrix_parent_inverse.identity()
        held_by = [m for m in o.modifiers if m.type == "ARMATURE"] or [o.modifiers.new("Armature", "ARMATURE")]
        for m in held_by:
            m.object = rig
    bpy.context.view_layer.update()
    top = max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
    print(
        f"MAN person {who}: {top:.2f} m, {sum(len(f.vertices) - 2 for o in parts for f in o.data.polygons)} triangles in "
        f"{[o.name for o in parts]}, cloth let out at {int(eased)} points"
    )
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(folder, f"SM_Character_{who}.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        use_armature_deform_only=True,
        bake_anim=False,
        use_mesh_modifiers=True,
        path_mode="STRIP",
    )
    # A look at her before she goes into the game: front and back, in a stride, because cloth must move with the legs.
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 16
    scene.cycles.use_denoising = False
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 460, 640
    world = bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.70, 0.78, 0.90, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    scene.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 1.95
    height = 0.86
    close = os.environ.get(
        "IDUKKI_LOOK", ""
    )  # "height,span": a close look at one part of her, standing, at four times the points (a piece is judged close up)
    if close:
        height, cam.data.ortho_scale = [float(x) for x in close.split(",")]
        scene.render.resolution_x, scene.render.resolution_y = 920, 1280
        scene.cycles.samples = 24
    if close and os.environ.get(
        "IDUKKI_MOVE"
    ):  # and in one of the ways she moves (garments.MOVES), to see what the numbers of garments.through say
        for bone, child, to in garments.MOVES[os.environ["IDUKKI_MOVE"]]:
            garments.aim(rig, P + bone, P + child, to)
        garments.sit(
            rig, float(os.environ["IDUKKI_MOVE"] == "sitting")
        )  # what she wears has a shape of its own for sitting, as in the game
    if not close:
        for bone, turn in (("LeftUpLeg", -0.42), ("RightUpLeg", 0.38), ("RightLeg", 0.45)):
            pb = rig.pose.bones[P + bone]
            pb.rotation_mode = "XYZ"
            pb.rotation_euler.x = turn
    for side, turn in (("front", 0.5), ("back", 3.5)) + ((("side", 1.75),) if close else ()):
        cam.location = (math.sin(turn) * 6, -math.cos(turn) * 6, height)
        cam.rotation_euler = (math.radians(90), 0, turn)
        scene.render.filepath = os.path.join(folder, f"look_{side}.png")
        bpy.ops.render.render(write_still=True)
    if close and os.environ.get(
        "IDUKKI_CLAY"
    ):  # the same close look in plain clay, lit from the side: the shape alone, with no picture to hide a ridge or to look like one
        clay = bpy.data.materials.new("clay")
        clay.use_nodes = True
        clay.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.30, 0.29, 0.28, 1)
        clay.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.55
        bpy.context.view_layer.material_override = clay
        sun.rotation_euler = (math.radians(62), 0, math.radians(75))
        for side, turn in (("clay_front", 0.0), ("clay_side", 1.2)):
            cam.location = (math.sin(turn) * 6, -math.cos(turn) * 6, height)
            cam.rotation_euler = (math.radians(90), 0, turn)
            scene.render.filepath = os.path.join(folder, f"look_{side}.png")
            bpy.ops.render.render(write_still=True)
        bpy.context.view_layer.material_override = None


if STAGE == "body":
    rig, body = bring_in()
    check(rig, body)
    regions(rig, body)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, "body.blend"))
    print("MAN_BODY_OK")
elif STAGE == "export":
    export()
elif STAGE == "person":
    person(argv[3])
elif STAGE == "anims":
    rigfile = json.loads(Path(os.path.join(WORK, "human_a_rig.json")).read_text(encoding="utf-8"))
    only = os.environ.get("IDUKKI_CLIPS", "").split(",") if os.environ.get("IDUKKI_CLIPS") else None
    for name, clip in CLIPS.items():
        if not only or name in only:
            carry(rigfile, name, *clip)
    print("MAN_ANIMS_OK")
