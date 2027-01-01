"""What stands in the street and on the festival ground."""

import math

import numpy as np
from mathutils import Matrix, Vector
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


def boards(r, a0, a1, at, z0, z1, along="x", look="blue", wide=0.13, thick=0.018, turn=None):
    """A wall of upright boards, no two quite alike: a finger's gap here and there, one a little proud of the next."""
    a = a0
    while a < a1 - 0.03:
        w = min(wide * R.uniform(0.85, 1.12), a1 - a)
        out, short = R.uniform(-0.003, 0.003), R.uniform(0, 0.012)
        lo, hi = a + 0.002, a + w - 0.002
        box = (lo, hi, at + out, at + out + thick) if along == "x" else (at + out, at + out + thick, lo, hi)
        r.wood(*box, z0 + short, z1, look=look, turn=turn)
        a += w


def iron_roof(r, x0, x1, y0, y1, turn, pitch=0.076, deep=0.009):
    """Corrugated iron sheets, seen from above and below, their edges lapped."""
    look = whole("tin")
    steps = round((x1 - x0) / pitch * 4)
    bend = (0.0, 1.0, 0.0, -1.0)
    for k in range(steps):
        xa, xb = x0 + (x1 - x0) * k / steps, x0 + (x1 - x0) * (k + 1) / steps
        za, zb = bend[k % 4] * deep, bend[(k + 1) % 4] * deep
        u0, u1 = k / steps, (k + 1) / steps
        q = [turn @ Vector(p) for p in ((xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za))]
        t = [look(u0, 0.1), look(u1, 0.1), look(u1, 0.95), look(u0, 0.95)]
        r.face(q, t)
        under = turn.to_3x3() @ Vector((0, 0, -0.0015))  # two faces on the same points would be taken for one
        r.face([p + under for p in q[::-1]], t[::-1])


def petty_box(r):  # the box itself: legs on stones, a frame of posts, boards and battens
    posts = [(x, y) for x in (-1.0, 1.0) for y in (-0.62, 0.56)]
    for x, y in posts:
        r.wood(x - 0.04, x + 0.04, y - 0.04, y + 0.04, -0.15, 2.14 if y > 0 else 2.0, look="wood")
        r.box(x - 0.13, x + 0.13, y - 0.12, y + 0.12, -0.9, -0.15, plain(1, 3))
    for y in (-0.6, -0.02, 0.54):
        r.wood(-1.04, 1.04, y - 0.03, y + 0.03, 0.36, 0.43)
    for k in range(9):
        y = -0.66 + k * 0.14
        r.wood(-1.05, 1.05, y + 0.002, y + 0.137, 0.43, 0.455, look="plank")
    boards(r, -1.05, 1.05, -0.685, 0.38, 2.06)
    boards(r, -0.67, 0.6, -1.065, 0.38, 2.1, "y")
    boards(r, -0.67, 0.6, 1.047, 0.38, 2.1, "y")
    boards(r, -1.05, 1.05, 0.6, 0.38, 0.99)
    for z in (0.6, 1.25, 1.95):  # battens, inside and out
        r.wood(-1.04, 1.04, -0.71, -0.685, z, z + 0.05)
        for side in (-1, 1):
            r.wood(side * 1.078 - 0.012, side * 1.078 + 0.012, -0.66, 0.6, z, z + 0.05)
    for z in (0.44, 0.9):
        r.wood(-1.06, 1.06, 0.618, 0.64, z, z + 0.055)
    r.wood(-1.04, 1.04, 0.52, 0.6, 2.08, 2.16)


def petty_front(r):  # the counter, and the shutter that is propped up over it by day
    for k in range(3):
        y = 0.34 + k * 0.17
        r.wood(-1.12, 1.12, y + 0.002, y + 0.167, 1.0, 1.03, look="plank")
    for x in (-0.95, 0, 0.95):
        r.rod((x, 0.63, 0.78), (x, 0.82, 0.99), 0.016, whole("wood"))
    hinge = Matrix.Translation((0, 0.63, 2.06)) @ Matrix.Rotation(math.radians(-72), 4, "X")
    boards(r, -1.04, 1.04, 0, 0, 0.92, turn=hinge)
    for z in (0.1, 0.76):
        r.wood(-1.02, 1.02, -0.024, 0, z, z + 0.055, look="wood", turn=hinge)
    for x in (-0.98, 0.98):
        r.rod((x, 0.61, 1.2), hinge @ Vector((x, -0.01, 0.8)), 0.013, whole("wood"))


def petty_goods(r):
    for k in range(3):
        z = 1.14 + k * 0.3
        r.wood(-1.0, 1.0, -0.62, -0.4, z - 0.02, z, look="plank")
        (packets, jars, packets)[k](r, -0.94, 0.94, -0.45, z, 0.24)
    jars(r, -1.08, 0.05, 0.72, 1.03, 0.2)
    bottles(r, 0.5, 1.05, 0.72, 1.03, 0.22)
    r.rod((-1.0, 0.5, 2.03), (1.0, 0.5, 2.03), 0.006, IRON)
    for x in np.arange(-0.96, 0.1, 0.105):
        strips(r, x + R.uniform(-0.012, 0.012), 0.5, 2.03, R.randint(4, 8))
    bananas(r, 0.42, 0.86, 2.03, 1)
    bananas(r, 0.85, 0.84, 2.03, 2)
    for k in range(3):
        y = 0.45 - k * 0.38
        r.sheet((-1.094, y, 0.72), (-1.094, y - 0.3, 0.72), (-1.094, y - 0.3, 1.12), (-1.094, y, 1.12), cell("papers", 4, 8 + k))


def petty_shop(r):  # the wooden box on legs that sells everything small
    petty_box(r)
    petty_front(r)
    petty_goods(r)
    lean = Matrix.Translation((0, 0, 2.2)) @ Matrix.Rotation(math.radians(5), 4, "X")
    for y in (-0.72, 0.1, 0.95):
        r.wood(-1.22, 1.22, y - 0.025, y + 0.025, -0.055, -0.01, turn=lean)
    iron_roof(r, -1.32, 1.32, -0.98, 1.3, lean)
    r.hit(-1.1, 1.1, -0.72, 0.85, -0.9, 2.2)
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
