"""How a person stands, sits and moves while clothes are made and tried on."""

import json
import math
import os
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

P = "mixamorig:"
ARM = ("Arm", "ForeArm", "Hand", "Shoulder")
# Where the mundu is tied, over the hip joints, in metres. It was 0.110: from behind, with the shirt off, the band of the boxer showed
# over the cloth (film of 2026-12-30). A mundu is tied at the navel, over what is worn under it.
WAIST = 0.140


def smooth(a, b, x):
    t = np.clip((np.asarray(x, dtype=np.float64) - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def aim(rig, name, child, target):
    """Turns a bone about its head so that its child's head lies in the direction asked for."""
    from mathutils import Matrix

    if name == P + "*":
        return as_in_the_game(rig, target)
    R = rig.matrix_world
    h = R @ rig.pose.bones[name].head
    c = R @ rig.pose.bones[child].head
    q = (c - h).normalized().rotation_difference(Vector(target).normalized())
    pb = rig.pose.bones[name]
    pb.matrix = R.inverted() @ (Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ (R @ pb.matrix))
    bpy.context.view_layer.update()
    return None


def stand(rig, arms=None):
    """Legs under him as he stands. Clothes are made on a standing man: made on the rest pose, with its legs apart, a mundu comes
    out a tent. `arms`: degrees his upper arms are held out from straight down, for a body that rests with its arms half raised; a
    sleeve cut on a raised arm stands off the shoulder like a box once the arm hangs."""
    for side, s in (("Left", 1), ("Right", -1)):
        aim(rig, P + side + "UpLeg", P + side + "Leg", (s * 0.045, -0.02, -1))
        aim(rig, P + side + "Leg", P + side + "Foot", (s * 0.02, 0.03, -1))
        if arms is not None:
            t = math.tan(math.radians(arms))
            aim(rig, P + side + "Arm", P + side + "ForeArm", (s * t, 0.0, -1))
            aim(rig, P + side + "ForeArm", P + side + "Hand", (s * t * 0.8, -0.06, -1))


def rest(rig):
    for pb in rig.pose.bones:
        pb.matrix_basis.identity()
    bpy.context.view_layer.update()


# Ways a person stands and moves that clothes must survive (the owner, 2026-12-30: "skin can be seen through the dress in some
# places; with the mundu and shirt too"; and no skin is taken away under clothes any more: "it should not be something hollow").
# Each is a list of (bone, its child, the direction the child lies in from it): -Y is forward, +X her left, Z up.
MOVES = {
    "standing": [],
    "stride, left leg forward": [
        ("LeftUpLeg", "LeftLeg", (0.04, -0.60, -1)),
        ("LeftLeg", "LeftFoot", (0.02, -0.15, -1)),
        ("RightUpLeg", "RightLeg", (-0.04, 0.38, -1)),
        ("RightLeg", "RightFoot", (-0.02, 0.75, -1)),
    ],
    "stride, right leg forward": [
        ("RightUpLeg", "RightLeg", (-0.04, -0.60, -1)),
        ("RightLeg", "RightFoot", (-0.02, -0.15, -1)),
        ("LeftUpLeg", "LeftLeg", (0.04, 0.38, -1)),
        ("LeftLeg", "LeftFoot", (0.02, 0.75, -1)),
    ],
    "a high step": [("LeftUpLeg", "LeftLeg", (0.05, -1.0, -0.55)), ("LeftLeg", "LeftFoot", (0.02, 0.10, -1))],
    "sitting": [
        ("LeftUpLeg", "LeftLeg", (0.09, -1.0, -0.06)),
        ("LeftLeg", "LeftFoot", (0.02, -0.05, -1)),
        ("RightUpLeg", "RightLeg", (-0.09, -1.0, -0.06)),
        ("RightLeg", "RightFoot", (-0.02, -0.05, -1)),
    ],
    "arms down": [
        ("LeftArm", "LeftForeArm", (0.14, 0.0, -1)),
        ("LeftForeArm", "LeftHand", (0.10, -0.10, -1)),
        ("RightArm", "RightForeArm", (-0.14, 0.0, -1)),
        ("RightForeArm", "RightHand", (-0.10, -0.10, -1)),
    ],
    "arms forward": [("LeftArm", "LeftForeArm", (0.10, -1.0, -0.15)), ("RightArm", "RightForeArm", (-0.10, -1.0, -0.15))],
    "arms up": [("LeftArm", "LeftForeArm", (0.35, 0.0, 1)), ("RightArm", "RightForeArm", (-0.35, 0.0, 1))],
}


def weigh(ob, weights, share):
    """Gives points of `ob` other weights by share(point), 0 to 1. weights(points) -> one dict of bone -> weight each. Where one garment
    lies on another they are given the same: then they cannot part in any movement."""
    W = ob.matrix_world
    pts = np.array([W @ v.co for v in ob.data.vertices])
    new = weights(pts)
    for v, q, w in zip(ob.data.vertices, pts, new, strict=False):
        k = float(share(q))
        if k <= 0:
            continue
        total = sum(w.values()) or 1.0
        mix = {ob.vertex_groups[g.group].name: g.weight * (1 - k) for g in v.groups}
        for b, x in w.items():
            mix[P + b] = mix.get(P + b, 0.0) + x / total * k
        best = sorted(mix.items(), key=lambda kv: -kv[1])[:4]
        whole = sum(x for _, x in best)
        for g in list(v.groups):
            ob.vertex_groups[g.group].remove([v.index])
        for b, x in best:
            if x > 0.002 * whole:
                (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add([v.index], x / whole, "REPLACE")


def as_in_the_game(rig, bones):
    """The whole skeleton as Unity poses it (data/game_poses.json, written by LayersPreview.Poses): each bone carries the body from its rest
    by a matrix."""
    from mathutils import Matrix

    R = rig.matrix_world
    Ri = R.inverted()
    carried = {}
    for pb in rig.pose.bones:
        short = pb.name.replace(P, "")
        above = carried.get(pb.parent.name, Matrix.Identity(4)) if pb.parent else Matrix.Identity(4)
        S = above
        if short in bones:
            m = bones[short]
            S = Ri @ Matrix((m[0:4], m[4:8], m[8:12], (0, 0, 0, 1))) @ R
        carried[pb.name] = S
        at = pb.bone.matrix_local
        pb.matrix_basis = at.inverted() @ above.inverted() @ S @ at
    bpy.context.view_layer.update()


def moves_of_the_game():
    """Her clothes are tried on in the poses the game really puts her in, besides our own: seated on a bench with her knees apart, two
    layers parted that never did here (P-0057)."""

    for name, bones in json.loads(
        Path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "data", "game_poses.json")).read_text(encoding="utf-8")
    ).items():
        MOVES[name] = [("*", "", bones)]


def sit(rig, on=1.0):
    """The shapes that belong to sitting, on or off, on everything he wears."""
    for o in bpy.data.objects:
        if o.type == "MESH" and o.data.shape_keys and "Sits" in o.data.shape_keys.key_blocks:
            o.data.shape_keys.key_blocks["Sits"].value = on
