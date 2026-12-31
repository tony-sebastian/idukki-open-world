"""The library's movements on our skeleton."""

import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from library import EXPORT, OUT, ROCKETBOX, P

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


def length(o, a, b, world):
    return ((world @ o.pose.bones[a].head) - (world @ o.pose.bones[b].head)).length


def one_moment(f, scene, src, bones, theirs, turns, turned, legs, places, local, rest, ground, lead):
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


def write_keys(person, bones, turns, places, act):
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


def export_move(person, scene, n, name):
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


def close_the_loop(places, bones, n, turns, name, lead):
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
    return places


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
        one_moment(f, scene, src, bones, theirs, turns, turned, legs, places, local, rest, ground, lead)
    n = f1 - f0
    places = close_the_loop(places, bones, n, turns, name, lead)
    person.animation_data_create()
    act = bpy.data.actions.new("ANIM_Human_" + name)
    person.animation_data.action = act
    write_keys(person, bones, turns, places, act)
    travel = (places[-1] - places[0]).length
    assert min(ground) > -0.02 and min(ground) < 0.03, f"{name}: his lower foot comes no nearer the floor than {min(ground):.3f} m"
    print(
        f"MAN clip {name}: {file}, {int(n)} frames ({n / 30:.2f} s), goes {travel:.2f} m ({travel / (n / 30) if n else 0:.2f} m/s), toes "
        f"between {min(ground):.3f} and {max(ground):.3f} m, legs {legs:.3f} of the library's"
    )
    os.makedirs(os.path.join(OUT, "Animations"), exist_ok=True)
    export_move(person, scene, n, name)
