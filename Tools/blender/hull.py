"""Cloth does not follow a body into its hollows: it spans them. So the layers of his clothes are measured not from his skin but from the
tightest band that
goes round him at each height (the convex outline of the slice). Used by make_man.py for the shirt and by the recording of the mundu's
movements."""

import math

import numpy as np

LAYERS = {
    "shirt": 0.0080,
    "lifted": 0.0125,
    "lifted_free": 0.0180,
}  # metres outside the band round his body and boxer; the mundu's first part lies in the first 3.5 mm


def outline(points):
    """The convex outline of points in a plane, anticlockwise."""
    p = points[np.lexsort((points[:, 1], points[:, 0]))]
    out = []
    for side in (p, p[::-1]):
        part = []
        for q in side:
            while (
                len(part) > 1
                and (part[-1][0] - part[-2][0]) * (q[1] - part[-2][1]) - (part[-1][1] - part[-2][1]) * (q[0] - part[-2][0]) <= 1e-12
            ):
                part.pop()
            part.append(q)
        out += part[:-1]
    return np.array(out)


def convex(pts):
    """The same for points that may lie on top of one another: to a hundredth of a millimetre."""
    pts = np.unique(np.round(pts, 5), axis=0)
    pts = pts[np.lexsort((pts[:, 1], pts[:, 0]))]

    def half(seq):
        out = []
        for p in seq:
            while len(out) >= 2:
                a, b = out[-1] - out[-2], p - out[-2]
                if a[0] * b[1] - a[1] * b[0] > 0:
                    break
                out.pop()
            out.append(p)
        return out

    lo, hi = half(pts), half(pts[::-1])
    return np.array(lo[:-1] + hi[:-1])


def rays(hull, c, angles):
    """Distance from c to the outline along each angle."""
    a, b = hull, np.roll(hull, -1, axis=0)
    out = np.zeros(len(angles))
    for i, t in enumerate(angles):
        d = np.array([math.cos(t), math.sin(t)])
        e = b - a
        den = d[0] * e[:, 1] - d[1] * e[:, 0]
        den = np.where(np.abs(den) < 1e-12, 1e-12, den)
        s = ((a[:, 0] - c[0]) * e[:, 1] - (a[:, 1] - c[1]) * e[:, 0]) / den
        u = ((a[:, 0] - c[0]) * d[1] - (a[:, 1] - c[1]) * d[0]) / den
        ok = (s > 0) & (u >= -1e-6) & (u <= 1 + 1e-6)
        out[i] = s[ok].max() if ok.any() else 0.0
    return out


def trunk(points):
    """His hips and thighs out of all the points of his body. Never his hands: hanging at his sides, the fingers lie nearer than a hand's
    breadth to the hip, and
    counted as hip they push every layer out round them (P-0039). Between 0.70 and 0.93 m his boxer says how wide he is."""
    x, z = np.abs(points[:, 0]), points[:, 2]
    return points[((z > 0.93) & (z < 1.10) & (x < 0.158)) | ((z > 0.40) & (z < 0.70) & (x < 0.165))]


class Bands:
    """The tightest band round a body at each height. Its reach is kept for 180 directions (support function), softened a little from height
    to height."""

    N = 180

    def __init__(self, surface, low, high, step=0.01):
        self.low, self.step = low, step
        a = np.arange(self.N) * 2 * np.pi / self.N
        self.dirs = np.stack([np.cos(a), np.sin(a)], 1)
        rows = []
        for z in np.arange(low, high + step / 2, step):
            width = step * 0.9  # wide enough to meet his points where they are far apart
            while (np.abs(surface[:, 2] - z) < width).sum() < 24 and width < 0.06:
                width *= 1.4
            rows.append((self.dirs @ outline(surface[np.abs(surface[:, 2] - z) < width][:, :2]).T).max(1))
        r = np.array(rows)
        for _ in range(2):
            r[1:-1] = 0.25 * r[:-2] + 0.5 * r[1:-1] + 0.25 * r[2:]
        # Downwards, too, cloth hangs straight over what is under it: from the hip past the boxer's leg to the thigh, without a dent between
        # them or a bump where the leg ends.
        z = low + np.arange(len(r)) * step
        hang = z >= 0.62
        for k in range(self.N):
            top = []
            for q in zip(z[hang], r[hang, k], strict=False):
                while len(top) > 1 and (top[-1][1] - top[-2][1]) * (q[0] - top[-2][0]) <= (q[1] - top[-2][1]) * (top[-1][0] - top[-2][0]):
                    top.pop()
                top.append(q)
            r[hang, k] = np.interp(z[hang], [t[0] for t in top], [t[1] for t in top])
        self.reach = r

    def off(self, points):
        """How far each point lies outside its band, and which way is out."""
        f = np.clip((points[:, 2] - self.low) / self.step, 0, len(self.reach) - 1.001)
        i = f.astype(int)
        t = (f - i)[:, None]
        reach = self.reach[i] * (1 - t) + self.reach[i + 1] * t
        gap = points[:, :2] @ self.dirs.T - reach
        k = gap.argmax(1)
        d = gap[np.arange(len(points)), k]
        near = np.exp(np.minimum(0, (gap - d[:, None])) / 0.0015)
        way = near @ self.dirs
        way /= np.linalg.norm(way, axis=1)[:, None] + 1e-9
        return d, way
