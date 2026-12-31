"""One of the village's people on the library's body."""

import math
import os
import sys

import bmesh
import bpy
import fit_clothes
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
import cloth_pictures
import delivery
import drapes
import garments
import gown
import library_woman
import outfits
import people_looks
import petticoat
import poses
import saree
import tailoring
import try_on
import unseen
import wearing
import womens_wear
from clothes_near_skin import outside
from library import KNEE_UP, WORK, P, pose_becomes_rest
from library_skin import face_shapes, picture, skin_material


def open_her_side_seams(sewn, p, made, rig):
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


def dress_her(as_worn, sewn, upto, p, body, rig, b):
    if as_worn:
        made, hidden = (womens_wear.inners(b, rig) if upto != "body" else []), []
        ground = p["cloth"][0]
        if upto not in ("inners", "body"):
            woman = wearing.Man(body, rig)
            tie = woman.waist + 0.005
            under_cloth = tuple(0.80 * c for c in ground)
            made += petticoat.pavada(
                woman,
                tie,
                cloth_pictures.material(
                    "M_pavada", cloth_pictures.cloth("T_pavada", under_cloth, border=[(0.026, 0.004, tuple(0.82 * c for c in under_cloth))])
                ),
            )  # its hem's row of stitches
            garments.press_layers(
                rig, [body, made[1], made[2]], deep=(made[1],)
            )  # her brief and her skin give way under it, in every way she moves; the cloth is not let out
        if upto not in ("inners", "pavada", "body"):
            made += womens_wear.blouse(b, rig, made[0], p["blouse"])  # hooked, darted, with set-in sleeves; her body stays whole under it
    elif sewn:
        made, hidden = womens_wear.inners(b, rig), []
        woman = wearing.Man(body, rig)
        if p["wear"] == ["churidar"]:
            made.append(gown.churidar(b, rig, made[1], p["second"]))
        made.append(gown.gown(b, woman, rig, list(made), p["cloth"], home=p["wear"] == ["nightie"]))
        if p["wear"] == ["churidar"]:
            made.append(drapes.dupatta(b, woman, made[-1], p["second"], p["cloth"][1][0][2]))
    else:
        made, hidden = outfits.dress(b, p)
    open_her_side_seams(sewn, p, made, rig)
    return hidden, made


def lay_the_saree(as_worn, made, upto, p, body, rig, set_mundu):
    worn = None
    if as_worn and upto == "":
        ground, border, pattern = p["cloth"]
        woman = wearing.Man(body, rig)
        border = list(border or []) + [
            (1.0 - w0 - w, w, c) for w0, w, c in (border or [])
        ]  # a saree has its border along both long edges: one is at the floor, the other is the line across her chest
        cloth = cloth_pictures.cloth("T_cloth", ground, border, pattern, seed=len(p["hair"]) * 7 + int(p["age"] * 100))
        image = cloth_pictures.material("M_saree", cloth)

        worn, _tie = saree.drape(
            woman, body, rig, {"pavada": made[2], "blouse": made[4]}, image, two=set_mundu
        )  # (the set-mundu: a mundu, and the neriyathu over it)
        made += [worn]
    return made, worn


def say_what_comes_through(as_worn, made, rig, body, who):
    if as_worn and made:  # what comes through what, in every way she moves (reported; docs/briefs/womens-dress.md)
        kinds_ = (
            [("inners", made[:2])]
            + ([("pavada", made[2:4])] if len(made) > 2 else [])
            + ([("what is over them", made[4:])] if len(made) > 4 else [])
        )
        try_on.through(rig, body, kinds_)
        if os.environ.get("IDUKKI_KEEP"):
            bpy.ops.wm.save_as_mainfile(filepath=os.environ["IDUKKI_KEEP"], copy=True)  # dressed, to measure in
        if os.environ.get("IDUKKI_LAYERS"):
            worn_ = (
                [("skin", [body]), ("bra", made[:1]), ("brief", made[1:2])]
                + ([("pavada", made[2:4])] if len(made) > 2 else [])
                + ([("blouse", made[4:5])] if len(made) > 4 else [])
                + ([("saree", made[5:])] if len(made) > 5 else [])
            )
            try_on.layers_pictures(rig, worn_, os.path.join(WORK, "layers_" + who))


def bind_and_export(parts, bones, rig, who, eased, folder):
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


def portraits(rig, folder):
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
    ):  # and in one of the ways she moves (poses.MOVES), to see what the numbers of try_on.through say
        for bone, child, to in poses.MOVES[os.environ["IDUKKI_MOVE"]]:
            poses.aim(rig, P + bone, P + child, to)
        poses.sit(rig, float(os.environ["IDUKKI_MOVE"] == "sitting"))  # what she wears has a shape of its own for sitting, as in the game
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
    return cam, close, height, scene, sun


def finish_the_gown(sewn, made, rig, body, who):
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
            unseen.leave_out_unseen(below, made[3] if len(made) > 3 else made[2], rig, 0.012)  # (P-0059)
        print(f"MAN worn: {[sum(len(f.vertices) - 2 for f in o.data.polygons) for o in made]} triangles")
        try_on.through(rig, body, [(o.data.materials[0].name, [o]) for o in made])
        if os.environ.get("IDUKKI_KEEP"):
            bpy.ops.wm.save_as_mainfile(filepath=os.environ["IDUKKI_KEEP"], copy=True)
        if os.environ.get("IDUKKI_LAYERS"):
            try_on.layers_pictures(
                rig,
                [("skin", [body]), ("bra", made[:1]), ("brief", made[1:2])]
                + [
                    (n_, [o]) for n_, o in zip(("churidar", "kameez", "dupatta") if len(made) > 3 else ("nightie",), made[2:], strict=False)
                ],
                os.path.join(WORK, "layers_" + who),
            )


def her_own_skin(body):
    for slot in body.material_slots:
        kind = "Head" if "head" in slot.material.name.lower() else "Body"
        slot.material = skin_material(
            "M_" + kind,
            picture(os.path.join(WORK, os.environ.get("IDUKKI_SKIN", "skin"), kind.lower() + ".png"), kind),
            picture(os.path.join(WORK, os.environ.get("IDUKKI_SKIN", "skin"), kind.lower() + "_normal.png"), kind + "N", True),
        )


def close_pictures(close, sun, cam, height, folder, scene):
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


def hand_over(who, p, body, made, rig, eased):
    folder = os.path.join(WORK, "people", who)
    parts = delivery.deliver(who, p, [body, *made], folder, None, tint=(1.0, 1.0, 1.0))
    bones = {x.name for x in rig.data.bones}
    bind_and_export(parts, bones, rig, who, eased, folder)
    cam, close, height, scene, sun = portraits(rig, folder)
    close_pictures(close, sun, cam, height, folder, scene)


def made_for_her(body, rig, as_worn, sewn, upto, p, set_mundu):
    b = tailoring.Body(body, rig)
    hidden, made = dress_her(as_worn, sewn, upto, p, body, rig, b)
    made, worn = lay_the_saree(as_worn, made, upto, p, body, rig, set_mundu)
    # Sewn cloth is her own surface moved out and smoothed. On this body, which has shoulder blades and a spine, the smoothing takes
    # it in under the skin in places: every garment is let out until it clears her by four millimetres.
    eased = sum(outside(o, body, 0.004) for o in made if not o.get("laid") for _ in range(2))
    # And what is worn over something else clears that too: a pallu lies over a blouse, and the blouse came through it at the breast.
    for i in range(1, len(made)):
        for below in made[:i]:
            eased += (
                outside(made[i], below, 0.005) if not (made[i].get("laid") or below.get("laid")) else 0
            )  # (a pavada is laid inside the saree and stays there)
    return b, eased, hidden, made, worn


def lighter(made):
    """Her pieces with far fewer points; the blouse and the pavada keep theirs."""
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


def person(who):
    """One of the village's people on the library's body, in the clothes make_people.py tailors (saree, set-mundu, churidar, nightie,
    uniforms): written as the game reads the people of make_people.py, into <work>/people/<who>. The body stage and skin_tone.py
    are run first, as for the man (the woman: IDUKKI_BODY=Professions/Sports_Female_01, a tone file with "fair": 1).
    IDUKKI_SKIN names the folder of <work> her skin pictures are in ("skin" if not given): each may have her own tone and grey."""

    bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, "body.blend"))
    rig = bpy.data.objects["Human_A"]
    body = bpy.data.objects["Body"]
    p = people_looks.PEOPLE[who]

    face_shapes(body)
    bpy.context.view_layer.objects.active = rig
    poses.stand(rig, arms=44)
    pose_becomes_rest(rig, body)
    her_own_skin(body)
    assert not p.get("suit"), (
        who + " wears a MakeHuman suit (shirt, uniform), which this body cannot take: only what the tailoring makes itself"
    )
    # A saree is laid on her as it is worn, one cloth over blouse and pavada (womens_wear.py; docs/briefs/womens-dress.md). The
    # other clothes are still make_people.py's stand-ins until they are made as cloth too.
    as_worn = p["wear"] == ["saree"]
    set_mundu = as_worn and p["cloth"][0] == people_looks.CREAM  # (the cream one is the set-mundu: two cloths)
    # She is dressed one piece at a time, each on a whole body (the owner, 2026-12-30: "3 pieces of clothes you need to design
    # right, one by one"; "inner should be there, always; it should not be something hollow"): inners, pavada, blouse, saree.
    # IDUKKI_UPTO=inners|pavada|blouse stops after that piece, to look at it alone.
    upto = os.environ.get("IDUKKI_UPTO", "")
    sewn = p["wear"] in (["churidar"], ["nightie"])  # cut and sewn: a gown (gown.py) over her inners
    if as_worn or sewn:
        poses.moves_of_the_game()
        library_woman.flush_strings(body)
        library_woman.even_hips(body, rig)
    if os.environ.get("IDUKKI_WHOLE"):
        fit_clothes.keep_whole(body, os.environ["IDUKKI_WHOLE"])
        return
    b, eased, hidden, made, worn = made_for_her(body, rig, as_worn, sewn, upto, p, set_mundu)
    finish_the_gown(sewn, made, rig, body, who)
    if as_worn and upto == "":  # made fine so that they fit; worn, far fewer points say the same (what is wholly covered needs fewest)
        lighter(made)
    # What lies wholly under something else and is never seen is left out: it could only come through (P-0059). Not the blouse under the
    # pallu: that hangs loose behind her, and from the side one sees in under it.
    if as_worn and upto == "":
        for below, over, whole in ((made[0], made[4], False), (made[1], made[2], False), (made[2], worn, True), (made[3], worn, True)):
            unseen.leave_out_unseen(below, over, rig, 0.012, round_her=whole)
        garments.close_inside(made[2], worn, KNEE_UP, 0.985)  # as wide as the saree, so that nothing is seen past its edge
    say_what_comes_through(as_worn, made, rig, body, who)
    if p.get("feet", 1):
        made += outfits.slippers(b, (0.14, 0.30, 0.62) if p["gender"] > 0.5 else (0.55, 0.12, 0.20), (0.94, 0.94, 0.90))
    for rule in hidden:
        b.__init__(body, rig)
        outfits.hide(b, rule)  # skin under cloth is taken away: nobody but the player changes clothes
    for g in [g for g in body.vertex_groups if g.name not in rig.data.bones]:
        body.vertex_groups.remove(g)
    hand_over(who, p, body, made, rig, eased)
