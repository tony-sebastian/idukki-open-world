"""Women's clothes made as they are worn (docs/briefs/womens-dress.md), on the tools of garments.py.

Her inners and blouse are here; the pavada is in petticoat.py, the saree in saree.py, the gowns in gown.py, and how tight cloth is made
on a skin in stretch.py. Layers never pass through each other: every piece is kept clear of whatever is worn under it.

Blender space as in garments.py: Z up, she faces -Y, her left is +X, metres.
"""

import math
from functools import partial

import bpy
import numpy as np
import press
import tailoring
from cut_piece import close_piece
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree
from poses import smooth
from stretch import cloth_form, fits_in_every_move, line, lined, stitches

TORSO = {
    "Hips": "Hips",
    "Spine": "Spine",
    "Spine1": "Spine1",
    "Spine2": "Spine2",
    "Neck": "Spine2",
    "LeftShoulder": "Spine2",
    "RightShoulder": "Spine2",
    "LeftArm": "Spine2",
    "RightArm": "Spine2",
}


def bra(S, cup, ease, strap, under, c, m):
    if m in ("Head", "Neck") or (("Arm" in m or "Hand" in m) and "Shoulder" not in m):
        return -0.02
    x = abs(c.x)
    round_ = math.degrees(math.atan2(x, -(c.y - S.y)))
    behind = ease(38.0, 96.0, round_)  # 0 in front, 1 behind: going round her side the cup's height comes down evenly to the band's
    edge = (cup - 0.050 * (1 - ease(0.012, 0.085, x))) * (1 - behind) + (
        under + 0.046
    ) * behind  # the upper edge: low between the cups, low again at her back
    rises = ease(cup - 0.03, cup + 0.10, c.z)
    centre = 0.085 + (strap - 0.085) * rises  # the straps go up from the cups to her shoulders, and down her back
    up, over = edge - c.z, 0.0095 - abs(x - (centre * (1 - behind) + strap * behind))
    return min(c.z - under, (up + over + math.hypot(up - over, 0.012)) / 2 - 0.0012)  # (the cup runs over into its strap in a curve)


def bra_sewn(S, apex, apex_x, cup, mid, under, P, rim):
    x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]
    front = y < mid - 0.02
    round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.14
    cups = front & (z < cup + 0.01) & (x > 0.013)
    t = np.where((rim < 0.0085) & (z < cup + 0.02), 0.965, 1.0) * stitches(
        rim - 0.0036, round_ + z
    )  # the elastic along every edge, and its row of stitches
    t *= np.where(z < under + 0.019, 0.965, 1.0) * stitches(z - (under + 0.0165), round_)  # the band under the cups
    t *= np.where(cups, line(z - (apex + 0.35 * (x - apex_x))), 1.0)  # the seam across each cup, rising a little to the strap
    t *= np.where(cups & (z < apex), line(x - apex_x - 0.10 * (apex - z)), 1.0)  # and the dart under it
    t *= np.where(front & (z < cup - 0.035), line(x - 0.012), 1.0)  # the centre piece
    t *= np.where(
        (z < under + 0.05) | ((z < cup - 0.02) & (y < mid)), line(y - (mid - 0.02), dark=0.86), 1.0
    )  # the side seams, under her arms
    hooks = ~front & (x < 0.017) & (z < under + 0.046)  # the fastening at her back: one end laid over the other, three hooks high, two rows
    t *= np.where(hooks, 0.94 * line(P[..., 0] - 0.017, dark=0.72) * line(P[..., 0] + 0.004, dark=0.84), 1.0)
    for hx in (-0.008, 0.007):
        for hz in (0.011, 0.023, 0.035):
            t *= np.where(hooks & (np.hypot(P[..., 0] - hx, (z - under - hz)) < 0.0019), 0.62, 1.0)
    slider = front & (np.abs(z - (cup + 0.055)) < 0.0045) & (rim > 0.0012)  # the slider on each strap
    t = t * np.where(slider, 0.70, 1.0) * np.where(front & (np.abs(z - (cup + 0.055)) < 0.0016) & (rim > 0.004), 1.35, 1.0)
    fades = np.clip((S.z - 0.030 - z) / 0.045, 0, 1)
    return 1 + (t - 1) * fades  # (over the top of her shoulder the strap is plain: a picture laid round her upright line has no room there)


def brief(ease, hip, mid, top, c, m):
    if not m.startswith(("Hips", "Spine", "LeftUpLeg", "RightUpLeg")):
        return -0.02
    legs = min(-(c.x - side * hip.x) * side * 0.70 + (c.z - (hip.z - 0.03)) * 0.71 for side in (1, -1)) + 0.040 * ease(
        mid - 0.02, mid + 0.07, c.y
    )  # cut fuller over her seat than in front
    return min(top - c.z, legs, c.z - (hip.z - 0.17))


def brief_sewn(crotch, mid, top, P, rim):
    x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]
    front = y < mid
    round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.16
    waist = z > top - 0.013
    t = np.where(
        waist, 0.955 * stitches(z - (top - 0.0035), round_) * stitches(z - (top - 0.0105), round_), 1.0
    )  # the elastic at her waist, two rows of stitches
    t *= np.where(~waist, stitches(rim - 0.0038, round_ * 2 + z), 1.0)  # and at each leg
    t *= np.where(~waist, line(y - (mid + 0.005), dark=0.86), 1.0)  # the side seams
    t *= np.where(
        front & (rim > 0.004), line(z - (crotch + 0.046) - 0.9 * x * x / 0.05, dark=0.86) * (z < top - 0.013) + (z >= top - 0.013), 1.0
    )  # the middle panel's seam, low in front
    return t


def inners(b, rig, colour=(0.87, 0.84, 0.79)):
    """Her inners: a brassiere and a brief, each its own piece on her skin, of one plain colour, sewn as the real ones are.
    The owner, 2026-12-30: "Inner should be there, always. It should not be something hollow, even from under. No compromise for
    the characters"; "a single colour like the real ones; don't do it by halves because it is an inner"; every piece 95 in 100
    by our own rating before it goes forward. So her body stays whole under her clothes, and these are on it.
    The brassiere: two cups, each with its seam across and a dart below, a centre piece between them, a band under them that
    goes round to the hooks at her back, side seams, straps with their sliders, every edge elastic and stitched. The brief: an
    elastic at the waist and at each leg, stitched, side seams, and the seams of the middle panel. (Men wear a boxer only.)"""
    S, hip = b.at("LeftArm"), b.at("LeftUpLeg")
    trunk = b.co[~b.limb & ~b.head]
    ease = tailoring.ease
    breast = trunk[
        (np.abs(np.abs(trunk[:, 0]) - 0.085) < 0.04) & (trunk[:, 2] > b.waist + 0.08) & (trunk[:, 2] < S.z - 0.03) & (trunk[:, 1] < S.y)
    ]
    tip = breast[np.argmin(breast[:, 1])]
    apex, apex_x = float(tip[2]), abs(float(tip[0]))
    under, cup = apex - 0.078, apex + 0.062
    strap = 0.60 * S.x
    top = hip.z + 0.085
    mid = float(S.y)

    crotch = hip.z - 0.085

    form, _ = cloth_form(b, crotch - 0.10, S.z + 0.10)
    made = [
        close_piece(
            b,
            form,
            "Clothes",
            "Bra",
            colour,
            partial(bra, S, cup, ease, strap, under),
            partial(bra_sewn, S, apex, apex_x, cup, mid, under),
        ),
        close_piece(b, form, "Clothes", "Brief", colour, partial(brief, ease, hip, mid, top), partial(brief_sewn, crotch, mid, top)),
    ]
    bpy.data.objects.remove(form)
    for o, what in zip(made, ("bra", "brief"), strict=False):
        press.press_under(b.ob, o)
        fits_in_every_move(b.ob, rig, o, say=what)
        press.press_until_clear(b.ob, o, rig, rounds=3, most=0.002, spare=0.0009, edge_free=0.0)
        lined(o)
    print(
        f"WOMEN inners: brassiere from {under - b.co[:, 2].min():.2f} to {cup - b.co[:, 2].min():.2f} m with straps, brief to "
        f"{top - b.co[:, 2].min():.2f} m; {len(made[0].data.polygons)} and {len(made[1].data.polygons)} triangles"
    )
    return made


def neck_on_her(ob, b, from_z, S, wide=0.032, off=0.0030):
    """A neckline lies on the skin: drawn tight across the hollow of the collar bone it stands off, and one looks in beside it, at a
    strap."""

    skin = BVHTree.FromPolygons([b.ob.matrix_world @ v.co for v in b.ob.data.vertices], [tuple(p_.vertices) for p_ in b.ob.data.polygons])
    W = ob.matrix_world
    inv = W.inverted()
    me = ob.data
    used = {}
    for p_ in me.polygons:
        for k in p_.edge_keys:
            used[k] = used.get(k, 0) + 1
    at = [W @ v.co for v in me.vertices]
    rim = [
        at[i].lerp(at[j], t / 3) for (i, j), n in used.items() if n == 1 for t in range(3) if at[i].z > from_z and abs(at[i].x) < 0.75 * S.x
    ]
    tree = kdtree.KDTree(max(1, len(rim)))
    [tree.insert(q, i) for i, q in enumerate(rim)]
    tree.balance()
    for v, q in zip(me.vertices, at, strict=False):
        if not rim or q.z < from_z - wide or abs(q.x) > S.x:
            continue
        far = tree.find(q)[2]
        f = float(smooth(wide, wide * 0.45, far))
        if f <= 0:
            continue
        loc, no, _, _d = skin.find_nearest(q, 0.05)
        here = 0.0007 + (off - 0.0007) * float(
            smooth(0.003, 0.014, far)
        )  # the very edge touches her: beside a gap of three millimetres one looks in at a strap, seen from the other side
        if loc is not None and (q - loc).dot(no) > here:
            v.co = inv @ q.lerp(loc + no * here, f)
    me.update()


def along(dirs, origins, c):
    return (Vector(c) - origins[0 if c[0] > 0 else 1]).dot(dirs[0 if c[0] > 0 else 1])


def level(S, back_low, dirs, front_low, half, long_, low, mid, origins, top, c, m):
    if m == "Head" or "ForeArm" in m or "Hand" in m:
        return -0.02
    if m in ("LeftArm", "RightArm") and along(dirs, origins, c) > 0.02:
        return long_ - along(dirs, origins, c)
    deep = top - (front_low if c.y < mid else back_low)
    down = max(0.0, top - c.z) / deep
    open_ = ((abs(c.x) / half) ** 2.5 + down**2.5) ** 0.4 - 1.0
    return min(c.z - low, open_ * half, S.z + 0.075 - c.z)


def sewn(S, apex, apex_x, dirs, front_low, low, mid, origins, P, rim):
    X, x, y, z = P[..., 0], np.abs(P[..., 0]), P[..., 1], P[..., 2]
    front = y < mid
    round_ = np.arctan2(X, -(y - mid)) * 0.14
    o, d = np.array(origins[0]), np.array(dirs[0])
    down = (x - o[0]) * d[0] + (y - o[1]) * d[1] + (z - o[2]) * d[2]
    sleeve = (down > 0.0) & (x > 0.8 * S.x)
    t = np.where(rim < 0.0030, 0.88, 1.0) * stitches(rim - 0.0065, round_ + z)  # piped, turned under and stitched
    body = ~sleeve
    t = t * np.where(
        body & front, line(X - 0.009, dark=0.70) * np.where(X < 0.009, stitches(X + 0.006, z), 1.0), 1.0
    )  # the hook band, her right side laid over her left
    for h in np.arange(low + 0.018, front_low - 0.006, 0.026):
        t = t * np.where(body & front & (np.hypot(X - 0.0045, (z - h) * 1.0) < 0.0016), 0.70, 1.0)  # a stitch where each hook sits
    t = t * np.where(body & front & (z < apex - 0.016), line(x - apex_x + 0.10 * (apex - z)), 1.0)  # the dart from below
    t = t * np.where(body & front & (x > apex_x + 0.018), line(z - (apex - 0.010) + 0.35 * (x - apex_x)), 1.0)  # the dart from the side
    t = t * np.where(body & ~front & (z < apex + 0.01), line(x - 0.070), 1.0)  # the darts at her back
    t = t * np.where(body & (z < S.z - 0.075), line(y - (mid - 0.004), dark=0.86), 1.0)  # side seams
    t = t * np.where(body & (z > S.z - 0.01), line(y - (mid + 0.004), dark=0.86), 1.0)  # shoulder seams
    return t * np.where((x > 0.72 * S.x), line(down - 0.004, dark=0.76) * stitches(down + 0.003, y + z), 1.0)  # the sleeves, set in


def blouse(b, rig, bra, colour):
    """The blouse under a saree: short, close, ending a hand's breadth above the pavada; sewn as the real one is. Hooked down its front, the
    edge of the hook band
    laid over; a dart up to each breast and one in from each side; sleeves set in at the shoulder, to the middle of the upper arm; a round
    neck in front, a
    rounder one behind, piped; every edge turned under and stitched. Cut from an even form, like the inners (never from her own surface
    moved out), and wide enough at the neck to
    hide the brassiere's straps and cups. What is under it is pressed in; it is not let out."""
    S, E = b.at("LeftArm"), b.at("LeftForeArm")
    mid = float(S.y)
    trunk = b.co[~b.limb & ~b.head]
    breast = trunk[
        (np.abs(np.abs(trunk[:, 0]) - 0.085) < 0.04) & (trunk[:, 2] > b.waist + 0.08) & (trunk[:, 2] < S.z - 0.03) & (trunk[:, 1] < S.y)
    ]
    tip = breast[np.argmin(breast[:, 1])]
    apex, apex_x = float(tip[2]), abs(float(tip[0]))
    under, cup = apex - 0.078, apex + 0.062
    low, top, half = under - 0.030, S.z + 0.030, 0.36 * S.x
    front_low, back_low = cup + 0.010, cup - 0.004
    ways = [(Vector((s_ * S.x, S.y, S.z)), Vector((s_ * (E.x - S.x), E.y - S.y, E.z - S.z))) for s_ in (1, -1)]
    long_ = ways[0][1].length * 0.56
    origins, dirs = [w[0] for w in ways], [w[1].normalized() for w in ways]

    form, _ = cloth_form(
        b, low - 0.04, S.z + 0.12, off=0.0038, pulls=40, reach=E.x - 0.01, over=[bra], taut=(under + 0.012, apex + 0.012, 0.10, mid - 0.03)
    )
    ob = close_piece(
        b,
        form,
        "Clothes",
        "Blouse",
        colour,
        partial(level, S, back_low, dirs, front_low, half, long_, low, mid, origins, top),
        partial(sewn, S, apex, apex_x, dirs, front_low, low, mid, origins),
        band=0.007,
        size=(2048, 1408),
        arms=(origins, dirs, long_),
    )
    bpy.data.objects.remove(form)
    neck_on_her(ob, b, cup - 0.03, S)
    press.press_until_clear(
        bra,
        ob,
        rig,
        most=0.004,
        # (cut with room for the brassiere: pressed in as deep as under a mundu, the brassiere pressed her skin, and that folded over itself
        # in the hollow between her breasts and came out)
    )
    press.press_under(b.ob, ob, deep=0.006, through=0.010)
    press.press_until_clear(b.ob, bra, rig, most=0.004)
    press.press_until_clear(b.ob, ob, rig, most=0.010)
    lined(ob)
    print(
        f"WOMEN blouse: from {low - b.co[:, 2].min():.2f} to {S.z - b.co[:, 2].min():.2f} m, neck to {front_low - b.co[:, 2].min():.2f} in "
        f"front and {back_low - b.co[:, 2].min():.2f} behind, sleeves {long_:.2f} m, "
        f"{sum(len(p_.vertices) - 2 for p_ in ob.data.polygons)} triangles"
    )
    return [ob]
