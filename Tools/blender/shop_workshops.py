"""The workshop, the hardware shop and the vessel shop."""

import itertools
import math

import numpy as np
from mathutils import Matrix
from shop_fittings import counter, shelves
from shop_goods import pots, tins
from shop_kit import (
    BACK,
    BLACK,
    BLUE,
    GREEN,
    IRON,
    PAINTS,
    PI,
    RED,
    STEEL,
    WHITE,
    YELLOW,
    R,
    plain,
)
from shop_small_goods import (
    fan,
    packets,
)


def hardware(r):
    counter(r, -0.5, 0.85, -1.0, -0.5, 0.92, "plank")
    shelves(
        r,
        [
            lambda *q: tins(*q, 0.1),
            tins,
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.12, 0.2)),
            tins,
            lambda *q: packets(*q, 0.2, "cartons", 8, (0.1, 0.2), 2),
        ],
        low=0.25,
        high=2.5,
        look="plank",
    )
    [r.put("cement_bag", 1.1, -0.0 + R.uniform(-0.02, 0.02), 0.16 * k, R.uniform(-4, 4), 1, 220) for k in range(5)]
    r.hit(0.85, 1.35, -0.35, 0.35, 0, 0.85)
    for k, c in enumerate((RED, BLUE, GREEN, YELLOW)):
        [
            r.lathe(
                -1.18 + (k % 2) * 0.42,
                0.15 - (k // 2) * 0.45,
                0.1 * j,
                [(0, 0), (0.11, 0), (0.15, 0.26), (0.165, 0.27), (0.15, 0.26), (0.115, 0.02)],
                c,
                14,
            )
            for j in range(4)
        ]
    [
        r.lathe(
            -1.36 + 0.035 * k, -1.0 - 0.05 * k, 0, [(0.022, 0), (0.022, 2.5)], WHITE if k % 3 else BLUE, 8, Matrix.Rotation(0.04, 4, "X")
        )
        for k in range(9)
    ]
    [r.put("rusted_spade_01", -1.38, -1.7 - k * 0.25, 1.2, 90, 1, 300) for k in range(4)]
    [r.put("hatchet", x, -0.75, 2.0, 0, 1, 250) for x in (-0.4, -0.25)]
    for k in range(4):  # rolls of pipe and wire hung on the wall
        y, c = -1.5 - k * 0.45, (YELLOW, GREEN, BLACK, BLUE)[k]
        pts = [(1.38, y + 0.2 * math.cos(a), 1.85 + 0.2 * math.sin(a)) for a in np.linspace(0, 2 * PI, 15)]
        [
            [r.rod((p[0] - j * 0.035, p[1], p[2]), (q[0] - j * 0.035, q[1], q[2]), 0.017, c, 5) for p, q in itertools.pairwise(pts)]
            for j in range(2)
        ]
    r.put("plastic_jerrycan", 0.3, -0.72, 0.92, 30, 1, 400)
    r.rod((-0.6, -0.1, 2.4), (0.8, -0.1, 2.4), 0.01, IRON)
    [r.rod((x, -0.1, 2.4), (x, -0.1, 2.1), 0.004, IRON) for x in (0, 0.3, 0.6)]
    [r.lathe(x, -0.1, 1.93, [(0, 0), (0.09, 0.02), (0.12, 0.16), (0.125, 0.165), (0.1, 0.03)], STEEL, 12) for x in (0, 0.3, 0.6)]
    r.put("Barrel_01", 1.12, -2.6, 0, 0, 0.9, 600, solid=True)
    fan(r)
    return {"keeper": (0.2, -1.5), "stand": (0.1, 0.4)}


def workshop(r):
    Matrix()
    [
        r.put("old_tyre", -1.05, -0.1, 0.08 + 0.16 * k, 40 * k, 1, 500, Matrix.Rotation(PI / 2, 4, "X") @ Matrix.Translation((0, 0, -0.3)))
        for k in range(5)
    ]
    r.hit(-1.35, -0.75, -0.4, 0.2, 0, 0.8)
    [r.put("old_tyre", -1.33, -1.1 - k * 0.55, 1.6, 90, 0.9, 450) for k in range(3)]
    r.put("tool_cart", 0.95, -1.6, 0, 200, 1, 900, solid=True)
    r.put("Barrel_01", 1.12, -0.5, 0, 0, 0.95, 600, solid=True)
    counter(r, -0.9, 1.0, BACK + 0.05, BACK + 0.6, 0.88, "plank")
    r.box(-0.9, 1.0, BACK + 0.01, BACK + 0.03, 1.1, 2.2, plain(9, 3))
    [
        r.box(x, x + 0.03, BACK + 0.03, BACK + 0.045, 1.95 - length, 1.95, STEEL)
        or r.lathe(x + 0.015, BACK + 0.05, 1.95, [(0.03, -0.01), (0.035, 0.0), (0.03, 0.01)], STEEL, 8, Matrix.Rotation(PI / 2, 4, "X"))
        for x, length in ((-0.7 + k * 0.13, 0.16 + 0.03 * (k % 6)) for k in range(12))
    ]
    [r.put("oil_tin", -0.7 + k * 0.17, BACK + 0.3, 0.88, 0, 1.2, 250) for k in range(4)]
    r.put("hatchet", 0.35, BACK + 0.06, 1.2, 0, 1, 250)
    r.lathe(0.65, BACK + 0.35, 0.88, [(0, 0), (0.16, 0), (0.19, 0.06), (0.16, 0.05), (0, 0.03)], IRON, 12)
    r.put("plastic_jerrycan", 0.55, -2.4, 0, 60, 1, 400)
    r.put("old_tyre", 0.1, -1.7, 0.08, 0, 1, 500, Matrix.Rotation(PI / 2, 4, "X") @ Matrix.Translation((0, 0, -0.3)))
    r.put("wooden_stool_01", -0.3, -1.2, 0, 0, 0.8, 400)
    r.box(-0.7, 0.8, -2.2, -0.7, 0.001, 0.004, plain(3, 4))
    tins(r, -0.8, 0.2, BACK + 0.5, 2.25)
    r.wood(-0.9, 1.0, BACK + 0.02, BACK + 0.3, 2.22, 2.25, look="plank")
    return {"keeper": (-0.3, -0.75), "stand": (0.1, 0.4)}


def vessels(r):
    shelves(
        r,
        [lambda *q, size=size: pots(q[0], q[1], q[2], q[3] - 0.13, q[4], size) for size in (0.15, 0.13, 0.11, 0.13, 0.1)],
        low=0.3,
        high=2.55,
        look="plank",
    )
    shelves(r, [lambda *q: pots(q[0], q[1], q[2], q[3] - 0.12, q[4], 0.11)] * 5, -3.0, -1.0, low=0.3, high=2.3, deep=0.28, side=1)
    counter(r, -1.0, 0.6, -1.1, -0.6, 0.88, "wood")
    pots(r, -0.95, 0.5, -0.85, 0.88, 0.12)
    r.put("brass_pot_02", -1.05, 0.0, 0, 30, 1.3, 600)
    r.put("brass_pot_01", -0.65, 0.1, 0, 10, 1.2, 600)
    for k in range(6):
        x, y = 1.12 - (k % 2) * 0.4, 0.15 - (k // 2) * 0.42
        [
            r.lathe(
                x,
                y,
                0.1 * j,
                [(0, 0), (0.12, 0), (0.16, 0.26), (0.175, 0.27), (0.16, 0.26), (0.125, 0.02)],
                PAINTS[(k * 2 + j) % 9] if k % 2 else STEEL,
                14,
            )
            for j in range(3)
        ]
    r.rod((-1.42, -0.05, 2.42), (1.42, -0.05, 2.42), 0.01, IRON)
    [
        (
            r.rod((x, -0.05, 2.42), (x, -0.05, 2.12), 0.006, STEEL),
            r.lathe(x, -0.05, 2.02, [(0, 0), (0.05, 0.01), (0.075, 0.06), (0.06, 0.03)], STEEL, 10, Matrix.Rotation(1.2, 4, "X")),
        )
        for x in np.arange(-1.3, 1.4, 0.17)
    ]
    [r.put("brass_pan_01", -1.4, -1.2 - k * 0.4, 1.5, 90, 1, 300, Matrix.Rotation(PI / 2, 4, "X")) for k in range(4)]
    fan(r)
    return {"keeper": (-0.2, -1.6), "stand": (-0.2, 0.4)}
