"""A new person for the game, from a model made anywhere, wearing the clothes of one we have.

    blender -b --python Tools/blender/new_person.py -- <model.fbx|.glb|.gltf|.blend> <Name> <work folder> [--height 1.70]
        [--clothes Human_A] [--source "Tripo 3D, made by the owner on 2027-01-05"] [--licence "..."] [--quick]

What the model must be like, and what comes after this (one command does it all: Tools/characters/new-person.sh), is in docs/CHARACTERS.md,
"A new person". Writes <work>/<Name>/: SM_Character_<Name>.fbx, his pictures (T_<Name>_<Part>_*.png), person.json. --quick leaves out the
pressing in of the skin (ten minutes), for a first look."""

import argparse
import json
import os
import shutil
import sys
from pathlib import Path

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
import bring_person
import fit_clothes
from bring_person import P

CHARACTERS = Path(__file__).resolve().parents[2] / "Game" / "Assets" / "_Project" / "Art" / "Characters"
SKIN = ("Body", "Head")
# The body of the women of the village, whole (make_man.py person Woman_Saree with IDUKKI_WHOLE=<this file>).
WHOLE = str(Path(__file__).with_name("data") / "woman_whole.npz")
# What a mesh of the model is, by its name; the largest is the body. In this order, for an eyelash is not an eye.
KINDS = {
    "Eyelashes": ("lash",),
    "Eyebrows": ("brow",),
    "Eyes": ("eye", "cornea"),
    "Teeth": ("teeth", "tooth", "tongue", "gum"),
    "Hair": ("hair", "beard", "moustache", "scalp"),
    "Head": ("head", "face"),
}
EXPORT = {
    "apply_scale_options": "FBX_SCALE_UNITS",
    "bake_space_transform": False,
    "axis_forward": "-Z",
    "axis_up": "Y",
    "add_leaf_bones": False,
    "use_armature_deform_only": True,
}
LARGEST = 2048


def read_arguments():
    a = argparse.ArgumentParser(prog="new_person.py")
    a.add_argument("model")
    a.add_argument("name")
    a.add_argument("work")
    a.add_argument("--height", type=float)
    a.add_argument("--clothes", default="Human_A")
    a.add_argument("--source", default="")
    a.add_argument("--licence", default="")
    a.add_argument("--quick", action="store_true")
    return a.parse_args(sys.argv[sys.argv.index("--") + 1 :])


def folder_of(name):
    """One who can be the player lies in Characters, somebody of the village in Characters/People."""
    return next((f for f in (CHARACTERS / name, CHARACTERS / "People" / name) if f.exists()), CHARACTERS / name)


def dressed_person(name):
    """The person whose clothes are taken: skeleton, skin, and everything worn."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(folder_of(name) / f"SM_Character_{name}.fbx"))
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    parts = [o for o in bpy.data.objects if o.type == "MESH"]
    for o in parts:
        o.shape_key_clear()
    skin = [o for o in parts if o.name in SKIN]
    worn = [o for o in parts if o not in skin and o.name not in KINDS]
    for o in [*skin, rig]:
        o.name = "Donor" + o.name
    return rig, skin, worn


def name_the_parts(meshes):
    """His own meshes named as the game knows them: Body, and what goes with it."""
    body = max(meshes, key=lambda o: len(o.data.vertices))
    parts = {}
    for o in meshes:
        said = (o.name + " " + " ".join(s.material.name for s in o.material_slots if s.material)).lower()
        kind = "Body" if o is body else next((k for k, w in KINDS.items() if any(x in said for x in w)), "Body")
        parts.setdefault(kind, []).append(o)
    out = []
    for kind, some in parts.items():
        bpy.ops.object.select_all(action="DESELECT")
        for o in some:
            o.select_set(True)
        bpy.context.view_layer.objects.active = some[0]
        if len(some) > 1:
            bpy.ops.object.join()
        some[0].name = some[0].data.name = kind
        out.append(some[0])
    return out


def head_of_its_own(rig, parts):
    """Head and neck as a part beside the body, as with all our people: the game leaves out skin that lies under clothes, and never of the
    head. The two keep the normals they shared, so no line shows where they meet."""
    body = next(o for o in parts if o.name == "Body")
    if any(o.name == "Head" for o in parts):
        return parts
    me = body.data
    me.normals_split_custom_set([n.vector.copy() for n in me.corner_normals])
    groups = {g.index for g in body.vertex_groups if g.name in (P + "Neck", P + "Head")}
    low = rig.data.bones[P + "Neck"].head_local.z - 0.04
    up = [v.co.z > low and sum(g.weight for g in v.groups if g.group in groups) > 0.35 for v in me.vertices]
    bpy.context.tool_settings.mesh_select_mode = (False, False, True)
    for x in (*me.vertices, *me.edges):
        x.select = False
    for f in me.polygons:
        f.select = all(up[i] for i in f.vertices)
    before = set(bpy.data.objects)
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    head = next(o for o in bpy.data.objects if o not in before)
    head.name = head.data.name = "Head"
    return [*parts, head]


def picture_into(material, socket):
    """The picture that feeds one input of a material, however many nodes lie between."""
    if not material or not material.use_nodes:
        return None
    shader = next((n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    todo = [link.from_node for link in shader.inputs[socket].links] if shader else []
    while todo:
        n = todo.pop(0)
        if n.type == "TEX_IMAGE" and n.image:
            return n.image
        todo += [link.from_node for i in n.inputs for link in i.links]
    return None


def keep_picture(image, path):
    im = image.copy()
    if max(im.size) > LARGEST:
        k = LARGEST / max(im.size)
        im.scale(int(im.size[0] * k), int(im.size[1] * k))
    im.filepath_raw, im.file_format = str(path), "PNG"
    im.save()


def his_pictures(parts, name, out):
    for o in parts:
        slots = [s.material for s in o.material_slots]
        if len(slots) > 1:
            print(f"PERSON WARNING {o.name} has {len(slots)} materials; the game gives a part one: the first is used")
            for f in o.data.polygons:
                f.material_index = 0
            while len(o.data.materials) > 1:
                o.data.materials.pop()
        colour = picture_into(slots[0] if slots else None, "Base Color")
        if not colour:
            raise ValueError(f"{o.name} has no picture for its colour")
        keep_picture(colour, out / f"T_{name}_{o.name}_Albedo.png")
        bumps = picture_into(slots[0], "Normal")
        if bumps:
            keep_picture(bumps, out / f"T_{name}_{o.name}_Normal.png")


def borrowed_pictures(clothes, name, out, own):
    """The pictures of what he wears are those of the person the clothes come from."""
    folder = folder_of(clothes)
    for f in sorted(folder.glob(f"T_{clothes}_*.png")):
        part = f.stem[len(f"T_{clothes}_") :].rsplit("_", 1)[0]
        if part not in own and part not in KINDS and part != "Body":
            shutil.copyfile(f, out / f"T_{name}_{f.stem[len(f'T_{clothes}_') :]}.png")


def as_a_villager(parts, clothes, name, out):
    """The people of the village have one picture to a material and a list that says which (materials.json)."""
    was = json.loads((folder_of(clothes) / "materials.json").read_text(encoding="utf-8"))["parts"]
    listed = []
    for o in parts:
        picture = out / f"T_{name}_{o.name}_Albedo.png"
        picture.rename(out / f"T_{name}_{o.name}.png")
        (out / f"T_{name}_{o.name}_Normal.png").unlink(missing_ok=True)
        listed.append({"part": o.name, "textures": [f"T_{name}_{o.name}.png"]})
    for part in (p for p in was if p["part"] in ("Clothes", "Shoes")):
        theirs = [t.replace(clothes, name) for t in part["textures"]]
        for a, b in zip(part["textures"], theirs, strict=True):
            shutil.copyfile(folder_of(clothes) / a, out / b)
        listed.append({"part": part["part"], "textures": theirs})
    (out / "materials.json").write_text(json.dumps({"parts": listed}, indent=1), encoding="utf-8")


def save(rig, parts, name, out):
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*parts, rig]:
        o.select_set(True)
        if o.type == "MESH":
            for m in [m for m in o.modifiers if m.type != "ARMATURE"]:
                o.modifiers.remove(m)
            for m in o.modifiers:
                m.object = rig
            o.parent = rig
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(out / f"SM_Character_{name}.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        mesh_smooth_type="FACE",
        bake_anim=False,
        use_mesh_modifiers=True,
        path_mode="STRIP",
        **EXPORT,
    )


def eyes_of(rig, skin):
    """How high his eyes are: halfway up a head, a little over where the neck ends."""
    top = max(v.co.z for o in skin for v in o.data.vertices)
    head = rig.data.bones[P + "Head"].head_local.z
    return head + 0.55 * (top - head)


def write_about(a, rig, skin, fit, out):
    about = {
        "name": a.name,
        "height": round(max(v.co.z for o in skin for v in o.data.vertices), 3),
        "eyes": round(eyes_of(rig, skin), 3),
        "clothesOf": a.clothes,
        "source": a.source,
        "licence": a.licence,
        "build": fit.how_thick(),
    }
    (out / "person.json").write_text(json.dumps(about, indent=1), encoding="utf-8")


def main():
    a = read_arguments()
    out = Path(a.work) / a.name
    shutil.rmtree(out, ignore_errors=True)
    out.mkdir(parents=True)
    ours, our_skin, worn = dressed_person(a.clothes)
    rig, meshes = bring_person.bring(os.path.abspath(a.model), ours, a.height)
    rig.name = rig.data.name = a.name
    parts = head_of_its_own(rig, name_the_parts(meshes))
    skin = sorted((o for o in parts if o.name in SKIN), key=lambda o: o.name)
    his_pictures(parts, a.name, out)
    fit = fit_clothes.Fit(ours, fit_clothes.OldSkin(our_skin, WHOLE if folder_of(a.clothes).parent.name == "People" else None), rig, skin)
    fit.bend_like_the_clothes(skin)
    for o in worn:
        if o.name == "Shoes":
            fit.put_on_his_feet(o, skin)
        else:
            fit.put_on(o)
        for m in o.modifiers:
            m.object = rig
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(a.work) / f"{a.name}_fitted.blend"))
    boxer = next((o for o in worn if o.name == "Boxer"), None)
    body = next(o for o in skin if o.name == "Body")
    if boxer and not a.quick:
        fit_clothes.press_in(rig, body, boxer, worn)
    elif not a.quick:
        fit_clothes.press_under_all(rig, body, [o for o in worn if o.name != "Shoes"])
    if folder_of(a.clothes).parent.name == "People":
        as_a_villager(parts, a.clothes, a.name, out)
    else:
        borrowed_pictures(a.clothes, a.name, out, [o.name for o in parts])
    save(rig, [*parts, *worn], a.name, out)
    write_about(a, rig, skin, fit, out)
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(a.work) / f"{a.name}.blend"))
    print("PERSON_OK", out)


main()
