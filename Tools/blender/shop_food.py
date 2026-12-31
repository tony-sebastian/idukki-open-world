"""The rooms that sell food."""

import math

import numpy as np
from mathutils import Vector
from shop_fittings import bench, board, chair, counter, fridge, shelves, showcase, table, tiled
from shop_goods import bananas, buns, cakes, crate, sack, snacks
from shop_kit import (
    BACK,
    BLACK,
    BRASS,
    BROWN,
    COPPER,
    CREAM,
    DARK,
    GREY,
    IRON,
    RED,
    STEEL,
    TAN,
    WHITE,
    YELLOW,
    R,
    plain,
)
from shop_small_goods import (
    bottles,
    calendar,
    fan,
    glasses,
    jars,
    news,
    packets,
    scales,
    strips,
)


def boiler(s, r):
    sx, sy = s * 0.33, -0.52
    r.lathe(
        sx,
        sy,
        0.9,
        [
            (0.13, 0),
            (0.15, 0.02),
            (0.15, 0.05),
            (0.17, 0.06),
            (0.17, 0.46),
            (0.15, 0.5),
            (0.1, 0.56),
            (0.06, 0.58),
            (0.06, 0.62),
            (0.075, 0.66),
            (0, 0.68),
        ],
        [IRON, IRON, BRASS, COPPER, BRASS, BRASS, BRASS, BRASS, BRASS, BRASS],
        20,
    )
    r.rod((sx, sy + 0.16, 1.03), (sx, sy + 0.25, 1.03), 0.013, BRASS)
    r.rod((sx, sy + 0.24, 0.985), (sx, sy + 0.24, 1.07), 0.012, BRASS)
    return sx, sy


# ---- the shops
def tea_(r, other=False):
    s = -1 if other else 1

    def across(a, b):
        return (min(s * a, s * b), max(s * a, s * b))

    look = "blue" if other else "wood"
    a, b = across(0.05, 1.38)
    counter(r, a, b, -0.85, -0.2, 0.9, look)
    c, d = across(0.68, 1.34)
    showcase(r, c, d, -0.75, -0.24, 0.9, 1.5, [snacks, snacks])
    sx, sy = boiler(s, r)
    [
        r.lathe(sx, sy, 0.9 + z, [(0.172, 0), (0.176, 0.01), (0.172, 0.02)], BRASS, 20) for z in (0.12, 0.26, 0.4)
    ]  # the boiler that hisses all day
    e, f = across(0.12, 0.56)
    glasses(r, e, f, -0.27, 0.9)
    r.put("metal_jug", s * 0.6, -0.68, 0.9, 40, 0.9, 400)
    strips(r, s * 1.42 - s * 0.06, -0.12, 2.3, 10)
    strips(r, s * 1.42 - s * 0.16, -0.12, 2.3, 8)
    r.rod((-1.42, 0.12, 2.36), (1.42, 0.12, 2.36), 0.015, BROWN)
    [bananas(r, s * x, 0.12, 2.36, n) for x, n in ((0.3, 2), (0.62, 2), (0.95, 1))]
    shelves(r, [jars, lambda *q: jars(*q, 0.2), lambda *q: packets(*q, 0.2)], *across(0.1, 1.4), low=1.15, high=2.3, look=look)
    g, h = across(0.12, 1.36)
    counter(r, g, h, BACK + 0.05, BACK + 0.6, 0.82, "plank")
    r.put("small_lpg_tank", s * 0.2, -2.6, 0, 30, 1, 800, solid=True)
    r.lathe(s * 0.75, BACK + 0.36, 0.82, [(0.2, 0), (0.2, 0.03), (0.1, 0.035), (0.1, 0.07), (0, 0.07)], DARK, 14)
    r.lathe(s * 0.75, BACK + 0.36, 0.89, [(0, 0), (0.13, 0), (0.15, 0.03), (0.15, 0.17), (0.165, 0.175), (0.14, 0.16)], STEEL, 16)
    r.put("brass_pot_01", s * 1.15, BACK + 0.34, 0.82, 0, 0.9, 500)
    table(r, -s * 0.85, -2.0, 90, 1.25, 0.58, look)
    bench(r, -s * 1.27, -2.0, 90, 1.25, look)
    bench(r, -s * 0.4, -2.0, 90, 1.25, look)
    news(r, -s * 0.85, -1.85, 0.75, 12, 1)
    glasses(r, -0.9 * s - 0.05, -0.9 * s + 0.1, -2.35, 0.75)
    bench(r, -s * 0.75, 0.62, 0, 1.3, "plank")
    news(r, -s * 0.95, 0.62, 0.455, 80, 3)
    board(r, -s * 0.85, BACK + 0.01, 1.35)
    calendar(r, -s * 0.25, 1.8)
    fan(r)
    return {"keeper": (s * 0.7, -1.35), "stand": (s * 0.5, 0.35)}


def tea_two(r):
    return tea_(r, True)


def bakery(r):
    showcase(r, -0.55, 1.4, -0.95, -0.35, 0.32, 1.28, [buns, cakes, snacks], foot=RED)
    r.box(-0.56, 1.41, -0.96, -0.33, 0, 0.06, STEEL)
    r.put("CashRegister_01", -0.3, -0.68, 1.28, 180, 0.55, 900)
    jars(r, 0.15, 1.35, -0.72, 1.28, 0.26)
    shelves(
        r,
        [
            lambda *q: packets(*q, 0.3),
            lambda *q: jars(*q, 0.26),
            lambda *q: packets(*q, 0.3),
            lambda *q: packets(*q, 0.28, size=(0.12, 0.2)),
            lambda *q: jars(*q, 0.24),
        ],
        -0.7,
        1.4,
        look="wood",
    )
    fridge(r, -1.08, BACK + 0.36)
    [strips(r, x, -0.1, 2.42, R.randint(7, 11)) for x in np.arange(-1.35, 1.4, 0.13) if abs(x + 0.3) > 0.35]
    r.rod((-1.42, -0.1, 2.42), (1.42, -0.1, 2.42), 0.008, IRON)
    shelves(r, [lambda *q: packets(*q, 0.24)] * 4, -2.6, -1.1, low=0.5, high=2.0, deep=0.24, side=1)
    r.put("metal_stool_02", -1.1, -1.1, 0, 0, 1, 500, solid=True)
    r.box(-1.2, -0.75, 0.15, 0.5, 0.0, 0.32, plain(10))
    crate(r, -0.98, 0.32, 0.32, "food_apple_01", 16, tris=90)
    fan(r)
    return {"keeper": (0.4, -1.45), "stand": (0.4, 0.3)}


def provision(r):
    counter(r, -0.95, 0.75, -1.05, -0.5, 0.92, "wood")
    scales(r, -0.65, -0.78, 0.92)
    jars(r, -0.35, 0.7, -0.62, 0.92, 0.2, [CREAM, BROWN, TAN, YELLOW])
    shelves(
        r,
        [
            lambda *q: packets(*q, 0.3, size=(0.12, 0.18)),
            lambda *q: packets(*q, 0.26, rows=2),
            lambda *q: packets(*q, 0.3),
            lambda *q: packets(*q, 0.26),
            lambda *q: jars(*q, 0.24),
            lambda *q: packets(*q, 0.28),
        ],
        low=0.2,
        high=2.55,
    )
    shelves(r, [lambda *q: packets(*q, 0.28)] * 5, -3.0, -1.3, low=0.3, high=2.3, deep=0.26, side=1)
    shelves(r, [lambda *q: packets(*q, 0.24), bottles] * 2, 1.3, 3.0, low=0.3, high=2.1, deep=0.26, side=-1)
    [
        sack(r, x, y, t, s, h)
        for x, y, t, s, h in (
            (-1.15, 0.12, "rice", 1, 0.55),
            (-0.62, 0.16, "chilli", 0.95, 0.5),
            (-1.12, -0.42, "coffee", 0.9, 0.5),
            (1.15, -0.05, "rice", 1, 0.6),
            (0.68, 0.2, "pepper", 0.85, 0.42),
        )
    ]
    [strips(r, x, -0.15, 2.42, R.randint(6, 12)) for x in np.arange(-0.9, 1.0, 0.12)]
    r.rod((-1.42, -0.15, 2.42), (1.42, -0.15, 2.42), 0.008, IRON)
    bananas(r, 1.2, 0.2, 2.4, 2)
    bananas(r, -1.2, 0.2, 2.4, 1)
    [r.put("oil_tin", 1.1 - 0.14 * k, -0.75, 0.0, 90, 1.5, 300) for k in range(2)]
    fan(r)
    return {"keeper": (-0.1, -1.6), "stand": (-0.1, 0.75)}


def meals(r):
    tiled(r, 1.35)
    for x, y in ((-0.95, -1.55), (-0.95, -2.85), (0.85, -2.85)):
        table(r, x, y, 0, 0.95, 0.6, "blue")
        chair(r, x - 0.2, y + 0.62, 180)
        r.put("metal_jug", x + 0.3, y, 0.75, R.uniform(0, 360), 0.8, 300)
        glasses(r, x - 0.1, x + 0.05, y + 0.1, 0.75, False)
        r.lathe(x - 0.28, y + 0.05, 0.75, [(0, 0), (0.13, 0), (0.15, 0.015), (0.13, 0.008)], STEEL, 16)
    counter(r, 0.35, 1.4, -1.05, -0.5, 0.95, "wood")
    r.put("CashRegister_01", 1.1, -0.78, 0.95, 180, 0.55, 800)
    jars(r, 0.4, 0.85, -0.62, 0.95, 0.2)
    r.lathe(-0.85, -0.05, 0.0, [(0.3, 0), (0.32, 0.7), (0.34, 0.72)], DARK, 18)
    r.lathe(-0.85, -0.05, 0.72, [(0.34, 0), (0.36, 0.02), (0.36, 0.05), (0, 0.05)], plain(3, 1), 20)
    r.hit(-1.2, -0.5, -0.4, 0.3, 0, 0.78)
    for k in range(4):
        a = k * 1.6
        r.lathe(
            -0.85 + 0.19 * math.cos(a),
            -0.05 + 0.19 * math.sin(a),
            0.77,
            [(0, 0), (0.085, 0), (0.09, 0.008), (0, 0.014)],
            plain(15, 1 + k % 2),
            14,
        )
    counter(r, -1.42, -0.3, -1.0, -0.45, 0.8, "plank")
    [
        r.lathe(
            x,
            -0.72,
            0.8,
            [(0, 0), (0.13, 0), (0.16, 0.04), (0.16, 0.2), (0.175, 0.205), (0.15, 0.19), (0, 0.17)],
            [STEEL] * 5 + [plain(c, 2)],
            16,
        )
        for x, c in ((-1.18, 4), (-0.8, 6), (-0.48, 0))
    ]
    r.box(1.0, 1.4, -1.9, -1.45, 0.75, 0.82, WHITE)
    r.rod((1.4, -1.68, 1.05), (1.24, -1.68, 1.05), 0.012, STEEL)
    r.put("plastic_jerrycan", 1.2, -1.65, 0, 20, 1, 400)
    board(r, 0.3, BACK + 0.02, 1.45, 0.7, 0.85, 8)
    calendar(r, -0.6, 1.85)
    bananas(r, 1.2, -0.1, 2.35, 1)
    bananas(r, 0.85, -0.1, 2.35, 2)
    fan(r)
    return {"keeper": (0.85, -1.45), "stand": (0.5, 0.3)}


def cool_bar(r):
    def fruit(i, n, s):
        return lambda q, x0, x1, y, z: [
            q.put(i, R.uniform(x0, x1), y - R.uniform(0, 0.28), z + (0.0 if k < n * 0.6 else 0.07), R.uniform(0, 360), s, 80)
            for k in range(n)
        ]

    counter(r, -1.38, 0.7, -0.95, -0.35, 0.95, "blue", plain(0))
    showcase(r, -1.32, -0.2, -0.88, -0.42, 0.95, 1.45, [fruit("food_pomegranate_01", 30, 1), fruit("food_apple_01", 32, 1)])
    r.lathe(
        0.1,
        -0.62,
        0.95,
        [(0.1, 0), (0.1, 0.13), (0.06, 0.14), (0.055, 0.16), (0.08, 0.38), (0.08, 0.4), (0, 0.41)],
        [RED, RED, BLACK, GREY, GREY, BLACK],
        12,
    )
    glasses(r, 0.3, 0.66, -0.5, 0.95, False)
    shelves(
        r,
        [lambda *q: packets(*q, 0.26), bottles, jars, bottles],
        -0.65,
        1.4,
        low=0.9,
        high=2.4,
    )
    fridge(r, -1.08, BACK + 0.36, plain(10))
    counter(r, -0.6, 1.38, BACK + 0.05, BACK + 0.5, 0.85, "blue")
    r.rod((-1.42, 0.0, 2.36), (1.42, 0.0, 2.36), 0.014, BROWN)
    [bananas(r, x, 0.0, 2.36, n) for x, n in ((-1.2, 2), (-0.9, 2), (0.9, 2), (1.25, 1))]
    [r.put("metal_stool_02", x, 0.25, 0, 40 * x, 1.15, 500, solid=True) for x in (-1.0, -0.5)]
    chair(r, 1.0, -1.5, 90)
    table(r, 1.0, -2.2, 0, 0.7, 0.6, "blue")
    board(r, 1.44, -1.4, 5)
    r.v = [Vector(p) for p in r.v]
    fan(r)
    return {"keeper": (-0.2, -1.5), "stand": (0.35, 0.35)}
