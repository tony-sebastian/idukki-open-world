"""Skeletons from anywhere, told in our names: a new person is brought in by them (docs/CHARACTERS.md)."""

import bone_names
import pytest


def tree(text):
    """ "a>b>c a>d": every bone and the one it hangs from."""
    parents = {}
    for line in text.split():
        above = None
        for b in line.split(">"):
            parents.setdefault(b, above)
            above = b
    return parents


def told(name, letter, small):
    return name.format(S=letter, s=small, side={"L": "Left", "R": "Right"}[letter])


def person(hips, spine, neck, head, limbs, fingers=()):
    lines = [">".join([hips, *spine, neck, head])]
    for left, right in (("L", "l"), ("R", "r")):
        for kind in limbs:
            base = [hips] if kind[0].startswith("LEG") else [hips, *spine]
            lines.append(
                ">".join(base + [k.replace("LEG", "").format(S=left, s=right, side={"L": "Left", "R": "Right"}[left]) for k in kind])
            )
        for chain in fingers:
            arm = next(k for k in limbs if not k[0].startswith("LEG"))
            lines.append(">".join(told(k, left, right) for k in [arm[-1], *chain]))
    return tree(" ".join(lines))


MIXAMO = person(
    "mixamorig:Hips",
    ["mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2"],
    "mixamorig:Neck",
    "mixamorig:Head",
    [
        ["mixamorig:{side}Shoulder", "mixamorig:{side}Arm", "mixamorig:{side}ForeArm", "mixamorig:{side}Hand"],
        ["LEGmixamorig:{side}UpLeg", "mixamorig:{side}Leg", "mixamorig:{side}Foot", "mixamorig:{side}ToeBase", "mixamorig:{side}Toe_End"],
    ],
    [[f"mixamorig:{{side}}HandThumb{i}" for i in (1, 2, 3, 4)][:3]],
)
UNREAL = person(
    "pelvis",
    ["spine_01", "spine_02", "spine_03", "spine_04", "spine_05"],
    "neck_01",
    "head",
    [
        ["clavicle_{s}", "upperarm_{s}", "lowerarm_{s}", "hand_{s}"],
        ["LEGthigh_{s}", "calf_{s}", "foot_{s}", "ball_{s}"],
    ],
    [["index_metacarpal_{s}", "index_01_{s}", "index_02_{s}", "index_03_{s}"]],
)
MAX = person(
    "Bip01_Pelvis",
    ["Bip01_Spine", "Bip01_Spine1"],
    "Bip01_Neck",
    "Bip01_Head",
    [
        ["Bip01_{S}_Clavicle", "Bip01_{S}_UpperArm", "Bip01_{S}_Forearm", "Bip01_{S}_Hand"],
        ["LEGBip01_{S}_Thigh", "Bip01_{S}_Calf", "Bip01_{S}_Foot", "Bip01_{S}_Toe0"],
    ],
    [["Bip01_{S}_Finger1", "Bip01_{S}_Finger11", "Bip01_{S}_Finger12"]],
)
SERVICE = person(
    "Hip",
    ["Waist", "Spine01", "Spine02"],
    "NeckTwist01",
    "Head",
    [
        ["{S}_Clavicle", "{S}_Upperarm", "{S}_Forearm", "{S}_Hand"],
        ["LEG{S}_Thigh", "{S}_Calf", "{S}_Foot", "{S}_ToeBase"],
    ],
)


@pytest.mark.parametrize("skeleton", [MIXAMO, UNREAL, MAX, SERVICE])
def test_every_limb_is_found_on_its_own_side(skeleton):
    found, _spine = bone_names.match(skeleton)
    for side, letter in (("Left", "l"), ("Right", "r")):
        for part in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot", "ToeBase"):
            theirs = found[side + part].lower()
            assert side.lower() in theirs or f"_{letter}" in theirs or theirs.startswith(f"{letter}_"), (side + part, theirs)
    assert len(set(found.values())) == len(found)  # no bone twice


def test_an_arm_is_not_a_forearm():
    found, _ = bone_names.match(MIXAMO)
    assert (found["LeftArm"], found["LeftForeArm"]) == ("mixamorig:LeftArm", "mixamorig:LeftForeArm")
    assert (found["LeftUpLeg"], found["LeftLeg"]) == ("mixamorig:LeftUpLeg", "mixamorig:LeftLeg")


def test_the_spine_is_what_lies_between_hips_and_neck_however_many_bones():
    assert bone_names.match(MIXAMO)[1] == ["mixamorig:Spine", "mixamorig:Spine1", "mixamorig:Spine2"]
    assert len(bone_names.match(UNREAL)[1]) == 5
    assert bone_names.match(SERVICE)[1] == ["Waist", "Spine01", "Spine02"]


def test_fingers_go_by_their_order_and_the_palm_is_left_out():
    found, _ = bone_names.match(UNREAL)
    assert [found[f"LeftHandIndex{k}"] for k in (1, 2, 3)] == ["index_01_l", "index_02_l", "index_03_l"]
    found, _ = bone_names.match(MAX)
    assert [found[f"RightHandIndex{k}"] for k in (1, 2, 3)] == ["Bip01_R_Finger1", "Bip01_R_Finger11", "Bip01_R_Finger12"]


def test_a_skeleton_without_arms_is_refused_by_name():
    with pytest.raises(ValueError, match="LeftHand"):
        bone_names.match(tree("Hips>Spine>Neck>Head Hips>LeftUpLeg>LeftLeg>LeftFoot Hips>RightUpLeg>RightLeg>RightFoot"))


def test_the_skin_of_a_twist_bone_goes_to_the_bone_it_belongs_to():
    parents = {"arm": None, "arm_twist": "arm", "hand": "arm"}
    assert bone_names.owner("arm_twist", {"arm": "LeftArm"}, parents) == "LeftArm"
