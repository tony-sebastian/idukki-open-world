"""The mugger's body as numbers: the curves of its back and jaw, its scutes and teeth."""

import itertools
import math

import numpy as np
from mathutils import Vector

HIP = 1.62
LIFT = 0.15
# from the tip of the snout: distance, half width, top, bottom, squareness of the section (2 round, 4 boxy)
BODY = np.array(
    [
        (0.000, 0.012, 0.024, 0.010, 2.0),
        (0.006, 0.034, 0.036, 0.005, 2.1),
        (0.020, 0.060, 0.048, 0.002, 2.4),
        (0.055, 0.080, 0.058, 0.000, 2.8),
        (0.12, 0.080, 0.056, 0.000, 3.0),
        (0.19, 0.083, 0.062, 0.000, 3.0),
        (0.26, 0.096, 0.074, 0.000, 3.0),
        (0.31, 0.118, 0.098, 0.000, 3.0),
        (0.36, 0.138, 0.112, 0.000, 3.2),
        (0.43, 0.158, 0.114, -0.030, 3.2),
        (0.48, 0.160, 0.108, -0.075, 2.8),
        (0.56, 0.150, 0.112, -0.100, 2.5),
        (0.66, 0.158, 0.130, -0.112, 2.4),
        (0.78, 0.195, 0.152, -0.122, 2.4),
        (0.95, 0.238, 0.170, -0.132, 2.4),
        (1.15, 0.262, 0.178, -0.138, 2.4),
        (1.35, 0.250, 0.176, -0.136, 2.4),
        (1.52, 0.210, 0.168, -0.126, 2.4),
        (1.66, 0.172, 0.160, -0.112, 2.3),
        (1.82, 0.140, 0.152, -0.098, 2.2),
        (2.05, 0.108, 0.142, -0.082, 2.1),
        (2.35, 0.076, 0.128, -0.066, 2.0),
        (2.65, 0.050, 0.110, -0.050, 2.0),
        (2.92, 0.028, 0.088, -0.034, 2.0),
        (3.12, 0.012, 0.064, -0.016, 2.0),
        (3.20, 0.003, 0.046, 0.016, 2.0),
    ]
)
JAW = np.array(
    [
        (0.012, 0.034, -0.004, -0.018, 2.4),
        (0.045, 0.066, -0.002, -0.032, 2.6),
        (0.12, 0.070, -0.002, -0.034, 2.8),
        (0.21, 0.076, -0.002, -0.038, 2.8),
        (0.30, 0.102, -0.002, -0.050, 2.8),
        (0.38, 0.132, -0.002, -0.066, 2.8),
        (0.46, 0.146, -0.010, -0.080, 2.6),
        (0.50, 0.140, -0.030, -0.084, 2.5),
    ]
)


def at(table, s):
    return [np.interp(s, table[:, 0], table[:, k]) for k in range(1, 5)]


def curve(table, s):
    """Smooth between the measured sections (Catmull-Rom), so the body has no facets along its length."""
    i = int(np.clip(np.searchsorted(table[:, 0], s) - 1, 0, len(table) - 2))
    a, b = table[i], table[i + 1]
    before = table[i - 1] if i > 0 else a
    after = table[i + 2] if i + 2 < len(table) else b
    h = b[0] - a[0]
    t = np.clip((s - a[0]) / h, 0, 1)
    m0 = (b - before) / max(1e-6, b[0] - before[0]) * h
    m1 = (after - a) / max(1e-6, after[0] - a[0]) * h
    return ((2 * t**3 - 3 * t**2 + 1) * a + (t**3 - 2 * t**2 + t) * m0 + (-2 * t**3 + 3 * t**2) * b + (t**3 - t**2) * m1)[1:]


V, F, UV, S, PART, OPEN = [], [], [], [], [], set()  # points, faces, uv per corner, distance along, which limb


def add(points, faces, uvs, s, part="", out=None):
    """out: a point inside the piece; its faces are turned away from it. Closed tubes are turned by Blender instead."""
    if out is not None:
        turned = []
        for f, u in zip(faces, uvs, strict=False):
            a, b, c = (np.array(points[i]) for i in f[:3])
            n = np.cross(b - a, c - a)
            back = np.dot(n, np.mean([points[i] for i in f], 0) - np.array(out)) < 0
            turned.append((f[::-1], u[::-1]) if back else (f, u))
        faces, uvs = [t[0] for t in turned], [t[1] for t in turned]
        OPEN.update(range(len(F), len(F) + len(faces)))
    o = len(V)
    V.extend(points)
    S.extend(s)
    PART.extend([part] * len(points))
    for f, u in zip(faces, uvs, strict=False):
        F.append([o + i for i in f])
        UV.append(u)


def loft(table, start, end, rows, around, v0, v1, part=""):
    pts, ss = [], []
    stations = np.concatenate([np.linspace(start, end, rows)])
    for s in stations:
        w, top, low, sq = curve(table, s)
        w = max(w, 0.002)
        c, h = (top + low) / 2, max(0.002, (top - low) / 2)
        for k in range(around):
            a = 2 * math.pi * k / around
            x = math.copysign(abs(math.cos(a)) ** (2 / sq), math.cos(a)) * w
            z = c + math.copysign(abs(math.sin(a)) ** (2 / sq), math.sin(a)) * h
            pts.append((x, s, z))
            ss.append(s)
    faces, uvs = [], []
    for r in range(rows - 1):
        for k in range(around):
            n = (k + 1) % around
            faces.append((r * around + k, r * around + n, (r + 1) * around + n, (r + 1) * around + k))
            u0, u1 = stations[r] / 3.2, stations[r + 1] / 3.2
            a0, a1 = k / around, (k + 1) / around

            def f(q):
                return v0 + (v1 - v0) * q

            uvs.append(((u0, f(a0)), (u0, f(a1)), (u1, f(a1)), (u1, f(a0))))
    for r, flip in ((0, True), (rows - 1, False)):
        ring = [r * around + k for k in range(around)]
        ring = ring[::-1] if flip else ring
        faces.append(ring)
        uvs.append([(stations[r] / 3.2, v0 + 0.02)] * around)
    add(pts, faces, uvs, ss, part)


def width_(s):
    return curve(BODY, s)[0]


def height(s, x):
    """The skin's height over the ground at a place on the back."""
    w, top, low, sq = curve(BODY, s)
    c, h = (top + low) / 2, (top - low) / 2
    q = min(0.98, abs(x) / max(w, 0.001))
    return c + h * (1 - q**sq) ** (1 / sq)


def scute(s, x, length, width, high, lean=0.35):
    """One keeled scale: a low ridge that rises towards its back end."""

    def z(ds, dx):
        return height(min(3.19, s + ds), x + dx) - 0.004

    length_one, w = length / 2, width / 2
    p = [
        (x - w, s - length_one, z(-length_one, -w)),
        (x + w, s - length_one, z(-length_one, w)),
        (x + w, s + length_one, z(length_one, w)),
        (x - w, s + length_one, z(length_one, -w)),
        (x, s - length_one * 0.6, z(-length_one * 0.6, 0) + high * 0.25),
        (x, s + length_one * lean, z(length_one * lean, 0) + high),
        (x, s + length_one, z(length_one, 0) + high * 0.45),
    ]
    f = [(0, 1, 4), (1, 2, 6, 5, 4), (3, 0, 4, 5, 6), (2, 3, 6)]

    def u(i):
        return ((p[i][1]) / 3.2, 0.15 + 0.1 * (p[i][0] / 0.26))

    add(p, [tuple(g) for g in f], [[u(i) for i in g] for g in f], [q[1] for q in p], "", (x, s, z(0, 0) - 0.03))


def ball(centre, r, squash, part, eye=False, seg=18, ring=12):
    pts = [
        (
            centre[0] + r * math.sin(math.pi * j / ring) * math.cos(2 * math.pi * i / seg),
            centre[1] + r * math.sin(math.pi * j / ring) * math.sin(2 * math.pi * i / seg) * squash[1],
            centre[2] + r * math.cos(math.pi * j / ring) * squash[2],
        )
        for j in range(ring + 1)
        for i in range(seg)
    ]
    f = [(j * seg + i, (j + 1) * seg + i, (j + 1) * seg + (i + 1) % seg, j * seg + (i + 1) % seg) for j in range(ring) for i in range(seg)]

    def paint(g):
        m = np.mean([pts[k] for k in g], 0) - np.array(centre)
        if not eye:
            return [(pts[k][1] / 3.2, 0.16 + pts[k][0] * 0.3) for k in g]
        return (
            [(0.985, 0.985)] * 4 if m[0] * centre[0] > 0 and abs(m[1]) < r * 0.20 and abs(m[2]) < r * 0.75 else [(0.91, 0.985)] * 4
        )  # an upright slit of a pupil

    add(pts, f, [paint(g) for g in f], [centre[1]] * len(pts), part, centre)


def tooth(s, x, z, length, down, part):
    r = length * 0.30
    pts = [(x + r * math.cos(a), s + r * math.sin(a), z) for a in np.arange(5) * 2 * math.pi / 5] + [
        (x * 0.985, s + length * 0.15, z - length if down else z + length)
    ]
    f = [((i + 1) % 5, i, 5) if down else (i, (i + 1) % 5, 5) for i in range(5)]
    add(pts, f, [[(0.955, 0.985)] * 3] * 5, [s] * 6, part, (x, s, z))


def tube(path, radii, part, around=12, v0=0.76, v1=0.93, flat=1.0):
    pts, ss = [], []
    path = [Vector(p) for p in path]
    for i, (p, r) in enumerate(zip(path, radii, strict=False)):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        a = d.cross(Vector((0, 0, 1)))
        a = a.normalized() if a.length > 0.1 else Vector((0, 1, 0))
        b = a.cross(d).normalized()
        for k in range(around):
            t = 2 * math.pi * k / around
            q = p + a * (r * math.cos(t)) + b * (r * math.sin(t) * flat)
            pts.append(tuple(q))
            ss.append(path[0].y)
    n = len(path)
    f = [
        (r * around + k, r * around + (k + 1) % around, (r + 1) * around + (k + 1) % around, (r + 1) * around + k)
        for r in range(n - 1)
        for k in range(around)
    ]
    long = np.concatenate([[0], np.cumsum([(b - a).length for a, b in itertools.pairwise(path)])]) / 3.2 + 0.12

    def at_(r_, k_):
        return (long[r_], v0 + (v1 - v0) * k_ / around)

    u = [
        (
            at_(i // around, i % around),
            at_(i // around, i % around + 1),
            at_(i // around + 1, i % around + 1),
            at_(i // around + 1, i % around),
        )
        for i in range(len(f))
    ]
    f.append([(n - 1) * around + k for k in range(around)])
    u.append([(0.6, v0)] * around)
    f.append(list(range(around))[::-1])
    u.append([(0.1, v0)] * around)
    add(pts, f, u, ss, part)
