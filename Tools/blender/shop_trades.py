"""The rooms of the other trades."""

import math

import numpy as np
from mathutils import Matrix
from shop_fittings import bench, chair, counter, shelves, showcase, table
from shop_goods import along, pairs, sandal
from shop_kit import (
    BACK,
    BLACK,
    BRASS,
    BROWN,
    GREEN,
    IRON,
    PAINTS,
    PI,
    SHINE,
    STEEL,
    WHITE,
    R,
    cell,
    plain,
    whole,
)
from shop_small_goods import (
    bottles,
    calendar,
    fan,
    folded,
    news,
    packets,
    spines,
    strips,
)


def barber(r):
    for y in (-1.15, -2.45):
        r.put("BarberShopChair_01", 0.3, y, 0, -90, 0.92, 2600, solid=True)
        r.wood(1.4, 1.44, y - 0.5, y + 0.5, 0.98, 2.02)
        r.sheet((1.395, y - 0.46, 1.02), (1.395, y + 0.46, 1.02), (1.395, y + 0.46, 1.98), (1.395, y - 0.46, 1.98), SHINE)
        r.box(1.1, 1.44, y - 0.55, y + 0.55, 0.84, 0.875, WHITE)
        r.wood(1.14, 1.44, y - 0.53, y + 0.53, 0.55, 0.84)
        bottles(r, 0, 0, 0, 0)
        for k in range(7):
            z = R.uniform(0.12, 0.22)
            c = R.choice(PAINTS)
            r.lathe(
                1.36,
                y - 0.48 + k * 0.07,
                0.875,
                [(0.022, 0), (0.024, z * 0.7), (0.01, z * 0.8), (0.01, z), (0, z)],
                [c, c, WHITE, WHITE],
                8,
            )
        r.box(1.18, 1.3, y + 0.22, y + 0.4, 0.875, 0.905, cell("cloth", 8, 4 + int(-y * 3)))
        r.lathe(1.25, y + 0.08, 0.875, [(0, 0), (0.05, 0), (0.06, 0.05), (0.055, 0.05), (0.04, 0.012)], STEEL, 12)
        r.box(1.385, 1.44, y - 0.4, y + 0.4, 2.08, 2.12, plain(0, 6))
    r.hit(1.1, 1.45, -3.0, -0.6, 0, 0.9)
    r.put("painted_wooden_bench", -1.18, -1.4, 0, 90, 0.72, 600, solid=True)
    r.put("painted_wooden_bench", -1.18, -2.65, 0, 90, 0.72, 600, solid=True)
    news(r, -1.12, -1.6, 0.475, 70, 2)
    [news(r, -1.1, -2.6 - 0.02 * k, 0.475 + 0.004 * k, 80 + 9 * k, 5 + k) for k in range(3)]
    r.rod((-1.3, BACK + 0.12, 1.9), (-0.1, BACK + 0.12, 1.9), 0.01, STEEL)
    [
        r.sheet(
            (x + 0.17, BACK + 0.125, 1.35), (x - 0.17, BACK + 0.13, 1.35), (x - 0.16, BACK + 0.12, 1.905), (x + 0.16, BACK + 0.12, 1.905), c
        )
        for x, c in ((-1.1, WHITE), (-0.7, plain(10, 1)), (-0.3, WHITE))
    ]
    r.put("wall_clock", 0.5, BACK + 0.05, 1.95, 180, 1, 500)
    calendar(r, 0.5, 1.45)
    [r.box(-1.44, -1.425, -0.95 - k * 0.6, -0.55 - k * 0.6, 1.5, 2.05, cell("papers", 4, 8 + k)) for k in range(4)]
    r.wood(-1.45, -0.35, -0.06, -0.03, 0.75, 1.7, look="blue")
    fan(r)
    return {"keeper": (-0.6, -1.8), "stand": (-0.1, 0.35)}


def stationery(r):
    pens = along(["stationery_supplies"], 0.34, 700)
    showcase(r, -1.38, 0.75, -0.9, -0.4, 0.42, 1.0, [lambda *q: spines(*q, 0.16), pens], foot=whole("blue"))
    [r.box(-1.25 + k * 0.24, -1.05 + k * 0.24, -0.8, -0.52, 1.0, 1.0 + 0.02 * (3 + k % 4), cell("books", 8, 9 * k + 3)) for k in range(5)]
    r.put("stationery_supplies", 0.25, -0.62, 1.0, 180, 1, 900)
    r.put("stationery_supplies", 0.55, -0.6, 1.0, 170, 0.9, 900)
    shelves(
        r,
        [
            spines,
            lambda *q: packets(*q, 0.24, "books", 8, (0.12, 0.2)),
            spines,
            lambda *q: packets(*q, 0.2, "cartons"),
            spines,
            lambda *q: packets(*q, 0.26),
        ],
        low=0.25,
        high=2.5,
    )
    shelves(r, [spines] * 5, 1.0, 2.9, low=0.4, high=2.2, deep=0.24, side=-1)
    r.rod((-1.42, 0.02, 2.36), (1.42, 0.02, 2.36), 0.006, IRON)
    [
        r.sheet((x + 0.1, 0.03, 2.08), (x - 0.1, 0.03, 2.08), (x - 0.1, 0.02, 2.36), (x + 0.1, 0.02, 2.36), cell("papers", 4, 8 + k % 8))
        for k, x in enumerate(np.arange(-1.3, 0.6, 0.22))
    ]
    for k, x in enumerate((0.72, 0.98, 1.24)):
        c = PAINTS[k * 3 % 9]
        r.lathe(
            x,
            -0.02,
            1.72,
            [(0, 0), (0.13, 0.02), (0.15, 0.1), (0.14, 0.32), (0.08, 0.4), (0, 0.41)],
            [c, c, plain(3), c, c],
            10,
            scale=(1, 0.6),
        )
        r.lathe(x, 0.06, 1.75, [(0.0, 0), (0.1, 0.02), (0.1, 0.16), (0, 0.18)], plain(3), 8, scale=(1, 0.5))
        r.rod((x, 0, 2.12), (x, 0.02, 2.36), 0.008, BLACK)
    r.put("football", 1.05, -0.6, 2.0, 0, 1, 500)
    [
        r.lathe(1.2 + 0.06 * k, -0.35, 0.0, [(0.02, 0), (0.025, 0.1), (0.028, 0.75), (0.008, 0.85), (0.012, 0.92)], PAINTS[k * 2], 8)
        for k in range(3)
    ]
    fan(r)
    return {"keeper": (-0.3, -1.5), "stand": (-0.3, 0.3)}


def medicals(r):
    def c(*q):
        return packets(*q, 0.17, "cartons", 8, (0.06, 0.13), 2)

    showcase(
        r,
        -1.4,
        1.0,
        -0.85,
        -0.4,
        0.4,
        1.02,
        [lambda *q: packets(*q, 0.18, "cartons"), lambda *q: bottles(*q, 0.16, [WHITE, BROWN, GREEN])],
        foot=WHITE,
    )
    shelves(r, [c] * 8, low=0.2, high=2.6, look="plank")
    shelves(r, [c] * 7, -3.1, -1.0, low=0.3, high=2.4, deep=0.22, side=1)
    shelves(r, [c] * 7, 1.0, 3.1, low=0.3, high=2.4, deep=0.22, side=-1)
    r.put("CashRegister_01", -1.0, -0.62, 1.02, 180, 0.5, 800)
    r.box(0.1, 0.42, -0.72, -0.5, 1.02, 1.06, cell("papers", 4, 2))
    r.box(1.1, 1.38, 0.08, 0.11, 1.95, 2.05, GREEN)
    r.box(1.19, 1.29, 0.08, 0.11, 1.86, 2.14, GREEN)
    r.put("metal_stool_02", 0, -1.6, 0, 0, 1.1, 400)
    fan(r)
    return {"keeper": (-0.2, -1.35), "stand": (-0.2, 0.3)}


def textiles(r):
    shelves(r, [folded] * 5, low=0.25, high=2.5)
    shelves(r, [folded] * 5, -3.0, -1.0, low=0.3, high=2.4, side=1)
    counter(r, -1.0, 0.75, -1.5, -0.7, 0.78, "wood")
    for k in range(5):
        y = -1.35 + k * 0.14
        r.box(-0.8 + 0.05 * k, 0.4 + 0.05 * k, y - 0.06, y + 0.06, 0.78, 0.80 + 0.008 * k, cell("cloth", 8, 7 * k + 2))
    r.rod((-1.42, -0.05, 2.42), (1.42, -0.05, 2.42), 0.014, STEEL)
    for k, x in enumerate(np.arange(-1.25, 1.4, 0.3)):
        if -0.55 < x < 0.5:
            continue
        c = cell("cloth", 8, 5 * k + 1)
        n = 6

        def y(j, k=k):
            return -0.05 + 0.03 * math.sin(j * 1.9 + k)

        [
            r.sheet(
                (x + 0.13 - j * 0.26 / n, y(j), 0.85),
                (x + 0.13 - (j + 1) * 0.26 / n, y(j + 1), 0.85),
                (x + 0.13 - (j + 1) * 0.26 / n, y(j + 1) * 0.6 - 0.02, 2.42),
                (x + 0.13 - j * 0.26 / n, y(j) * 0.6 - 0.02, 2.42),
                lambda u, v, j=j, c=c, n=n: c((j + u) / n, v),
            )
            for j in range(n)
        ]
    for k in range(5):  # shirts on hangers along the other wall
        y = -1.0 - k * 0.4
        c = cell("cloth", 8, 11 * k + 6)
        r.sheet((-1.4, y + 0.2, 1.25), (-1.4, y - 0.2, 1.25), (-1.4, y - 0.22, 1.9), (-1.4, y + 0.22, 1.9), c)
        r.sheet((-1.4, y + 0.2, 1.6), (-1.39, y + 0.34, 1.62), (-1.39, y + 0.24, 1.9), (-1.4, y + 0.18, 1.9), c)
        r.sheet((-1.39, y - 0.34, 1.62), (-1.4, y - 0.2, 1.6), (-1.4, y - 0.18, 1.9), (-1.39, y - 0.24, 1.9), c)
    r.put("metal_stool_02", 0.2, -0.35, 0, 0, 1, 400)
    fan(r)
    return {"keeper": (-0.1, -1.95), "stand": (0, 0.3)}


def footwear(r):
    shelves(r, [pairs] * 7, low=0.25, high=2.4, look="plank")
    shelves(r, [pairs] * 6, -3.0, -0.6, low=0.3, high=2.1, deep=0.26, side=1)
    shelves(r, [pairs] * 6, 0.6, 3.0, low=0.3, high=2.1, deep=0.26, side=-1)
    bench(r, 0, -2.25, 90, 1.1)
    counter(r, -0.45, 0.45, -0.6, -0.2, 0.9, "blue")
    packets(r, -0.4, 0.4, -0.25, 0.9, 0.16, "cartons", 8, (0.26, 0.34), 2)
    r.rod((-1.42, 0.0, 2.4), (1.42, 0.0, 2.4), 0.008, IRON)
    [
        sandal(r, Matrix.Translation((x, 0.0, 2.08)) @ Matrix.Rotation(-PI / 2, 4, "X"), plain(R.choice([3, 4, 10, 12, 13]), 8))
        for x in np.arange(-1.35, 1.4, 0.1)
    ]
    r.put("rubber_boots", 1.0, 0.1, 0, 180, 0.9, 500)
    fan(r)
    return {"keeper": (0.0, -0.95), "stand": (0, 0.35)}


def reading(r):
    table(r, 0, -1.7, 90, 2.0, 0.85, "wood")
    [bench(r, x, -1.7, 90, 1.9) for x in (-0.75, 0.75)]
    [news(r, R.uniform(-0.2, 0.2), -2.5 + k * 0.36, 0.752 + 0.002 * k, R.choice([90, 80, 100, 270]), k) for k in range(6)]
    shelves(r, [spines] * 6, low=0.2, high=2.5)
    shelves(r, [spines] * 6, -3.0, -1.0, low=0.2, high=2.4, deep=0.24, side=1)
    r.put("wall_clock", -0.0, BACK + 0.05, 2.62, 180, 1, 400)
    [r.box(-1.44, -1.425, -1.0 - k * 0.5, -0.62 - k * 0.5, 1.45, 1.98, cell("papers", 4, k + 8)) for k in range(5)]
    table(r, -1.05, -0.45, 0, 0.7, 0.5)
    chair(r, -1.05, -0.95, 0)
    r.box(-1.2, -0.95, -0.55, -0.35, 0.75, 0.78, cell("books", 8, 8))
    bench(r, 0.7, 0.6, 0, 1.3, "plank")
    fan(r)
    return {"keeper": (-0.1, -0.33), "stand": (-0.35, 0.75)}


def counter_(r):
    def small(*q):
        return packets(*q, 0.1, "cartons", 8, (0.05, 0.11))

    showcase(r, -1.4, 0.7, -0.85, -0.42, 0.35, 1.0, [small, small, small], foot=BLACK)
    showcase(
        r,
        0.72,
        1.12,
        -2.2,
        -0.42,
        0.35,
        1.0,
        [
            lambda q, x0, x1, y, z: [
                q.box(x0 + 0.02, x1 - 0.02, y - 0.1 - k * 0.2, y - k * 0.2, z, z + 0.1, cell("cartons", 8, R.randrange(64)))
                for k in range(8)
            ]
        ]
        * 3,
        foot=BLACK,
    )
    shelves(
        r,
        [
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.1, 0.18)),
            small,
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.1, 0.16)),
            small,
            lambda *q: packets(*q, 0.2, "packets"),
            small,
        ],
        low=0.8,
        high=2.5,
        look="plank",
    )
    r.put("Television_01", -1.0, -0.62, 1.0, 180, 0.8, 700)
    r.put("wall_clock", 1.42, -2.7, 1.9, 90, 1, 400)
    [strips(r, x, -0.1, 2.4, 6, "cartons") for x in np.arange(-1.35, 0.7, 0.16)]
    r.rod((-1.42, -0.1, 2.4), (0.8, -0.1, 2.4), 0.006, IRON)
    r.put("metal_stool_02", -0.3, -0.1, 0, 0, 1.2, 500, solid=True)
    fan(r)
    return {"keeper": (-0.3, -1.4), "stand": (0.45, 0.3)}


def furniture(r):
    r.wood(-1.35, -0.2, BACK + 0.05, BACK + 0.6, 0.08, 1.95, solid=True)
    [r.wood(-1.32 + k * 0.56, -0.79 + k * 0.56, BACK + 0.6, BACK + 0.625, 0.14, 1.9) for k in range(2)]
    [r.lathe(-0.82 + k * 0.09, BACK + 0.64, 1.0, [(0, 0), (0.012, 0.005), (0.012, 0.09), (0, 0.095)], BRASS, 6) for k in range(2)]
    r.sheet((-0.3, BACK + 0.628, 0.5), (-0.68, BACK + 0.628, 0.5), (-0.68, BACK + 0.628, 1.75), (-0.3, BACK + 0.628, 1.75), SHINE)
    r.put("wooden_display_shelves_01", 0.75, BACK + 0.25, 0, 180, 1.1, 900, solid=True)
    table(r, -0.75, -1.7, 0, 1.15, 0.75)
    [r.put("plastic_monobloc_chair_01", 1.05, -0.25, 0.075 * k, 180 + k, 1, 700) for k in range(7)]
    r.hit(0.7, 1.4, -0.6, 0.1, 0, 1.3)
    r.put("painted_wooden_bench", -0.8, 0.3, 0, 0, 1.05, 600, solid=True)
    [chair(r, -1.0 + k * 0.5, -1.15, 180) for k in range(2)]
    r.wood(0.35, 1.35, -2.75, -0.95, 0.28, 0.33, solid=True)
    r.wood(0.35, 1.35, -2.8, -2.74, 0, 0.95)
    r.wood(0.35, 1.35, -0.95, -0.9, 0, 0.6)
    r.box(0.38, 1.32, -2.72, -0.98, 0.33, 0.45, cell("cloth", 8, 12))
    [r.put("wooden_stool_01", -1.15 + 0.45 * k, -0.35, 0, 30 * k, 1, 500) for k in range(2)]
    r.put("wall_clock", -0.1, BACK + 0.05, 2.1, 180, 1, 400)
    table(r, -0.75, -2.35, 0, 1.0, 0.5)
    r.put("Television_01", -0.75, -2.35, 0.75, 180, 0.9, 800)
    fan(r)
    return {"keeper": (0.3, -0.5), "stand": (0.1, 0.45)}
