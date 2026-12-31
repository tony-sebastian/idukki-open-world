"""Puts motion-capture clips (100STYLE, CC BY 4.0; CMU, free for any project) onto the character's own skeleton and saves
them as FBX animation files for Unity.

Run:  blender -b --python Tools/blender/make_human_anims.py -- <folder with the BVH files> <output dir>

Each clip is cut to the part that is wanted (several whole strides, no two alike, starting and ending in the same pose so that it
loops; some seconds of standing; a stretch of sitting), resampled to 30 frames a second, and
carried over to the character's skeleton (Tools/blender/data/human_a_rig.json, written by make_man.py body) here, limb by limb:
every limb of the character points where the captured limb points. Unity then only has to play the clip on the skeleton it was
made for. Leaving the carrying-over to Unity's Humanoid does not work for this capture skeleton: it has joints Unity has no
name for (hip sockets, a second neck joint), Unity guesses a T-pose for it, and the arms come out folded forward.
See docs/CHARACTERS.md for where the clips come from.
"""

import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from capture_solve import PAIRS, RIG, carry_over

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


def open_capture(styled, file):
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
    return STEP, first, fps, last, rig, scene


def main():
    for name, (file, cut) in CLIPS.items():
        if not find(SRC, file):
            print(f"ANIM {name}: {file} is not here, the clip already made is kept")
            continue
        styled = file in TRIM
        STEP, first, fps, last, rig, scene = open_capture(styled, file)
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
