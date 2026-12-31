"""Puts motion-capture clips (100STYLE, CC BY 4.0; CMU, free for any project) onto the character's own skeleton and saves
them as FBX animation files for Unity.

Run:  blender -b --python Tools/blender/make_human_anims.py -- <folder with the BVH files> <output dir>

Each clip is cut to the part that is wanted (several whole strides, no two alike, starting and ending in the same pose so that it
loops; some seconds of standing; a stretch of sitting), resampled to 30 frames a second, and
carried over to the character's skeleton (Tools/blender/data/human_a_rig.json, written by make_human.py) here, limb by limb:
every limb of the character points where the captured limb points. Unity then only has to play the clip on the skeleton it was
made for. Leaving the carrying-over to Unity's Humanoid does not work for this capture skeleton: it has joints Unity has no
name for (hip sockets, a second neck joint), Unity guesses a T-pose for it, and the arms come out folded forward.
See docs/CHARACTERS.md for where the clips come from.
"""

import json
import math
import os
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

args = sys.argv[sys.argv.index("--") + 1 :]
SRC, OUT = os.path.abspath(args[0]), os.path.abspath(args[1])
os.makedirs(OUT, exist_ok=True)
OUT_FPS = 30

# name: (file, how to cut it)
CLIPS = {
    # Straight, even strides whose last pose is within a centimetre of their first, found by Tools/blender/find_gaits.py.
    "Walk": ("39_04.bvh", ("frames", 23, 278)),
    "Jog": ("16_36.bvh", ("frames", 80, 175)),
    "Run": ("09_09.bvh", ("frames", 36, 128)),
    "Idle": ("Neutral_ID.bvh", ("still", 10.0)),
    "Drive": ("14_30.bvh", ("seated", 1.5)),  # sitting on a low stool: the pose of a driver; the hands are placed by the game
    "Sweep": (
        "13_24.bvh",
        ("still", 4.6),
    ),  # sweeping a floor with a long broom; the broom is put into the hands by the game (People/Broom)
}
TRIM = {
    "Neutral_FW.bvh": (327, 7445),
    "Neutral_FR.bvh": (357, 4227),
    "Neutral_ID.bvh": (655, 1555),
}  # 100STYLE's own Frame_Cuts.csv: without the T-pose at each end
# 100STYLE joint -> the CMU name used below. In this order: a name is free before it is given again.
RENAME = [("Chest", "LowerBack"), ("Chest2", "Spine"), ("Chest4", "Spine1")]
for side in ("Left", "Right"):
    RENAME += [
        (side + a, side + b)
        for a, b in (
            ("Shoulder", "Arm"),
            ("Collar", "Shoulder"),
            ("Elbow", "ForeArm"),
            ("Wrist", "Hand"),
            ("Hip", "UpLeg"),
            ("Knee", "Leg"),
            ("Ankle", "Foot"),
            ("Toe", "ToeBase"),
        )
    ]
# Degrees each joint is bent in a hand that is doing nothing: knuckle, middle, tip. The little finger curls most, the index least, and
# the thumb comes in toward the index. Four fingers bent alike with a straight thumb is a claw.
RELAXED = {
    "Index": (12.0, 20.0, 12.0),
    "Middle": (18.0, 26.0, 14.0),
    "Ring": (24.0, 30.0, 16.0),
    "Pinky": (28.0, 34.0, 18.0),
    "Thumb": (8.0, 10.0, 14.0),
}
# The base mesh rests with its fingers spread; a hand at rest holds them together: degrees each finger is brought toward the middle one.
TOGETHER = {"Index": 5.0, "Ring": 4.0, "Pinky": 9.0}
# Running, the hands are loose fists, not open hands: how much more the fingers curl in those clips.
GRIP = {"Run": 2.3, "Jog": 1.9}


def find(folder, name):
    for root, _, files in os.walk(folder):
        if name in files:
            return os.path.join(root, name)
    return None


def samples(rig, first, last):
    """Per frame: every joint's place relative to the hips, seen from the hips' heading; the heading; the lead of the left foot; the hips'
    place."""
    scene = bpy.context.scene
    names = ["LeftFoot", "RightFoot", "LeftLeg", "RightLeg", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "Head", "Spine1"]
    shape, heading, lead, place = [], [], [], []
    for f in range(first, last + 1):
        scene.frame_set(f)
        w = rig.matrix_world
        h = w @ rig.pose.bones["Hips"].head
        v = (w @ rig.pose.bones["LeftUpLeg"].head) - (w @ rig.pose.bones["RightUpLeg"].head)
        a = math.atan2(v.y, v.x)
        back = Matrix.Rotation(-a, 3, "Z")
        rel = {n: back @ ((w @ rig.pose.bones[n].head) - h) for n in names}
        shape.append([c for n in names for c in rel[n]] + [h.z])
        heading.append(a)
        lead.append(rel["RightFoot"].y - rel["LeftFoot"].y)
        place.append((h.x, h.y))
    return np.array(shape), np.unwrap(heading), np.array(lead), np.array(place)


def strides(rig, first, last, count, fps):
    """`count` whole strides walked straight ahead at an even pace, whose last pose is as near as possible to their first."""
    shape, heading, lead, place = samples(rig, first, last)
    w = int(0.2 * fps)
    peaks = [i for i in range(w, len(lead) - w) if lead[i] == lead[i - w : i + w + 1].max() and lead[i] > 0.6 * np.percentile(lead, 95)]
    best = None
    for a, b in zip(peaks, peaks[count:], strict=False):
        if b + 2 >= len(lead):
            continue
        turn = np.ptp(np.convolve(heading[a:b], np.ones(w) / w, "valid"))
        path = place[b] - place[a]
        run = np.linalg.norm(np.diff(place[a : b + 1], axis=0), axis=1).sum()
        beat = np.diff([p for p in peaks if a <= p <= b])
        if len(beat) != count or beat.max() > 1.25 * beat.min():
            continue
        gap = np.abs(shape[a] - shape[b]).mean() + 0.5 * np.abs((shape[a + 1] - shape[a]) - (shape[b + 1] - shape[b])).mean() * fps * 0.1
        score = gap + 0.3 * turn + 0.5 * (1 - np.linalg.norm(path) / max(run, 1e-6))
        if best is None or score < best[0]:
            best = (score, a, b, gap, math.degrees(turn), np.linalg.norm(path) * 0 + run / ((b - a) / fps))
    if not best:
        return None
    print(
        f"ANIM strides: {count} in {(best[2] - best[1]) / fps:.2f} s, first and last pose {best[3] * 100:.1f} cm apart, heading wanders "
        f"{best[4]:.0f} deg, {best[5]:.2f} m/s as captured"
    )
    return first + best[1], first + best[2]


def still(rig, first, last, seconds, fps):
    """The stretch of standing whose end is most like its beginning."""
    shape, _heading, _, place = samples(rig, first, last)
    n = int(seconds * fps)
    best = min(range(len(shape) - n), key=lambda a: np.abs(shape[a] - shape[a + n]).mean() + np.linalg.norm(place[a] - place[a + n]))
    print(f"ANIM still: first and last pose {np.abs(shape[best] - shape[best + n]).mean() * 100:.1f} cm apart")
    return first + best, first + best + n


RIG = json.loads(Path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "data", "human_a_rig.json")).read_text(encoding="utf-8"))
P = "mixamorig:"
# capture joint -> character bone. Joints with no partner (hip sockets, second neck joint) need none: the work is done in world
# space, so whatever they did is already in the direction of the next limb.
PAIRS = [("Hips", "Hips"), ("LowerBack", "Spine"), ("Spine", "Spine1"), ("Spine1", "Spine2"), ("Neck", "Neck"), ("Head", "Head")]
for side in ("Left", "Right"):
    PAIRS += [
        (side + a, side + b)
        for a, b in (
            ("Shoulder", "Shoulder"),
            ("Arm", "Arm"),
            ("ForeArm", "ForeArm"),
            ("Hand", "Hand"),
            ("UpLeg", "UpLeg"),
            ("Leg", "Leg"),
            ("Foot", "Foot"),
            ("ToeBase", "ToeBase"),
        )
    ]
LIMBS = [s + length for s in ("Left", "Right") for length in ("Arm", "ForeArm", "UpLeg", "Leg")]


def build_person():
    """The character's skeleton, rebuilt bone for bone from the numbers make_human.py wrote."""
    data = bpy.data.armatures.new(RIG["name"])
    person = bpy.data.objects.new(RIG["name"], data)
    bpy.context.scene.collection.objects.link(person)
    bpy.ops.object.select_all(action="DESELECT")
    person.select_set(True)
    bpy.context.view_layer.objects.active = person
    bpy.ops.object.mode_set(mode="EDIT")
    for b in RIG["bones"]:
        e = data.edit_bones.new(b["name"])
        e.head, e.tail, e.roll = b["head"], b["tail"], b["roll"]
        e.use_deform = b["deform"]
    for b in RIG["bones"]:
        if b["parent"]:
            e = data.edit_bones[b["name"]]
            e.parent = data.edit_bones[b["parent"]]
            e.use_connect = b["connect"]
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in person.pose.bones:
        pb.rotation_mode = "QUATERNION"
    return person


def carry_over(source, name, start, end, STEP, feet="lowest", ease=False):
    """Makes an action on the character's skeleton in which every paired bone turns, in the world, exactly as its capture joint turns.
    With `ease` (standing and going on foot) the actor's habits in a capture suit are taken out, each by one fixed amount for the whole
    clip so the movement itself is untouched: he stands straight with his head up, his arms hang by his body and his palms face his
    thighs."""
    scene = bpy.context.scene
    person = build_person()
    person.animation_data_create()
    person.animation_data.action = bpy.data.actions.new("ANIM_Human_" + name)
    sw = source.matrix_world.to_3x3()
    src_rest = {a: (sw @ source.data.bones[a].matrix_local.to_3x3()) for a, _ in PAIRS}
    tgt_rest = {b: person.data.bones[P + b].matrix_local.to_3x3() for _, b in PAIRS}
    # Turn that lays the character's resting bone along the capture's resting joint (A-pose arms up to the capture's T-pose, by the
    # shortest way). The hips get none: both figures stand upright facing the same way.
    align = {}
    for a, b in PAIRS:
        ds, dt = src_rest[a].col[1].normalized(), tgt_rest[b].col[1].normalized()
        align[b] = Matrix.Identity(3) if b == "Hips" else dt.rotation_difference(ds).to_matrix()
        # Feet: two skeletons put the ankle at different heights, so their foot bones slope differently though both soles are flat. Only the
        # direction the foot points in is matched; the slope stays the character's own, or he walks with his toes in the air.
        if b.endswith("Foot"):
            align[b] = Matrix.Rotation(math.atan2(ds.y, ds.x) - math.atan2(dt.y, dt.x), 3, "Z")
        # Back, neck, head and collarbones: both skeletons rest upright, so the character keeps his own posture and takes only the movement.
        # Pointing these bones where the capture's point straightens the back like a plank and pulls the shoulders up.
        if b in ("Spine", "Spine1", "Spine2", "Neck", "Head", "LeftShoulder", "RightShoulder"):
            align[b] = Matrix.Identity(3)
    # A man at ease stands with the pelvis tucked under him; the base mesh rests with it tipped forward, which pushes the seat out.
    align["Hips"] = Matrix.Rotation(math.radians(-5.0), 3, "X")
    # This actor stood looking at the floor in front of him; people here look at whoever is coming.
    if "Chest3" in source.data.bones and not ease:
        align["Neck"] = align["Head"] = Matrix.Rotation(math.radians(-11.0), 3, "X")
    # Toes turn with the foot's own correction: some captures have a toe joint of no length, whose direction means nothing.
    for side in ("Left", "Right"):
        align[side + "ToeBase"] = align[side + "Foot"]
    # The hands. The capture's T-pose has the palms down; the character rests with them turned some other way, and pointing the arm the
    # right way does not turn the palm. So the hand is rolled until its back is up in the T-pose, half of it in the forearm as in a real
    # arm.
    back = {}
    for side in ("Left", "Right"):

        def head(n, side=side):
            return person.data.bones[P + side + n].head_local

        b = (head("HandIndex1") - head("HandPinky1")).cross(head("HandMiddle1") - head("Hand")).normalized()
        b = b if b.z > 0 else -b
        back[side] = b
        along = src_rest[side + "Hand"].col[1].normalized()
        shown = align[side + "Hand"] @ b
        shown = (shown - along * shown.dot(along)).normalized()
        up = Vector((0, 0, 1))
        up = (up - along * up.dot(along)).normalized()
        roll = math.atan2(shown.cross(up).dot(along), shown.dot(up))
        print(f"ANIM {name}: {side} palm rolled {math.degrees(roll):.0f} deg")
        align[side + "Hand"] = Matrix.Rotation(roll, 3, along) @ align[side + "Hand"]
        align[side + "ForeArm"] = Matrix.Rotation(roll * 0.5, 3, src_rest[side + "ForeArm"].col[1].normalized()) @ align[side + "ForeArm"]
    curl = {}  # finger bone -> (axis at rest, degrees): towards the palm; the thumb a little less
    for side in ("Left", "Right") if name != "Drive" else ():  # at the wheel the game closes the hands itself (PlayerBody.CloseHands)
        middle = (
            person.data.bones[P + side + "HandMiddle1"].tail_local - person.data.bones[P + side + "HandMiddle1"].head_local
        ).normalized()
        for finger in ("Index", "Middle", "Ring", "Pinky", "Thumb"):
            for j in (1, 2, 3):
                bone = person.data.bones[P + side + "Hand" + finger + str(j)]
                along = (bone.tail_local - bone.head_local).normalized()
                turns = [
                    (
                        along.cross(-back[side]).normalized(),
                        RELAXED[finger][j - 1] * (GRIP.get(name, 1.0) if finger != "Thumb" else min(1.5, GRIP.get(name, 1.0))),
                    )
                ]
                if j == 1 and finger in TOGETHER:
                    turns.append((back[side], TOGETHER[finger] * (1.0 if along.cross(middle).dot(back[side]) > 0 else -1.0)))
                curl[bone.name] = turns
    assert (source.matrix_world @ source.data.bones["LeftArm"].head_local).x * person.data.bones[P + "LeftArm"].head_local.x > 0, (
        "the capture and the character face opposite ways"
    )

    # Leg length decides how far the hips travel and how high they ride: a shorter-legged figure takes shorter steps.
    def leg(bones, up, low, foot, world=None):
        def h(n):
            return bones[n].head_local if world is None else world @ bones[n].head_local

        return (h(up) - h(low)).length + (h(low) - h(foot)).length

    k = leg(person.data.bones, P + "LeftUpLeg", P + "LeftLeg", P + "LeftFoot") / leg(
        source.data.bones, "LeftUpLeg", "LeftLeg", "LeftFoot", source.matrix_world
    )
    top = next(b for b in person.data.bones if not b.parent)  # the bone that carries the body: a root bone below the hips, if there is one
    hips_above_sockets = top.head_local.z - 0.5 * (
        person.data.bones[P + "LeftUpLeg"].head_local.z + person.data.bones[P + "RightUpLeg"].head_local.z
    )

    # The actor stood and walked whichever way the studio allowed. The character must face the way the game says it faces, so the whole
    # clip is turned about the vertical until the actor's hips, on average, face the way the character's do at rest.
    def across(left, right):
        v = right - left
        return Vector((v.x, v.y, 0.0))

    mean = Vector((0.0, 0.0, 0.0))
    for f in range(start, end + 1, STEP * 3):
        scene.frame_set(f)
        mean += across(
            source.matrix_world @ source.pose.bones["LeftUpLeg"].head, source.matrix_world @ source.pose.bones["RightUpLeg"].head
        ).normalized()
    own = across(person.data.bones[P + "LeftUpLeg"].head_local, person.data.bones[P + "RightUpLeg"].head_local)
    turn = Matrix.Rotation(math.atan2(own.y, own.x) - math.atan2(mean.y, mean.x), 3, "Z")
    # The sole on the floor: the capture's ankle at its lowest is the character's ankle at rest, whatever shoes either wears.
    ankles = []
    for f in range(start, end + 1, STEP):
        scene.frame_set(f)
        ankles.append(min((source.matrix_world @ source.pose.bones[n].head).z for n in ("LeftFoot", "RightFoot")))
    floor = min(person.data.bones[P + n].head_local.z for n in ("LeftFoot", "RightFoot")) - k * float(np.percentile(ankles, 4))
    # A jump, a swim or a climb has no lowest step to stand on: there the two skeletons' resting ankles are matched instead.
    if feet == "rest":
        floor = min(person.data.bones[P + n].head_local.z for n in ("LeftFoot", "RightFoot")) - k * min(
            (source.matrix_world @ source.data.bones[n].head_local).z for n in ("LeftFoot", "RightFoot")
        )
    order = list(person.pose.bones)  # parents come before children in a pose's bone list
    paired = {P + b: a for a, b in PAIRS}
    worst = 0.0
    hands = []
    origin = None
    up = Vector((0, 0, 1))
    deg = math.degrees

    def lean(m, rest, fwd):
        u = m @ rest.inverted() @ up
        return deg(math.atan2(u.dot(fwd), u.z))  # how far forward a bone that rests upright is tipped

    def solve(fix, notes=None):
        """How every bone is turned, in the world, in the frame the scene is at. `fix` holds the amounts taken out of the actor's habits."""
        world = {}
        pose = {a: (sw @ source.pose.bones[a].matrix.to_3x3()) for a, _ in PAIRS}
        want = {b: turn @ (pose[a] @ src_rest[a].inverted()) @ align[b] @ tgt_rest[b] for a, b in PAIRS}
        fwd = want["Hips"] @ tgt_rest["Hips"].inverted() @ Vector((0, -1, 0))
        fwd.z = 0
        fwd.normalize()
        left = up.cross(fwd)
        if notes is not None:
            notes["chest"].append(lean(want["Spine2"], tgt_rest["Spine2"], fwd))
            notes["head"].append(lean(want["Head"], tgt_rest["Head"], fwd))
        for b, angle in (fix or {}).get("bend", {}).items():
            want[b] = Matrix.Rotation(math.radians(angle), 3, left) @ want[b]
        for side, sgn in (("Left", 1), ("Right", -1)):
            d = want[side + "Arm"].col[1].normalized()
            hang = min(1.0, max(0.0, (-d.z - 0.5) / 0.35))
            along = want[side + "ForeArm"].col[1].normalized()
            palm = want[side + "Hand"] @ tgt_rest[side + "Hand"].inverted() @ (-back[side])
            goal = -left * sgn * 0.94 - fwd * 0.34  # toward the thigh, a little to the back
            a_ = palm - along * palm.dot(along)
            b_ = goal - along * goal.dot(along)
            if notes is not None and hang > 0.7:
                notes[side + "out"].append(deg(math.atan2(abs(d.dot(left)), -d.z)))
                notes[side + "roll"].append(deg(math.atan2(a_.cross(b_).dot(along), a_.dot(b_))))
            if fix and hang > 0:
                inward = Matrix.Rotation(math.radians(fix[side + "in"] * hang), 3, fwd)
                if abs((inward @ d).dot(left)) > abs(d.dot(left)):
                    inward = Matrix.Rotation(math.radians(-fix[side + "in"] * hang), 3, fwd)
                for n in ("Arm", "ForeArm", "Hand"):
                    want[side + n] = inward @ want[side + n]
                along = want[side + "ForeArm"].col[1].normalized()
                roll = math.radians(fix[side + "roll"] * hang)
                want[side + "ForeArm"] = Matrix.Rotation(roll * 0.5, 3, along) @ want[side + "ForeArm"]
                want[side + "Hand"] = Matrix.Rotation(roll, 3, along) @ want[side + "Hand"]
                # a hanging hand is in line with its forearm; in a capture suit the wrists are cocked outward
                q = want[side + "Hand"].col[1].normalized().rotation_difference(along)
                want[side + "Hand"] = Quaternion().slerp(q, 0.7 * hang).to_matrix() @ want[side + "Hand"]
        for pb in order:
            rest = pb.bone.matrix_local.to_3x3()
            parent = pb.parent
            if pb.name in paired:
                w = want[pb.name[len(P) :]]
            else:
                w = world[parent.name] @ parent.bone.matrix_local.to_3x3().inverted() @ rest if parent else rest  # rides on its parent
            for axis, degrees in curl.get(pb.name, ()):
                w = Matrix.Rotation(math.radians(degrees), 3, world[parent.name] @ parent.bone.matrix_local.to_3x3().inverted() @ axis) @ w
            world[pb.name] = w
        return world, pose

    fix = None
    if ease:
        notes = {k: [] for k in ("chest", "head", "Leftout", "Rightout", "Leftroll", "Rightroll")}
        for f in range(start, end + 1, STEP * 3):
            scene.frame_set(f)
            solve(None, notes)

        def avg(k):
            return float(np.mean(notes[k])) if len(notes[k]) >= 4 else 0.0

        def clamp(x, lo, hi):
            return max(lo, min(hi, x))

        straighten = clamp(avg("chest") - 1.5, -4.0, 14.0)
        nod = clamp(avg("head"), -8.0, 22.0)
        fix = {"bend": {"Spine": -0.35 * straighten, "Spine1": -0.7 * straighten, "Spine2": -straighten, "Neck": -0.6 * nod, "Head": -nod}}
        for side in ("Left", "Right"):
            fix[side + "in"] = clamp(avg(side + "out") - 8.0, 0.0, 12.0)
            fix[side + "roll"] = 0.9 * clamp(avg(side + "roll"), -70.0, 70.0)
        print(
            f"ANIM {name}: at ease: chest was {avg('chest'):+.0f} deg forward, head {avg('head'):+.0f}; arms "
            f"{avg('Leftout'):.0f}/{avg('Rightout'):.0f} deg off the body, brought in {fix['Leftin']:.0f}/{fix['Rightin']:.0f}; palms "
            f"turned {fix['Leftroll']:+.0f}/{fix['Rightroll']:+.0f} deg"
        )
    for i, f in enumerate(range(start, end + 1, STEP)):
        scene.frame_set(f)
        frame = 1 + i
        world, pose = solve(fix)
        sockets = 0.5 * (
            (source.matrix_world @ source.pose.bones["LeftUpLeg"].head) + (source.matrix_world @ source.pose.bones["RightUpLeg"].head)
        )
        if origin is None:
            origin = Vector((sockets.x, sockets.y, 0.0))  # every clip starts over the origin
        for pb in order:
            rest = pb.bone.matrix_local.to_3x3()
            parent = pb.parent
            want = world[pb.name]
            basis = (
                (rest.inverted() @ want)
                if not parent
                else ((parent.bone.matrix_local.to_3x3().inverted() @ rest).inverted() @ world[parent.name].inverted() @ want)
            )
            pb.rotation_quaternion = basis.to_quaternion()
            pb.keyframe_insert("rotation_quaternion", frame=frame)
            if not parent:
                place = turn @ ((sockets - origin) * k)
                place.z = sockets.z * k + hips_above_sockets + floor
                pb.location = rest.inverted() @ (place - pb.bone.head_local)
                pb.keyframe_insert("location", frame=frame)
        if i % 5 == 0:
            bpy.context.view_layer.update()
            for limb in LIMBS:
                got = person.pose.bones[P + limb].matrix.to_3x3().col[1].normalized()
                meant = (turn @ pose[limb]).col[1].normalized()
                worst = max(worst, math.degrees(got.angle(meant)) if not (ease and "Arm" in limb) else 0.0)
            hips = person.pose.bones[P + "Hips"].head
            hands.append(min(hips.z - person.pose.bones[P + "LeftHand"].head.z, hips.z - person.pose.bones[P + "RightHand"].head.z))
    feet = min(person.pose.bones[P + "LeftFoot"].head.z, person.pose.bones[P + "RightFoot"].head.z)
    return (
        worst,
        f"turned {math.degrees(math.atan2(own.y, own.x) - math.atan2(mean.y, mean.x)) % 360:.0f} deg, stride scale {k:.2f}, hands at least "
        f"{min(hands):+.2f} m below the hips, last frame ankle at {feet:.2f} m",
    )


def save(name, frames):
    """Writes the character's skeleton and its movement (frames 1 to 1 + `frames`) as OUT/ANIM_Human_<name>.fbx."""
    scene = bpy.context.scene
    # Frame 0 is the character at rest, and the file is saved from there: Unity reads the skeleton's shape from the pose the file is saved
    # in, and a skeleton measured in mid-stride makes it play every movement wrongly (feet in the air, limbs bent too little or too much).
    for pb in bpy.data.objects[RIG["name"]].pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.keyframe_insert("rotation_quaternion", frame=0)
        if not pb.parent:
            pb.location = (0, 0, 0)
            pb.keyframe_insert("location", frame=0)
    path = os.path.join(OUT, f"ANIM_Human_{name}.fbx")
    for o in bpy.data.objects:
        o.select_set(o.name == RIG["name"])
    person = bpy.data.objects[RIG["name"]]
    bpy.context.view_layer.objects.active = person
    scene.frame_start, scene.frame_end = 1, 1 + frames
    scene.render.fps = OUT_FPS
    scene.frame_set(0)
    # Same settings as the character's own file, so Unity sees the same skeleton in both.
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        use_armature_deform_only=True,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1,
        bake_anim_simplify_factor=0.0,
    )
    return path


def main():
    for name, (file, cut) in CLIPS.items():
        if not find(SRC, file):
            print(f"ANIM {name}: {file} is not here, the clip already made is kept")
            continue
        styled = file in TRIM
        fps = 60 if styled else 120
        STEP = fps // OUT_FPS
        for o in list(bpy.data.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        for a in list(bpy.data.actions):
            bpy.data.actions.remove(a)
        for a in list(bpy.data.armatures):
            bpy.data.armatures.remove(a)
        bpy.ops.import_anim.bvh(
            filepath=find(SRC, file),
            axis_forward="-Z",
            axis_up="Y",
            rotate_mode="NATIVE",
            global_scale=0.01 if styled else 0.056,
            frame_start=1,
            use_fps_scale=False,
            update_scene_fps=False,
            update_scene_duration=True,
        )
        rig = bpy.context.object
        rig.name = "Mocap"
        scene = bpy.context.scene
        scene.render.fps = fps
        if styled:
            for old, new in RENAME:
                rig.data.bones[old].name = new
        first, last = (
            int(rig.animation_data.action.frame_range[0]) + 1,
            int(rig.animation_data.action.frame_range[1]),
        )  # frame 1 is the T-pose
        if styled:
            first, last = TRIM[file]
        if cut[0] == "frames":
            _, start, end = cut
        elif cut[0] == "strides":
            found = strides(rig, first, last, cut[1], fps)
            if not found:
                print(f"ANIM {name}: no even strides in {file} ({last - first} frames), skipped")
                continue
            start, end = found
        elif cut[0] == "seated":
            # The stretch of the clip where the hips are lowest and stillest: the person is sitting, not on the way down or up.
            heights = []
            for f in range(first, last + 1, STEP):
                scene.frame_set(f)
                heights.append(rig.pose.bones["Hips"].head.z)
            span = int(cut[1] * fps / STEP)
            best, at = 1e9, 0
            for i in range(max(1, len(heights) - span)):
                window = heights[i : i + span]
                mean = sum(window) / len(window)
                score = mean + 4.0 * (max(window) - min(window))
                if score < best:
                    best, at = score, i
            start, end = first + at * STEP, first + (at + span) * STEP
            print(f"ANIM {name}: seated with hips at {sum(heights[at : at + span]) / span:.2f} m (standing {max(heights):.2f} m)")
        else:
            start, end = still(rig, first, last, cut[1], fps)
        worst, facts = carry_over(
            rig, name, start, end, STEP, ease=name in ("Idle", "Walk")
        )  # a runner leans and carries his arms bent: that is the run, not a habit
        path = save(name, (end - start) // STEP)
        print(
            f"ANIM {name}: {file} frames {start}-{end} ({(end - start) / fps:.2f} s); limbs within {worst:.1f} deg of the capture; {facts} "
            f"-> {path}"
        )
        assert worst < 4.0, f"{name}: the character's limbs do not follow the capture"
    print("ANIM_OK")


if __name__ == "__main__":
    main()
