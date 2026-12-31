"""The market's rooms: vegetables, fish and sacks of grain."""

import math

from mathutils import Matrix
from shop_fittings import chair, counter, table, tiled
from shop_goods import bananas, crate, full_sack, sack
from shop_kit import (
    BACK,
    BLACK,
    BLUE,
    BROWN,
    PI,
    STEEL,
    WHITE,
    R,
    cell,
    plain,
    whole,
)
from shop_small_goods import (
    calendar,
    fan,
    scales,
)


def vegetables(r):
    r.wood(-1.4, 1.4, -0.3, 0.1, 0.55, 0.58, look="plank")
    r.wood(-1.4, 1.4, 0.1, 0.5, 0.33, 0.36, look="plank")
    r.wood(-1.4, 1.4, 0.5, 0.9, 0.1, 0.13, look="plank")
    [r.wood(x - 0.03, x + 0.03, -0.3, 0.9, 0, z, look="plank") for x, z in ((-1.35, 0.1), (0, 0.1), (1.35, 0.1))]
    [r.wood(x - 0.03, x + 0.03, -0.3, y, 0, z, look="plank") for x in (-1.35, 0, 1.35) for y, z in ((0.1, 0.55), (0.5, 0.33))]
    r.hit(-1.4, 1.4, -0.3, 0.1, 0, 0.7)
    r.hit(-1.4, 1.4, 0.1, 0.9, 0, 0.45)
    goods = [
        ("yellow_onion", 24, 1),
        ("sweet_potato", 22, 1),
        ("lemon", 26, 0.8),
        ("greens", 0, 1),
        ("chilli", 0, 1),
        ("food_ginger_01", 5, 0.45),
        ("food_pomegranate_01", 14, 0.95),
        ("food_apple_01", 16, 0.9),
        ("food_lime_01", 26, 0.9),
        ("greens", 0, 1),
        ("yellow_onion", 24, 0.9),
        ("sweet_potato", 22, 1),
        ("lemon", 24, 0.8),
        ("food_pomegranate_01", 14, 1),
        ("greens", 0, 1),
    ]
    for k, (item, n, s) in enumerate(goods):
        row, c = divmod(k, 5)
        crate(r, -1.1 + c * 0.55, (-0.1, 0.3, 0.7)[row], (0.58, 0.36, 0.13)[row], item, n, 0, 0, 56, scale=s, spread=(0.2, 0.13))
    counter(r, 0.3, 1.38, -1.35, -0.8, 0.9, "plank")
    scales(r, 0.75, -1.05, 0.9)
    r.rod((-1.42, 0.25, 2.36), (1.42, 0.25, 2.36), 0.016, BROWN)
    [bananas(r, x, 0.25, 2.36, n) for x, n in ((-1.2, 3), (-0.85, 2), (-0.45, 3), (0.5, 1), (0.9, 2), (1.25, 2))]
    for k in range(9):
        a, d = R.uniform(0, 6.3), 0.28 * math.sqrt(R.random())
        r.lathe(
            -0.9 + d * math.cos(a),
            -1.1 + d * math.sin(a),
            0.0 if k < 6 else 0.17,
            [(0, 0), (0.07, 0.02), (0.105, 0.1), (0.09, 0.19), (0.03, 0.23), (0, 0.23)],
            plain(7 if k % 3 else 5, 3),
            10,
        )
    for x, y in ((-1.1, -1.9), (-0.7, -2.1), (-1.15, -2.4)):
        r.lathe(
            x, y, 0, [(0, 0.03), (0.1, 0), (0.19, 0.06), (0.2, 0.13), (0.13, 0.22), (0.03, 0.2), (0.02, 0.26), (0, 0.26)], plain(5, 2), 14
        )
    [
        crate(r, 0.2 + c * 0.6, BACK + 0.3, z, i, n, tris=50)
        for c, z, i, n in (
            (0, 0, "yellow_onion", 18),
            (1, 0, "sweet_potato", 18),
            (0, 0.2, "yellow_onion", 20),
            (1, 0.2, "greens", 0),
            (1.7, 0, "food_lime_01", 20),
        )
    ]
    [full_sack(r, -0.75, BACK + 0.4, 0.2 * k, 4 * k) for k in range(4)]
    return {"keeper": (-0.1, -0.95), "stand": (0, 1.35)}


def sacks(r):
    [
        sack(r, x, y, t, 1.05, h)
        for x, y, t, h in (
            (-1.15, -0.05, "cardamom", 0.62),
            (-0.58, -0.02, "pepper", 0.6),
            (0, -0.05, "coffee", 0.62),
            (-1.15, -0.62, "cardamom", 0.66),
            (-0.58, -0.6, "cardamom", 0.62),
            (1.15, 0.05, "pepper", 0.55),
        )
    ]
    for x, n in ((-0.98, 7), (-0.05, 6), (0.95, 4)):
        [full_sack(r, x + R.uniform(-0.03, 0.03), BACK + 0.4, 0.19 * k, R.uniform(-5, 5)) for k in range(n)]
        r.hit(x - 0.42, x + 0.42, BACK, BACK + 0.7, 0, 0.19 * n)
    [full_sack(r, -0.98, BACK + 1.0, 0.19 * k, R.uniform(-4, 4)) for k in range(4)]
    r.hit(-1.4, -0.55, BACK + 0.7, BACK + 1.3, 0, 0.8)
    table(r, 0.85, -1.25, 0, 1.0, 0.6)
    chair(r, 0.85, -1.85, 0)
    r.box(0.6, 0.85, -1.35, -1.1, 0.75, 0.775, cell("books", 8, 5))
    r.put("CashRegister_01", 1.12, -1.25, 0.75, 180, 0.5, 700)
    r.box(0.35, 0.85, -0.75, -0.25, 0.04, 0.12, plain(8, 2))
    r.box(0.3, 0.36, -0.55, -0.45, 0, 1.0, plain(8, 2))
    r.box(0.24, 0.42, -0.62, -0.38, 1.0, 1.2, plain(1))
    r.box(0.42, 0.423, -0.58, -0.42, 1.06, 1.14, BLACK)
    r.hit(0.3, 0.85, -0.75, -0.25, 0, 0.3)
    r.put("wicker_basket_01", 0.1, -1.3, 0, 20, 1.2, 500)
    calendar(r, 0.95, 1.7)
    fan(r)
    return {"keeper": (0.05, -1.5), "stand": (0.35, 0.55)}


def fish(r):
    tiled(r, 1.7)
    r.box(-1.4, 1.2, -0.55, 0.15, 0, 0.8, whole("tiles"), solid=True)
    r.box(-1.42, 1.22, -0.58, 0.18, 0.8, 0.85, plain(1))
    Matrix.Rotation(PI / 2, 4, "X")
    for k in range(34):
        c, row = k % 9, k // 9
        s = (1.0, 1.35, 0.8, 1.1)[row % 4]
        x, y = -1.22 + c * (0.15 if row != 1 else 0.17), 0.02 - row * 0.155
        M = Matrix.Rotation(math.radians(R.uniform(60, 82)), 4, "Z") @ Matrix.Rotation(PI / 2, 4, "Y")
        body = plain((1, 0, 5, 6)[row], 13)
        r.lathe(
            x,
            y,
            0.872,
            [
                (0, -0.11 * s),
                (0.012 * s, -0.1 * s),
                (0.026 * s, -0.05 * s),
                (0.028 * s, 0),
                (0.014 * s, 0.07 * s),
                (0.006 * s, 0.1 * s),
                (0.022 * s, 0.135 * s),
                (0, 0.13 * s),
            ],
            [body] * 7,
            8,
            M,
            scale=(0.8, 1.5),
        )
    r.wood(0.65, 1.1, -0.42, 0.02, 0.85, 0.92, look="plank")
    r.box(0.72, 0.95, -0.2, -0.14, 0.92, 0.925, STEEL)
    r.box(0.95, 1.06, -0.185, -0.155, 0.92, 0.94, BLACK)
    scales(r, 0.4, -0.38, 0.85)
    [r.box(-1.3 + k * 0.62, -0.75 + k * 0.62, -1.9, -1.4, 0, 0.36, (WHITE, plain(10), WHITE)[k], solid=True) for k in range(3)]
    [r.box(-1.32 + k * 0.62, -0.73 + k * 0.62, -1.92, -1.38, 0.36, 0.4, (BLUE, WHITE, BLUE)[k]) for k in range(3)]
    r.put("Barrel_01", 1.1, -2.9, 0, 0, 0.95, 600, solid=True)
    r.put("plastic_container", -0.6, -2.9, 0, 0, 1, 500, solid=True)
    r.lathe(
        0.3, -2.9, 0, [(0, 0), (0.16, 0), (0.2, 0.34), (0.215, 0.35), (0.2, 0.33), (0.17, 0.28), (0, 0.27)], [BLUE] * 5 + [plain(9, 9)], 14
    )
    return {"keeper": (-0.2, -1.0), "stand": (-0.2, 0.7)}
