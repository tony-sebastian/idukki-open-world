"""Bushes and garden plants."""

import math
import random

from mathutils import Vector
from tree_parts import Builder, ribbon


def bush(seed, lod, field, height, reach, cards, size):
    """A shrub of sprays from the ground up: coffee, cocoa."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    heart = Vector((0, 0, height * 0.4))

    def light(p):
        return ((p - heart) + Vector((0, 0, reach * 0.5))).normalized()

    n = cards if near else cards // 2
    for s in range(3):
        a = s * 2.1
        B.tube(
            [
                Vector((0, 0, -0.2)),
                Vector((math.cos(a) * reach * 0.22, math.sin(a) * reach * 0.22, height * 0.45)),
                Vector((math.cos(a) * reach * 0.4, math.sin(a) * reach * 0.4, height * 0.8)),
            ],
            [0.04, 0.028, 0.01],
            4 if near else 3,
        )
    for j in range(n):
        t = (j + 0.5) / n
        a = j * 2.399963
        o = Vector((math.cos(a), math.sin(a), 0))
        p = o * reach * 0.18 + Vector((0, 0, height * (0.10 + 0.66 * t)))
        d = (o * (1 - 0.72 * t) + Vector((0, 0, 0.15 + 0.9 * t))).normalized()
        length = size * (1 if near else 1.35) * rnd.uniform(0.85, 1.15)
        right = d.cross(o * 0.5 + Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), 1))).normalized()
        q = p + d * length * 0.55
        ribbon(B, field, [p, q, q + (d + Vector((0, 0, -0.45))).normalized() * length * 0.5], right, [length] * 3, light)
    return B


def tea(seed, lod):
    """Four metres of a tea garden: three clipped hedges, flat on top."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    n = 5 if near else 3
    for row in (-1.45, 0, 1.45):
        for k in range(n):
            x = -2.0 + 4.0 * (k + 0.5) / n
            w = 4.0 / n * 1.35
            for a, z, ln in ((0, 0.10, 0.80), (math.pi, 0.10, 0.80)):
                o = Vector((0, math.cos(a), 0))
                p = Vector((x + rnd.uniform(-0.1, 0.1), row, z)) + o * 0.46
                ribbon(
                    B,
                    "Tea",
                    [p, p + Vector((0, 0, ln)) + o * 0.06],
                    Vector((1, 0, 0)),
                    [w] * 2,
                    lambda q, o=o: (o * 0.7 + Vector((0, 0, 0.7))).normalized(),
                )
            p = Vector((x, row - 0.60, 0.80 + rnd.uniform(-0.03, 0.03)))
            ribbon(B, "Tea", [p, p + Vector((0, 1.2, rnd.uniform(-0.03, 0.05)))], Vector((1, 0, 0)), [w] * 2, lambda q: Vector((0, 0, 1)))
    return B


def cardamom(seed, lod):
    """A clump: canes that stand close at the foot and lean outwards, each a bent card with one shoot on it (T_Cardamom_Shoot)."""
    rnd = random.Random(seed)
    B = Builder()
    near = lod == 0
    n, k = (10, 4) if near else (6, 2)
    for j in range(n):
        az = j * 2.399963 + rnd.uniform(-0.3, 0.3)
        out = Vector((math.cos(az), math.sin(az), 0))
        inner = j < n // 3
        length = rnd.uniform(2.3, 2.8) if inner else rnd.uniform(1.7, 2.4)
        lean = rnd.uniform(0.05, 0.18) if inner else rnd.uniform(0.25, 0.5)
        p, d = out * rnd.uniform(0.05, 0.32) - Vector((0, 0, 0.12)), (Vector((0, 0, 1)) + out * lean).normalized()
        line = [p]
        for _ in range(k):
            line.append(line[-1] + d * length / k)
            d = (d + out * (0.10 + lean * 0.5) * 3 / k - Vector((0, 0, 0.05 * 4 / k))).normalized()
        turn = az + rnd.uniform(0.7, 2.4)
        B.strip(line, Vector((math.cos(turn), math.sin(turn), 0)), [length * 0.5] * (k + 1), (Vector((0, 0, 1)) + out * 0.35).normalized())
    return B


def bougainvillea(seed, lod):
    """Long arching shoots from one root, heavy with colour towards their ends, falling over like they do over a wall."""
    rnd = random.Random(seed)
    B = Builder()
    n = 11 if lod == 0 else 7
    segs = 6 if lod == 0 else 3
    for j in range(n):
        az = j * 2.399963 + rnd.uniform(-0.2, 0.2)
        out = Vector((math.cos(az), math.sin(az), 0))
        L = rnd.uniform(2.0, 3.0)
        el = math.radians(rnd.uniform(58, 86))
        pts = [Vector((rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), -0.15))]
        for i in range(segs):
            e = el - math.radians(105) * ((i + 0.5) / segs) ** 1.6
            pts.append(pts[-1] + (out * math.cos(e) + Vector((0, 0, math.sin(e)))) * L / segs)
        B.tube(pts, [0.035 * (1 - 0.75 * i / segs) for i in range(segs + 1)], 4 if lod == 0 else 3)
        for i in range(1, segs + 1):
            for _c in range(2 if lod == 0 else 1):
                size = rnd.uniform(0.75, 1.1) * (1.0 if lod == 0 else 1.45)
                d = (pts[i] - pts[i - 1]).normalized()
                up = (d * 0.6 + out * 0.3 + Vector((rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), rnd.uniform(0, 0.5)))).normalized()
                right = up.cross(Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))).normalized()
                B.card(pts[i] - up * size * 0.45, up, right, size, size, (pts[i] - Vector((0, 0, 0.7))).normalized())
    return B


def croton(seed, lod):
    rnd = random.Random(seed)
    B = Builder()
    n = 7 if lod == 0 else 4
    for j in range(n):
        az = math.pi * j / n + rnd.uniform(-0.2, 0.2)
        right = Vector((math.cos(az), math.sin(az), 0))
        up = (Vector((0, 0, 1)) + right.cross(Vector((0, 0, 1))) * rnd.uniform(-0.35, 0.35)).normalized()
        s = rnd.uniform(0.9, 1.35)
        B.card(Vector((rnd.uniform(-0.22, 0.22), rnd.uniform(-0.22, 0.22), rnd.uniform(-0.06, 0.25))), up, right, s, s, Vector((0, 0, 1)))
    return B


def banana(seed, height, lod):
    """A clump: one tall plant and a sucker or two beside it, each a smooth false stem with a crown of arching leaves."""
    rnd = random.Random(seed)
    B = Builder()
    for x, y, k in ((0, 0, 1.0), (0.75, 0.35, 0.62), (-0.5, 0.7, 0.42)):
        h = height * k * 0.52
        foot = Vector((x, y, -0.2))
        lean = Vector((rnd.uniform(-0.08, 0.08), rnd.uniform(-0.08, 0.08), 0))
        pts = [foot + Vector((0, 0, (h + 0.2) * i / 4)) + lean * h * (i / 4) ** 2 for i in range(5)]
        B.tube(pts, [0.15 * k**0.6 * (1.15 - 0.13 * i) for i in range(5)], 9 if lod == 0 else 5)
        n = 9 if lod == 0 else 6
        fs = 7 if lod == 0 else 4
        for j in range(n):
            az = j * 2.399963 + rnd.uniform(-0.2, 0.2)
            out = Vector((math.cos(az), math.sin(az), 0))
            L = height * k * rnd.uniform(0.50, 0.62)
            el = math.radians(86 - 52 * (j / n))
            p = pts[-1] + Vector((0, 0, -0.05 * j * k))
            line = [p]
            for i in range(fs):
                e = el - math.radians(100) * ((i + 0.5) / fs) ** 1.7
                line.append(line[-1] + (out * math.cos(e) + Vector((0, 0, math.sin(e)))) * L / fs)
            B.strip(line, out.cross(Vector((0, 0, 1))).normalized(), [L * 0.31] * (fs + 1), (out * 0.3 + Vector((0, 0, 1))).normalized())
    return B
