"""What each of the people wears, put together of the pieces in tailoring.py."""

import math

import bmesh
import numpy as np
from cloth_pictures import cloth
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from people_looks import GOLD
from tailoring import drape, ease, finish, outline, sew, wrap
from uniforms import arm, top, torso, wear_police, wear_uniform


def foot_top(b, side, floor):
    """How high the upper side of a foot is at a place: the first skin met from above, below the ankle."""

    mine = [m.startswith(side) and ("Foot" in m or "Toe" in m) for m in b.main]
    faces = [tuple(p.vertices) for p in b.ob.data.polygons if all(mine[i] for i in p.vertices)]
    tree = BVHTree.FromPolygons([Vector(q) for q in b.co], faces)
    lid = b.at(side + "Foot").z + 0.03

    def top(x, y):
        hit = tree.ray_cast(Vector((x, y, lid)), Vector((0, 0, -1)), 0.3)[0]
        return hit.z if hit is not None else floor + 0.004

    return top


def slippers(b, colour, strap):
    """Rubber slippers: a sole cut to the foot and a strap from between the toes to both sides."""
    made = []
    img = cloth("T_rubber", colour)
    img2 = cloth("T_strap", strap)
    for side in ("Left", "Right"):
        pick = np.array([m.startswith(side) and ("Foot" in m or "Toe" in m) for m in b.main]) & (b.co[:, 2] < b.at(side + "Foot").z * 0.45)
        foot = b.co[pick]
        floor = foot[:, 2].min()
        c = foot[:, :2].mean(0)
        ang = np.linspace(0, 2 * math.pi, 28, endpoint=False)
        r = outline(foot, c, ang) + 0.005
        toe = b.at(side + "ToeBase").y
        verts = [(c[0] + math.cos(a) * d, c[1] + math.sin(a) * d, floor + z) for z in (-0.016, 0.001) for a, d in zip(ang, r, strict=False)]
        n = 28
        faces = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        uvs = [[(0.1, 0.5)] * len(f) for f in faces]

        def weigh(y, side=side, toe=toe):
            return {side + "Foot": ease(toe - 0.01, toe + 0.03, y), side + "ToeBase": 1 - ease(toe - 0.01, toe + 0.03, y)}

        made.append(finish("Shoes", verts, faces, uvs, [weigh(v[1]) for v in verts], img, b, False))
        s = 1 if side == "Left" else -1
        front = foot[:, 1].min()
        fork = Vector((c[0] - s * 0.012, front + 0.052, floor + 0.002))
        top = foot_top(b, side, floor)
        for edge in (-1, 1):
            sv, sf = [], []
            end = Vector((c[0] + edge * (abs(foot[:, 0] - c[0]).max() - 0.004), front + 0.150, floor + 0.004))
            # The strap lies on the foot: looked for from above at every place, then evened (point by point it went up and down like a saw).
            way = [(fork.x + (end.x - fork.x) * (i / 8) ** 0.8, fork.y + (end.y - fork.y) * i / 8) for i in range(9)]
            high = [top(x, y) for x, y in way]
            for _ in range(2):
                high = [high[0]] + [max(high[i], (high[i - 1] + high[i + 1]) / 2) for i in range(1, 8)] + [high[8]]
            for _ in range(2):
                high = [high[0]] + [max(high[i], 0.25 * high[i - 1] + 0.5 * high[i] + 0.25 * high[i + 1]) for i in range(1, 8)] + [high[8]]
            line = [(x, y, h + 0.003 if 0 < i < 8 else floor + 0.004) for i, ((x, y), h) in enumerate(zip(way, high, strict=False))]
            for i in range(9):
                x, y, z = line[i]
                d = 0.0065
                sv += [(x - d, y + d * 0.6, z), (x + d, y - d * 0.6, z), (x, y, z + 0.005)]
                if i:
                    o = (i - 1) * 3
                    sf += [(o, o + 3, o + 5, o + 2), (o + 2, o + 5, o + 4, o + 1), (o + 1, o + 4, o + 3, o)]
            made.append(finish("Shoes", sv, sf, [[(0.5, 0.5)] * 4 for _ in sf], [weigh(v[1]) for v in sv], img2, b, False))
    return made


def hide(b, gone):
    """Takes away skin that cloth covers, so that it cannot show through in movement."""
    bm = bmesh.new()
    bm.from_mesh(b.ob.data)
    bm.verts.ensure_lookup_table()
    mw = b.ob.matrix_world
    dead = {v for v in bm.verts if gone(mw @ v.co, b.main[v.index])}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(v in dead for v in f.verts)], context="FACES")
    bm.to_mesh(b.ob.data)
    bm.free()


def island(ob, upper):
    """Keeps the shirt (upper) or the trousers of a MakeHuman suit, whose two halves are separate pieces of one mesh."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    left = set(bm.verts)
    pieces = []
    while left:
        stack = [left.pop()]
        piece = set(stack)
        while stack:
            for e in stack.pop().link_edges:
                for v in e.verts:
                    if v in left:
                        left.discard(v)
                        piece.add(v)
                        stack.append(v)
        pieces.append(piece)
    mw = ob.matrix_world

    def mid(p):
        return sum((mw @ v.co).z for v in p) / len(p)

    split = (max(mid(p) for p in pieces) + min(mid(p) for p in pieces)) / 2
    print("PEOPLE pieces", [(len(p), round(mid(p), 2)) for p in pieces][:8])
    bmesh.ops.delete(bm, geom=[v for p in pieces if (mid(p) > split) != upper for v in p], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def wear_saree(what, b, p, made, T, elbow, hidden, shoulder, image):
    if what == "saree":
        blouse = cloth("T_blouse", p["blouse"], [(0.0, 0.02, GOLD)])
        made.append(top(T, b, elbow, hidden, shoulder, "Clothes", blouse, b.at("Spine1").z + 0.035, 0.62, 0.055, 0.006))
        made.append(
            wrap(
                b,
                "Clothes",
                image,
                b.waist + 0.0,
                0.035,
                off=0.013,
                fall=0.05,
                folds=(8, 0.010),
                pleat=0.030,
                seed=8,
                flare=0.02,
                legs=0.92,
            )
        )
        w = b.waist
        hidden.append(lambda c, m, w=w: not arm(m) and 0.15 < c.z < w - 0.05)
        # From the right hip across the chest to the left shoulder, then down the back.
        spine = b.at("Spine1").y
        a0, a1 = Vector((-shoulder.x * 0.95, 0, b.waist - 0.03)), Vector((shoulder.x * 0.60, 0, b.neck - 0.015))
        along = (a1 - a0).normalized()
        across = Vector((-along.z, 0, along.x))
        half = 0.105
        made.append(
            sew(
                b,
                "Clothes",
                image,
                lambda c, m, spine=spine, a0=a0, across=across, half=half: (
                    torso(m)
                    and not m.startswith(("LeftUpLeg", "RightUpLeg"))
                    and c.y < spine + 0.09
                    and abs((c - a0).dot(across)) < half + 0.06
                    and c.z > b.waist - 0.14
                ),
                0.017,
                12,
                [
                    (a0 + across * half, across),
                    (a0 - across * half, -across),
                    ((0, 0, b.waist - 0.04), (0, 0, -1)),
                    ((0, spine + 0.02, 0), (0, 1, 0)),
                ],
                low=b.waist - 0.05,
                high=b.neck + 0.08,
            )
        )
        made.append(
            drape(b, "Clothes", image, shoulder.x * 0.40, shoulder.x * 0.95, b.neck - 0.09, b.hip - 0.22, off=0.019, end_behind=True)
        )


def wear_churidar(what, p, made, b, T, elbow, hidden, shoulder, image):
    if what == "churidar":  # (the legs are sewn up to the hip: they are seen through the kameez's open side seams)
        second = cloth("T_second", p["second"])
        made.append(
            sew(
                b,
                "Clothes",
                second,
                lambda c, m: m.startswith(("LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg")) and 0.05 < c.z < b.hip + 0.02,
                0.012,
                5,
                [((0, 0, 0.075), (0, 0, -1))],
            )
        )
        made.append(top(T, b, elbow, hidden, shoulder, "Clothes", image, b.waist - 0.02, 0.95, 0.045, 0.010, 0.004))
        made.append(
            wrap(
                b,
                "Clothes",
                image,
                b.waist + 0.03,
                b.knee - 0.02,
                off=0.016,
                fall=0.02,
                folds=(6, 0.010),
                seed=4,
                flare=0.12,
                legs=0.72,
            )
        )
        hidden.append(lambda c, m: not arm(m) and 0.12 < c.z < b.waist)
        shawl = cloth("T_drape", p["second"], [(0.0, 0.03, GOLD), (0.97, 0.03, GOLD)])
        made.append(drape(b, "Clothes", shawl, shoulder.x * 0.42, shoulder.x * 0.88, b.waist + 0.01, b.hip - 0.10, off=0.028))


def put_on(what, b, made, image, hidden, p, T, shoulder, elbow):
    if what in ("mundu", "lungi"):
        shirt = bool(p.get("suit") or p.get("tee"))
        made.append(
            wrap(
                b,
                "Clothes",
                image,
                b.waist + (-0.05 if shirt else 0.015),
                0.075 * T / 1.7 if what == "mundu" else 0.13,
                off=0.004 if shirt else 0.012,
                fall=0.07,
                folds=(7, 0.009),
                pleat=0.012,
                seed=3,
                legs=0.93,
            )
        )
        w = b.waist
        hidden.append(lambda c, m, w=w: not arm(m) and 0.17 < c.z < w - 0.05)
        if not shirt:
            made.append(
                wrap(b, "Clothes", image, b.waist + 0.032, b.waist - 0.055, off=0.018, folds=(5, 0.004), rows=5, seed=5)
            )  # rolled over at the waist
    if what == "towel":  # the thorthu over the left shoulder
        t = cloth(
            "T_towel",
            (0.94, 0.92, 0.86),
            [(0.0, 0.03, (0.70, 0.16, 0.14)), (0.045, 0.006, (0.70, 0.16, 0.14)), (0.97, 0.03, (0.70, 0.16, 0.14))],
        )
        made.append(
            drape(b, "Clothes", t, shoulder.x * 0.42, shoulder.x * 0.84, b.at("Spine1").z - 0.02, b.at("Spine1").z - 0.10, off=0.012)
        )
    if what == "blouse":  # the blouse alone: her saree is then laid on her as one cloth (womens_wear.py)
        blouse = cloth("T_blouse", p["blouse"], [(0.0, 0.02, GOLD)])
        made.append(top(T, b, elbow, hidden, shoulder, "Clothes", blouse, b.at("Spine1").z + 0.035, 0.62, 0.055, 0.006))
    wear_saree(what, b, p, made, T, elbow, hidden, shoulder, image)
    wear_churidar(what, p, made, b, T, elbow, hidden, shoulder, image)
    if what == "nightie":
        made.append(top(T, b, elbow, hidden, shoulder, "Clothes", image, b.at("Spine1").z, 0.70, 0.04, 0.012, 0.010, 9))
        made.append(
            wrap(
                b,
                "Clothes",
                image,
                b.at("Spine2").z - 0.02,
                0.09,
                off=0.024,
                fall=0.015,
                folds=(8, 0.016),
                seed=6,
                flare=0.07,
                legs=0.70,
                chest=True,
            )
        )
        hidden.append(lambda c, m: not arm(m) and 0.17 < c.z < b.at("Spine2").z - 0.05)
    wear_uniform(what, b, p, made, T, elbow, hidden, shoulder, image)
    wear_police(what, b, made)


def dress(b, p):
    """Makes the clothes; returns them and the rule for skin that they hide."""
    ground, border, pattern = p["cloth"]
    image = cloth("T_cloth", ground, border, pattern, seed=len(p["hair"]) * 7 + int(p["age"] * 100))
    made, hidden = [], []
    T = b.top
    shoulder, elbow = b.at("LeftArm"), b.at("LeftForeArm")

    if p.get("tee"):
        made.append(
            top(
                T,
                b,
                elbow,
                hidden,
                shoulder,
                "Clothes",
                cloth("T_tee", p["tee"], [(0.0, 0.012, tuple(c * 0.7 for c in p["tee"]))]),
                b.waist - 0.11,
                0.66,
                0.03,
                0.016,
                0.004,
            )
        )
    for what in p["wear"]:
        put_on(what, b, made, image, hidden, p, T, shoulder, elbow)
    return made, hidden
