"""The leaves of the trees and shrubs of Idukki: one picture sheet, on which every field is a whole spray (a branch end with its leaves), a
frond or a vine, not a single leaf.

Run:  blender -b -P Tools/blender/make_leaf_sheet.py -- <output folder> [preview.png]
Writes T_Leaves_Idukki_Albedo.png (4096 x 4096, with transparency) and leaves.json (where each field is: left, bottom, width, height).
make_trees.py puts the fields on cards.
Every leaf here is modelled with its own outline, midrib and fold, and laid out as it grows on that kind; the picture is taken from above.
Sizes and shapes follow the species, from common botanical knowledge.
"""

import json
import math
import os
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

OUT, *REST = sys.argv[sys.argv.index("--") + 1 :]
PI = math.pi
rnd = random.Random(1)
N, UNIT, SS = 4096, 512, 2
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


class Spray:
    """Drawn in a field 1 wide and h high, the cut end of the branch at (0, 0), growing towards +Y. z is only which leaf lies over which,
    and how light it is."""

    def __init__(self):
        self.v, self.f, self.c = [], [], []

    def poly(self, pts, colour):
        i = len(self.v)
        self.v += [tuple(p) for p in pts]
        self.f.append(tuple(range(i, i + len(pts))))
        self.c.append(colour)

    def stem(self, a, b, w, colour=(0.23, 0.17, 0.10), z=0.0):
        d = Vector((b[0] - a[0], b[1] - a[1])).normalized()
        n = Vector((-d.y, d.x))
        self.poly(
            [
                (a[0] + n.x * w, a[1] + n.y * w, z),
                (a[0] - n.x * w, a[1] - n.y * w, z),
                (b[0] - n.x * w * 0.6, b[1] - n.y * w * 0.6, z),
                (b[0] + n.x * w * 0.6, b[1] + n.y * w * 0.6, z),
            ],
            colour,
        )

    def leaf(self, at, angle, length, width, colour, z, shape="oval", bend=0.0, vein=(1.25, 1.22, 1.0), tip=0.0):
        """angle: 90 is straight up. The two halves catch the light differently, the rib is pale."""
        n = 7
        a = math.radians(angle)
        pts, dirs, p = [], [], Vector(at)
        for i in range(n + 1):
            t = i / n
            d = a + math.radians(bend) * t
            dirs.append(Vector((-math.sin(d), math.cos(d))))
            pts.append(p.copy())
            p = p + Vector((math.cos(d), math.sin(d))) * length / n
        prof = {
            "oval": lambda t: math.sin(PI * t**0.85) ** 0.8,
            "lance": lambda t: math.sin(PI * t**0.7) ** 0.9,
            "obovate": lambda t: math.sin(PI * t**1.45) ** 0.8,
            "round": lambda t: math.sin(PI * t**0.8) ** 0.55,
            "heart": lambda t: (1 - t) ** 0.8 * min(1, t * 9) * 1.35,
            "strap": lambda t: min(1, t * 6) * (1 - t**5) ** 0.8,
            "fish": lambda t: t**0.9 * (1.0 if t < 0.97 else 0.8),
            "rhomb": lambda t: min(t / 0.35, (1 - t) / 0.65) if t > 0 else 0,
        }[shape]
        w = [max(0.0, prof(i / n)) * width * 0.5 for i in range(n + 1)]
        light = rnd.uniform(0.86, 1.12)
        side = 1 if math.cos(a) > 0 else -1
        for s in (1, -1):
            k = light * (1.10 if s * side > 0 else 0.84)
            q = [(*(pts[i] + dirs[i] * w[i] * s), z) for i in range(n + 1)]
            for i in range(n):
                e = k * (0.90 + 0.16 * i / n)
                self.poly(
                    [(*pts[i], z + 0.0004), (*pts[i + 1], z + 0.0004), q[i + 1], q[i]]
                    if s > 0
                    else [q[i], q[i + 1], (*pts[i + 1], z + 0.0004), (*pts[i], z + 0.0004)],
                    tuple(c * e for c in colour),
                )
        r = max(0.0012, width * 0.025)
        [
            self.poly(
                [
                    (*(pts[i] + dirs[i] * r), z + 0.001),
                    (*(pts[i] - dirs[i] * r), z + 0.001),
                    (*(pts[i + 1] - dirs[i + 1] * r * 0.6), z + 0.001),
                    (*(pts[i + 1] + dirs[i + 1] * r * 0.6), z + 0.001),
                ],
                tuple(min(1, c * light * v + 0.03) for c, v in zip(colour, vein, strict=False)),
            )
            for i in range(n)
        ]
        return pts[-1]


FINE = 0.62  # how large a leaf is beside its spray: a spray is some 1.6 m of branch


def hue(base, spread=0.10):
    k = rnd.uniform(1 - spread, 1 + spread)
    return (base[0] * k * rnd.uniform(0.9, 1.15), base[1] * k, base[2] * k * rnd.uniform(0.85, 1.1))


def deep(i, n):
    return 0.30 + 0.70 * i / max(1, n - 1)  # what lies underneath is in shade


def dim(c, k):
    return tuple(x * k for x in c)


def twigs(s, count, reach, spread=(28, 62), top=0.80, w=0.0075):
    """A branch with side twigs left and right. Returns the points along them where leaves sit: (x, y, direction, how far out)."""
    s.stem((0, 0), (rnd.uniform(-0.02, 0.02), top), w)
    spots = []
    for k in range(count):
        t = 0.10 + 0.84 * k / count
        side = 1 if k % 2 else -1
        a = 90 - side * rnd.uniform(*spread)
        L = reach * (1.05 - 0.55 * t) * rnd.uniform(0.85, 1.1)
        a0 = (0, t * top)
        m = (a0[0] + math.cos(math.radians(a)) * L, a0[1] + math.sin(math.radians(a)) * L)
        s.stem(a0, m, w * 0.5)
        for j in range(9):
            u = 0.16 + 0.84 * j / 8
            spots.append((a0[0] + (m[0] - a0[0]) * u, a0[1] + (m[1] - a0[1]) * u, a, u))
    spots.extend((0, top * (0.15 + 0.85 * j / 10), 90, j / 10) for j in range(11))
    return spots


def leafy(
    colour, size, width, shape="oval", count=9, reach=0.40, open_=(30, 75), per=2, bend=0, droop=0, young=None, spread=(28, 62), h=0.80
):
    def draw():
        s = Spray()
        spots = twigs(s, count, reach, spread, h)
        rnd.shuffle(spots)
        n = len(spots) * per
        i = 0
        for x, y, a, u in spots:
            for side in (1, -1) if per == 2 else (rnd.choice((1, -1)),):
                L = rnd.uniform(*size) * FINE
                c = young if young and u > 0.85 and rnd.random() < 0.45 else colour
                s.leaf(
                    (x, y),
                    a + side * rnd.uniform(*open_) - (droop if math.cos(math.radians(a)) > 0 else -droop),
                    L,
                    L * width,
                    dim(hue(c), deep(i, n)),
                    0.01 + i * 0.002,
                    shape,
                    bend * side,
                )
                i += 1
        return s

    return draw


def rosettes(colour, size, width, shape, count, leaves, reach=0.40, young=None, droop=0, colour2=None):
    """Leaves in whorls at the ends of the twigs: mango, jack, teak."""

    def draw():
        s = Spray()
        ends = [(x, y, a) for x, y, a, u in twigs(s, count, reach) if u > 0.97 or (u > 0.3 and rnd.random() < 0.42)]
        rnd.shuffle(ends)
        i, _n = 0, len(ends) * leaves
        for e, (x, y, a) in enumerate(ends):
            c = young if young and rnd.random() < 0.09 else colour
            for k in range(leaves):
                L = rnd.uniform(*size) * FINE
                s.leaf(
                    (x, y),
                    a + (k - (leaves - 1) / 2) * 300 / leaves + rnd.uniform(-9, 9),
                    L,
                    L * width,
                    dim(hue(c), 0.5 + 0.5 * e / max(1, len(ends) - 1) * (0.8 + 0.2 * k / leaves)),
                    0.01 + i * 0.002,
                    shape,
                    rnd.uniform(-14, 14),
                )
                i += 1
        return s

    return draw


def pinnate(colour, pairs, leaflet, width, shape="lance", count=7, L=(0.30, 0.42), droop=8, top=0.8, flowers=None, twice=False, reach=0.26):
    """Feather leaves: neem and red cedar; with twice, the fern-fine ones of gulmohar and jacaranda."""

    def draw():
        s = Spray()
        spots = [q for q in twigs(s, count, reach, h if False else (30, 60), top) if q[3] > 0.3]
        rnd.shuffle(spots)
        spots = spots[: count * 4]
        n = len(spots)
        for e, (x, y, a, _u) in enumerate(spots):
            side = rnd.choice((1, -1))
            a2 = a + side * rnd.uniform(15, 65)
            length = rnd.uniform(*L)
            k0 = deep(e, n)
            p = Vector((x, y))
            step = length / pairs
            d = math.radians(a2)
            for j in range(pairs):
                d -= math.radians(droop / pairs) * (1 if math.cos(d) > 0 else -1)
                q = p + Vector((math.cos(d), math.sin(d))) * step
                s.stem(p, q, 0.0018, dim((0.42, 0.46, 0.20), k0), 0.01 + e * 0.02)
                size = leaflet * math.sin(PI * (0.18 + 0.74 * j / pairs)) ** 0.6
                for sd in (1, -1):
                    if twice:
                        m, dd = q.copy(), d + sd * math.radians(62)
                        for _ in range(6):
                            r = m + Vector((math.cos(dd), math.sin(dd))) * size / 6
                            [
                                s.leaf(
                                    m, math.degrees(dd) + w * 60, size * 0.20, size * 0.085, dim(hue(colour), k0), 0.012 + e * 0.02, "oval"
                                )
                                for w in (1, -1)
                            ]
                            m = r
                    else:
                        s.leaf(
                            q,
                            math.degrees(d) + sd * rnd.uniform(48, 66),
                            size,
                            size * width,
                            dim(hue(colour), k0),
                            0.012 + e * 0.02 + j * 0.0005,
                            shape,
                            -sd * 10,
                        )
                p = q
        if flowers:
            flowers(s, spots, n)
        return s

    return draw


def three(colour, size, width, shape="rhomb", count=8, reach=0.38, flowers=None, h=0.8, keep=0.75):
    """Leaves of three: murikku and rubber."""

    def draw():
        s = Spray()
        spots = [q for q in twigs(s, count, reach, (30, 60), h) if q[3] > 0.15 and rnd.random() < keep]
        rnd.shuffle(spots)
        n = len(spots)
        for i, (x, y, a, _u) in enumerate(spots):
            a2 = a + rnd.choice((1, -1)) * rnd.uniform(20, 70)
            length = rnd.uniform(*size) * FINE
            q = (x + math.cos(math.radians(a2)) * length * 0.55, y + math.sin(math.radians(a2)) * length * 0.55)
            s.stem((x, y), q, 0.002, dim((0.40, 0.44, 0.20), deep(i, n)), 0.01 + i * 0.006)
            for k in (1, -1, 0):
                s.leaf(
                    q,
                    a2 + k * 72,
                    length * (1 if k == 0 else 0.88),
                    length * width,
                    dim(hue(colour), deep(i, n)),
                    0.012 + i * 0.006 + (0.002 if k == 0 else 0),
                    shape,
                )
        if flowers:
            flowers(s, spots, n)
        return s

    return draw


def bloom(colour, centre, size, petals=5, per=5, share=0.55, ends=0.0, hang=0):
    def draw(s, spots, n):
        for x, y, _a, u in spots:
            if u < ends or rnd.random() > share:
                continue
            for k in range(per):
                b = (x + rnd.gauss(0, 0.034), y + rnd.gauss(0, 0.034) - hang * k / per)
                t = rnd.uniform(0, 360)
                z = 0.8 + rnd.random() * 0.1
                length = size * rnd.uniform(0.8, 1.2)
                c = hue(colour, 0.14)
                [
                    s.leaf(b, t + j * 360 / petals, length, length * 0.62, c, z + j * 0.0003, "obovate", 0, (1.1, 1.05, 1.0))
                    for j in range(petals)
                ]
                s.leaf(b, t, length * 0.3, length * 0.3, centre, z + 0.004, "round")

    return draw


def feathery(colour, back):  # silver oak: fern-like leaves, silver beneath
    def draw():
        s = Spray()
        spots = [q for q in twigs(s, 8, 0.34, (26, 55), 0.82) if q[3] > 0.2]
        rnd.shuffle(spots)
        n = len(spots)
        for i, (x, y, a, _u) in enumerate(spots):
            a2 = a + rnd.choice((1, -1)) * rnd.uniform(15, 60)
            length = rnd.uniform(0.20, 0.29)
            c = back if rnd.random() < 0.30 else colour
            d = math.radians(a2)
            p = Vector((x, y))
            for j in range(9):
                q = p + Vector((math.cos(d), math.sin(d))) * length / 9
                s.stem(p, q, 0.002, dim(c, deep(i, n)), 0.01 + i * 0.01)
                m = length * 0.34 * math.sin(PI * (0.14 + 0.8 * j / 9))
                for sd in (1, -1):
                    e = s.leaf(q, a2 + sd * 48, m, m * 0.16, dim(hue(c), deep(i, n)), 0.012 + i * 0.01, "lance", -sd * 12)
                    s.leaf(q + (e - q) * 0.45, a2 + sd * 20, m * 0.5, m * 0.10, dim(hue(c), deep(i, n)), 0.012 + i * 0.01, "lance")
                p = q
        return s

    return draw


def bamboo():
    s = Spray()
    spots = twigs(s, 9, 0.42, (24, 60), 0.84, 0.005)
    rnd.shuffle(spots)
    n = len(spots) * 2
    for i in range(n):
        x, y, a, _u = spots[i // 2]
        s.leaf(
            (x, y),
            a + rnd.uniform(-55, 55) - 22 * (1 if math.cos(math.radians(a)) > 0 else -1),
            rnd.uniform(0.13, 0.22),
            rnd.uniform(0.016, 0.024),
            dim(hue((0.30, 0.44, 0.13), 0.16), deep(i, n)),
            0.01 + i * 0.002,
            "lance",
            rnd.uniform(-20, 20),
        )
    return s


def frond(colour, count, leaflet, width, h, droop, thick=0.011, stiff=1.0):  # palm fronds: long narrow fields
    def draw():
        s = Spray()
        L = h * 0.97
        s.stem((0, 0), (0, L), thick, (0.42, 0.46, 0.18), 0.5)
        for i in range(count):
            t = 0.10 + 0.895 * i / count
            length = leaflet * math.sin(PI * (0.16 + 0.80 * t)) ** 0.55
            y = t * L
            for sd in (1, -1):
                a = 90 - sd * (66 - 40 * t**2.2) * stiff + rnd.uniform(-4, 4)
                s.leaf(
                    (sd * 0.003, y),
                    a,
                    length * rnd.uniform(0.93, 1.05),
                    width,
                    dim(hue(colour, 0.13), 0.74 + 0.26 * (sd * 0.5 + 0.5)),
                    0.1 + i * 0.001 + sd * 0.0003,
                    "strap",
                    -sd * droop,
                    (1.3, 1.25, 1.1),
                )
        return s

    return draw


def fishtail():
    s = Spray()
    h = 2.0
    s.stem((0, 0), (0, h * 0.95), 0.011, (0.34, 0.40, 0.15), 0.4)
    for i in range(11):
        t = 0.12 + 0.82 * i / 11
        length = 0.50 * math.sin(PI * (0.2 + 0.72 * t))
        y = t * h * 0.95
        for sd in (1, -1):
            a = 90 - sd * rnd.uniform(46, 58)
            p = Vector((0, y))
            d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a))))
            s.stem(p, p + d * length, 0.004, (0.34, 0.42, 0.15), 0.2 + i * 0.01)
            for j in range(6):
                q = p + d * length * (0.2 + 0.8 * j / 5)
                for w in (1, -1):
                    s.leaf(
                        q,
                        a + w * rnd.uniform(24, 46),
                        0.125,
                        0.085,
                        dim(hue((0.13, 0.30, 0.07), 0.12), rnd.uniform(0.75, 1.05)),
                        0.21 + i * 0.01 + j * 0.001,
                        "fish",
                        0,
                        (1.15, 1.15, 1.1),
                    )
    return s


def vine():  # pepper on a trunk: heart leaves lying over one another like tiles, green strings of berries
    s = Spray()
    spots = [(rnd.uniform(-0.40, 0.40), rnd.uniform(0.0, 0.93)) for _ in range(150)]
    spots.sort(key=lambda p: -p[1])
    for i, (x, y) in enumerate(spots):
        s.leaf(
            (x, y + 0.07),
            rnd.uniform(-130, -50),
            rnd.uniform(0.11, 0.15),
            rnd.uniform(0.085, 0.11),
            dim(hue((0.12, 0.29, 0.08), 0.16), 0.6 + 0.4 * rnd.random()),
            0.01 + i * 0.002,
            "heart",
        )
        if rnd.random() < 0.16:
            [
                s.leaf(
                    (x + 0.02 + rnd.uniform(-0.004, 0.004), y + 0.02 - k * 0.009),
                    0,
                    0.011,
                    0.011,
                    hue((0.30, 0.42, 0.10)),
                    0.5 + i * 0.001,
                    "round",
                )
                for k in range(9)
            ]
    return s


def cannabis():  # hands of narrow leaflets, and pale heads at the tips
    s = Spray()
    spots = [q for q in twigs(s, 8, 0.36, (30, 58), 0.86) if rnd.random() < 0.5]
    rnd.shuffle(spots)
    n = len(spots)
    for i, (x, y, a, u) in enumerate(spots):
        a2 = a + rnd.choice((1, -1)) * rnd.uniform(10, 55)
        length = rnd.uniform(0.11, 0.17)
        for k in (3, -3, 2, -2, 1, -1, 0):
            s.leaf(
                (x, y),
                a2 + k * 27,
                length * (1 - 0.13 * abs(k)),
                length * 0.15,
                dim(hue((0.15, 0.31, 0.08)), deep(i, n)),
                0.01 + i * 0.006 + (3 - abs(k)) * 0.0005,
                "lance",
            )
        if u > 0.85:
            [
                s.leaf(
                    (x + rnd.gauss(0, 0.010), y + rnd.gauss(0.012, 0.02)),
                    rnd.uniform(40, 140),
                    0.04,
                    0.018,
                    hue((0.36, 0.42, 0.16)),
                    0.7 + j * 0.002,
                    "oval",
                )
                for j in range(12)
            ]
    return s


def tea():
    s = Spray()
    n = 170
    for i in range(n):
        x = rnd.uniform(-0.45, 0.45)
        y = rnd.uniform(0.02, 0.86) * (1 - abs(x) * 0.25)
        young = y > 0.66 or rnd.random() < 0.2
        s.leaf(
            (x, y),
            90 + rnd.uniform(-70, 70),
            rnd.uniform(0.08, 0.12),
            rnd.uniform(0.03, 0.042),
            dim(hue((0.34, 0.50, 0.12) if young else (0.10, 0.25, 0.07), 0.12), 0.55 + 0.45 * i / n),
            0.01 + i * 0.002,
            "oval",
        )
    return s


JACK, MANGO = (0.105, 0.235, 0.055), (0.12, 0.255, 0.065)
FIELDS = {  # name: (width, height in units of 512, drawing)
    "Jackfruit": (2, 2, rosettes(JACK, (0.17, 0.23), 0.50, "obovate", 13, 8, 0.40, (0.30, 0.42, 0.10))),
    "Mango": (2, 2, rosettes(MANGO, (0.23, 0.31), 0.235, "lance", 12, 11, 0.38, (0.36, 0.20, 0.10))),
    "Anjili": (2, 2, leafy((0.13, 0.27, 0.07), (0.16, 0.23), 0.52, "oval", 12, 0.40)),
    "SilverOak": (2, 2, feathery((0.25, 0.33, 0.17), (0.52, 0.55, 0.46))),
    "Murikku": (2, 2, three((0.20, 0.37, 0.09), (0.12, 0.17), 0.86, "rhomb", 9, 0.40, keep=0.62)),
    "Teak": (2, 2, rosettes((0.24, 0.36, 0.12), (0.27, 0.37), 0.60, "oval", 10, 5, 0.36)),
    "Eucalyptus": (2, 2, leafy((0.26, 0.36, 0.20), (0.19, 0.28), 0.13, "lance", 9, 0.42, (15, 55), 2, 25, 38)),
    "Bamboo": (2, 2, bamboo),
    "RedCedar": (2, 2, pinnate((0.20, 0.34, 0.09), 11, 0.075, 0.32, "lance", 9, (0.24, 0.33), 26)),
    "Karuna": (2, 2, leafy((0.17, 0.31, 0.10), (0.17, 0.25), 0.42, "lance", 12, 0.40, (35, 80))),
    "Gulmohar": (
        2,
        2,
        pinnate(
            (0.17, 0.33, 0.07),
            9,
            0.085,
            0.3,
            "oval",
            7,
            (0.28, 0.38),
            20,
            0.8,
            bloom((0.80, 0.09, 0.02), (0.95, 0.62, 0.15), 0.030, 5, 6, 0.62, 0.45),
            True,
        ),
    ),
    "Jacaranda": (
        2,
        2,
        pinnate(
            (0.20, 0.35, 0.10),
            9,
            0.08,
            0.3,
            "oval",
            6,
            (0.26, 0.36),
            16,
            0.8,
            bloom((0.40, 0.27, 0.78), (0.75, 0.68, 0.92), 0.024, 5, 9, 0.85, 0.2),
            True,
        ),
    ),
    "TulipTree": (
        1,
        1,
        pinnate(
            (0.12, 0.27, 0.06),
            6,
            0.085,
            0.48,
            "oval",
            9,
            (0.22, 0.30),
            12,
            0.8,
            bloom((0.86, 0.20, 0.03), (0.98, 0.66, 0.10), 0.044, 5, 6, 0.30, 0.75),
        ),
    ),
    "Coconut": (1, 2, frond((0.22, 0.37, 0.07), 74, 0.47, 0.020, 2.0, 24)),
    "Arecanut": (1, 2, frond((0.13, 0.29, 0.06), 34, 0.47, 0.050, 2.0, 18)),
    "Fishtail": (1, 2, fishtail),
    "PepperVine": (1, 1, vine),
    "Rubber": (1, 1, three((0.15, 0.30, 0.07), (0.22, 0.29), 0.42, "lance", 8, 0.36)),
    "Coffee": (1, 1, leafy((0.08, 0.22, 0.05), (0.24, 0.32), 0.42, "oval", 8, 0.40, (50, 80), 2)),
    "Tea": (1, 1, tea),
    "Cannabis": (1, 1, cannabis),
    "Cocoa": (1, 1, leafy((0.14, 0.28, 0.07), (0.36, 0.46), 0.36, "obovate", 6, 0.36, (30, 70), 2, 0, 30, (0.50, 0.26, 0.12))),
    "Konna": (
        1,
        1,
        pinnate(
            (0.20, 0.36, 0.08),
            5,
            0.13,
            0.5,
            "oval",
            6,
            (0.26, 0.34),
            14,
            0.8,
            bloom((0.92, 0.70, 0.05), (0.98, 0.86, 0.30), 0.030, 5, 9, 0.9, 0.3, 0.16),
        ),
    ),
}


SHADE = {"Gulmohar": 0.88, "Jacaranda": 0.88, "Konna": 0.90, "TulipTree": 0.80, "SilverOak": 0.60}


def draw(name, w, h, make):
    rnd.seed(sum(map(ord, name)) * 7)
    s = make()
    me = bpy.data.meshes.new(name)
    me.from_pydata(s.v, [], s.f)
    layer = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    data = np.ones((len(me.loops), 4), np.float32)
    i = 0
    for p, c in zip(me.polygons, s.c, strict=False):
        data[i : i + p.loop_total, :3] = c
        i += p.loop_total
    layer.data.foreach_set("color", data.ravel())
    me.color_attributes.active_color = layer
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    sc.render.resolution_x, sc.render.resolution_y = w * UNIT * SS, h * UNIT * SS
    cam.data.ortho_scale = max(w, h) / w
    cam.location = (0, h / w * 0.5, 20)
    path = f"/tmp/leaf_{name}.png"
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    a = np.empty(img.size[0] * img.size[1] * 4, np.float32)
    img.pixels.foreach_get(a)
    a = a.reshape(img.size[1], img.size[0], 4)
    # A little unevenness, as leaves have, and less of the paint-box: darker, not so pure a green.
    g = np.random.default_rng(3)
    H, W = a.shape[:2]
    spots = np.repeat(np.repeat(g.normal(0, 0.055, (H // 8, W // 8)), 8, 0), 8, 1) + np.repeat(
        np.repeat(g.normal(0, 0.05, (H // 2, W // 2)), 2, 0), 2, 1
    )
    grey = a[..., :3].mean(2, keepdims=True)
    a[..., :3] = np.clip((a[..., :3] * 0.84 + grey * 0.16) * SHADE.get(name, 0.84) * (1 + spots[..., None]), 0, 1)
    a[..., :3] *= a[..., 3:]
    a = a.reshape(h * UNIT, SS, w * UNIT, SS, 4).mean((1, 3))
    a[..., :3] /= np.maximum(a[..., 3:], 1e-4)
    bpy.data.objects.remove(o)
    bpy.data.images.remove(img)
    # Under what is transparent goes the colour of the nearest leaves, or far off the edges would turn dark.
    low = [(a[..., :3] * a[..., 3:], a[..., 3:])]
    while min(low[-1][0].shape[:2]) > 1:
        c, m = low[-1]
        H, W = c.shape[0] // 2, c.shape[1] // 2
        low.append((c[: H * 2, : W * 2].reshape(H, 2, W, 2, 3).sum((1, 3)), m[: H * 2, : W * 2].reshape(H, 2, W, 2, 1).sum((1, 3))))
    fill = low[-1][0] / np.maximum(low[-1][1], 1e-6)
    for c, m in reversed(low[:-1]):
        up = np.repeat(np.repeat(fill, 2, 0), 2, 1)[: c.shape[0], : c.shape[1]]
        fill = np.where(m > 0.02 * m.max(), c / np.maximum(m, 1e-6), up)
    a[..., :3] = np.where(a[..., 3:] > 0.5, a[..., :3], fill)
    return a


cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
cam.data.type = "ORTHO"
cam.data.clip_end = 50
bpy.context.collection.objects.link(cam)
sc.camera = cam
sc.render.engine = "BLENDER_WORKBENCH"
sc.render.film_transparent = True
sc.display.shading.light = "FLAT"
sc.display.shading.color_type = "VERTEX"
sc.display.render_aa = "OFF"
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.color_mode = "RGBA"
sc.display.shading.show_backface_culling = False
sheet = np.zeros((N, N, 4), np.float32)
sheet[..., :3] = (0.2, 0.3, 0.12)
taken = np.zeros((8, 8), bool)
where = {}
for name, (w, h, make) in sorted(FIELDS.items(), key=lambda q: -q[1][0] * q[1][1]):
    r, c = next(
        (r, c) for r in range(9 - h) for c in range(9 - w) if not taken[r : r + h, c : c + w].any() and (w < 2 or c % 2 == 0) and r % h == 0
    )
    taken[r : r + h, c : c + w] = True
    sheet[r * UNIT : (r + h) * UNIT, c * UNIT : (c + w) * UNIT] = draw(name, w, h, make)
    where[name] = [c / 8, r / 8, w / 8, h / 8]
    print("LEAVES", name, round(float((sheet[r * UNIT : (r + h) * UNIT, c * UNIT : (c + w) * UNIT, 3] > 0.4).mean()), 2), flush=True)


def save(px, path):
    im = bpy.data.images.new("out", px.shape[1], px.shape[0], alpha=True)
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(px.astype(np.float32).ravel())
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()


os.makedirs(OUT, exist_ok=True)
save(sheet, os.path.join(OUT, "T_Leaves_Idukki_Albedo.png"))
Path(os.path.join(OUT, "leaves.json")).write_text(json.dumps(where, indent=1), encoding="utf-8")
if REST:
    p = sheet[::3, ::3].copy()
    p[..., :3] = p[..., :3] * p[..., 3:] + 0.42 * (1 - p[..., 3:])
    p[..., 3] = 1
    save(p, REST[0])
