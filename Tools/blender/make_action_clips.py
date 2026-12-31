"""Puts the actions the captures do not have (jump, fall, land, roll, climb, swim, push ...) onto the character's own skeleton.

Run:  blender -b --python Tools/blender/make_action_clips.py -- <folder with the two unpacked libraries> <output dir>

Source: Universal Animation Library 1 and 2, Standard edition, by Quaternius (CC0), https://quaternius.com. The .glb files are used.
The carrying over is make_human_anims.py's, so everything said there about posture, palms and feet holds here too.
"""

import glob
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import capture_solve
import make_human_anims as moves

# clip name: (library action, first frame, last frame or None for all). The libraries run at 24 frames a second.
ACTIONS = {
    "JumpStart": ("Jump_Start_Rig", 0, None),
    "Fall": ("Jump_Loop_Rig", 0, None),
    "Land": ("Jump_Land_Rig", 0, None),
    "Roll": ("Roll_Rig", 0, None),
    "Climb": ("ClimbUp_1m_RM_Armature", 0, None),
    "Swim": ("Swim_Fwd_Loop_Rig", 0, None),
    "Tread": ("Swim_Idle_Loop_Rig", 0, None),
    "Push": ("Push_Loop_Rig", 0, None),
    "FlipStart": ("NinjaJump_Start_Armature", 0, None),
    "FlipLoop": ("NinjaJump_Idle_Loop_Armature", 0, None),
    "FlipLand": ("NinjaJump_Land_Armature", 0, None),
    "Slide": ("Slide_Loop_Armature", 0, None),
    # the urumi: three strokes that follow on one another, and what they do to people
    "SlashA": ("Sword_Regular_A_Armature", 0, None),
    "SlashB": ("Sword_Regular_B_Armature", 0, None),
    "SlashC": ("Sword_Regular_C_Armature", 0, None),
    "Guard": ("Sword_Idle_Rig", 0, None),
    "Death": ("Death01_Rig", 0, None),
    "Struck": ("Hit_Chest_Rig", 0, None),
    # fists, and what people do all day
    "Rise": ("LayToIdle_Armature", 0, None),
    "Punch": ("Punch_Cross_Rig", 0, None),
    "Jab": ("Punch_Jab_Rig", 0, None),
    "Reel": ("Hit_Head_Rig", 0, None),
    "Drink": ("Consume_Armature", 0, None),
    "Sit": ("Sitting_Idle_Loop_Rig", 0, None),
    "SitTalk": ("Sitting_Talking_Loop_Rig", 0, None),
    "FoldArms": ("Idle_FoldArms_Loop_Armature", 0, None),
    "Chat": ("Idle_Talking_Loop_Rig", 0, None),
    "Phone": ("Idle_TalkingPhone_Loop_Armature", 0, None),
    "Pick": ("Farm_Harvest_Armature", 0, None),
    "Hand": ("Interact_Rig", 0, None),
    "Chop": ("TreeChopping_Loop_Armature", 0, None),
}
FPS = 24
NAMES = {
    "Hips": ("DEF-hips", "pelvis"),
    "LowerBack": ("DEF-spine.001", "spine_01"),
    "Spine": ("DEF-spine.002", "spine_02"),
    "Spine1": ("DEF-spine.003", "spine_03"),
    "Neck": ("DEF-neck", "neck_01"),
    "Head": ("DEF-head", "Head"),
}
for side, length, s in (("Left", ".L", "_l"), ("Right", ".R", "_r")):
    for ours, a, b in (
        ("Shoulder", "DEF-shoulder", "clavicle"),
        ("Arm", "DEF-upper_arm", "upperarm"),
        ("ForeArm", "DEF-forearm", "lowerarm"),
        ("Hand", "DEF-hand", "hand"),
        ("UpLeg", "DEF-thigh", "thigh"),
        ("Leg", "DEF-shin", "calf"),
        ("Foot", "DEF-foot", "foot"),
        ("ToeBase", "DEF-toe", "ball"),
    ):
        NAMES[side + ours] = (a + length, b + s)

done, only = [], []
for library in sorted(glob.glob(os.path.join(moves.SRC, "**", "*.glb"), recursive=True)):
    only = os.environ.get("ONLY", "").split()
    wanted = {k: v for k, v in ACTIONS.items() if not only or k in only}
    for clip, (action, first, last) in wanted.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=library)
        if action not in bpy.data.actions:
            continue
        rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
        scene = bpy.context.scene
        scene.render.fps = FPS
        for o in [o for o in bpy.data.objects if o is not rig]:
            bpy.data.objects.remove(o, do_unlink=True)
        for ours, theirs in NAMES.items():
            for t in theirs:
                if t in rig.data.bones:
                    rig.data.bones[t].name = ours
        rig.animation_data_create()
        [rig.animation_data.nla_tracks.remove(t) for t in list(rig.animation_data.nla_tracks)]
        rig.animation_data.action = bpy.data.actions[action]
        a, b = (int(v) for v in rig.animation_data.action.frame_range)
        start = a + first
        end = b if last is None else a + last
        # 24 frames a second become 30 by stretching the action first, so that every frame carried over is a whole one.
        for curve in rig.animation_data.action.fcurves:
            for key in curve.keyframe_points:
                key.co.x = 1 + (key.co.x - start) * moves.OUT_FPS / FPS
                key.interpolation = "LINEAR"
            curve.update()
        frames = round((end - start) * moves.OUT_FPS / FPS)
        worst, facts = capture_solve.carry_over(rig, clip, 1, 1 + frames, 1, feet="rest")
        path = moves.save(clip, frames)
        print(f"ACTION {clip}: {action}, {frames / moves.OUT_FPS:.2f} s, limbs within {worst:.1f} deg; {facts}")
        done.append(clip)
missing = (set(only) if only else set(ACTIONS)) - set(done)
assert not missing, f"not found in {moves.SRC}: {missing}"
print("ACTIONS_OK", len(done))
