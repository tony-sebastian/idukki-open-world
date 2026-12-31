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
import os
import sys
from pathlib import Path

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from his_clothes import dress
from his_moves import CLIPS, carry
from library import EXPORT, OUT, STAGE, WORK, argv, bring_in, check, skeleton_file
from library_skin import materials_of_the_skin, regions
from villager import person

os.makedirs(WORK, exist_ok=True)


def skin_under_the_clothes(skin, parts, rig):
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


def bind_parts(parts, bones):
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


def export():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, "body.blend"))
    rig = bpy.data.objects["Human_A"]
    body = bpy.data.objects["Body"]
    os.makedirs(OUT, exist_ok=True)

    skin, worn = dress(rig, body) if os.environ.get("IDUKKI_BARE") != "1" else ([], [])
    # Head and body as two parts, each with one picture, as the game's materials are one to a part. The normals they share along
    # the neck are kept (they came with the file), so no line shows there.
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.separate(type="MATERIAL")
    bpy.ops.object.mode_set(mode="OBJECT")
    parts = [o for o in bpy.context.scene.objects if o.type == "MESH" and o not in worn and o not in skin]
    materials_of_the_skin(parts, rig)
    print(
        "MAN parts",
        {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in parts},
        "face shapes",
        [k.name for k in bpy.data.objects["Head"].data.shape_keys.key_blocks[1:]],
    )
    skin_under_the_clothes(skin, parts, rig)
    parts += worn
    bones = {b.name for b in rig.data.bones}
    bind_parts(parts, bones)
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
