"""The people of the hills: men and women, young and old, and children, dressed as they really dress here. One FBX and its textures for
each.

Run:  blender -b --python Tools/blender/make_people.py   (Blender 4.2 LTS with MPFB2, see docs/CHARACTERS.md) -- <mpfb user dir> <out dir>
[names, comma separated] [preview folder]

Bodies, skins, hair and some shirts are MakeHuman's (CC0). What MakeHuman does not have is made here from each body itself: the mundu and
lungi, saree, set-mundu, churidar,
nightie, school uniform, the towel on the shoulder and rubber slippers. A wrapped garment hangs from the widest line above it and falls in
folds; a sewn one is the body's own
surface, moved outwards and smoothed. Weights come from the body (sewn) or from the nearer leg (wrapped). All use the one skeleton, so every
movement plays on every body.
"""

import math
import os
import sys

import addon_utils
import bpy
import numpy as np
from delivery import deliver
from mathutils import Vector
from outfits import dress, hide, island, slippers
from people_looks import PEOPLE, SKIN
from tailoring import Body, points

# The tailoring below (cloth, Body, wrap, sew, drape, slippers, hide, dress, deliver, PEOPLE) is also used by make_man.py for people who
# stand on the library's body: it imports this file, and then nothing of MakeHuman is touched.
MAIN = __name__ == "__main__"
USER = OUT = ONLY = PREVIEW = DATA = TARGETS = None
if MAIN:
    args = sys.argv[sys.argv.index("--") + 1 :]
    USER, OUT = os.path.abspath(args[0]), os.path.abspath(args[1])
    ONLY = args[2].split(",") if len(args) > 2 and args[2] else None
    PREVIEW = os.path.abspath(args[3]) if len(args) > 3 else None
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import face_keys

    DATA = os.path.join(USER, "data")
    addon_utils.enable("bl_ext.user_default.mpfb", default_set=True)
    import bl_ext.user_default.mpfb as package
    from bl_ext.user_default.mpfb.services.humanservice import HumanService
    from bl_ext.user_default.mpfb.services.targetservice import TargetService

    TARGETS = os.path.join(os.path.dirname(package.__file__), "data", "targets")


# MPFB gives every body the bones of an average man. The bones are moved here the way the flesh round them moved from the man they do fit
# (Human_A) to this body.
REFERENCE = {}


def shape(p, build=()):
    macro = TargetService.get_default_macro_info_dict()
    macro.update({k: p[k] for k in ("gender", "age", "muscle", "weight", "height")}, proportions=0.5)
    macro["race"] = {"asian": 0.34, "caucasian": 0.42, "african": 0.24}
    body = HumanService.create_human(
        mask_helpers=True, detailed_helpers=False, extra_vertex_groups=True, feet_on_ground=False, scale=0.1, macro_detail_dict=macro
    )
    body.name = "Body"
    bpy.context.view_layer.objects.active = body
    TargetService.bake_targets(body)
    rig = HumanService.add_builtin_rig(body, "mixamo_unity", import_weights=True)
    bpy.context.view_layer.update()
    return body, rig


def fit_bones(body, rig):
    here, there = REFERENCE["body"], points(body)
    moved = there - here
    skin = REFERENCE["skin"]
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    inv = rig.matrix_world.inverted()
    rolls = {b.name: b.roll for b in rig.data.edit_bones}

    def carry(q):
        d = np.linalg.norm(here[skin] - np.array(q), axis=1)
        near = np.argsort(d)[:90]
        w = 1 / (d[near] ** 2 + 1e-5)
        return Vector(np.array(q) + (moved[skin][near] * w[:, None]).sum(0) / w.sum())

    for b in rig.data.edit_bones:
        b.use_connect = False
    new = {b.name: (carry(rig.matrix_world @ b.head), carry(rig.matrix_world @ b.tail)) for b in rig.data.edit_bones}
    for b in rig.data.edit_bones:
        b.head, b.tail = inv @ new[b.name][0], inv @ new[b.name][1]
        b.roll = rolls[b.name]
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()


def wear(body, kind, relative, title):
    before = set(bpy.data.objects)
    HumanService.add_mhclo_asset(
        os.path.join(DATA, relative),
        body,
        asset_type=kind,
        subdiv_levels=0,
        material_type="MAKESKIN",
        set_up_rigging=True,
        interpolate_weights=True,
        import_subrig=False,
        import_weights=False,
    )
    new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    new[0].name = title
    return new[0]


def take_previews(rig, name):
    if PREVIEW:
        os.makedirs(PREVIEW, exist_ok=True)
        scene = bpy.context.scene
        scene.render.engine = "CYCLES"
        scene.cycles.samples = 12
        scene.render.resolution_x, scene.render.resolution_y = 900, 640
        world = bpy.data.worlds.new("w")
        scene.world = world
        world.use_nodes = True
        world.node_tree.nodes["Background"].inputs[0].default_value = (0.8, 0.85, 0.95, 1)
        sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
        sun.data.energy = 3
        sun.rotation_euler = (math.radians(50), 0, math.radians(35))
        scene.collection.objects.link(sun)
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
        scene.collection.objects.link(cam)
        scene.camera = cam
        cam.data.type = "ORTHO"
        cam.data.ortho_scale = 2.7
        for bone, turn in (("LeftUpLeg", -0.42), ("RightUpLeg", 0.38), ("RightLeg", 0.45)):
            pb = rig.pose.bones["mixamorig:" + bone]
            pb.rotation_mode = "XYZ"
            pb.rotation_euler.x = turn  # a stride: cloth must move with the legs
        for side, turn in (("front", 0.5), ("back", 3.5)):
            cam.location = (math.sin(turn) * 6, -math.cos(turn) * 6, 0.92)
            cam.rotation_euler = (math.radians(90), 0, turn)
            scene.render.filepath = os.path.join(PREVIEW, f"{name}_{side}.png")
            scene.render.resolution_x = 460
            cam.data.ortho_scale = 1.95
            bpy.ops.render.render(write_still=True)


def thin_and_bind(body, parts):
    # Passers-by, not portraits: half the skin's triangles go, none of them from the face.
    face = body.vertex_groups.get("mixamorig:Head")
    thin = body.modifiers.new("Thin", "DECIMATE")
    thin.ratio = 0.45
    thin.vertex_group = face.name
    thin.invert_vertex_group = True
    body.modifiers.move(len(body.modifiers) - 1, 0)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.modifier_apply(modifier=thin.name)
    face_keys.keys(body)
    for o in parts:
        world = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = world


def export(rig, parts, folder, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*parts, rig]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(folder, f"SM_Character_{name}.fbx"),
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


def clothe(b, p, suit, rig, body, floor):
    made, hidden = dress(b, p)
    clothes = made + (([suit] if p.get("whole") else [island(suit, True)]) if suit else [])
    if suit and p.get("whole"):
        suit.name = "Clothes"
    elif suit:
        suit.name = "Clothes"
        low = min((suit.matrix_world @ v.co).z for v in suit.data.vertices)
        hidden.append(lambda c, m: m.startswith("Spine") and low + 0.05 < c.z < b.neck - 0.12)
    if p.get("feet", 1):
        made_feet = slippers(b, (0.14, 0.30, 0.62) if p["gender"] > 0.5 else (0.55, 0.12, 0.20), (0.94, 0.94, 0.90))
        clothes += made_feet
        rig.location.z += 0.016
        bpy.context.view_layer.update()
    for rule in hidden:
        b.__init__(body, rig)
        lifted = Vector((0, 0, rig.location.z + floor))
        hide(b, lambda c, m, rule=rule, lifted=lifted: rule(c - lifted, m))
    return clothes


def measure_reference():
    if not REFERENCE:
        body, rig = shape({"gender": 1.0, "age": 0.56, "muscle": 0.60, "weight": 0.54, "height": 0.44})
        names = {g.index for g in body.vertex_groups if g.name.startswith("mixamorig:")}
        REFERENCE.update(
            body=points(body),
            skin=np.array(
                [i for i, v in enumerate(body.data.vertices) if any(g.group in names and g.weight > 0.05 for g in v.groups) and i < 13380]
            ),
        )  # the first 13,380 points are the body; the rest are MakeHuman's helpers
        for o in (body, rig):
            bpy.data.objects.remove(o, do_unlink=True)


def bake_the_shapes(parts, suit, body, p):
    for o in parts + ([suit] if suit else []):
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            if m.type == "SUBSURF":
                o.modifiers.remove(m)
            elif m.type == "MASK":
                if suit and not p.get("whole") and o == body and "suit" in m.name.lower():
                    o.modifiers.remove(m)
                    continue  # the suit's trousers go: the legs under them stay
                try:
                    bpy.ops.object.modifier_apply(modifier=m.name)
                except Exception as e:
                    print("PEOPLE note:", m.name, str(e)[:60])
    bpy.context.view_layer.update()
    return min((o.matrix_world @ v.co).z for o in parts if o.name.startswith(("Body", "Shoes")) for v in o.data.vertices)


def rest_everything(rig, parts):
    bpy.ops.object.select_all(action="DESELECT")
    for o in [*parts, rig]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in parts:
        o.parent = rig
        o.matrix_parent_inverse.identity()
        arm_ = [m for m in o.modifiers if m.type == "ARMATURE"] or [o.modifiers.new("Armature", "ARMATURE")]
        for m in arm_:
            m.object = rig


def make(name, p):
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for store in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.armatures):
        for x in list(store):
            store.remove(x)
    measure_reference()
    body, rig = shape(p)
    rig.name = name
    fit_bones(body, rig)
    face_keys.remember(body)
    skin = SKIN[p["skin"]]
    HumanService.set_character_skin(os.path.join(DATA, f"skins/{skin}/{skin}.mhmat"), body, skin_type="MAKESKIN", material_instances=False)

    parts = [
        body,
        wear(body, "Eyes", "eyes/low-poly/low-poly.mhclo", "Eyes"),
        wear(
            body,
            "Eyebrows",
            "eyebrows/eyebrow012/eyebrow012.mhclo" if p["gender"] > 0.5 else "eyebrows/eyebrow001/eyebrow001.mhclo",
            "Eyebrows",
        ),
        wear(body, "Hair", f"hair/{p['hair']}/{p['hair']}.mhclo", "Hair"),
    ]
    if p.get("shoes"):
        parts.append(wear(body, "Clothes", f"clothes/{p['shoes']}/{p['shoes']}.mhclo", "Shoes"))
    suit = wear(body, "Clothes", f"clothes/{p['suit']}/{p['suit']}.mhclo", "Suit") if p.get("suit") else None
    bpy.context.view_layer.objects.active = body
    floor = bake_the_shapes(parts, suit, body, p)
    rig.location.z -= floor
    bpy.context.view_layer.update()
    b = Body(body, rig)
    print(
        f"PEOPLE {name} body: feet {b.co[:, 2].min():.3f}, top {b.top:.3f}, ankle {b.at('LeftFoot').z:.3f}, knee {b.knee:.2f}, hip "
        f"{b.hip:.2f}, waist {b.waist:.2f}, neck {b.neck:.2f}"
    )
    clothes = clothe(b, p, suit, rig, body, floor)
    parts += clothes
    folder = os.path.join(OUT, name)
    parts = deliver(name, p, parts, folder, suit)
    thin_and_bind(body, parts)
    rest_everything(rig, parts)
    bpy.context.view_layer.update()
    tris = sum(sum(len(f.vertices) - 2 for f in o.data.polygons) for o in parts)
    height = max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
    hips = (rig.matrix_world @ rig.data.bones["mixamorig:Hips"].head_local).z
    print(f"PEOPLE {name}: {height:.2f} m, hips {hips:.2f}, {tris} triangles, {[(o.name, len(o.material_slots)) for o in parts]}")
    assert 0.48 * height < hips < 0.64 * height
    export(rig, parts, folder, name)
    take_previews(rig, name)


if MAIN:
    for person, spec in PEOPLE.items():
        if ONLY and person not in ONLY:
            continue
        make(person, spec)
    print("PEOPLE_OK")
