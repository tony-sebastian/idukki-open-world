#!/usr/bin/env python3
"""Patterns in the manner of Kerala's ritual and festival arts, drawn from their grammar (rings of petals, interlaced serpents, the great headdress and
eyes of a Theyyam), not copied from any one work. For the test view of "art in the land" (docs/BACKLOG.md, The look).
Usage: make_art_patterns.py <out dir>      writes T_Art_Pookalam.png, T_Art_Naga.png, T_Art_Theyyam.png (2048 x 2048)"""
import math, sys
import cairocffi as cairo
import numpy as np
N = 2048; T = 2 * math.pi
RED, ORANGE, YELLOW, WHITE, GREEN, BLACK, MAROON, PINK, LEAF = (.78, .07, .05), (.96, .42, .04), (.98, .76, .08), (.97, .95, .88), (.13, .42, .12), (.06, .04, .05), (.42, .03, .07), (.86, .13, .42), (.24, .55, .14)


def sheet(ground):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); c = cairo.Context(s); c.scale(N / 2, N / 2); c.translate(1, 1); c.set_source_rgb(*ground); c.paint(); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND); return s, c


def disc(c, r, col): c.arc(0, 0, r, 0, T); c.set_source_rgb(*col); c.fill()


def petals(c, n, inner, outer, width, col, edge=None, turn=0.0, pointed=0.35):
    """A ring of n petals between two radii; width is the share of its slice each fills."""
    for i in range(n):
        c.save(); c.rotate(T * (i + turn) / n); w = math.sin(math.pi / n) * (inner + outer) / 2 * width; m = inner + (outer - inner) * 0.55
        c.move_to(inner, 0); c.curve_to(inner + (m - inner) * 0.3, w, m, w * 1.15, outer - (outer - inner) * pointed * 0.4, w * 0.45); c.line_to(outer, 0); c.line_to(outer - (outer - inner) * pointed * 0.4, -w * 0.45); c.curve_to(m, -w * 1.15, inner + (m - inner) * 0.3, -w, inner, 0); c.close_path()
        c.set_source_rgb(*col); c.fill_preserve()
        if edge: c.set_source_rgb(*edge); c.set_line_width(0.006); c.stroke()
        else: c.new_path()
        c.restore()


def beads(c, n, r, size, col, turn=0.0):
    c.set_source_rgb(*col)
    for i in range(n): a = T * (i + turn) / n; c.arc(r * math.cos(a), r * math.sin(a), size, 0, T); c.fill()


def pookalam():
    s, c = sheet(LEAF); disc(c, .97, MAROON); petals(c, 48, .84, .965, 1.0, YELLOW); disc(c, .85, ORANGE); petals(c, 24, .62, .85, 1.0, WHITE, RED); petals(c, 24, .64, .80, .62, PINK); disc(c, .635, GREEN); petals(c, 16, .42, .632, 1.02, YELLOW, MAROON); petals(c, 16, .42, .60, .55, RED, turn=.5); disc(c, .43, WHITE); beads(c, 36, .40, .017, RED)
    disc(c, .37, MAROON); petals(c, 12, .16, .37, 1.05, ORANGE, YELLOW); petals(c, 12, .16, .31, .55, YELLOW, turn=.5); disc(c, .17, GREEN); petals(c, 8, .02, .165, 1.05, WHITE, RED); disc(c, .045, RED); return s


def naga():
    """Two serpents wound round each other in a closed knot of eight, as in a kalam drawn in five powders."""
    s, c = sheet(BLACK); disc(c, .97, RED); disc(c, .94, YELLOW); petals(c, 40, .84, .94, 1.0, GREEN); disc(c, .845, BLACK); n = 8; steps = 2400
    def at(t, k): a = t * T; r = .52 + .235 * math.sin(n * a / 1 + (math.pi if k else 0)); return r * math.cos(a), r * math.sin(a)
    def body(k, a, b):
        for w, col in ((.135, WHITE), (.118, RED if k else GREEN), (.060, YELLOW), (.030, BLACK)):
            c.set_line_width(w); c.set_source_rgb(*col); c.set_line_cap(cairo.LINE_CAP_BUTT); c.move_to(*at(a, k)); [c.line_to(*at(a + (b - a) * i / 60, k)) for i in range(1, 61)]; c.stroke()
    for k in (0, 1):
        for i in range(24): body(k, i / 24 - .001, (i + 1) / 24 + .001)
    for x in range(2 * n):                                   # over and under by turns at each crossing
        m = x / (2 * n); body(x % 2, m - .013, m + .013)
    for k in (0, 1):                                         # scales
        c.set_source_rgb(*WHITE)
        for i in range(160): px, py = at((i + .5) / 160, k); c.arc(px, py, .007, 0, T); c.fill()
    disc(c, .225, YELLOW); disc(c, .205, RED); petals(c, 12, .06, .20, 1.0, WHITE, BLACK); disc(c, .07, BLACK); disc(c, .045, YELLOW); return s


def theyyam():
    """The round crown of a Theyyam behind a painted face: rays of palm leaf, rings of silver and red, lined eyes."""
    s, c = sheet(MAROON); petals(c, 72, .70, .985, .9, YELLOW, RED); disc(c, .76, RED); beads(c, 60, .72, .018, WHITE); disc(c, .68, BLACK); petals(c, 36, .54, .68, 1.0, ORANGE, YELLOW); disc(c, .555, WHITE); disc(c, .535, RED); beads(c, 44, .505, .014, YELLOW); disc(c, .475, BLACK)
    c.save(); c.translate(0, .04); c.scale(.80, 1); c.arc(0, 0, .43, 0, T); c.set_source_rgb(*ORANGE); c.fill(); c.restore()
    for sx in (-1, 1):
        c.save(); c.scale(sx, 1)
        for w, col in ((.085, BLACK), (.050, WHITE), (.022, RED)):               # the curled line from the eye round the cheek
            c.set_line_width(w); c.set_source_rgb(*col); c.move_to(.05, -.02); c.curve_to(.10, -.17, .27, -.17, .30, -.04); c.curve_to(.33, .12, .22, .26, .11, .22); c.curve_to(.05, .19, .08, .10, .14, .12); c.stroke()
        c.move_to(.055, -.035); c.curve_to(.10, -.115, .20, -.115, .255, -.045); c.curve_to(.20, .005, .10, .005, .055, -.035); c.set_source_rgb(*WHITE); c.fill_preserve(); c.set_source_rgb(*BLACK); c.set_line_width(.018); c.stroke(); c.arc(.155, -.052, .036, 0, T); c.set_source_rgb(*BLACK); c.fill(); c.arc(.165, -.062, .010, 0, T); c.set_source_rgb(*WHITE); c.fill()
        c.set_line_width(.030); c.set_source_rgb(*BLACK); c.move_to(.04, -.12); c.curve_to(.10, -.22, .23, -.22, .30, -.13); c.stroke(); c.restore()
    c.move_to(0, -.34); c.curve_to(.055, -.27, .04, -.20, 0, -.16); c.curve_to(-.04, -.20, -.055, -.27, 0, -.34); c.set_source_rgb(*RED); c.fill(); beads(c, 1, 0, .001, RED)
    c.move_to(0, -.03); c.curve_to(.03, .07, .055, .11, .035, .135); c.curve_to(.015, .155, -.015, .155, -.035, .135); c.curve_to(-.055, .11, -.03, .07, 0, -.03); c.set_source_rgb(*RED); c.fill()
    c.move_to(-.13, .27); c.curve_to(-.06, .215, .06, .215, .13, .27); c.curve_to(.06, .345, -.06, .345, -.13, .27); c.set_source_rgb(*BLACK); c.fill_preserve(); c.set_source_rgb(*RED); c.set_line_width(.028); c.stroke()
    c.set_source_rgb(*WHITE); [(c.rectangle(-.075 + i * .026, .250, .021, .030), c.fill()) for i in range(6)]; return s


if __name__ == '__main__':
    for name, make in (('Pookalam', pookalam), ('Naga', naga), ('Theyyam', theyyam)): s = make(); s.write_to_png(f'{sys.argv[1]}/T_Art_{name}.png'); print(name)
