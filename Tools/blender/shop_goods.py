"""Goods that stand, lie and hang in the shops."""

import itertools
import math

import numpy as np
from mathutils import Matrix, Vector
from shop_kit import (
    BLUE,
    BRASS,
    BROWN,
    GREEN,
    PAINTS,
    PI,
    RED,
    SHINE,
    STEEL,
    YELLOW,
    R,
    plain,
    uv,
    whole,
)


def pots(r, x0, x1, y, z, size=0.13, look=None):
    x = x0 + size
    while x < x1 - size * 0.6:
        s, up = size * R.uniform(0.7, 1), z
        c = look or R.choice([STEEL, STEEL, SHINE, BRASS])
        k = R.randrange(3)
        for _ in range(R.randint(1, 3)):
            if k == 0:
                r.lathe(
                    x,
                    y,
                    up,
                    [(0, 0), (s * 0.7, 0), (s, s * 0.35), (s, s * 0.9), (s * 1.08, s * 0.92), (s * 0.94, s * 0.9), (s * 0.9, s * 0.3)],
                    c,
                    12,
                )
                up += s * 0.5
            elif k == 1:
                r.lathe(
                    x,
                    y,
                    up,
                    [
                        (0, 0),
                        (s * 0.55, 0),
                        (s * 0.95, s * 0.5),
                        (s * 0.7, s * 1.05),
                        (s * 0.55, s * 1.15),
                        (s * 0.75, s * 1.35),
                        (0, s * 1.3),
                    ],
                    c,
                    12,
                )
                break
            else:
                r.lathe(
                    x,
                    y,
                    up,
                    [
                        (0, 0),
                        (s * 0.8, 0),
                        (s * 0.85, s * 0.7),
                        (s * 0.9, s * 0.7),
                        (s * 0.9, s * 0.8),
                        (s * 0.1, s * 0.9),
                        (s * 0.1, s),
                        (0, s),
                    ],
                    c,
                    12,
                )
                up += s * 0.85
        x += s * 2.2


def along(items, step, tris=260, scale=1.0, rows=1, gap=0.2):
    def fill(r, x0, x1, y, z):
        x = x0 + step / 2
        i = 0
        while x < x1 - step / 2 + 0.01:
            for k in range(rows):
                r.put(items[i % len(items)], x, y - k * gap - 0.05, z, R.uniform(0, 360), scale * R.uniform(0.94, 1.05), tris)
            x += step
            i += R.randint(1, 3)

    return fill


def snacks(r, x0, x1, y, z):  # vada, bonda, banana fritters, in heaps on steel plates
    x = x0 + 0.13
    k = 0
    while x < x1 - 0.08:
        r.lathe(x, y - 0.1, z, [(0, 0.004), (0.11, 0.004), (0.125, 0.02), (0.12, 0.02), (0.105, 0.008)], STEEL, 14)
        for i in range(13):
            a, d, h = R.uniform(0, 6.3), 0.075 * math.sqrt(R.random()) * (1 if i < 7 else 0.55), 0.008 if i < 7 else 0.042
            px, py = x + d * math.cos(a), y - 0.1 + d * math.sin(a)
            if k % 3 == 0:
                r.lathe(px, py, z + h, [(0, 0), (0.026, 0.006), (0.032, 0.018), (0.022, 0.032), (0, 0.034)], plain(13, 1 + i % 2), 8)
            elif k % 3 == 1:
                r.lathe(px, py, z + h, [(0, 0), (0.022, 0.008), (0.028, 0.024), (0.018, 0.044), (0, 0.05)], plain(5, 2 + i % 3), 8)
            else:
                r.lathe(
                    px,
                    py,
                    z + h + 0.012,
                    [(0, -0.055), (0.014, -0.045), (0.017, 0), (0.014, 0.045), (0, 0.055)],
                    plain(6, 2 + i % 3),
                    6,
                    Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(PI / 2, 4, "X"),
                    scale=(1.5, 0.8),
                )
        x += 0.27
        k += 1


def banana(r, foot, out, size):
    """One banana: it leaves the stalk outwards, hangs a little and bends up to its dark tip."""
    skin = [(0.06, 0.62), (0.22, 0.86)]  # a clean yellow piece of the scanned skin
    rings = []
    shape = (
        (0.0, 0.0, 0.006),
        (0.030, -0.012, 0.0085),
        (0.066, -0.010, 0.0165),
        (0.098, 0.014, 0.0175),
        (0.116, 0.062, 0.0125),
        (0.117, 0.076, 0.005),
    )
    side = Vector((-out.y, out.x, 0))
    for k, (away, up, thick) in enumerate(shape):
        middle = foot + out * (away * size) + Vector((0, 0, up * size))
        before, after = shape[max(k - 1, 0)], shape[min(k + 1, len(shape) - 1)]
        along = (out * (after[0] - before[0]) + Vector((0, 0, after[1] - before[1]))).normalized()
        over = side.cross(along)
        rings.append([middle + (side * math.cos(a) + over * math.sin(a)) * thick * size for a in (m * PI / 2 for m in range(4))])
    off = R.uniform(0, 0.05)
    for k in range(len(shape) - 1):
        look = BROWN if k == len(shape) - 2 else None
        for m in range(4):
            n = (m + 1) % 4
            u0, u1 = (skin[0][0] + off + (skin[1][0] - skin[0][0]) * c / 4 for c in (m, m + 1))
            v0, v1 = (skin[0][1] + (skin[1][1] - skin[0][1]) * c / 5 for c in (k, k + 1))
            t = [look(0, 0)] * 4 if look else [uv("bananas", u, v) for u, v in ((u0, v0), (u1, v0), (u1, v1), (u0, v1))]
            r.face([rings[k][m], rings[k][n], rings[k + 1][n], rings[k + 1][m]], t)


def bananas(r, x, y, z, n=1):
    """A whole bunch as it is cut from the plant, hanging from its stalk: hands of bananas round it, smaller towards the tip."""
    hands = 2 * n + 2
    tall = 0.20 + 0.07 * hands
    r.rod((x, y, z), (x, y, z - 0.1), 0.006, plain(14))
    r.lathe(x, y, z - 0.1 - tall, [(0.010, 0), (0.017, 0.1), (0.021, tall)], plain(7, 3), 7)
    for i in range(hands):
        size = 1.12 - 0.07 * i
        for k in range(13):
            a = k * 2 * PI / 13 + i * 0.7 + R.uniform(-0.08, 0.08)
            out = Vector((math.cos(a), math.sin(a), 0))
            banana(r, Vector((x, y, z - 0.24 - i * 0.07 + R.uniform(-0.006, 0.006))) + out * 0.012, out, size * R.uniform(0.93, 1.05))


def sack(r, x, y, top, s=1.0, h=0.62):
    r.lathe(
        x,
        y,
        0,
        [
            (0, 0),
            (0.2 * s, 0),
            (0.25 * s, 0.08),
            (0.255 * s, h * 0.55),
            (0.225 * s, h - 0.06),
            (0.25 * s, h - 0.03),
            (0.245 * s, h + 0.02),
            (0.215 * s, h - 0.005),
        ],
        whole("jute"),
        16,
    )
    r.lathe(
        x,
        y,
        h - 0.03,
        [(0.225 * s, 0), (0.17 * s, 0.05), (0.09 * s, 0.095), (0, 0.115)],
        lambda u, v: uv(top, 0.5 + (1 - v) * 0.48 * math.cos(u * 2 * PI), 0.5 + (1 - v) * 0.48 * math.sin(u * 2 * PI)),
        16,
    )
    r.hit(x - 0.22 * s, x + 0.22 * s, y - 0.22 * s, y + 0.22 * s, 0, h)


def full_sack(r, x, y, z, turn=0.0):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    n = 9

    def place(i, j, up):
        return M @ Vector(
            (
                (i / (n - 1) - 0.5) * 0.8,
                (j / (n - 1) - 0.5) * 0.5,
                0.1 + up * 0.1 * (max(0, 1 - (2 * i / (n - 1) - 1) ** 4) * max(0, 1 - (2 * j / (n - 1) - 1) ** 4)) ** 0.5,
            )
        )

    for up in (1, -1):
        for i in range(n - 1):
            for j in range(n - 1):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                q = q if up > 0 else q[::-1]
                r.face([place(a, b, up) for a, b in q], [uv("jute", a / (n - 1), b / (n - 1)) for a, b in q])


def crate(r, x, y, z, item, n, turn=0.0, tilt=0.0, tris=60, look=None, scale=1.0, spread=(0.21, 0.15)):
    M = Matrix.Rotation(math.radians(tilt), 4, "X")
    c = look or R.choice([BLUE, GREEN, RED, YELLOW])
    T = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ M
    w, d, h = spread[0] + 0.05, spread[1] + 0.05, 0.17
    r.box(-w, w, -d, d, 0, 0.015, c, turn=T)
    [
        r.box(*a, c, turn=T)
        for a in (
            (-w, w, -d, -d + 0.012, 0, h),
            (-w, w, d - 0.012, d, 0, h),
            (-w, -w + 0.012, -d, d, 0, h),
            (w - 0.012, w, -d, d, 0, h),
            (-w - 0.01, w + 0.01, d, d + 0.012, h - 0.03, h),
            (-w - 0.01, w + 0.01, -d - 0.012, -d, h - 0.03, h),
        )
    ]
    if item in ("greens", "chilli"):
        g = 7
        for i in range(g - 1):
            for j in range(g - 1):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]

                def height_at(a, b):
                    return h * 0.8 + 0.1 * math.sin(a / (g - 1) * PI) * math.sin(b / (g - 1) * PI) + 0.018 * math.sin(a * 5 + b * 9)

                r.face(
                    [T @ Vector(((a / (g - 1) * 2 - 1) * (w - 0.014), (b / (g - 1) * 2 - 1) * (d - 0.014), height_at(a, b))) for a, b in q],
                    [uv(item, a / (g - 1), b / (g - 1)) for a, b in q],
                )
        return
    r.box(-w + 0.013, w - 0.013, -d + 0.013, d - 0.013, 0.016, h * 0.7, plain(13, 5), turn=T)
    for k in range(n):
        f = k / n
        p = T @ Vector((R.uniform(-1, 1) * spread[0] * (1 - f * 0.45), R.uniform(-1, 1) * spread[1] * (1 - f * 0.45), h * 0.66 + f * 0.11))
        r.put(item, *p, R.uniform(0, 360), scale * R.uniform(0.88, 1.1), tris, Matrix.Rotation(R.uniform(0, 3), 4, "X"))


def cakes(r, x0, x1, y, z):
    along(["strawberry_chocolate_cake", "carrot_cake"], 0.3, 420)(r, x0, x1, y - 0.07, z)


def buns(r, x0, x1, y, z):
    along(["croissant", "hamburger_buns", "croissant"], 0.21, 150, 1, 2, 0.14)(r, x0, x1, y, z)


def tins(r, x0, x1, y, z, s=0.075):
    x = x0 + s
    while x < x1 - s * 0.6:
        c = R.choice(PAINTS)
        [
            r.lathe(
                x,
                y - s,
                z + k * s * 2.1,
                [
                    (s * 0.94, 0),
                    (s * 0.94, s * 0.5),
                    (s * 0.94, s * 1.5),
                    (s * 0.94, s * 2),
                    (s, s * 2),
                    (s * 0.85, s * 2.02),
                    (0, s * 1.96),
                ],
                [STEEL, c, STEEL, STEEL, STEEL, STEEL],
                10,
            )
            for k in range(R.randint(1, 2))
        ]
        x += s * 2.05


def sandal(r, M, c, s=1.0):
    out = [
        (0.0, -0.125),
        (0.032, -0.105),
        (0.03, -0.02),
        (0.044, 0.06),
        (0.03, 0.12),
        (-0.012, 0.13),
        (-0.04, 0.07),
        (-0.03, -0.02),
        (-0.032, -0.105),
    ]
    top = [M @ Vector((x * s, y * s, 0.018)) for x, y in out]
    low = [M @ Vector((x * s, y * s, 0)) for x, y in out]
    k = plain(13, 3)(0, 0)
    d = c(0, 0)
    r.face(top, [k] * len(top))
    [r.face([low[i], low[(i + 1) % 9], top[(i + 1) % 9], top[i]], [d] * 4) for i in range(9)]
    a = [Vector((0.042 * math.cos(t) * s, 0.05 * s, 0.018 + 0.045 * math.sin(t) * s)) for t in np.linspace(0, PI, 6)]
    [
        r.sheet(
            M @ (p + Vector((0, -0.022, 0))),
            M @ (p + Vector((0, 0.022, 0))),
            M @ (q + Vector((0, 0.022, 0))),
            M @ (q + Vector((0, -0.022, 0))),
            c,
        )
        for p, q in itertools.pairwise(a)
    ]


def pairs(r, x0, x1, y, z):
    x = x0 + 0.1
    Matrix.Rotation(math.radians(24), 4, "X")
    while x < x1 - 0.08:
        c = plain(R.choice([3, 13, 14, 4, 10, 12, 11]), R.choice([2, 8]))
        s = R.uniform(0.8, 1.05)
        [
            sandal(
                r,
                Matrix.Translation((x + d, y - 0.13, z + 0.06)) @ Matrix.Rotation(PI, 4, "Z") @ Matrix.Rotation(math.radians(-22), 4, "X"),
                c,
                s,
            )
            for d in (-0.045, 0.045)
        ]
        x += 0.22
