"""Packets, jars, bottles, books and papers."""

import math

from mathutils import Matrix, Vector
from shop_kit import (
    BACK,
    BLACK,
    BLUE,
    BROWN,
    GREEN,
    GREY,
    LIME,
    ORANGE,
    RED,
    STEEL,
    WHITE,
    YELLOW,
    R,
    cell,
    plain,
)


# ---- what several shops have
def packets(r, x0, x1, y, z, tall=0.26, field="packets", n=8, size=(0.09, 0.15), rows=1):
    x = x0
    while x < x1 - size[0]:
        w, h, i = R.uniform(*size), tall * R.uniform(0.62, 1), R.randrange(n * n)
        for _ in range(R.randint(1, 4)):
            if x + w > x1:
                break
            up = z
            for _ in range(rows if h * rows <= tall * 1.1 else 1):
                r.box(
                    x + 0.003, x + w - 0.003, y - 0.09 + R.uniform(0, 0.02), y + R.uniform(0, 0.015), up, up + h - 0.003, cell(field, n, i)
                )
                up += h
            x += w
        x += R.uniform(0, 0.03)


def jar(r, x, y, z, h, kind, lid):
    """A glass jar with its screw lid. What is in it is a smaller shape of its own, with the sweets drawn on it; the glass is clear."""
    full = h * R.uniform(0.45, 0.7)
    show = cell("sweets", 4, kind)
    off = R.random()

    def side(u, v):  # the picture goes round twice, there and back, so that there is no seam
        return show(abs((u * 2 + off) % 2 - 1), v * full / h)

    r.lathe(x, y, z, [(0.055, 0.006), (0.0575, 0.014), (0.0575, full)], side, 10)
    r.lathe(
        x, y, z, [(0.0575, full), (0.03, full + 0.008), (0, full + 0.004)], lambda u, _v: show(0.5 + 0.4 * math.cos(u * 6.283), 0.5), 10
    )
    r.lathe(x, y, z, [(0.052, 0), (0.0625, 0.008), (0.0625, h * 0.74), (0.045, h * 0.85)], lambda u, v: (u, v), 10, mat=1)
    r.lathe(x, y, z, [(0.049, h * 0.84), (0.051, h * 0.86), (0.051, h * 0.97), (0.046, h), (0, h)], lid, 10)


def jars(r, x0, x1, y, z, h=0.24, fill=None):
    x = x0 + 0.07
    while x < x1 - 0.06:
        jar(r, x, y, z, h, R.choice(fill or range(16)), R.choice((RED, RED, YELLOW, BLUE, GREEN)))
        x += R.uniform(0.135, 0.16)


def bottles(r, x0, x1, y, z, h=0.26, colours=None):
    x = x0 + 0.04
    while x < x1 - 0.03:
        c = R.choice(colours or [ORANGE, BROWN, LIME, BLACK, YELLOW, RED])
        for _ in range(R.randint(2, 5)):
            if x > x1 - 0.03:
                break
            r.lathe(
                x,
                y,
                z,
                [(0.03, 0), (0.032, h * 0.55), (0.012, h * 0.82), (0.012, h * 0.93), (0.016, h * 0.93), (0.016, h), (0, h)],
                [c, c, c, WHITE, RED, RED],
                7,
            )
            x += 0.072


def folded(r, x0, x1, y, z, tall=0.34, deep=0.26):
    x = x0
    while x < x1 - 0.2:
        w, up = R.uniform(0.24, 0.32), z
        while up < z + tall - 0.05:
            h = R.uniform(0.03, 0.05)
            r.box(
                x + 0.005,
                min(x1, x + w) - 0.005,
                y - deep,
                y + R.uniform(-0.012, 0.012),
                up,
                up + h - 0.002,
                cell("cloth", 8, R.randrange(64)),
            )
            up += h
        x += w


def spines(r, x0, x1, y, z, tall=0.25):
    x = x0
    while x < x1 - 0.03:
        if R.random() < 0.3 and x < x1 - 0.22:
            w = 0.2
            [
                r.box(x, x + w, y - 0.15, y, z + k * 0.018, z + k * 0.018 + 0.016, cell("books", 8, R.randrange(64)))
                for k in range(R.randint(5, 12))
            ]
            x += w + 0.02
            continue
        i = R.randrange(64)
        h, w = tall * R.uniform(0.75, 1), R.uniform(0.014, 0.034)
        for _ in range(R.randint(3, 9)):
            if x + w > x1:
                break
            r.box(x, x + w - 0.001, y - 0.16, y - 0.01, z, z + h, cell("books", 8, i))
            x += w


def strips(r, x, y, z, n=9, field="packets"):  # small packets hanging in a chain
    c = R.randrange(64)
    [
        r.box(x - 0.035, x + 0.035, y - 0.006 - 0.008 * (k % 2), y + 0.006, z - 0.085 * (k + 1) + 0.004, z - 0.085 * k, cell(field, 8, c))
        for k in range(n)
    ]


def fan(r):
    R.uniform(0, 90)  # it turns, so it is a thing of its own in the game (room "Fan"), hung at 2.6 m, 1.8 m in from the front (Bazaar.Fit)


def calendar(r, x, z=1.75, y=BACK + 0.02):
    r.box(x - 0.16, x + 0.16, y, y + 0.012, z, z + 0.24, cell("papers", 4, 8 + R.randrange(8)))
    r.box(x - 0.16, x + 0.16, y, y + 0.01, z - 0.24, z, cell("papers", 4, R.randrange(8)))


def scales(r, x, y, z):
    r.box(x - 0.15, x + 0.15, y - 0.14, y + 0.14, z, z + 0.09, plain(1))
    r.box(x - 0.08, x + 0.08, y + 0.14, y + 0.143, z + 0.02, z + 0.07, BLACK)
    r.lathe(x, y, z + 0.09, [(0.03, 0), (0.03, 0.03), (0.15, 0.035), (0.17, 0.055), (0.15, 0.045), (0, 0.04)], STEEL, 16)


def glasses(r, x0, x1, y, z, tea=True):
    x = x0
    while x < x1:
        r.lathe(
            x,
            y + R.uniform(-0.01, 0.01),
            z,
            [
                (0.026, 0),
                (0.028, 0.065 if tea else 0.01),
                (0.034, 0.10),
                (0.03, 0.10),
                (0.028, 0.07 if tea else 0.012),
                (0, 0.07 if tea else 0.012),
            ],
            [plain(13, 8) if tea else GREY, GREY, GREY, GREY, plain(14, 8)],
            9,
        )
        x += 0.085


def news(r, x, y, z, turn=0.0, i=0):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    r.sheet(
        M @ Vector((-0.19, -0.27, 0.004)),
        M @ Vector((0.19, -0.27, 0.006)),
        M @ Vector((0.19, 0.27, 0.004)),
        M @ Vector((-0.19, 0.27, 0.009)),
        cell("papers", 4, i % 8),
    )
