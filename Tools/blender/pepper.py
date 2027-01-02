"""The pepper vine of Idukki on the trunk of any tree, after photographs of the owner's own vines.

How it grows: several old jointed stems climb the trunk from its foot, tied to it, and twist about one another. From them thin side
branches stand out, kneed at every joint; at each joint hangs one leaf with its tip down, and opposite many of the leaves a spike of
berries. Together they make a column about a metre wide, wider low down, with the bare stems showing at the foot.
All of it uses the leaf sheet: four single leaves (PepperLeaves) and, side by side in PepperVine, a whole bunch, a spike and bark.
Three shapes: CLOSE every leaf by itself as high as one looks at it, bunches on cards above; NEAR bunches; FAR a few large bunches.
The pictures in data/pepper_parts.png were cut from the owner's photographs, turned upright and freed of the light of that day.
"""

import math

from mathutils import Vector
from tree_parts import FIELD

CLOSE, NEAR, FAR = "Close", "LOD0", "Far1"
BUNCH, SPIKE, BARK = (0.0, 0.5), (0.5, 0.75), (0.752, 0.998)  # where each lies across the field PepperVine
LEAVES = (0, 0, 0, 1, 1, 1, 2, 2, 3)  # how often each of the four leaves: dark, dark, young, turning yellow
KNEE = 0.085  # metres from one joint of a side branch to the next
LOOKED_AT = 3.4  # metres up to which every leaf is made by itself
BARE = 0.45  # metres of the foot where hardly a leaf hangs
STEMS = {CLOSE: (7, 5), NEAR: (5, 4), FAR: (0, 0)}  # how many stems, and how many sides each has
UP = Vector((0, 0, 1))


def patch(field, across=(0.0, 1.0)):
    """Left, right, bottom and top of a piece of the sheet, drawn in a little so that no neighbour shows."""
    x, y, w, h = FIELD[field]
    e = 0.0008
    return x + w * across[0] + e, x + w * across[1] - e, y + e, y + h - e


def quad(B, corners, uv, normals):
    """Four corners; turned over if its front would look away from the light it is given."""
    if (corners[1] - corners[0]).cross(corners[2] - corners[0]).dot(normals[0]) < 0:
        corners, uv, normals = corners[::-1], uv[::-1], normals[::-1]
    base = len(B.v)
    B.v += corners
    B.f.append(tuple(range(base, base + len(corners))))
    B.mat.append(1)
    B.uv.append(uv)
    B.nrm.append(normals)


def leaf(B, rnd, foot, down, face, long_, light):
    """One leaf, hanging from its foot: folded along its rib, or bent over towards its tip."""
    x0, x1, y0, y1 = patch("PepperLeaves", (rnd.choice(LEAVES) * 0.25, 0))
    x1 = x0 + FIELD["PepperLeaves"][2] * 0.25 - 0.0016
    side = down.cross(face).normalized() * long_ * 0.31
    tip, xm, ym = foot + down * long_, (x0 + x1) / 2, (y0 + y1) / 2
    n = [light] * 4
    if rnd.random() < 0.5:
        lift = face * long_ * 0.09
        quad(B, [foot, tip, tip + side + lift, foot + side + lift], ((xm, y1), (xm, y0), (x1, y0), (x1, y1)), n)
        quad(B, [tip, foot, foot - side + lift, tip - side + lift], ((xm, y0), (xm, y1), (x0, y1), (x0, y0)), n)
        return
    knee = foot + down * long_ * 0.5 + face * long_ * 0.10
    quad(B, [knee - side, knee + side, foot + side, foot - side], ((x0, ym), (x1, ym), (x1, y1), (x0, y1)), n)
    quad(B, [tip - side, tip + side, knee + side, knee - side], ((x0, y0), (x1, y0), (x1, ym), (x0, ym)), n)


def hanging(B, across, top, right, wide, long_, light, out=None):
    """A flat card that hangs from its upper edge, with a piece of PepperVine on it."""
    x0, x1, y0, y1 = patch("PepperVine", across)
    r, d = right * wide / 2, (out or Vector()) - UP * long_
    quad(B, [top - r + d, top + r + d, top + r, top - r], ((x0, y0), (x1, y0), (x1, y1), (x0, y1)), [light] * 4)


def spike(B, rnd, top, long_, light):
    """A spike of berries: two cards crossed."""
    a = rnd.uniform(0, math.pi)
    for turn in (0, math.pi / 2):
        hanging(B, SPIKE, top, Vector((math.cos(a + turn), math.sin(a + turn), 0)), long_ * 0.27, long_, light)


def cane(B, line, radii, sides, green_from=None):
    """A stem with bark from the sheet: the picture is turned back at every ring and half way round, so that it has no seam.
    green_from: from this ring on it is young and green."""
    x0, x1, y0, y1 = patch("PepperVine", BARK)
    base, count = len(B.v), len(line)
    for i, p in enumerate(line):
        t = (line[min(i + 1, count - 1)] - line[max(i - 1, 0)]).normalized()
        r = t.cross(Vector((0.3, 0.9, 0.2))).normalized()
        q = t.cross(r)
        B.v += [p + (r * math.cos(k * 2 * math.pi / sides) + q * math.sin(k * 2 * math.pi / sides)) * radii[i] for k in range(sides)]
    young = patch("PepperLeaves", (0.09, 0.11))
    for i in range(count - 1):
        if green_from is not None and i >= green_from:
            x0, x1, y0, y1 = young[0], young[1], young[2] + 0.055, young[2] + 0.065
        for k in range(sides):
            k1, a = (k + 1) % sides, base + i * sides
            u, w = (x0 + (x1 - x0) * abs(1 - 2 * (j % sides) / sides) for j in (k, k + 1))
            low, high = (y0 + (y1 - y0) * abs((j * 0.25) % 2 - 1) for j in (i, i + 1))
            B.f.append((a + k, a + k1, a + sides + k1, a + sides + k))
            B.mat.append(1)
            B.nrm.append(None)
            B.uv.append(((u, low), (w, low), (w, high), (u, high)))


def stem(B, rnd, number, of, tall, centre, radius, shape):
    """One old stem from the ground up the trunk: thick and knobbly at the foot, where one sees it, plain above among the leaves."""
    a = number * 2 * math.pi / of + rnd.uniform(-0.5, 0.5)
    end, thick = tall * rnd.uniform(0.62, 0.97), rnd.uniform(0.013, 0.024)
    drift, sway, spread = rnd.uniform(-0.45, 0.45), rnd.uniform(0, 6.3), rnd.uniform(0.01, 0.11)
    line, radii, h = [], [], -0.12
    while h < end:
        close = shape == CLOSE and h < 2.6
        off = spread * math.exp(-max(h, 0) / 0.16) + 0.018 * math.sin(h * 2.1 + sway) ** 2
        turn = a + drift * h + 0.30 * math.sin(h * 1.3 + sway)
        mid = Vector((math.cos(turn), math.sin(turn), 0)) * (radius(h) + thick * 0.7 + off)
        r = thick * (1 - 0.55 * max(h, 0) / tall)
        for step, bulge in ((-0.016, 1.0), (0.0, 1.42), (0.016, 1.0)) if close else ((0.0, 1.0),):
            line.append(centre(h) + mid + UP * step)
            radii.append(r * bulge)
        h += rnd.uniform(0.15, 0.24) if close else 0.75 if shape == CLOSE else 1.3
    cane(B, line, radii, STEMS[shape][1])


def reach(h, tall):
    """How far the side branches stand out from the trunk at a height: widest at a third, short at the top."""
    t = h / tall
    return (
        (0.30 + 0.30 * math.sin(math.pi * min(1, 0.22 + t * 0.95))) * min(1.0, 0.55 + h / 1.6) * (1.0 if t < 0.85 else 1 - (t - 0.85) * 2)
    )


def branch(B, rnd, start, out, long_, sparse):
    """A side branch: at every joint it takes a small turn, and there a leaf hangs on its stalk, now on one side, now on the other."""
    side = Vector((-out.y, out.x, 0)) * rnd.choice((1, -1))
    d = (out + side * rnd.uniform(-1.1, 1.1) + UP * rnd.uniform(-0.55, 0.85)).normalized()
    line = [start]
    for j in range(max(2, round(long_ / KNEE))):
        d = (d - UP * 0.10).normalized()
        line.append(line[-1] + (d + side * (0.28 if j % 2 else -0.28)).normalized() * KNEE)
    bends = line[::2] if len(line) > 3 and len(line) % 2 else line
    cane(B, bends, [0.0055 - 0.0035 * j / len(bends) for j in range(len(bends))], 3, max(1, len(bends) // 3))
    for j, p in enumerate(line[1:]):
        if rnd.random() < sparse:
            continue
        away = (out * rnd.uniform(0.2, 0.7) + side * (0.55 if j % 2 else -0.55)).normalized()
        foot = p + away * 0.03
        down = (-UP + away * rnd.uniform(0.15, 0.75)).normalized()
        face = (out + side * rnd.uniform(-0.55, 0.55) + UP * 0.35).normalized()
        face = (face - down * face.dot(down)).normalized()
        light = (face * 0.55 + out * 0.45 + UP * 0.25).normalized()
        leaf(B, rnd, foot, down, face, rnd.uniform(0.13, 0.215), light)
        if rnd.random() < 0.26:
            spike(B, rnd, p - away * 0.015, rnd.uniform(0.08, 0.14), light)
    last = (d - UP * 0.9).normalized()
    face = (out + UP * 0.8 - last * (out + UP * 0.8).dot(last)).normalized()
    leaf(B, rnd, line[-1], last, face, rnd.uniform(0.10, 0.16), (face + out * 0.4).normalized())


def leafy(B, rnd, tall, centre, radius):
    """Every leaf by itself: what one stands beside."""
    top = min(tall, LOOKED_AT)
    count = round(top * (30 + 125 * radius(1.5)))  # more round a thick trunk
    for i in range(count):
        h = BARE + (top - BARE) * ((i + rnd.random()) / count)
        a = i * 2.399963 + rnd.uniform(-0.4, 0.4)
        out = Vector((math.cos(a), math.sin(a), 0))
        branch(B, rnd, centre(h) + out * radius(h), out, reach(h, tall) * (0.32 + 1.0 * rnd.random() ** 1.2), 0.45 if h < 0.9 else 0.06)


def bunches(B, rnd, low, tall, centre, radius, each, wide, round_):
    """Whole bunches on cards: what one drives past. Each leans out at its foot, and the rows lie over one another like tiles."""
    rows = max(2, round((tall - low) / each))
    for i in range(rows):
        for k in range(round_):
            h = low + 0.5 * wide + (tall - low - 0.5 * wide) * (i + 0.5 + rnd.uniform(-0.3, 0.3)) / rows
            a = (k + 0.5 * (i % 2)) * 2 * math.pi / round_ + rnd.uniform(-0.25, 0.25)
            out = Vector((math.cos(a), math.sin(a), 0))
            far = radius(h) + reach(h, tall) * rnd.uniform(0.15, 0.62)
            right = (Vector((-out.y, out.x, 0)) + out * rnd.uniform(-0.5, 0.5)).normalized()
            hanging(
                B, BUNCH, centre(h) + out * far + UP * wide * 0.9, right, wide, wide * 2, (out + UP * 0.3).normalized(), out * wide * 0.22
            )


def vine(B, rnd, tall, centre, radius, shape):
    """The whole vine on a trunk. centre(h) is the middle of the trunk at a height, radius(h) its half thickness."""
    for i in range(STEMS[shape][0]):
        stem(B, rnd, i, STEMS[shape][0], tall, centre, radius, shape)
    if shape == CLOSE:
        leafy(B, rnd, tall, centre, radius)
    if shape == FAR:
        bunches(B, rnd, BARE, tall, centre, radius, 1.0, 0.95, 4)
    elif shape == NEAR or tall > LOOKED_AT + 0.5:
        bunches(B, rnd, BARE if shape == NEAR else LOOKED_AT - 0.3, tall, centre, radius, 0.44, 0.58, 5)
