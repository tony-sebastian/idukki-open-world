"""Uniforms of the school and the police, and the sewn top they and others have."""

import math

import bmesh
import numpy as np
from cloth_pictures import cloth
from mathutils import Vector
from tailoring import ease, finish, outline, sew, wrap


def arm(m):
    return "Arm" in m or "Hand" in m


def torso(m):
    return m.startswith(("Spine", "Hips", "LeftShoulder", "RightShoulder", "LeftUpLeg", "RightUpLeg", "Neck"))


def sleeve(elbow, shoulder, length):  # trims both sleeves square to the arm
    out = []
    for s in (1, -1):
        d = Vector((s * (elbow.x - shoulder.x), elbow.y - shoulder.y, elbow.z - shoulder.z))
        out.append((Vector((s * shoulder.x, shoulder.y, shoulder.z)) + d * length, d.normalized()))
    return out


def top(T, b, elbow, hidden, shoulder, name, img, low, sleeves, neck, off=0.010, puff=0.0, smooth=6):
    def inside(c, m):
        if m in ("LeftArm", "RightArm"):
            return True
        if arm(m):
            return False
        return torso(m) and c.z > low - 0.11 and c.z < b.neck + 0.03 - neck * ease(0.12, 0.0, abs(c.x)) * (1.0 if c.y < 0.02 else 0.35)

    ob = sew(b, name, img, inside, off, smooth, [((0, 0, low), (0, 0, -1))], low=low, high=b.neck, puff=puff)
    arms = sleeve(elbow, shoulder, sleeves)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    inv = ob.matrix_world.inverted()
    for (pt, no), s in zip(arms, (1, -1), strict=False):

        def on_arm(c, s=s):
            return (
                c.z > elbow.z - 0.05
                and c.x * s > shoulder.x + (shoulder.z - c.z) * (elbow.x - shoulder.x) / (shoulder.z - elbow.z) - 0.036 * T
            )

        geom = [f for f in bm.faces if on_arm(ob.matrix_world @ f.calc_center_median())]
        geom += list({v for f in geom for v in f.verts}) + list({e for f in geom for e in f.edges})
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=inv @ pt, plane_no=(inv.to_3x3() @ no).normalized(), clear_outer=True)
    bm.to_mesh(ob.data)
    bm.free()
    behind = b.at("Spine2").y + 0.02  # behind this she is seen from the back, where a top reaches up to the neck
    # The arm under a sleeve, to a centimetre short of the sleeve's end: on the library's body it came through the cloth along its
    # underside, and with the arm hanging at the sleeve's end too.
    hidden.append(
        lambda c, m, cut=arms: m in ("LeftArm", "RightArm") and (c - cut[0 if c.x > 0 else 1][0]).dot(cut[0 if c.x > 0 else 1][1]) < -0.01
    )
    hidden.append(
        lambda c, m: (
            (torso(m) or m in ("LeftArm", "RightArm"))
            and low + 0.015 < c.z < (b.neck - 0.015 if c.y > behind else b.neck - neck - 0.05)
            and abs(c.x) < shoulder.x * 0.95
        )
    )
    return ob  # also what the upper arm's bone holds of the back (the library's body: its shoulder blades came through the cloth)


def wear_uniform(what, b, p, made, T, elbow, hidden, shoulder, image):
    if what.startswith("uniform"):
        second = cloth("T_second", p["second"])
        made.append(
            top(
                T,
                b,
                elbow,
                hidden,
                shoulder,
                "Clothes",
                image,
                b.waist - (0.12 if what.endswith("boy") else 0.02),
                0.62,
                0.02,
                0.014,
                0.004,
            )
        )
        knee = b.knee
        if what.endswith("boy"):
            made.append(
                wrap(b, "Clothes", second, b.waist - 0.01, b.hip - 0.07, off=0.005, fall=0.02, folds=(3, 0.0), rows=8, seed=7, legs=0.8)
            )  # the seat of the trousers
        if what.endswith("boy"):
            made.append(
                sew(
                    b,
                    "Clothes",
                    second,
                    lambda c, m: m.startswith(("LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "Hips", "Spine")) and 0.05 < c.z < b.waist,
                    0.009,
                    7,
                    [((0, 0, 0.07), (0, 0, -1))],
                )
            )
            hidden.append(lambda c, m: not arm(m) and 0.12 < c.z < b.waist - 0.02)
        else:
            made.append(
                wrap(
                    b,
                    "Clothes",
                    second,
                    b.waist + 0.03,
                    knee - 0.02,
                    off=0.016,
                    fall=0.0,
                    folds=(16, 0.013),
                    seed=9,
                    flare=0.22,
                    legs=0.6,
                )
            )
            hidden.append(lambda c, m, knee=knee: not arm(m) and knee + 0.03 < c.z < b.waist - 0.02)


def dye(made, ob, v):
    for loop in ob.data.uv_layers.active.data:
        loop.uv = (0.3 + (loop.uv[0] % 1) * 0.2, v)
    made.append(ob)


def block(b, made, kit, x0, x1, y0, y1, z0, z1, colour, bone):
    v = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    f = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    dye(made, finish("Clothes", v, f, [[(0, 0), (1, 0), (1, 1), (0, 1)]] * 6, [{bone: 1.0}] * 8, kit, b, False), colour)


def shell(b, made, kit, round_brow, levels, colour):  # (height, wider by)
    c, brow, ang, r = round_brow
    v, u = [], []
    for h, wide in levels:
        v += [
            (
                c[0] + math.cos(a) * max(0.0, q + wide),
                c[1] + math.sin(a) * max(0.0, q + wide),
                brow + h + (0.014 * -math.sin(a) if h > 0.05 else 0.0),
            )
            for a, q in zip(ang, r, strict=False)
        ]
    f = [
        (k * 40 + i, k * 40 + (i + 1) % 40, (k + 1) * 40 + (i + 1) % 40, (k + 1) * 40 + i)
        for k in range(len(levels) - 1)
        for i in range(40)
    ]
    u = [[(0, 0), (0.1, 0), (0.1, 0.1), (0, 0.1)]] * len(f)
    dye(made, finish("Clothes", v, f, u, [{"Head": 1.0}] * len(v), kit, b), colour)


def police_cap(b, made, band, khaki, black, kit, brass):
    # The cap: a band round the brow, a crown wider than the head, a peak in front. All of it belongs to the head.
    head = b.co[b.head]
    highest = head[:, 2].max()
    brow = highest - 0.078
    ring = head[np.abs(head[:, 2] - brow) < 0.02]
    c = np.array([(ring[:, 0].min() + ring[:, 0].max()) / 2, (ring[:, 1].min() + ring[:, 1].max()) / 2])
    ang = np.linspace(0, 2 * math.pi, 40, endpoint=False)
    r = outline(ring, c, ang) + 0.014

    shell(b, made, kit, (c, brow, ang, r), [(-0.004, 0.0), (0.034, 0.002)], band)
    shell(
        b,
        made,
        kit,
        (c, brow, ang, r),
        [(0.034, 0.002), (0.060, 0.022), (0.074, 0.028), (0.086, 0.021), (0.096, -0.015), (0.104, -0.06), (0.106, -0.2)],
        khaki,
    )
    v, f = [], []
    front_ = list(np.linspace(math.pi * 1.5 - 1.05, math.pi * 1.5 + 1.05, 15))
    for a in front_:
        q = float(np.interp(a % (2 * math.pi), np.append(ang, 2 * math.pi), np.append(r, r[0])))
        reach = 0.052 * math.cos((a - math.pi * 1.5) / 1.05 * math.pi / 2) ** 0.7
        for d, h in ((-0.002, 0.004), (reach, -0.020 * reach / 0.052), (reach, -0.020 * reach / 0.052 - 0.004), (-0.002, -0.002)):
            v.append((c[0] + math.cos(a) * (q + d), c[1] + math.sin(a) * (q + d), brow + h))
    for i in range(14):
        f += [(i * 4 + k, i * 4 + 4 + k, i * 4 + 4 + (k + 1) % 4, i * 4 + (k + 1) % 4) for k in range(4)]
    dye(made, finish("Clothes", v, f, [[(0, 0), (0.1, 0), (0.1, 0.1), (0, 0.1)]] * len(f), [{"Head": 1.0}] * len(v), kit, b), black)
    block(
        b,
        made,
        kit,
        c[0] - 0.014,
        c[0] + 0.014,
        c[1] - float(r[30]) - 0.012,
        c[1] - float(r[30]) + 0.004,
        brow + 0.012,
        brow + 0.040,
        brass,
        "Head",
    )


def wear_police(what, b, made):
    if what == "police":
        kit = cloth(
            "T_kit",
            (0.58, 0.47, 0.29),
            [
                (0.0, 0.2, (0.20, 0.10, 0.05)),
                (0.2, 0.2, (0.80, 0.62, 0.24)),
                (0.4, 0.2, (0.07, 0.10, 0.26)),
                (0.6, 0.2, (0.05, 0.05, 0.06)),
            ],
        )
        _leather, brass, band, black, khaki = (
            0.1,
            0.3,
            0.5,
            0.7,
            0.9,
        )  # one picture for all of it: each thing takes its colour from one height

        for s in (1, -1):
            p1 = b.at("LeftArm")
            near = b.co[(np.abs(b.co[:, 0] - s * p1.x * 0.66) < 0.02) & (b.co[:, 2] > p1.z - 0.06) & ~b.head]
            k = near[np.argmax(near[:, 2])]
            block(
                b, made, kit, k[0] - 0.030, k[0] + 0.030, k[1] - 0.020, k[1] + 0.020, k[2] + 0.008, k[2] + 0.019, band, "Spine2"
            )  # shoulder straps
        police_cap(b, made, band, khaki, black, kit, brass)
