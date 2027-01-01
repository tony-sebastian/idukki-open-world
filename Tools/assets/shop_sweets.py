"""What is in the glass jars of a small shop, seen from the side through the glass: sixteen kinds, each packed to the edge of its field."""

import math
import random

R = random.Random(11)
BRIGHT = [(226, 44, 40), (246, 176, 28), (60, 160, 70), (236, 110, 30), (240, 232, 214), (214, 70, 130)]


def _shade(c, k):
    return tuple(int(max(0, min(255, v * k))) for v in c)


def _ball(d, x, y, r, c):  # dark below, a light on the upper left
    for k in range(7):
        f = 1 - k / 7
        d.ellipse(
            (x - r * f - r * 0.1 * k / 7, y - r * f - r * 0.1 * k / 7, x + r * f * 0.9, y + r * f * 0.9), fill=_shade(c, 0.5 + 0.11 * k)
        )
    d.ellipse((x - r * 0.45, y - r * 0.5, x - r * 0.15, y - r * 0.22), fill=(255, 255, 250))


def _wrapped(d, x, y, r, c):  # a toffee in paper, twisted at both ends
    a = R.uniform(0, math.pi)
    ux, uy = math.cos(a), math.sin(a)
    for side in (-1, 1):
        ex, ey = x + ux * r * 1.6 * side, y + uy * r * 1.6 * side
        d.polygon([(x, y), (ex - uy * r * 0.6, ey + ux * r * 0.6), (ex + uy * r * 0.6, ey - ux * r * 0.6)], fill=_shade(c, 0.72))
    _ball(d, x, y, r * 0.95, c)
    d.line((x - ux * r * 0.6, y - uy * r * 0.6, x + ux * r * 0.6, y + uy * r * 0.6), fill=_shade(c, 1.45), width=max(1, int(r * 0.2)))


def _slab(d, x, y, r, c):  # groundnut or sesame sweet, cut in squares
    a = R.uniform(-0.5, 0.5)
    q = [(x + math.cos(a + k * math.pi / 2) * r * 1.3, y + math.sin(a + k * math.pi / 2) * r * 1.3) for k in range(4)]
    d.polygon([(px, py + r * 0.35) for px, py in q], fill=_shade(c, 0.45))
    d.polygon(q, fill=c)
    for _ in range(9):
        px, py = x + R.uniform(-0.7, 0.7) * r, y + R.uniform(-0.7, 0.7) * r
        d.ellipse((px - r * 0.16, py - r * 0.12, px + r * 0.16, py + r * 0.12), fill=_shade(c, R.uniform(1.15, 1.45)))


def _ring(d, x, y, r, c):  # murukku
    for k in range(3):
        f = r * (1.25 - 0.42 * k)
        d.ellipse((x - f, y - f * 0.8, x + f, y + f * 0.8), outline=_shade(c, 0.6), width=max(2, int(r * 0.34)))
        d.ellipse((x - f, y - f * 0.8 - r * 0.07, x + f, y + f * 0.8 - r * 0.07), outline=c, width=max(1, int(r * 0.2)))


def _chip(d, x, y, r, c):  # banana chips
    a = R.uniform(0.35, 1.0)
    d.ellipse((x - r, y - r * a + r * 0.2, x + r, y + r * a + r * 0.2), fill=_shade(c, 0.55))
    d.ellipse((x - r, y - r * a, x + r, y + r * a), fill=c)
    d.ellipse((x - r * 0.35, y - r * a * 0.35, x + r * 0.35, y + r * a * 0.35), fill=_shade(c, 1.12))


KINDS = [
    (_ball, BRIGHT, 0.055),
    (_wrapped, [(226, 44, 40), (240, 200, 60)], 0.05),
    (_slab, [(176, 104, 44)], 0.07),
    (_ring, [(190, 122, 52)], 0.1),
    (_chip, [(238, 188, 62)], 0.075),
    (_ball, [(238, 232, 220)], 0.045),
    (_wrapped, [(56, 140, 70), (236, 232, 214)], 0.05),
    (_ball, [(112, 54, 30)], 0.06),
    (_wrapped, [(236, 110, 30)], 0.055),
    (_slab, [(222, 190, 132)], 0.07),
    (_ball, [(232, 96, 34), (246, 176, 28)], 0.05),
    (_ring, [(214, 150, 66)], 0.08),
    (_wrapped, [(128, 50, 140), (226, 70, 130)], 0.05),
    (_ball, [(60, 160, 70)], 0.05),
    (_chip, [(206, 140, 84)], 0.08),
    (_wrapped, BRIGHT, 0.055),
]


def sweets(d, s, i, _picture):
    """Draws kind i into a field s wide, back layers first and darker, so that no ground is seen between them."""
    draw, colours, size = KINDS[i % len(KINDS)]
    d.rectangle((0, 0, s, s), _shade(colours[0], 0.25))
    step = s * size * 1.25
    for layer in range(3):
        dark = 0.45 + 0.27 * layer
        rows = int(s / step) + 3
        spots = [(x, y) for y in range(-1, rows) for x in range(-1, rows)]
        R.shuffle(spots)
        for x, y in spots:
            at = ((x + R.uniform(-0.4, 0.4) + 0.5 * (y % 2)) * step, (y + R.uniform(-0.4, 0.4)) * step)
            draw(d, *at, s * size * R.uniform(0.85, 1.1), _shade(R.choice(colours), dark))
