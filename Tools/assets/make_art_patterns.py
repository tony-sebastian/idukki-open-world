#!/usr/bin/env python3
"""Patterns in the manner of Kerala's ritual and festival arts, drawn from their grammar (rings of petals, interlaced serpents, the great headdress and
eyes of a Theyyam), not copied from any one work. For the test view of "art in the land" (docs/BACKLOG.md, The look).
Usage: make_art_patterns.py <out dir>      writes T_Art_Pookalam.png, T_Art_Naga.png, T_Art_Theyyam.png (2048 x 2048)"""

import math, sys
import cairocffi as cairo
import numpy as np

N = 2048
T = 2 * math.pi
RED, ORANGE, YELLOW, WHITE, GREEN, BLACK, MAROON, PINK, LEAF = (
    (0.78, 0.07, 0.05),
    (0.96, 0.42, 0.04),
    (0.98, 0.76, 0.08),
    (0.97, 0.95, 0.88),
    (0.13, 0.42, 0.12),
    (0.06, 0.04, 0.05),
    (0.42, 0.03, 0.07),
    (0.86, 0.13, 0.42),
    (0.24, 0.55, 0.14),
)


def sheet(ground):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N)
    c = cairo.Context(s)
    c.scale(N / 2, N / 2)
    c.translate(1, 1)
    c.set_source_rgb(*ground)
    c.paint()
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    return s, c


def disc(c, r, col):
    c.arc(0, 0, r, 0, T)
    c.set_source_rgb(*col)
    c.fill()


def petals(c, n, inner, outer, width, col, edge=None, turn=0.0, pointed=0.35):
    """A ring of n petals between two radii; width is the share of its slice each fills."""
    for i in range(n):
        c.save()
        c.rotate(T * (i + turn) / n)
        w = math.sin(math.pi / n) * (inner + outer) / 2 * width
        m = inner + (outer - inner) * 0.55
        c.move_to(inner, 0)
        c.curve_to(inner + (m - inner) * 0.3, w, m, w * 1.15, outer - (outer - inner) * pointed * 0.4, w * 0.45)
        c.line_to(outer, 0)
        c.line_to(outer - (outer - inner) * pointed * 0.4, -w * 0.45)
        c.curve_to(m, -w * 1.15, inner + (m - inner) * 0.3, -w, inner, 0)
        c.close_path()
        c.set_source_rgb(*col)
        c.fill_preserve()
        if edge:
            c.set_source_rgb(*edge)
            c.set_line_width(0.006)
            c.stroke()
        else:
            c.new_path()
        c.restore()


def beads(c, n, r, size, col, turn=0.0):
    c.set_source_rgb(*col)
    for i in range(n):
        a = T * (i + turn) / n
        c.arc(r * math.cos(a), r * math.sin(a), size, 0, T)
        c.fill()


def pookalam():
    s, c = sheet(LEAF)
    disc(c, 0.97, MAROON)
    petals(c, 48, 0.84, 0.965, 1.0, YELLOW)
    disc(c, 0.85, ORANGE)
    petals(c, 24, 0.62, 0.85, 1.0, WHITE, RED)
    petals(c, 24, 0.64, 0.80, 0.62, PINK)
    disc(c, 0.635, GREEN)
    petals(c, 16, 0.42, 0.632, 1.02, YELLOW, MAROON)
    petals(c, 16, 0.42, 0.60, 0.55, RED, turn=0.5)
    disc(c, 0.43, WHITE)
    beads(c, 36, 0.40, 0.017, RED)
    disc(c, 0.37, MAROON)
    petals(c, 12, 0.16, 0.37, 1.05, ORANGE, YELLOW)
    petals(c, 12, 0.16, 0.31, 0.55, YELLOW, turn=0.5)
    disc(c, 0.17, GREEN)
    petals(c, 8, 0.02, 0.165, 1.05, WHITE, RED)
    disc(c, 0.045, RED)
    return s


def naga():
    """Two serpents wound round each other in a closed knot of eight, as in a kalam drawn in five powders."""
    s, c = sheet(BLACK)
    disc(c, 0.97, RED)
    disc(c, 0.94, YELLOW)
    petals(c, 40, 0.84, 0.94, 1.0, GREEN)
    disc(c, 0.845, BLACK)
    n = 8
    steps = 2400

    def at(t, k):
        a = t * T
        r = 0.52 + 0.235 * math.sin(n * a / 1 + (math.pi if k else 0))
        return r * math.cos(a), r * math.sin(a)

    def body(k, a, b):
        for w, col in ((0.135, WHITE), (0.118, RED if k else GREEN), (0.060, YELLOW), (0.030, BLACK)):
            c.set_line_width(w)
            c.set_source_rgb(*col)
            c.set_line_cap(cairo.LINE_CAP_BUTT)
            c.move_to(*at(a, k))
            [c.line_to(*at(a + (b - a) * i / 60, k)) for i in range(1, 61)]
            c.stroke()

    for k in (0, 1):
        for i in range(24):
            body(k, i / 24 - 0.001, (i + 1) / 24 + 0.001)
    for x in range(2 * n):  # over and under by turns at each crossing
        m = x / (2 * n)
        body(x % 2, m - 0.013, m + 0.013)
    for k in (0, 1):  # scales
        c.set_source_rgb(*WHITE)
        for i in range(160):
            px, py = at((i + 0.5) / 160, k)
            c.arc(px, py, 0.007, 0, T)
            c.fill()
    disc(c, 0.225, YELLOW)
    disc(c, 0.205, RED)
    petals(c, 12, 0.06, 0.20, 1.0, WHITE, BLACK)
    disc(c, 0.07, BLACK)
    disc(c, 0.045, YELLOW)
    return s


def theyyam():
    """The round crown of a Theyyam behind a painted face: rays of palm leaf, rings of silver and red, lined eyes."""
    s, c = sheet(MAROON)
    petals(c, 72, 0.70, 0.985, 0.9, YELLOW, RED)
    disc(c, 0.76, RED)
    beads(c, 60, 0.72, 0.018, WHITE)
    disc(c, 0.68, BLACK)
    petals(c, 36, 0.54, 0.68, 1.0, ORANGE, YELLOW)
    disc(c, 0.555, WHITE)
    disc(c, 0.535, RED)
    beads(c, 44, 0.505, 0.014, YELLOW)
    disc(c, 0.475, BLACK)
    c.save()
    c.translate(0, 0.04)
    c.scale(0.80, 1)
    c.arc(0, 0, 0.43, 0, T)
    c.set_source_rgb(*ORANGE)
    c.fill()
    c.restore()
    for sx in (-1, 1):
        c.save()
        c.scale(sx, 1)
        for w, col in ((0.085, BLACK), (0.050, WHITE), (0.022, RED)):  # the curled line from the eye round the cheek
            c.set_line_width(w)
            c.set_source_rgb(*col)
            c.move_to(0.05, -0.02)
            c.curve_to(0.10, -0.17, 0.27, -0.17, 0.30, -0.04)
            c.curve_to(0.33, 0.12, 0.22, 0.26, 0.11, 0.22)
            c.curve_to(0.05, 0.19, 0.08, 0.10, 0.14, 0.12)
            c.stroke()
        c.move_to(0.055, -0.035)
        c.curve_to(0.10, -0.115, 0.20, -0.115, 0.255, -0.045)
        c.curve_to(0.20, 0.005, 0.10, 0.005, 0.055, -0.035)
        c.set_source_rgb(*WHITE)
        c.fill_preserve()
        c.set_source_rgb(*BLACK)
        c.set_line_width(0.018)
        c.stroke()
        c.arc(0.155, -0.052, 0.036, 0, T)
        c.set_source_rgb(*BLACK)
        c.fill()
        c.arc(0.165, -0.062, 0.010, 0, T)
        c.set_source_rgb(*WHITE)
        c.fill()
        c.set_line_width(0.030)
        c.set_source_rgb(*BLACK)
        c.move_to(0.04, -0.12)
        c.curve_to(0.10, -0.22, 0.23, -0.22, 0.30, -0.13)
        c.stroke()
        c.restore()
    c.move_to(0, -0.34)
    c.curve_to(0.055, -0.27, 0.04, -0.20, 0, -0.16)
    c.curve_to(-0.04, -0.20, -0.055, -0.27, 0, -0.34)
    c.set_source_rgb(*RED)
    c.fill()
    beads(c, 1, 0, 0.001, RED)
    c.move_to(0, -0.03)
    c.curve_to(0.03, 0.07, 0.055, 0.11, 0.035, 0.135)
    c.curve_to(0.015, 0.155, -0.015, 0.155, -0.035, 0.135)
    c.curve_to(-0.055, 0.11, -0.03, 0.07, 0, -0.03)
    c.set_source_rgb(*RED)
    c.fill()
    c.move_to(-0.13, 0.27)
    c.curve_to(-0.06, 0.215, 0.06, 0.215, 0.13, 0.27)
    c.curve_to(0.06, 0.345, -0.06, 0.345, -0.13, 0.27)
    c.set_source_rgb(*BLACK)
    c.fill_preserve()
    c.set_source_rgb(*RED)
    c.set_line_width(0.028)
    c.stroke()
    c.set_source_rgb(*WHITE)
    [(c.rectangle(-0.075 + i * 0.026, 0.250, 0.021, 0.030), c.fill()) for i in range(6)]
    return s


if __name__ == "__main__":
    for name, make in (("Pookalam", pookalam), ("Naga", naga), ("Theyyam", theyyam)):
        s = make()
        s.write_to_png(f"{sys.argv[1]}/T_Art_{name}.png")
        print(name)
