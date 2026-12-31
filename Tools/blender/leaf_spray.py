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
        self.tufts = [[rnd.random() for _ in range(12)] for _ in range(24)]

    def tuft(self, at, fine=7.0):
        """0 to 1, slowly changing over the field: what lies in light and what in shade. From afar a leaf is no longer seen, a tuft is."""
        x, y = (at[0] + 0.6) * fine, max(0.0, at[1]) * fine
        i, j = int(x) % 11, int(y) % 23
        u, w = x % 1, y % 1
        u, w = u * u * (3 - 2 * u), w * w * (3 - 2 * w)
        a, b = self.tufts[j], self.tufts[j + 1]
        return (a[i] * (1 - u) + a[i + 1] * u) * (1 - w) + (b[i] * (1 - u) + b[i + 1] * u) * w

    def airy(self, spots, share):
        """The spots without those where the air shows through: whole tufts are missing, not single leaves."""
        lowest = sorted(self.tuft((q[1], q[0] + 0.5), 5.0) for q in spots)[int(len(spots) * share)]
        return [q for q in spots if self.tuft((q[1], q[0] + 0.5), 5.0) >= lowest]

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
        light = rnd.uniform(0.74, 1.18) if rnd.random() < 0.8 else rnd.uniform(1.15, 1.5)  # one in five lies flat to the sky and shines
        light *= 0.50 + 0.95 * self.tuft(at)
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


FINE = 0.40  # how large a leaf is beside its spray: a spray is some 1.8 m of branch, a leaf of mango or jack a hand long (P-0085)


def hue(base, spread=0.10):
    """No two leaves the same: some new and light, now and then one that goes yellow."""
    k = rnd.uniform(1 - 1.6 * spread, 1 + 2.2 * spread)
    if spread == 0.10 and base[1] > base[0] and rnd.random() < 0.035:
        base = (base[1] * 1.05, base[1], base[2])
    return (base[0] * k * rnd.uniform(0.9, 1.15), base[1] * k, base[2] * k * rnd.uniform(0.85, 1.1))


def deep(i, n):
    return 0.30 + 0.70 * i / max(1, n - 1)  # what lies underneath is in shade


def dim(c, k):
    return tuple(x * k for x in c)


def offshoots(s, foot, end, a, length, w, spots):
    """The twigs of a twig, to both sides, shorter towards its end: they carry most of the leaves, in tufts with air between them."""
    for k, u in enumerate((0.30, 0.45, 0.60, 0.75, 0.88)):
        if rnd.random() < 0.3:
            continue
        b = a + (1 if k % 2 else -1) * rnd.uniform(30, 62)
        reach = length * (0.62 - 0.42 * u) * rnd.uniform(0.7, 1.2)
        x, y = foot[0] + (end[0] - foot[0]) * u, foot[1] + (end[1] - foot[1]) * u
        tip = (x + math.cos(math.radians(b)) * reach, y + math.sin(math.radians(b)) * reach)
        s.stem((x, y), tip, w * 0.3)
        spots.extend((x + (tip[0] - x) * v, y + (tip[1] - y) * v, b, max(u, v)) for v in (0.35, 0.55, 0.75, 0.9, 1.0))


def twigs(s, count, reach, spread=(28, 62), top=0.80, w=0.0075, finer=False):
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
            if not finer or j % 2 or j == 8:
                spots.append((a0[0] + (m[0] - a0[0]) * u, a0[1] + (m[1] - a0[1]) * u, a, u))
        if finer:
            offshoots(s, a0, m, a, L, w, spots)
    spots.extend((0, top * (0.15 + 0.85 * j / 10), 90, j / 10) for j in range(11))
    return spots
