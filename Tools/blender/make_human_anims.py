"""Puts CMU motion-capture clips (BVH, free for research and commercial projects) onto the character's own skeleton and saves
them as FBX animation files for Unity.

Run:  blender -b --python Tools/blender/make_human_anims.py -- <folder with the BVH files> <output dir>

Each clip is cut to the part that is wanted (one whole walking or running cycle from a foot strike to the same foot's next
strike, so that it loops; a few seconds of standing; a stretch of sitting), resampled from 120 to 30 frames a second, and
carried over to the character's skeleton (Tools/blender/data/human_a_rig.json, written by make_human.py) here, limb by limb:
every limb of the character points where the captured limb points. Unity then only has to play the clip on the skeleton it was
made for. Leaving the carrying-over to Unity's Humanoid does not work for this capture skeleton: it has joints Unity has no
name for (hip sockets, a second neck joint), Unity guesses a T-pose for it, and the arms come out folded forward.
See docs/CHARACTERS.md for where the clips come from.
"""
import bpy, os, sys, math, json
from mathutils import Matrix, Vector, Quaternion

args = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT = os.path.abspath(args[0]), os.path.abspath(args[1]); os.makedirs(OUT, exist_ok=True)
STEP = 4            # 120 fps capture, every fourth frame kept

# name: (file, how to cut it)
CLIPS = {
    "Walk": ("07_01.bvh", "cycle"), "Run": ("16_55.bvh", "cycle"),
    "Idle": ("82_08.bvh", ("seconds", 0.5, 5.5)), "Drive": ("14_30.bvh", ("seated", 3.0)),        # sitting on a low stool: the pose of a driver; the hands are placed by the game
}

def find(folder, name):
    for root, _, files in os.walk(folder):
        if name in files: return os.path.join(root, name)
    raise SystemExit("missing " + name)

def cycle(rig, first, last):
    """Frames of one full stride: from one moment the left foot is furthest ahead of the hips to the next such moment."""
    scene = bpy.context.scene; lead = []
    for f in range(first, last + 1):
        scene.frame_set(f); hips = rig.pose.bones["Hips"]; foot = rig.pose.bones["LeftFoot"]; other = rig.pose.bones["RightFoot"]
        forward = (hips.matrix.to_3x3().col[2]).normalized()            # the hips' own forward axis
        lead.append((foot.head - other.head).dot(forward))
    peaks = [i for i in range(2, len(lead) - 2) if lead[i] > 0.05 and lead[i] >= max(lead[i - 2:i + 3])]
    strides = [(a, b) for a, b in zip(peaks, peaks[1:]) if 60 <= b - a <= 220]          # half a second to under two seconds at 120 fps
    if not strides: return None
    a, b = strides[len(strides) // 2]                                                     # one from the middle: settled gait
    return first + a, first + b


RIG = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "data", "human_a_rig.json")))
P = "mixamorig:"
# capture joint -> character bone. Joints with no partner (hip sockets, second neck joint) need none: the work is done in world
# space, so whatever they did is already in the direction of the next limb.
PAIRS = [("Hips", "Hips"), ("LowerBack", "Spine"), ("Spine", "Spine1"), ("Spine1", "Spine2"), ("Neck", "Neck"), ("Head", "Head")]
for side in ("Left", "Right"):
    PAIRS += [(side + a, side + b) for a, b in (("Shoulder", "Shoulder"), ("Arm", "Arm"), ("ForeArm", "ForeArm"), ("Hand", "Hand"), ("UpLeg", "UpLeg"), ("Leg", "Leg"), ("Foot", "Foot"), ("ToeBase", "ToeBase"))]
LIMBS = [s + l for s in ("Left", "Right") for l in ("Arm", "ForeArm", "UpLeg", "Leg")]

def build_person():
    """The character's skeleton, rebuilt bone for bone from the numbers make_human.py wrote."""
    data = bpy.data.armatures.new(RIG["name"]); person = bpy.data.objects.new(RIG["name"], data); bpy.context.scene.collection.objects.link(person)
    bpy.ops.object.select_all(action="DESELECT"); person.select_set(True); bpy.context.view_layer.objects.active = person; bpy.ops.object.mode_set(mode="EDIT")
    for b in RIG["bones"]:
        e = data.edit_bones.new(b["name"]); e.head, e.tail, e.roll = b["head"], b["tail"], b["roll"]; e.use_deform = b["deform"]
    for b in RIG["bones"]:
        if b["parent"]: e = data.edit_bones[b["name"]]; e.parent = data.edit_bones[b["parent"]]; e.use_connect = b["connect"]
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in person.pose.bones: pb.rotation_mode = "QUATERNION"
    return person

def carry_over(source, name, start, end):
    """Makes an action on the character's skeleton in which every paired bone turns, in the world, exactly as its capture joint turns."""
    scene = bpy.context.scene; person = build_person(); person.animation_data_create(); person.animation_data.action = bpy.data.actions.new("ANIM_Human_" + name)
    sw = source.matrix_world.to_3x3()
    src_rest = {a: (sw @ source.data.bones[a].matrix_local.to_3x3()) for a, _ in PAIRS}
    tgt_rest = {b: person.data.bones[P + b].matrix_local.to_3x3() for _, b in PAIRS}
    # Turn that lays the character's resting bone along the capture's resting joint (A-pose arms up to the capture's T-pose, by the
    # shortest way). The hips get none: both figures stand upright facing the same way.
    align = {}
    for a, b in PAIRS:
        ds, dt = src_rest[a].col[1].normalized(), tgt_rest[b].col[1].normalized()
        align[b] = Matrix.Identity(3) if b == "Hips" else dt.rotation_difference(ds).to_matrix()
    assert (source.matrix_world @ source.data.bones["LeftArm"].head_local).x * person.data.bones[P + "LeftArm"].head_local.x > 0, "the capture and the character face opposite ways"
    # Leg length decides how far the hips travel and how high they ride: a shorter-legged figure takes shorter steps.
    def leg(bones, up, low, foot, world=Matrix.Identity(4)):
        h = lambda n: world @ bones[n].head_local
        return (h(up) - h(low)).length + (h(low) - h(foot)).length
    k = leg(person.data.bones, P + "LeftUpLeg", P + "LeftLeg", P + "LeftFoot") / leg(source.data.bones, "LeftUpLeg", "LeftLeg", "LeftFoot", source.matrix_world)
    hips_above_sockets = person.data.bones[P + "Hips"].head_local.z - 0.5 * (person.data.bones[P + "LeftUpLeg"].head_local.z + person.data.bones[P + "RightUpLeg"].head_local.z)
    # The actor stood and walked whichever way the studio allowed. The character must face the way the game says it faces, so the whole
    # clip is turned about the vertical until the actor's hips, on average, face the way the character's do at rest.
    def across(left, right): v = right - left; return Vector((v.x, v.y, 0.0))
    mean = Vector((0.0, 0.0, 0.0))
    for f in range(start, end + 1, STEP * 3):
        scene.frame_set(f); mean += across(source.matrix_world @ source.pose.bones["LeftUpLeg"].head, source.matrix_world @ source.pose.bones["RightUpLeg"].head).normalized()
    own = across(person.data.bones[P + "LeftUpLeg"].head_local, person.data.bones[P + "RightUpLeg"].head_local)
    turn = Matrix.Rotation(math.atan2(own.y, own.x) - math.atan2(mean.y, mean.x), 3, "Z")
    order = [pb for pb in person.pose.bones]            # parents come before children in a pose's bone list
    paired = {P + b: a for a, b in PAIRS}; worst = 0.0; hands = []; origin = None
    for i, f in enumerate(range(start, end + 1, STEP)):
        scene.frame_set(f); frame = 1 + i; world = {}
        pose = {a: (sw @ source.pose.bones[a].matrix.to_3x3()) for a, _ in PAIRS}
        sockets = 0.5 * ((source.matrix_world @ source.pose.bones["LeftUpLeg"].head) + (source.matrix_world @ source.pose.bones["RightUpLeg"].head))
        if origin is None: origin = Vector((sockets.x, sockets.y, 0.0))            # every clip starts over the origin
        for pb in order:
            rest = pb.bone.matrix_local.to_3x3(); parent = pb.parent
            if pb.name in paired:
                a = paired[pb.name]; b = pb.name[len(P):]
                want = turn @ (pose[a] @ src_rest[a].inverted()) @ align[b] @ tgt_rest[b]
            else: want = world[parent.name] @ parent.bone.matrix_local.to_3x3().inverted() @ rest if parent else rest          # rides on its parent
            world[pb.name] = want
            basis = (rest.inverted() @ want) if not parent else ((parent.bone.matrix_local.to_3x3().inverted() @ rest).inverted() @ world[parent.name].inverted() @ want)
            pb.rotation_quaternion = basis.to_quaternion(); pb.keyframe_insert("rotation_quaternion", frame=frame)
            if not parent:
                place = turn @ ((sockets - origin) * k); place.z = sockets.z * k + hips_above_sockets
                pb.location = rest.inverted() @ (place - pb.bone.head_local); pb.keyframe_insert("location", frame=frame)
        if i % 5 == 0:
            bpy.context.view_layer.update()
            for limb in LIMBS:
                got = person.pose.bones[P + limb].matrix.to_3x3().col[1].normalized(); meant = (turn @ pose[limb]).col[1].normalized(); worst = max(worst, math.degrees(got.angle(meant)))
            hips = person.pose.bones[P + "Hips"].head; hands.append(min(hips.z - person.pose.bones[P + "LeftHand"].head.z, hips.z - person.pose.bones[P + "RightHand"].head.z))
    feet = min(person.pose.bones[P + "LeftFoot"].head.z, person.pose.bones[P + "RightFoot"].head.z)
    return worst, f"turned {math.degrees(math.atan2(own.y, own.x) - math.atan2(mean.y, mean.x)) % 360:.0f} deg, stride scale {k:.2f}, hands at least {min(hands):+.2f} m below the hips, last frame ankle at {feet:.2f} m"

for name, (file, cut) in CLIPS.items():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    for a in list(bpy.data.armatures): bpy.data.armatures.remove(a)
    bpy.ops.import_anim.bvh(filepath=find(SRC, file), axis_forward="-Z", axis_up="Y", rotate_mode="NATIVE", global_scale=0.056, frame_start=1, use_fps_scale=False, update_scene_fps=False, update_scene_duration=True)
    rig = bpy.context.object; rig.name = "Mocap"; scene = bpy.context.scene; scene.render.fps = 120
    first, last = int(rig.animation_data.action.frame_range[0]) + 1, int(rig.animation_data.action.frame_range[1])       # frame 1 is the T-pose
    if cut == "cycle":
        found = cycle(rig, first, last)
        if not found: print(f"ANIM {name}: no whole stride in {file} ({last - first} frames), skipped"); continue
        start, end = found
    elif cut[0] == "seated":
        # The stretch of the clip where the hips are lowest and stillest: the person is sitting, not on the way down or up.
        heights = []
        for f in range(first, last + 1, STEP): scene.frame_set(f); heights.append(rig.pose.bones["Hips"].head.z)
        span = int(cut[1] * 120 / STEP); best, at = 1e9, 0
        for i in range(0, max(1, len(heights) - span)):
            window = heights[i:i + span]; mean = sum(window) / len(window); score = mean + 4.0 * (max(window) - min(window))
            if score < best: best, at = score, i
        start, end = first + at * STEP, first + (at + span) * STEP
        print(f"ANIM {name}: seated with hips at {sum(heights[at:at + span]) / span:.2f} m (standing {max(heights):.2f} m)")
    else: start, end = first + int(cut[1] * 120), min(last, first + int(cut[2] * 120))
    worst, facts = carry_over(rig, name, start, end)
    path = os.path.join(OUT, f"ANIM_Human_{name}.fbx")
    for o in bpy.data.objects: o.select_set(o.name == RIG["name"])
    person = bpy.data.objects[RIG["name"]]; bpy.context.view_layer.objects.active = person; scene.frame_start, scene.frame_end = 1, 1 + (end - start) // STEP; scene.render.fps = 120 // STEP
    # Same settings as the character's own file, so Unity sees the same skeleton in both.
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=False, axis_forward="-Z", axis_up="Y",
                             add_leaf_bones=False, use_armature_deform_only=True, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
                             bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0.0)
    print(f"ANIM {name}: {file} frames {start}-{end} ({(end - start) / 120:.2f} s); limbs within {worst:.1f} deg of the capture; {facts} -> {path}")
    assert worst < 4.0, f"{name}: the character's limbs do not follow the capture"
print("ANIM_OK")
