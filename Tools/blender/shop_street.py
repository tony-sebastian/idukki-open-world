"""What stands in the street and on the festival ground."""

import math

import numpy as np
from mathutils import Matrix
from shop_fittings import bench
from shop_goods import bananas, full_sack
from shop_kit import BROWN, GREEN, IRON, PI, PINK, STEEL, TEAL, R, cell, plain, whole
from shop_small_goods import bottles, folded, glasses, jars, news, packets, strips


# ---- what gives a junction its face. These stand free: the origin is on the ground in the middle, the front is +Y, and they reach 0.9 m
# into the ground, which is never quite level.
def shed(r):  # where one waits for the bus
    c, trim = plain(9, 1), plain(6, 2)
    r.box(-2.3, 2.3, -1.1, 1.2, -0.9, 0.16, plain(1, 5), solid=True)
    r.box(-2.2, 2.2, -1.02, -0.88, 0.16, 2.5, c, solid=True)
    [r.box(x - 0.07, x + 0.07, -1.0, 0.55, 0.16, 1.25, c, solid=True) for x in (-2.13, 2.13)]
    for x in (-2.1, -0.7, 0.7, 2.1):
        r.box(x - 0.09, x + 0.09, 0.82, 1.0, 0.16, 2.55, trim, solid=True)
    r.box(-2.55, 2.55, -1.3, 1.55, 2.5, 2.64, plain(1, 4))
    r.box(-2.56, 2.56, 1.55, 1.6, 2.42, 2.82, trim)
    r.box(-2.2, 2.2, -0.88, -0.45, 0.54, 0.62, plain(4, 3))
    [r.box(x - 0.12, x + 0.12, -0.88, -0.5, 0.16, 0.54, c) for x in (-1.9, -0.65, 0.65, 1.9)]
    r.hit(-2.2, 2.2, -0.88, -0.45, 0.16, 0.62)
    [
        r.box(
            -1.9 + k * 0.44,
            -1.9 + k * 0.44 + R.uniform(0.26, 0.36),
            -0.879,
            -0.872,
            1.15 + R.uniform(0, 0.3),
            1.75 + R.uniform(0, 0.2),
            cell("papers", 4, R.randrange(16)),
        )
        for k in range(9)
    ]
    r.box(-2.2, 2.2, -0.88, -0.87, 0.62, 0.95, plain(4, 1))
    news(r, 0.9, -0.66, 0.62, 12, 2)
    r.box(-1.0, 1.0, 1.6, 1.62, 2.48, 2.76, plain(10, 2))
    return {}


def well(r):
    for a, b, h0, h1, look in ((1.05, 1.05, -0.9, 0.95, plain(1, 4)), (1.05, 0.82, 0.95, 0.97, plain(1, 3))):
        r.lathe(0, 0, 0, [(a, h0), (b, h1)], look, 28)
    r.lathe(0, 0, 0, [(0.82, 0.95), (0.82, -0.6)], plain(2, 3), 28)
    r.lathe(0, 0, -0.6, [(0.82, 0), (0, 0.001)], plain(3, 8), 28)
    r.lathe(0, 0, 0, [(1.9, -0.9), (1.9, 0.06), (1.05, 0.1)], plain(1, 5), 28)
    r.lathe(0, 0, 0, [(1.075, 0.1), (1.075, 0.22), (1.05, 0.23)], plain(4, 2), 28)
    [
        r.hit(math.cos(t) * 0.92 - 0.22, math.cos(t) * 0.92 + 0.22, math.sin(t) * 0.92 - 0.22, math.sin(t) * 0.92 + 0.22, -0.5, 0.97)
        for t in np.arange(0, 2 * PI, PI / 5)
    ]
    r.hit(-1.6, 1.6, -1.6, 1.6, -0.9, 0.08)
    [r.box(x - 0.09, x + 0.09, -0.09, 0.09, 0.9, 2.5, plain(1, 4)) for x in (-0.95, 0.95)]
    r.wood(-1.15, 1.15, -0.07, 0.07, 2.42, 2.56)
    r.lathe(0, 0, 2.26, [(0.02, -0.03), (0.12, -0.03), (0.1, 0), (0.12, 0.03), (0.02, 0.03)], IRON, 14, Matrix.Rotation(PI / 2, 4, "X"))
    r.rod((-0.11, 0, 2.26), (-0.11, 0, 1.12), 0.012, plain(14))
    r.rod((0.11, 0, 2.26), (0.5, 0.75, 1.0), 0.012, plain(14))
    r.lathe(-0.11, 0, 0.84, [(0, 0), (0.11, 0), (0.14, 0.24), (0.13, 0.23), (0.1, 0.02)], STEEL, 14)
    r.rod((-0.25, 0, 1.08), (-0.11, 0, 1.2), 0.006, IRON)
    r.rod((0.03, 0, 1.08), (-0.11, 0, 1.2), 0.006, IRON)
    [
        r.lathe(x, y, 0.08, [(0, 0), (0.12, 0), (0.16, 0.26), (0.175, 0.27), (0.15, 0.26), (0.12, 0.03)], c, 14)
        for x, y, c in ((1.35, 0.7, PINK), (1.1, 1.15, GREEN))
    ]
    r.put("brass_pot_01", -1.3, 0.75, 0.08, 0, 1.1, 500)
    return {}


def lamp(r):
    r.lathe(0, 0, 0, [(1.1, -0.9), (1.1, 0.42), (1.0, 0.46), (0, 0.47)], plain(1, 5), 24)
    [
        r.lathe(0, 0, 0, [(1.125, 0.06 + 0.14 * k), (1.125, 0.06 + 0.14 * k + 0.07)], c, 24)
        for k, c in ((0, plain(3)), (1, plain(6)), (2, plain(3)))
    ]
    r.hit(-0.8, 0.8, -0.8, 0.8, -0.9, 0.47)
    r.lathe(0, 0, 0.46, [(0.24, 0), (0.24, 0.05), (0.13, 0.06), (0.11, 3.5), (0.075, 8.6), (0, 8.62)], plain(1, 13), 14)
    r.hit(-0.14, 0.14, -0.14, 0.14, 0.4, 6)
    for k in range(6):
        a = k * PI / 3
        x, y = math.cos(a), math.sin(a)
        r.rod((0, 0, 8.7), (x * 0.62, y * 0.62, 8.85), 0.025, STEEL)
        T = Matrix.Translation((x * 0.72, y * 0.72, 8.8)) @ Matrix.Rotation(a - PI / 2, 4, "Z") @ Matrix.Rotation(math.radians(-58), 4, "X")
        r.box(-0.17, 0.17, -0.06, 0.06, -0.14, 0.14, plain(2, 8), turn=T)
        r.box(-0.15, 0.15, 0.06, 0.066, -0.12, 0.12, plain(0, 6), turn=T)
    r.box(-0.16, 0.16, 0.1, 0.3, 0.95, 1.5, plain(2, 8))
    [
        r.box(
            math.cos(a) * 0.7 - 0.16,
            math.cos(a) * 0.7 + 0.16,
            math.sin(a) * 0.7 - 0.004,
            math.sin(a) * 0.7 + 0.004,
            1.3,
            1.75,
            cell("papers", 4, k + 4),
            turn=None,
        )
        for k, a in ()
    ]
    return {}


def tree_seat(r):  # a round seat of stone round the foot of a great tree; the tree is one of the game's own
    r.lathe(
        0,
        0,
        0,
        [(1.95, -0.9), (1.95, 0.44), (2.0, 0.45), (2.0, 0.52), (1.25, 0.54), (1.2, 0.4), (0, 0.42)],
        [plain(1, 5), plain(1, 4), plain(1, 4), plain(1, 4), plain(1, 5), plain(13, 5)],
        30,
    )
    r.lathe(0, 0, 0, [(1.975, 0.1), (1.975, 0.3)], plain(4, 3), 30)
    [
        r.hit(math.cos(t) * 1.6 - 0.35, math.cos(t) * 1.6 + 0.35, math.sin(t) * 1.6 - 0.35, math.sin(t) * 1.6 + 0.35, -0.9, 0.53)
        for t in np.arange(0, 2 * PI, PI / 6)
    ]
    r.hit(-1.3, 1.3, -1.3, 1.3, -0.9, 0.42)
    news(r, 0.2, 1.6, 0.535, 100, 1)
    glasses(r, -0.35, -0.2, 1.6, 0.53)
    return {}


def petty_shop(r):  # the wooden box on legs that sells everything small
    Matrix.Translation((0, 0, 0.45))
    [r.wood(x - 0.05, x + 0.05, y - 0.05, y + 0.05, -0.9, 0.45) for x in (-0.95, 0.95) for y in (-0.6, 0.55)]
    look = "blue"
    r.wood(-1.05, 1.05, -0.7, 0.6, 0.42, 0.48, look=look)
    r.wood(-1.05, 1.05, -0.7, -0.66, 0.48, 2.2, look=look)
    [r.wood(x - 0.02, x + 0.02, -0.68, 0.6, 0.48, 2.2, look=look) for x in (-1.03, 1.03)]
    r.wood(-1.05, 1.05, 0.56, 0.6, 0.48, 1.0, look=look)
    r.wood(-1.12, 1.12, 0.3, 0.85, 1.0, 1.04)
    r.hit(-1.08, 1.08, -0.7, 0.85, -0.9, 2.2)
    M = Matrix.Translation((0, 0, 2.28)) @ Matrix.Rotation(math.radians(-7), 4, "X")
    r.box(-1.35, 1.35, -1.0, 1.35, 0, 0.025, plain(2, 13), turn=M)
    r.wood(-1.2, 1.2, 0.6, 0.64, 2.1, 2.2)
    [r.rod((x, 0.58, 1.0), (x, 0.58, 2.2), 0.025, BROWN) for x in (-1.0, 1.0)]
    for k in range(3):
        z = 1.12 + k * 0.32
        r.wood(-1.0, 1.0, -0.64, -0.4, z - 0.02, z, look=look)
        (packets, jars, packets)[k](r, -0.98, 0.98, -0.45, z, 0.24)
    jars(r, -1.05, 0.1, 0.62, 1.04, 0.22)
    [strips(r, x, 0.72, 2.17, R.randint(6, 9)) for x in np.arange(-1.0, 0.2, 0.12)]
    r.rod((-1.1, 0.72, 2.17), (1.1, 0.72, 2.17), 0.008, IRON)
    bananas(r, 0.55, 0.72, 2.17, 1)
    bananas(r, 0.9, 0.72, 2.17, 2)
    [
        r.sheet(
            (-1.06, 0.4 - k * 0.36, 0.75),
            (-1.06, 0.1 - k * 0.36, 0.75),
            (-1.06, 0.1 - k * 0.36, 1.15),
            (-1.06, 0.4 - k * 0.36, 1.15),
            cell("papers", 4, 8 + k),
        )
        for k in range(3)
    ]
    bottles(r, 0.2, 0.9, 0.6, 1.04, 0.22)
    bench(r, -1.75, 0.2, 90, 1.2, "plank")
    return {}


def camp(r):  # a shelter in the forest: a tarpaulin on poles, and what somebody lives with who does not want to be found
    tops = {}
    for i, x in enumerate((-1.9, 0, 1.9)):
        for j, y in enumerate((-1.5, 0, 1.5)):
            tops[i, j] = (x, y, 2.05 - 0.30 * abs(i - 1) - 0.42 * abs(j - 1) + (0.0 if (i + j) % 2 else -0.05))
    for i in range(2):
        for j in range(2):
            r.sheet(tops[i, j], tops[i + 1, j], tops[i + 1, j + 1], tops[i, j + 1], TEAL)
    for (i, j), p in tops.items():
        if (i, j) in ((0, 0), (2, 0), (0, 2), (2, 2), (0, 1), (2, 1)):
            r.rod((p[0], p[1], -0.4), (p[0], p[1], p[2] + 0.08), 0.032, whole("wood"))
            r.hit(p[0] - 0.05, p[0] + 0.05, p[1] - 0.05, p[1] + 0.05, -0.4, p[2])
    r.rod((-1.95, 0, 1.74), (0, 0, 2.02), 0.028, whole("wood"))
    r.rod((0, 0, 2.02), (1.95, 0, 1.74), 0.028, whole("wood"))
    for k in range(9):
        y = -1.05 + k * 0.09
        r.rod((-1.6, y, 0.42), (0.1, y, 0.42), 0.03, whole("wood"))  # a bed of poles
    for x in (-1.5, 0):
        r.wood(x - 0.04, x + 0.04, -1.12, -0.28, 0.30, 0.39)
    for x, y in ((-1.5, -1.08), (-1.5, -0.32), (0, -1.08), (0, -0.32)):
        r.rod((x, y, -0.3), (x, y, 0.34), 0.035, whole("wood"))
    r.box(-1.58, 0.08, -1.08, -0.30, 0.45, 0.48, BROWN)
    r.hit(-1.6, 0.1, -1.1, -0.28, -0.3, 0.48)
    folded(r, -1.5, -1.1, -0.9, 0.48, 0.14)
    r.put("plastic_jerrycan", 0.75, -1.0, 0, 20, 1, 500, solid=True)
    r.put("plastic_jerrycan", 1.12, -0.92, 0, 75, 1, 500)
    r.put("compost_bag_02", 1.45, -0.45, 0, 95, 1, 500, solid=True)
    r.put("compost_bag_02", 1.4, -0.05, 0, 80, 1, 500)
    full_sack(r, 0.7, -0.35, 0, 30)
    r.put("wooden_stool_01", -0.5, 0.55, 0, 15, 1, 400, solid=True)
    r.put("wicker_basket_01", 1.2, 0.6, 0, 40, 1, 500)
    r.put("rusted_spade_01", 1.78, 0.4, 0.55, 10, 1, 300, Matrix.Rotation(math.radians(78), 4, "X"))
    r.put("rubber_boots", 0.25, -0.55, 0, 160, 1, 400)
    for k in range(9):
        a = k * 2 * PI / 9
        r.lathe(
            -0.6 + math.cos(a) * 0.3,
            1.75 + math.sin(a) * 0.3,
            -0.05,
            [(0, 0), (0.11, 0.03), (0.12, 0.1), (0.07, 0.17), (0, 0.19)],
            plain(1 + k % 2),
            7,
        )  # stones round a dead fire
    for k in range(5):
        a = k * 1.3
        r.rod(
            (-0.6 - math.cos(a) * 0.22, 1.75 - math.sin(a) * 0.22, 0.02),
            (-0.6 + math.cos(a) * 0.18, 1.75 + math.sin(a) * 0.18, 0.07),
            0.025,
            plain(3),
        )
    r.put("pot_enamel_01", -0.6, 1.75, 0.13, 0, 1, 500)
    return {}


def fan_(r):
    r.put("ceiling_fan", 0, 0, 0, 0, 0.82, 900)
    return {}


def load(r):
    [
        full_sack(r, x + R.uniform(-0.02, 0.02), R.uniform(-0.03, 0.03), 0.19 * k, 90 + R.uniform(-5, 5))
        for k in range(3)
        for x in (-0.27, 0.27)
    ]
    full_sack(r, 0, 0.03, 0.57, 86)
    return {}  # what a trader gives to carry
