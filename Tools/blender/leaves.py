"""The sprays of leaves on the sheet, each kind drawn its own way."""

import math

from leaf_spray import FINE, PI, Spray, deep, dim, hue, rnd, twigs
from mathutils import Vector


def leafy(
    colour, size, width, shape="oval", count=9, reach=0.40, open_=(30, 75), per=2, bend=0, droop=0, young=None, spread=(28, 62), h=0.80
):
    def draw():
        s = Spray()
        spots = s.airy(twigs(s, count, reach, spread, h, finer=True), 0.28)
        rnd.shuffle(spots)
        n = len(spots) * per
        i = 0
        for x, y, a, u in spots:
            for side in (1, -1) if per == 2 else (rnd.choice((1, -1)),):
                L = rnd.uniform(*size) * FINE
                c = young if young and u > 0.85 and rnd.random() < 0.45 else colour
                s.leaf(
                    (x, y),
                    a + side * rnd.uniform(*open_) - (droop if math.cos(math.radians(a)) > 0 else -droop),
                    L,
                    L * width,
                    dim(hue(c), deep(i, n)),
                    0.01 + i * 0.002,
                    shape,
                    bend * side,
                )
                i += 1
        return s

    return draw


def rosettes(colour, size, width, shape, count, leaves, reach=0.40, young=None, fine=FINE):
    """Leaves in whorls at the ends of the twigs: mango, jack, teak."""

    def draw():
        s = Spray()
        ends = [(x, y, a) for x, y, a, u in twigs(s, count, reach, finer=fine < 0.5) if u > 0.97 or (u > 0.3 and rnd.random() < 0.10)]
        ends = s.airy(ends, 0.22)
        rnd.shuffle(ends)
        i, _n = 0, len(ends) * leaves
        for e, (x, y, a) in enumerate(ends):
            c = young if young and rnd.random() < 0.09 else colour
            for k in range(leaves):
                L = rnd.uniform(*size) * fine
                s.leaf(
                    (x, y),
                    a + (k - (leaves - 1) / 2) * 300 / leaves + rnd.uniform(-9, 9),
                    L,
                    L * width,
                    dim(hue(c), 0.5 + 0.5 * e / max(1, len(ends) - 1) * (0.8 + 0.2 * k / leaves)),
                    0.01 + i * 0.002,
                    shape,
                    rnd.uniform(-14, 14),
                )
                i += 1
        return s

    return draw


def pinnate(colour, pairs, leaflet, width, shape="lance", count=7, L=(0.30, 0.42), droop=8, top=0.8, flowers=None, twice=False, reach=0.26):
    """Feather leaves: neem and red cedar; with twice, the fern-fine ones of gulmohar and jacaranda."""

    def draw():
        s = Spray()
        spots = [q for q in twigs(s, count, reach, (30, 60), top) if q[3] > 0.3]
        rnd.shuffle(spots)
        spots = spots[: count * 4]
        n = len(spots)
        for e, (x, y, a, _u) in enumerate(spots):
            side = rnd.choice((1, -1))
            a2 = a + side * rnd.uniform(15, 65)
            length = rnd.uniform(*L)
            k0 = deep(e, n)
            p = Vector((x, y))
            step = length / pairs
            d = math.radians(a2)
            for j in range(pairs):
                d -= math.radians(droop / pairs) * (1 if math.cos(d) > 0 else -1)
                q = p + Vector((math.cos(d), math.sin(d))) * step
                s.stem(p, q, 0.0018, dim((0.42, 0.46, 0.20), k0), 0.01 + e * 0.02)
                size = leaflet * math.sin(PI * (0.18 + 0.74 * j / pairs)) ** 0.6
                for sd in (1, -1):
                    if twice:
                        m, dd = q.copy(), d + sd * math.radians(62)
                        for _ in range(6):
                            r = m + Vector((math.cos(dd), math.sin(dd))) * size / 6
                            [
                                s.leaf(
                                    m, math.degrees(dd) + w * 60, size * 0.20, size * 0.085, dim(hue(colour), k0), 0.012 + e * 0.02, "oval"
                                )
                                for w in (1, -1)
                            ]
                            m = r
                    else:
                        s.leaf(
                            q,
                            math.degrees(d) + sd * rnd.uniform(48, 66),
                            size,
                            size * width,
                            dim(hue(colour), k0),
                            0.012 + e * 0.02 + j * 0.0005,
                            shape,
                            -sd * 10,
                        )
                p = q
        if flowers:
            flowers(s, spots, n)
        return s

    return draw


def three(colour, size, width, shape="rhomb", count=8, reach=0.38, flowers=None, h=0.8, keep=0.75):
    """Leaves of three: murikku and rubber."""

    def draw():
        s = Spray()
        spots = [q for q in twigs(s, count, reach, (30, 60), h) if q[3] > 0.15 and rnd.random() < keep]
        rnd.shuffle(spots)
        n = len(spots)
        for i, (x, y, a, _u) in enumerate(spots):
            a2 = a + rnd.choice((1, -1)) * rnd.uniform(20, 70)
            length = rnd.uniform(*size) * FINE
            q = (x + math.cos(math.radians(a2)) * length * 0.55, y + math.sin(math.radians(a2)) * length * 0.55)
            s.stem((x, y), q, 0.002, dim((0.40, 0.44, 0.20), deep(i, n)), 0.01 + i * 0.006)
            for k in (1, -1, 0):
                s.leaf(
                    q,
                    a2 + k * 72,
                    length * (1 if k == 0 else 0.88),
                    length * width,
                    dim(hue(colour), deep(i, n)),
                    0.012 + i * 0.006 + (0.002 if k == 0 else 0),
                    shape,
                )
        if flowers:
            flowers(s, spots, n)
        return s

    return draw


def bloom(colour, centre, size, petals=5, per=5, share=0.55, ends=0.0, hang=0):
    def draw(s, spots, n):
        for x, y, _a, u in spots:
            if u < ends or rnd.random() > share:
                continue
            for k in range(per):
                b = (x + rnd.gauss(0, 0.034), y + rnd.gauss(0, 0.034) - hang * k / per)
                t = rnd.uniform(0, 360)
                z = 0.8 + rnd.random() * 0.1
                length = size * rnd.uniform(0.8, 1.2)
                c = hue(colour, 0.14)
                [
                    s.leaf(b, t + j * 360 / petals, length, length * 0.62, c, z + j * 0.0003, "obovate", 0, (1.1, 1.05, 1.0))
                    for j in range(petals)
                ]
                s.leaf(b, t, length * 0.3, length * 0.3, centre, z + 0.004, "round")

    return draw


def feathery(colour, back):  # silver oak: fern-like leaves, silver beneath
    def draw():
        s = Spray()
        spots = [q for q in twigs(s, 8, 0.34, (26, 55), 0.82) if q[3] > 0.2]
        rnd.shuffle(spots)
        n = len(spots)
        for i, (x, y, a, _u) in enumerate(spots):
            a2 = a + rnd.choice((1, -1)) * rnd.uniform(15, 60)
            length = rnd.uniform(0.20, 0.29)
            c = back if rnd.random() < 0.30 else colour
            d = math.radians(a2)
            p = Vector((x, y))
            for j in range(9):
                q = p + Vector((math.cos(d), math.sin(d))) * length / 9
                s.stem(p, q, 0.002, dim(c, deep(i, n)), 0.01 + i * 0.01)
                m = length * 0.34 * math.sin(PI * (0.14 + 0.8 * j / 9))
                for sd in (1, -1):
                    e = s.leaf(q, a2 + sd * 48, m, m * 0.16, dim(hue(c), deep(i, n)), 0.012 + i * 0.01, "lance", -sd * 12)
                    s.leaf(q + (e - q) * 0.45, a2 + sd * 20, m * 0.5, m * 0.10, dim(hue(c), deep(i, n)), 0.012 + i * 0.01, "lance")
                p = q
        return s

    return draw


def bamboo():
    s = Spray()
    spots = twigs(s, 9, 0.42, (24, 60), 0.84, 0.005)
    rnd.shuffle(spots)
    n = len(spots) * 2
    for i in range(n):
        x, y, a, _u = spots[i // 2]
        s.leaf(
            (x, y),
            a + rnd.uniform(-55, 55) - 22 * (1 if math.cos(math.radians(a)) > 0 else -1),
            rnd.uniform(0.13, 0.22),
            rnd.uniform(0.016, 0.024),
            dim(hue((0.30, 0.44, 0.13), 0.16), deep(i, n)),
            0.01 + i * 0.002,
            "lance",
            rnd.uniform(-20, 20),
        )
    return s


def frond(colour, count, leaflet, width, h, droop, thick=0.011, stiff=1.0):  # palm fronds: long narrow fields
    def draw():
        s = Spray()
        L = h * 0.97
        s.stem((0, 0), (0, L), thick, (0.42, 0.46, 0.18), 0.5)
        for i in range(count):
            t = 0.10 + 0.895 * i / count
            length = leaflet * math.sin(PI * (0.16 + 0.80 * t)) ** 0.55
            y = t * L
            for sd in (1, -1):
                a = 90 - sd * (66 - 40 * t**2.2) * stiff + rnd.uniform(-4, 4)
                s.leaf(
                    (sd * 0.003, y),
                    a,
                    length * rnd.uniform(0.93, 1.05),
                    width,
                    dim(hue(colour, 0.13), 0.74 + 0.26 * (sd * 0.5 + 0.5)),
                    0.1 + i * 0.001 + sd * 0.0003,
                    "strap",
                    -sd * droop,
                    (1.3, 1.25, 1.1),
                )
        return s

    return draw


def fishtail():
    s = Spray()
    h = 2.0
    s.stem((0, 0), (0, h * 0.95), 0.011, (0.34, 0.40, 0.15), 0.4)
    for i in range(11):
        t = 0.12 + 0.82 * i / 11
        length = 0.50 * math.sin(PI * (0.2 + 0.72 * t))
        y = t * h * 0.95
        for sd in (1, -1):
            a = 90 - sd * rnd.uniform(46, 58)
            p = Vector((0, y))
            d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a))))
            s.stem(p, p + d * length, 0.004, (0.34, 0.42, 0.15), 0.2 + i * 0.01)
            for j in range(6):
                q = p + d * length * (0.2 + 0.8 * j / 5)
                for w in (1, -1):
                    s.leaf(
                        q,
                        a + w * rnd.uniform(24, 46),
                        0.125,
                        0.085,
                        dim(hue((0.13, 0.30, 0.07), 0.12), rnd.uniform(0.75, 1.05)),
                        0.21 + i * 0.01 + j * 0.001,
                        "fish",
                        0,
                        (1.15, 1.15, 1.1),
                    )
    return s


def vine():  # pepper on a trunk: heart leaves lying over one another like tiles, green strings of berries
    s = Spray()
    spots = [(rnd.uniform(-0.40, 0.40), rnd.uniform(0.0, 0.93)) for _ in range(150)]
    spots.sort(key=lambda p: -p[1])
    for i, (x, y) in enumerate(spots):
        s.leaf(
            (x, y + 0.07),
            rnd.uniform(-130, -50),
            rnd.uniform(0.11, 0.15),
            rnd.uniform(0.085, 0.11),
            dim(hue((0.12, 0.29, 0.08), 0.16), 0.6 + 0.4 * rnd.random()),
            0.01 + i * 0.002,
            "heart",
        )
        if rnd.random() < 0.16:
            [
                s.leaf(
                    (x + 0.02 + rnd.uniform(-0.004, 0.004), y + 0.02 - k * 0.009),
                    0,
                    0.011,
                    0.011,
                    hue((0.30, 0.42, 0.10)),
                    0.5 + i * 0.001,
                    "round",
                )
                for k in range(9)
            ]
    return s


def cannabis():  # hands of narrow leaflets, and pale heads at the tips
    s = Spray()
    spots = [q for q in twigs(s, 8, 0.36, (30, 58), 0.86) if rnd.random() < 0.5]
    rnd.shuffle(spots)
    n = len(spots)
    for i, (x, y, a, u) in enumerate(spots):
        a2 = a + rnd.choice((1, -1)) * rnd.uniform(10, 55)
        length = rnd.uniform(0.11, 0.17)
        for k in (3, -3, 2, -2, 1, -1, 0):
            s.leaf(
                (x, y),
                a2 + k * 27,
                length * (1 - 0.13 * abs(k)),
                length * 0.15,
                dim(hue((0.15, 0.31, 0.08)), deep(i, n)),
                0.01 + i * 0.006 + (3 - abs(k)) * 0.0005,
                "lance",
            )
        if u > 0.85:
            [
                s.leaf(
                    (x + rnd.gauss(0, 0.010), y + rnd.gauss(0.012, 0.02)),
                    rnd.uniform(40, 140),
                    0.04,
                    0.018,
                    hue((0.36, 0.42, 0.16)),
                    0.7 + j * 0.002,
                    "oval",
                )
                for j in range(12)
            ]
    return s


def tea():
    s = Spray()
    n = 170
    for i in range(n):
        x = rnd.uniform(-0.45, 0.45)
        y = rnd.uniform(0.02, 0.86) * (1 - abs(x) * 0.25)
        young = y > 0.66 or rnd.random() < 0.2
        s.leaf(
            (x, y),
            90 + rnd.uniform(-70, 70),
            rnd.uniform(0.08, 0.12),
            rnd.uniform(0.03, 0.042),
            dim(hue((0.34, 0.50, 0.12) if young else (0.10, 0.25, 0.07), 0.12), 0.55 + 0.45 * i / n),
            0.01 + i * 0.002,
            "oval",
        )
    return s


def cardamom():
    """One shoot: a cane with long narrow leaves in two ranks, the oldest hanging and yellowing (field 1 wide, 2 high)."""
    s = Spray()
    s.stem((0, 0), (0, 1.62), 0.013, (0.24, 0.36, 0.13), 0.30)
    n = 23
    for i in range(n):
        t = i / (n - 1)
        side = 1 if i % 2 else -1
        length = 0.47 * math.sin(PI * (0.22 + 0.60 * t)) ** 0.7 * rnd.uniform(0.9, 1.08)
        rise = 22 + 52 * t + rnd.uniform(-7, 7)
        old = t < 0.18 and rnd.random() < 0.5
        colour = (0.36, 0.37, 0.12) if old else (0.15 + 0.06 * t, 0.31 + 0.08 * t, 0.075)
        s.leaf(
            (0, 0.22 + 1.36 * t),
            90 - side * (90 - rise),
            length,
            length * 0.17,
            hue(colour, 0.12),
            0.31 + i * 0.004,
            "lance",
            -side * (34 - 16 * t),
            (1.35, 1.3, 1.15),
        )
    return s
