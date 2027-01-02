"""A clump of cardamom (ഏലം) as it stands on the hills of Idukki, after photographs of many of them.

How it grows: thirty-five to fifty canes rise close together from one foot and lean outwards, the outer ones most, so that the clump is
wider than it is high. Their lower half is bare; above, long narrow leaves stand out to the left and the right and hang over at their
tips. From the foot long thin runners creep out over the ground and up between the canes, and on these hang the pods.
Three shapes: CLOSE every leaf by itself; NEAR every cane, with its leaves on one picture; FAR a few large pictures.
All of it uses one picture of its own, T_Cardamom_Albedo.png, made by make_cardamom_sheet.py.
"""

import math
import random

from mathutils import Vector

CLOSE, NEAR, FAR = "Close", "LOD0", "Far1"
SIDE = 1024
# Left, top, width, height in the picture, in points.
PLACES = {
    "dark": (0, 0, 96, 512),
    "green": (96, 0, 96, 512),
    "young": (192, 0, 96, 512),
    "old": (288, 0, 96, 512),
    "dry": (384, 0, 96, 512),
    "cane": (480, 0, 64, 512),
    "runner": (544, 0, 160, 512),
    "runner2": (704, 0, 160, 512),
    "shoot": (0, 512, 512, 512),
    "shoot2": (512, 512, 512, 512),
}
SHOOT_WIDE, SHOOT_HIGH = 1.12, 1.90  # metres that the picture of a shoot shows
CANES = {CLOSE: 42, NEAR: 42, FAR: 12}
RUNNERS = {CLOSE: 38, NEAR: 20, FAR: 7}
LEAFY_FROM = 0.44  # of a cane's length: below it is bare
UP = Vector((0, 0, 1))


def patch(name):
    """Left, right, bottom, top of a piece of the picture, drawn in a little so that no neighbour shows."""
    x, y, w, h = PLACES[name]
    return (x + 1.5) / SIDE, (x + w - 1.5) / SIDE, 1 - (y + h - 1.5) / SIDE, 1 - (y + 1.5) / SIDE


def face(B, corners, uv, light):
    """A card of four corners; turned over if its front would look away from the light it is given."""
    if (corners[1] - corners[0]).cross(corners[2] - corners[0]).dot(light) < 0:
        corners, uv = corners[::-1], uv[::-1]
    base = len(B.v)
    B.v += corners
    B.f.append(tuple(range(base, base + 4)))
    B.mat.append(1)
    B.uv.append(uv)
    B.nrm.append([light] * 4)


def band(B, line, sides, name, light):
    """A bent card along a line, with a piece of the picture on it from its foot to its tip. sides: half its width at each point."""
    x0, x1, y0, y1 = patch(name)
    n = len(line) - 1
    for i in range(n):
        low, high = (y0 + (y1 - y0) * k / n for k in (i, i + 1))
        p, q = line[i], line[i + 1]
        face(B, [p - sides[i], p + sides[i], q + sides[i + 1], q - sides[i + 1]], ((x0, low), (x1, low), (x1, high), (x0, high)), light)


def leaf(B, rnd, foot, out, side, long_, kind, bends):
    """One leaf: it stands out from the cane, and bends over by its own weight."""
    line, d = [foot], out
    for _ in range(bends):
        line.append(line[-1] + d * long_ / bends)
        d = (d - UP * (0.95 if kind != "young" else 0.5) * 2 / bends * rnd.uniform(0.75, 1.2)).normalized()
    wide = long_ * rnd.uniform(0.078, 0.094)
    top = side.cross(line[-1] - foot).normalized()
    top = top if top.z > 0 else -top
    band(B, line, [side * wide] * (bends + 1), kind, (top + UP * 0.7 + out * 0.25).normalized())


def leaves(B, rnd, line, rank, count, bends, turned=0.0):
    """The leaves of one cane, left and right in turn; the lowest are the oldest, the last one stands up like a spear.
    turned: how far each blade shows its face to one who stands beside it (on a picture that is seen from the side only)."""
    for i in range(count):
        t = i / (count - 1)
        at = (LEAFY_FROM + (1 - LEAFY_FROM) * t) * (len(line) - 1)
        k = min(int(at), len(line) - 2)
        foot, up = line[k].lerp(line[k + 1], at - k), (line[k + 1] - line[k]).normalized()
        way = rank if i % 2 else -rank
        rise = math.radians(20 + 46 * t**1.3 + rnd.uniform(-8, 8)) if t < 1 else math.radians(80)
        out = (way * math.cos(rise) + up * math.sin(rise)).normalized()
        face_ = up.cross(rank).normalized()
        side = (face_ + way * rnd.uniform(-0.25, 0.25) + up * (turned * rnd.uniform(0.6, 1.5) + rnd.uniform(-0.55, 0.55))).normalized()
        side = (side - out * side.dot(out)).normalized()
        long_ = 0.60 * math.sin(math.pi * (0.27 + 0.52 * t)) ** 0.8 * rnd.uniform(0.9, 1.1)
        old = t < 0.25 and rnd.random() < 0.35
        kind = (
            "dry"
            if old and rnd.random() < 0.3
            else "old"
            if old
            else "young"
            if t > 0.82
            else rnd.choice(("dark", "green", "green", "young"))
        )
        leaf(B, rnd, foot, out, side, long_, kind, bends)


def cane(B, line, thick, sides):
    """A cane: round, thicker at its foot."""
    x0, x1, y0, y1 = patch("cane")
    base, n = len(B.v), len(line) - 1
    a = (line[1] - line[0]).normalized()
    r = a.cross(Vector((0.3, 0.9, 0.1))).normalized()
    q = a.cross(r)
    for i, p in enumerate(line):
        half = thick * (1 - 0.55 * i / n)
        B.v += [p + (r * math.cos(k * 2 * math.pi / sides) + q * math.sin(k * 2 * math.pi / sides)) * half for k in range(sides)]
    for i in range(n):
        low, high = (y0 + (y1 - y0) * k / n for k in (i, i + 1))
        for k in range(sides):
            k1, b = (k + 1) % sides, base + i * sides
            u, w = (x0 + (x1 - x0) * abs(1 - 2 * (j % sides) / sides) for j in (k, k + 1))
            B.f.append((b + k, b + k1, b + sides + k1, b + sides + k))
            B.mat.append(1)
            B.nrm.append(None)
            B.uv.append(((u, low), (w, low), (w, high), (u, high)))


def way_of(rnd, number, of, steps):
    """The line of one cane from under the ground to its tip. The first ones stand in the middle and almost straight."""
    t = ((number + 0.5) / of) ** 0.5
    a = number * 2.399963 + rnd.uniform(-0.25, 0.25)
    out = Vector((math.cos(a), math.sin(a), 0))
    long_ = rnd.uniform(2.45, 2.95) * (1 - 0.14 * t) * (1 if rnd.random() > 0.15 else 0.72)
    lean = math.radians(2 + 24 * t**1.3 + rnd.uniform(-4, 4))
    line, d = [out * 0.40 * t - UP * 0.05], out * math.sin(lean) + UP * math.cos(lean)
    for _ in range(steps):
        line.append(line[-1] + d * long_ / steps)
        d = (d + out * (0.03 + 0.085 * t) * 4 / steps).normalized()
    return line, out


def runner(B, rnd, number, of, shape):
    """A thin long runner with the pods on it: most lie over the ground outwards from the foot, some climb between the canes."""
    a = number * 2 * math.pi / of + rnd.uniform(-0.2, 0.2)
    out = Vector((math.cos(a), math.sin(a), 0))
    climbs = number % 3 == 0
    long_ = rnd.uniform(0.45, 0.65) if climbs else rnd.uniform(0.65, 1.0)
    rise = math.radians(rnd.uniform(55, 78) if climbs else rnd.uniform(18, 40))
    steps = 1 if shape == FAR else 2 if shape == NEAR else 4
    line, d = [out * rnd.uniform(0.18, 0.40) + UP * 0.02], out * math.cos(rise) + UP * math.sin(rise)
    for _ in range(steps):
        p = line[-1] + d * long_ / steps
        p.z = max(p.z, 0.035)
        line.append(p)
        d = (
            d - UP * (0.5 if climbs else 1.15) * 2 / steps + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0)) * 0.35 / steps
        ).normalized()
    wide = long_ * 0.155 * (1.5 if shape == FAR else 1)
    across = out.cross(UP).normalized()
    name = "runner" if number % 2 else "runner2"
    light = (UP + out * 0.4).normalized()
    band(B, line, [across * wide] * (steps + 1), name, light)
    if shape != FAR:  # and a second one through it, upright, so that it has a body from every side
        band(B, line, [across.cross(d).normalized() * wide] * (steps + 1), name, light)


def clump(seed, shape):
    """The whole plant."""
    from tree_parts import Builder

    rnd = random.Random(seed)
    B = Builder()
    for i in range(CANES[shape]):
        line, out = way_of(rnd, i, CANES[shape], 4 if shape == CLOSE else 3 if shape == NEAR else 2)
        a = rnd.uniform(0, math.pi)
        rank = Vector((math.cos(a), math.sin(a), 0))
        if shape != FAR:
            cane(B, line, rnd.uniform(0.013, 0.018), 5 if shape == CLOSE else 3)
        if shape == CLOSE:
            leaves(B, rnd, line, rank, rnd.choice((13, 14, 15)), 4)
        else:
            shoot(B, rnd, line, rank, out, shape)
    for i in range(RUNNERS[shape]):
        runner(B, rnd, i, RUNNERS[shape], shape)
    return B


def shoot(B, rnd, line, rank, out, shape):
    """All leaves of a cane on one bent card."""
    top, low = line[-1], line[0].lerp(line[-1], LEAFY_FROM - 0.10)
    along = (top - low).normalized()
    top = top + along * 0.38
    big = (top - low).length / SHOOT_HIGH * (1.45 if shape == FAR else 1.0)
    half = (rank - along * rank.dot(along)).normalized() * SHOOT_WIDE / 2 * big
    points = [low, low.lerp(top, 0.5) + out * 0.03, top]
    if shape == FAR:
        points = [low - UP * 0.2, top]
        band(B, [line[0], low], [half.normalized() * 0.045] * 2, "cane", (UP + out).normalized())
    band(B, points, [half] * len(points), rnd.choice(("shoot", "shoot2")), (UP + out * 0.45).normalized())
