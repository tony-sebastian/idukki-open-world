"""One spray of the sheet: its field, its twigs, and the greens it is drawn in."""

import math
import random
import sys

from mathutils import Vector

OUT, *REST = sys.argv[sys.argv.index("--") + 1 :]
PI = math.pi
rnd = random.Random(1)
N, UNIT, SS = 4096, 512, 2


class Spray:
    """Drawn in a field 1 wide and h high, the cut end of the branch at (0, 0), growing towards +Y. z is only which leaf lies over which,
    and how light it is."""

    def __init__(self):
        self.v, self.f, self.c = [], [], []

    def poly(self, pts, colour):
        i = len(self.v)
        self.v += [tuple(p) for p in pts]
        self.f.append(tuple(range(i, i + len(pts))))
        self.c.append(colour)

    def stem(self, a, b, w, colour=(0.23, 0.17, 0.10), z=0.0):
        d = Vector((b[0] - a[0], b[1] - a[1])).normalized()
        n = Vector((-d.y, d.x))
        self.poly(
            [
                (a[0] + n.x * w, a[1] + n.y * w, z),
                (a[0] - n.x * w, a[1] - n.y * w, z),
                (b[0] - n.x * w * 0.6, b[1] - n.y * w * 0.6, z),
                (b[0] + n.x * w * 0.6, b[1] + n.y * w * 0.6, z),
            ],
            colour,
        )

    def leaf(self, at, angle, length, width, colour, z, shape="oval", bend=0.0, vein=(1.25, 1.22, 1.0), tip=0.0):
        """angle: 90 is straight up. The two halves catch the light differently, the rib is pale."""
        n = 7
        a = math.radians(angle)
        pts, dirs, p = [], [], Vector(at)
        for i in range(n + 1):
            t = i / n
            d = a + math.radians(bend) * t
            dirs.append(Vector((-math.sin(d), math.cos(d))))
            pts.append(p.copy())
            p = p + Vector((math.cos(d), math.sin(d))) * length / n
        prof = {
            "oval": lambda t: math.sin(PI * t**0.85) ** 0.8,
            "lance": lambda t: math.sin(PI * t**0.7) ** 0.9,
            "obovate": lambda t: math.sin(PI * t**1.45) ** 0.8,
            "round": lambda t: math.sin(PI * t**0.8) ** 0.55,
            "heart": lambda t: (1 - t) ** 0.8 * min(1, t * 9) * 1.35,
            "strap": lambda t: min(1, t * 6) * (1 - t**5) ** 0.8,
            "fish": lambda t: t**0.9 * (1.0 if t < 0.97 else 0.8),
            "rhomb": lambda t: min(t / 0.35, (1 - t) / 0.65) if t > 0 else 0,
        }[shape]
        w = [max(0.0, prof(i / n)) * width * 0.5 for i in range(n + 1)]
        light = rnd.uniform(0.86, 1.12)
        side = 1 if math.cos(a) > 0 else -1
        for s in (1, -1):
            k = light * (1.10 if s * side > 0 else 0.84)
            q = [(*(pts[i] + dirs[i] * w[i] * s), z) for i in range(n + 1)]
            for i in range(n):
                e = k * (0.90 + 0.16 * i / n)
                self.poly(
                    [(*pts[i], z + 0.0004), (*pts[i + 1], z + 0.0004), q[i + 1], q[i]]
                    if s > 0
                    else [q[i], q[i + 1], (*pts[i + 1], z + 0.0004), (*pts[i], z + 0.0004)],
                    tuple(c * e for c in colour),
                )
        r = max(0.0012, width * 0.025)
        [
            self.poly(
                [
                    (*(pts[i] + dirs[i] * r), z + 0.001),
                    (*(pts[i] - dirs[i] * r), z + 0.001),
                    (*(pts[i + 1] - dirs[i + 1] * r * 0.6), z + 0.001),
                    (*(pts[i + 1] + dirs[i + 1] * r * 0.6), z + 0.001),
                ],
                tuple(min(1, c * light * v + 0.03) for c, v in zip(colour, vein, strict=False)),
            )
            for i in range(n)
        ]
        return pts[-1]


FINE = 0.62  # how large a leaf is beside its spray: a spray is some 1.6 m of branch


def hue(base, spread=0.10):
    k = rnd.uniform(1 - spread, 1 + spread)
    return (base[0] * k * rnd.uniform(0.9, 1.15), base[1] * k, base[2] * k * rnd.uniform(0.85, 1.1))


def deep(i, n):
    return 0.30 + 0.70 * i / max(1, n - 1)  # what lies underneath is in shade


def dim(c, k):
    return tuple(x * k for x in c)


def twigs(s, count, reach, spread=(28, 62), top=0.80, w=0.0075):
    """A branch with side twigs left and right. Returns the points along them where leaves sit: (x, y, direction, how far out)."""
    s.stem((0, 0), (rnd.uniform(-0.02, 0.02), top), w)
    spots = []
    for k in range(count):
        t = 0.10 + 0.84 * k / count
        side = 1 if k % 2 else -1
        a = 90 - side * rnd.uniform(*spread)
        L = reach * (1.05 - 0.55 * t) * rnd.uniform(0.85, 1.1)
        a0 = (0, t * top)
        m = (a0[0] + math.cos(math.radians(a)) * L, a0[1] + math.sin(math.radians(a)) * L)
        s.stem(a0, m, w * 0.5)
        for j in range(9):
            u = 0.16 + 0.84 * j / 8
            spots.append((a0[0] + (m[0] - a0[0]) * u, a0[1] + (m[1] - a0[1]) * u, a, u))
    spots.extend((0, top * (0.15 + 0.85 * j / 10), 90, j / 10) for j in range(11))
    return spots
