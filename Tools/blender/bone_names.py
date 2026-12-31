"""Whose bone is whose: the bones of a skeleton from anywhere (Mixamo, Unreal, 3ds Max, Rigify, VRM, Character Creator, the image-to-3D
services) told in our own names. Names say what a limb is and which side it is on; for the spine and the fingers their order in the
skeleton counts, not their numbers, for some begin at 0 and some at 1."""

import re

SIDES = {"l": "Left", "left": "Left", "r": "Right", "right": "Right"}
NOISE = {"def", "org", "j", "bip", "bip01", "bip001", "cc", "base", "mixamorig", "mixamorig1", "c", "bone", "jnt", "joint", "skin", "sk"}
HELPERS = {"twist", "roll", "ik", "fk", "helper", "share", "end", "tip", "nub", "pole", "target", "volume", "correct", "leaf", "nt"}
PALM = {"metacarpal", "palm"}
WORDS = {
    "Hips": {"hips", "hip", "pelvis"},
    "Neck": {"neck"},
    "Head": {"head"},
    "Shoulder": {"shoulder", "clavicle", "collar", "collarbone"},
    "Arm": {"arm", "upperarm", "uparm", "armupper"},
    "ForeArm": {"forearm", "lowerarm", "elbow", "armlower"},
    "Hand": {"hand", "wrist"},
    "UpLeg": {"upleg", "thigh", "upperleg", "legupper"},
    "Leg": {"leg", "calf", "shin", "lowerleg", "knee", "leglower"},
    "Foot": {"foot", "ankle"},
    "ToeBase": {"toe", "toes", "toebase", "ball", "toe0"},
}
FINGERS = {"thumb": "Thumb", "index": "Index", "middle": "Middle", "mid": "Middle", "ring": "Ring", "pinky": "Pinky", "little": "Pinky"}
MAX_FINGERS = ("Thumb", "Index", "Middle", "Ring", "Pinky")  # 3ds Max numbers them: Finger0 is the thumb
NEEDED = ["Hips", "Neck", "Head"] + [s + k for s in ("Left", "Right") for k in ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")]


def words(name):
    """The parts of a bone's name: "CC_Base_L_Upperarm" and "mixamorig:LeftForeArm" alike."""
    name = re.sub(r"([a-z0-9])([A-Z])", r"\1 \2", name.split("|")[-1])
    parts = [p.lower() for p in re.split(r"[\s_.:\-]+", name) if p]
    out = []
    for p in parts:
        m = re.fullmatch(r"([a-z]+)(\d+)", p)
        out += [m[1], m[2]] if m and p not in NOISE and p != "toe0" else [p]
    return [p for p in out if p not in NOISE]


def side_and_rest(name):
    parts = words(name)
    side = next((SIDES[p] for p in parts if p in SIDES), "")
    return side, [p for p in parts if p not in SIDES]


def finger_of(rest):
    letters = [p for p in rest if not p.isdigit()]
    for p in letters:
        for key, finger in FINGERS.items():
            if p in (key, "f" + key, "hand" + key, key + "finger"):
                return finger
    digits = [p for p in rest if p.isdigit()]
    if "finger" in letters and digits:
        return MAX_FINGERS[int(digits[0][0])] if int(digits[0][0]) < len(MAX_FINGERS) else None
    return None


def part_of(name):
    """What one bone is ("Arm", "Thumb", ...) and on which side, or nothing."""
    side, rest = side_and_rest(name)
    if any(p in HELPERS | PALM for p in rest):
        return side, None
    if side:
        finger = finger_of(rest)
        if finger and "toe" not in rest:
            return side, finger
    joined = "".join(p for p in rest if not p.isdigit())
    for part, called in WORDS.items():
        if joined in called or (joined == "" and rest and rest[0] in called):
            return side, part
    return side, None


def up_to_the_top(name, parents):
    line = [name]
    while parents.get(line[-1]):
        line.append(parents[line[-1]])
    return line


def match(parents):
    """{our name: their name} for a skeleton given as {bone: its parent or None}. The spine comes as a list, from the hips up."""
    found, fingers = {}, {}
    depth = {b: len(up_to_the_top(b, parents)) for b in parents}
    for b in sorted(parents, key=lambda b: (depth[b], b)):
        side, part = part_of(b)
        if part in MAX_FINGERS:
            fingers.setdefault((side, part), []).append(b)
        elif part and (side or part in ("Hips", "Neck", "Head")):
            found.setdefault(side + part if part not in ("Hips", "Neck", "Head") else part, b)
    for (side, finger), chain in fingers.items():
        for k, b in enumerate(chain[-3:] if len(chain) > 3 else chain):  # a fourth, nearest the wrist, is a bone of the palm
            found[f"{side}Hand{finger}{k + 1}"] = b
    if "Neck" not in found and "Head" in found and parents[found["Head"]]:
        found["Neck"] = parents[found["Head"]]
    missing = [n for n in NEEDED if n not in found]
    if missing:
        raise ValueError(f"The skeleton has no bone that can be told as {', '.join(missing)}. Its bones: {', '.join(sorted(parents))}")
    line = up_to_the_top(found["Neck"], parents)
    if found["Hips"] not in line:
        raise ValueError(f"'{found['Neck']}' does not hang from '{found['Hips']}': this is not one skeleton")
    return found, line[1 : line.index(found["Hips"])][::-1]


def owner(name, known, parents):
    """The nearest bone above it, itself included, that we have a name for: what a twist or helper bone's share of the skin goes to."""
    return next((known[b] for b in up_to_the_top(name, parents) if b in known), None)
