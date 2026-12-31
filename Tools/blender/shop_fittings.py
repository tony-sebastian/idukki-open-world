"""Counters, shelves, tables and what else a shop is fitted with."""

import math

import numpy as np
from mathutils import Matrix, Vector
from shop_kit import BACK, HALF, PI, RED, STEEL, WHITE, R, Room, plain, whole
from shop_small_goods import bottles


def shelves(r, fills, x0=-HALF + 0.06, x1=HALF - 0.06, y=BACK + 0.06, deep=0.3, low=0.35, high=2.45, look="wood", side=None):
    """Shelves against the back wall (or with side = -1 or 1 against that wall, x0 and x1 being then along the room), each filled by its own
    function(room, x0, x1, front, height)."""
    part = Room("part") if side else r
    n = len(fills)
    step = (high - low) / n
    for x in np.linspace(x0, x1, 1 + max(1, round((x1 - x0) / 1.0))):
        part.wood(x - 0.015, x + 0.015, y, y + deep, 0, high, look=look)
    part.wood(x0, x1, y, y + deep, high - 0.015, high + 0.015, look=look)
    for i, fill in enumerate(fills):
        z = low + i * step
        part.wood(x0, x1, y, y + deep, z - 0.02, z, look=look)
        if fill:
            fill(part, x0 + 0.03, x1 - 0.03, y + deep - 0.03, z)
    if side:  # the wall at x = -1.45 or 1.45: the shelf's front turned towards the middle of the room
        M = Matrix.Translation((side * HALF, 0, 0)) @ Matrix.Rotation(PI / 2 * side, 4, "Z") @ Matrix.Translation((0, -y, 0))
        i = len(r.v)
        r.v += [M @ Vector(p) for p in part.v]
        r.f += [tuple(i + k for k in f) for f in part.f]
        r.t += part.t
        r.m += part.m
        a, b = sorted((side * x0, side * x1))
        r.hit(min(side * HALF, side * (HALF - deep)), max(side * HALF, side * (HALF - deep)), a, b, 0, high)
    else:
        r.hit(x0, x1, y, y + deep, 0, high)


def counter(r, x0, x1, y0, y1, h=0.92, look="wood", top=None):
    r.wood(x0 + 0.03, x1 - 0.03, y0 + 0.03, y1 - 0.03, 0, h - 0.035, look=look)
    [
        r.wood(x, x + 0.05, y1 - 0.035, y1 - 0.012, 0.06, h - 0.06, look=look)
        for x in np.linspace(x0 + 0.03, x1 - 0.08, max(2, round((x1 - x0) / 0.5) + 1))
    ]
    if top:
        r.box(x0, x1, y0, y1, h - 0.035, h, top)
    else:
        r.wood(x0, x1, y0, y1, h - 0.035, h, look=look)
    r.hit(x0, x1, y0, y1, 0, h)


def showcase(r, x0, x1, y0, y1, z0, z1, fills, look=STEEL, foot=None):
    """A glass case with shelves, each filled by its own function."""
    if foot:
        r.box(x0, x1, y0, y1, 0, z0, foot)
    for x in (x0, x1 - 0.02):
        for y in (y0, y1 - 0.02):
            r.box(x, x + 0.02, y, y + 0.02, z0, z1, look)
    for z in (z0, z1 - 0.02):
        r.box(x0, x1, y1 - 0.02, y1, z, z + 0.02, look)
        r.box(x0, x1, y0, y0 + 0.02, z, z + 0.02, look)
        r.box(x0, x0 + 0.02, y0, y1, z, z + 0.02, look)
        r.box(x1 - 0.02, x1, y0, y1, z, z + 0.02, look)
    step = (z1 - z0 - 0.02) / len(fills)
    for i, fill in enumerate(fills):
        z = z0 + 0.015 + i * step
        r.box(x0 + 0.015, x1 - 0.015, y0 + 0.02, y1 - 0.03, z - 0.008, z, WHITE)
        fill(r, x0 + 0.05, x1 - 0.05, y1 - 0.1, z)
    r.pane(x0 + 0.005, x1 - 0.005, y1 - 0.012, y1 - 0.006, z0 + 0.02, z1 - 0.02)
    r.pane(x0 + 0.006, x0 + 0.012, y0 + 0.02, y1 - 0.02, z0 + 0.02, z1 - 0.02)
    r.pane(x1 - 0.012, x1 - 0.006, y0 + 0.02, y1 - 0.02, z0 + 0.02, z1 - 0.02)
    r.pane(x0 + 0.02, x1 - 0.02, y0 + 0.02, y1 - 0.02, z1 - 0.004, z1)
    r.hit(x0, x1, y0, y1, 0, z1)


def table(r, x, y, turn=0, w=1.1, d=0.6, look="wood"):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    r.wood(-w / 2, w / 2, -d / 2, d / 2, 0.72, 0.75, look=look, turn=M)
    [
        r.wood(a - 0.025, a + 0.025, b - 0.025, b + 0.025, 0, 0.72, look=look, turn=M)
        for a in (-w / 2 + 0.06, w / 2 - 0.06)
        for b in (-d / 2 + 0.06, d / 2 - 0.06)
    ]
    r.wood(-w / 2 + 0.05, w / 2 - 0.05, -0.02, 0.02, 0.6, 0.7, look=look, turn=M)
    a, b = (w, d) if turn % 180 == 0 else (d, w)
    r.hit(x - a / 2, x + a / 2, y - b / 2, y + b / 2, 0, 0.75)


def bench(r, x, y, turn=0, w=1.2, look="wood"):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    r.wood(-w / 2, w / 2, -0.15, 0.15, 0.42, 0.455, look=look, turn=M)
    [
        (
            r.wood(a - 0.025, a + 0.025, -0.13, -0.08, 0, 0.42, look=look, turn=M),
            r.wood(a - 0.025, a + 0.025, 0.08, 0.13, 0, 0.42, look=look, turn=M),
            r.wood(a - 0.02, a + 0.02, -0.1, 0.1, 0.15, 0.19, look=look, turn=M),
        )
        for a in (-w / 2 + 0.1, w / 2 - 0.1)
    ]
    a, b = (w, 0.3) if turn % 180 == 0 else (0.3, w)
    r.hit(x - a / 2, x + a / 2, y - b / 2, y + b / 2, 0, 0.455)


def fridge(r, x, y, look=RED):
    r.box(x - 0.33, x + 0.33, y - 0.3, y + 0.27, 0.05, 1.9, look, solid=True)
    r.box(x - 0.33, x + 0.33, y + 0.27, y + 0.3, 1.62, 1.9, WHITE)
    r.box(x - 0.29, x + 0.29, y + 0.271, y + 0.276, 0.2, 1.58, plain(2, 5))
    [
        (
            bottles(r, x - 0.27, x + 0.27, y + 0.315, 0.22 + k * 0.34, 0.27),
            r.box(x - 0.29, x + 0.29, y + 0.27, y + 0.36, 0.2 + k * 0.34, 0.215 + k * 0.34, WHITE),
        )
        for k in range(4)
    ]
    for a in (-0.33, 0.29):
        r.box(x + a, x + a + 0.04, y + 0.27, y + 0.38, 0.15, 1.62, look)
    r.box(x - 0.33, x + 0.33, y + 0.27, y + 0.38, 0.1, 0.19, look)
    r.pane(x - 0.29, x + 0.29, y + 0.372, y + 0.378, 0.19, 1.62)


def tiled(r, h=1.5):
    for k in range(3):
        x = -HALF + k * HALF * 2 / 3
        r.sheet(
            (x + HALF * 2 / 3, BACK + 0.012, 0),
            (x, BACK + 0.012, 0),
            (x, BACK + 0.012, h),
            (x + HALF * 2 / 3, BACK + 0.012, h),
            whole("tiles"),
            both=False,
        )
    for s in (-1, 1):
        for k in range(3):
            y = BACK + k * 3.4 / 3
            a, b = (s * (HALF - 0.012), y, 0), (s * (HALF - 0.012), y + 3.4 / 3, 0)
            a, b = (a, b) if s < 0 else (b, a)
            a, b = b, a
            r.sheet(a, b, (b[0], b[1], h), (a[0], a[1], h), whole("tiles"))


def board(r, x, y, z, w=0.6, h=0.8, lines=7):  # what there is today, in chalk: strokes, not letters
    r.box(x - w / 2, x + w / 2, y, y + 0.02, z, z + h, plain(3, 2))
    [
        r.wood(*a)
        for a in (
            (x - w / 2 - 0.03, x - w / 2, y, y + 0.03, z - 0.03, z + h + 0.03),
            (x + w / 2, x + w / 2 + 0.03, y, y + 0.03, z - 0.03, z + h + 0.03),
            (x - w / 2, x + w / 2, y, y + 0.03, z - 0.03, z),
            (x - w / 2, x + w / 2, y, y + 0.03, z + h, z + h + 0.03),
        )
    ]
    for k in range(lines):
        up, a = z + h - 0.1 - k * (h - 0.14) / lines, x + w / 2 - 0.06
        while a > x + 0.02:
            length = R.uniform(0.02, 0.06)
            r.box(a - length, a, y + 0.02, y + 0.022, up, up + R.uniform(0.02, 0.035), plain(0, 2))
            a -= length + 0.012
        r.box(x - w / 2 + 0.05, x - w / 2 + 0.12, y + 0.02, y + 0.022, up, up + 0.03, plain(6, 1))


def chair(r, x, y, turn=0, solid=True):
    r.put("plastic_monobloc_chair_01", x, y, 0, turn, 1, 900, solid=solid)
