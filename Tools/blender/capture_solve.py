"""A captured movement carried over to our skeleton, limb by limb."""

import json
import math
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

# Degrees each joint is bent in a hand that is doing nothing: knuckle, middle, tip. Four fingers bent alike with a straight thumb is a claw.
RELAXED = {
    "Index": (12.0, 20.0, 12.0),
    "Middle": (18.0, 26.0, 14.0),
    "Ring": (24.0, 30.0, 16.0),
    "Pinky": (28.0, 34.0, 18.0),
    "Thumb": (8.0, 10.0, 14.0),
}
# A hand at rest holds its fingers together: degrees each one is brought toward the middle one from the base mesh's spread.
TOGETHER = {"Index": 5.0, "Ring": 4.0, "Pinky": 9.0}
# Running, the hands are loose fists, not open hands: how much more the fingers curl in those clips.
GRIP = {"Run": 2.3, "Jog": 1.9}
RIG = json.loads((Path(__file__).resolve().parent / "data" / "human_a_rig.json").read_text(encoding="utf-8"))
P = "mixamorig:"
# capture joint -> character bone. Joints with no partner need none: what they did is already in the direction of the next limb.
PAIRS = [("Hips", "Hips"), ("LowerBack", "Spine"), ("Spine", "Spine1"), ("Spine1", "Spine2"), ("Neck", "Neck"), ("Head", "Head")]
LIMBS = [s + length for s in ("Left", "Right") for length in ("Arm", "ForeArm", "UpLeg", "Leg")]


def build_person():
    """The character's skeleton, rebuilt bone for bone from the numbers make_man.py wrote."""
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


# Leg length decides how far the hips travel and how high they ride: a shorter-legged figure takes shorter steps.
def leg(bones, up, low, foot, world=None):
    def h(n):
        return bones[n].head_local if world is None else world @ bones[n].head_local

    return (h(up) - h(low)).length + (h(low) - h(foot)).length


# The actor stood and walked whichever way the studio allowed. The character must face the way the game says it faces, so the whole
# clip is turned about the vertical until the actor's hips, on average, face the way the character's do at rest.
def across(left, right):
    v = right - left
    return Vector((v.x, v.y, 0.0))


def lean(deg, up, m, rest, fwd):
    u = m @ rest.inverted() @ up
    return deg(math.atan2(u.dot(fwd), u.z))  # how far forward a bone that rests upright is tipped


def line_up_the_rests(src_rest, tgt_rest, ease, source):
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
    return align


def close_the_hands(name, person, back):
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
    return curl


def arms_at_ease(align, name, person, src_rest):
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
    return back, up


def solve(align, back, curl, deg, order, paired, source, src_rest, sw, tgt_rest, turn, up, fix, notes=None):
    """How every bone is turned, in the world, in the frame the scene is at. `fix` holds the amounts taken out of the actor's habits."""
    world = {}
    pose = {a: (sw @ source.pose.bones[a].matrix.to_3x3()) for a, _ in PAIRS}
    want = {b: turn @ (pose[a] @ src_rest[a].inverted()) @ align[b] @ tgt_rest[b] for a, b in PAIRS}
    fwd = want["Hips"] @ tgt_rest["Hips"].inverted() @ Vector((0, -1, 0))
    fwd.z = 0
    fwd.normalize()
    left = up.cross(fwd)
    if notes is not None:
        notes["chest"].append(lean(deg, up, want["Spine2"], tgt_rest["Spine2"], fwd))
        notes["head"].append(lean(deg, up, want["Head"], tgt_rest["Head"], fwd))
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


def find_the_ease(
    ease, fix, start, end, STEP, align, back, curl, deg, order, paired, source, src_rest, sw, tgt_rest, turn, up, scene, name
):
    if ease:
        notes = {k: [] for k in ("chest", "head", "Leftout", "Rightout", "Leftroll", "Rightroll")}
        for f in range(start, end + 1, STEP * 3):
            scene.frame_set(f)
            solve(align, back, curl, deg, order, paired, source, src_rest, sw, tgt_rest, turn, up, None, notes)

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
    return fix


def key_the_bones(order, world, frame, turn, floor, k, hips_above_sockets, sockets, origin):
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


def write_frames(
    order,
    start,
    STEP,
    align,
    back,
    curl,
    deg,
    paired,
    source,
    src_rest,
    sw,
    tgt_rest,
    turn,
    up,
    fix,
    origin,
    end,
    scene,
    worst,
    floor,
    hands,
    k,
    hips_above_sockets,
    person,
    ease,
):
    for i, f in enumerate(range(start, end + 1, STEP)):
        scene.frame_set(f)
        frame = 1 + i
        world, pose = solve(align, back, curl, deg, order, paired, source, src_rest, sw, tgt_rest, turn, up, fix)
        sockets = 0.5 * (
            (source.matrix_world @ source.pose.bones["LeftUpLeg"].head) + (source.matrix_world @ source.pose.bones["RightUpLeg"].head)
        )
        if origin is None:
            origin = Vector((sockets.x, sockets.y, 0.0))  # every clip starts over the origin
        key_the_bones(order, world, frame, turn, floor, k, hips_above_sockets, sockets, origin)
        if i % 5 == 0:
            bpy.context.view_layer.update()
            for limb in LIMBS:
                got = person.pose.bones[P + limb].matrix.to_3x3().col[1].normalized()
                meant = (turn @ pose[limb]).col[1].normalized()
                worst = max(worst, math.degrees(got.angle(meant)) if not (ease and "Arm" in limb) else 0.0)
            hips = person.pose.bones[P + "Hips"].head
            hands.append(min(hips.z - person.pose.bones[P + "LeftHand"].head.z, hips.z - person.pose.bones[P + "RightHand"].head.z))
    return worst


def turned_to_face(start, end, STEP, scene, source, person):
    mean = Vector((0.0, 0.0, 0.0))
    for f in range(start, end + 1, STEP * 3):
        scene.frame_set(f)
        mean += across(
            source.matrix_world @ source.pose.bones["LeftUpLeg"].head, source.matrix_world @ source.pose.bones["RightUpLeg"].head
        ).normalized()
    own = across(person.data.bones[P + "LeftUpLeg"].head_local, person.data.bones[P + "RightUpLeg"].head_local)
    turn = Matrix.Rotation(math.atan2(own.y, own.x) - math.atan2(mean.y, mean.x), 3, "Z")
    return mean, own, turn


def height_of_the_floor(start, STEP, end, scene, source, k, person, feet):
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
    return floor


def how_he_stands(person, worst, k, hands, own, mean):
    feet = min(person.pose.bones[P + "LeftFoot"].head.z, person.pose.bones[P + "RightFoot"].head.z)
    return (
        worst,
        f"turned {math.degrees(math.atan2(own.y, own.x) - math.atan2(mean.y, mean.x)) % 360:.0f} deg, stride scale {k:.2f}, hands at least "
        f"{min(hands):+.2f} m below the hips, last frame ankle at {feet:.2f} m",
    )


def where_he_stands(source, person, start, end, STEP, scene, feet):
    k = leg(person.data.bones, P + "LeftUpLeg", P + "LeftLeg", P + "LeftFoot") / leg(
        source.data.bones, "LeftUpLeg", "LeftLeg", "LeftFoot", source.matrix_world
    )
    top = next(b for b in person.data.bones if not b.parent)  # the bone that carries the body: a root bone below the hips, if there is one
    hips_above_sockets = top.head_local.z - 0.5 * (
        person.data.bones[P + "LeftUpLeg"].head_local.z + person.data.bones[P + "RightUpLeg"].head_local.z
    )

    mean, own, turn = turned_to_face(start, end, STEP, scene, source, person)
    floor = height_of_the_floor(start, STEP, end, scene, source, k, person, feet)
    return floor, hips_above_sockets, k, mean, own, turn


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
    align = line_up_the_rests(src_rest, tgt_rest, ease, source)
    # Toes turn with the foot's own correction: some captures have a toe joint of no length, whose direction means nothing.
    for side in ("Left", "Right"):
        align[side + "ToeBase"] = align[side + "Foot"]
    back, up = arms_at_ease(align, name, person, src_rest)
    curl = close_the_hands(name, person, back)
    assert (source.matrix_world @ source.data.bones["LeftArm"].head_local).x * person.data.bones[P + "LeftArm"].head_local.x > 0, (
        "the capture and the character face opposite ways"
    )

    floor, hips_above_sockets, k, mean, own, turn = where_he_stands(source, person, start, end, STEP, scene, feet)
    order = list(person.pose.bones)  # parents come before children in a pose's bone list
    paired = {P + b: a for a, b in PAIRS}
    hands = []
    up = Vector((0, 0, 1))
    deg = math.degrees

    fix = find_the_ease(
        ease, None, start, end, STEP, align, back, curl, deg, order, paired, source, src_rest, sw, tgt_rest, turn, up, scene, name
    )
    worst = write_frames(
        order,
        start,
        STEP,
        align,
        back,
        curl,
        deg,
        paired,
        source,
        src_rest,
        sw,
        tgt_rest,
        turn,
        up,
        fix,
        None,
        end,
        scene,
        0.0,
        floor,
        hands,
        k,
        hips_above_sockets,
        person,
        ease,
    )
    return how_he_stands(person, worst, k, hands, own, mean)
