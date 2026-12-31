#!/usr/bin/env python3
"""Makes the small map: a place of our own with the hills of Idukki (docs/briefs/small-map.md, the owner, 2026-12-31 04:17: "Idukki type
landscape, realistic, not one large
mountain; some good roads, not too many; no real names").

The hills themselves are real ones, for nothing drawn looks like them: a piece of eight by eight kilometres out of our open height and
land-cover data (Copernicus, ESA), turned round as
in a mirror, so that it is nowhere. Everything else is made here: the river and the streams run where the water of these slopes would run,
one of them falls over a cliff,
the outline follows the ridges some four kilometres out, and a few good roads, one town, one off-road track and the names are ours. No road,
house or name is taken from any map.

Usage: make_small_world.py <out folder> [--picture file.png]
"""

import argparse
import heapq
import itertools
import json
import math
import os
from pathlib import Path

import numba as nb
import numpy as np
from scipy import ndimage as nd
from scipy.spatial import KDTree

HERE = os.path.dirname(os.path.abspath(__file__))
TILE, TILES, MARGIN, STEP, AROUND, FAR = 2048, 4, 160, 10, 7000, 1025
SIZE = TILE * TILES
N = (SIZE + 2 * MARGIN) // STEP + 1
X = np.arange(N) * STEP - MARGIN
XX, ZZ = np.meshgrid(X, X)  # [z, x]


def source():
    """The hills (hills.npz): the ground and its cover on our grid, and a coarse sheet of what lies round about. A piece of eight by eight
    kilometres of Copernicus GLO-30 and ESA WorldCover as
    build_world.py brings them, cut out at the south-west corner (10240, 14336) of that data and turned round as in a mirror."""
    z = np.load(os.path.join(HERE, "hills.npz"))
    return z["h"] / 32.0, z["c"], z["fh"] / 16.0, z["fc"]


@nb.njit(cache=True)
def drain(h):
    """Where the water of every cell goes, hollows filled as a pond fills (priority flood), and how much land lies above each cell."""
    n = h.shape[0]
    H = h.copy().ravel()
    to = np.full(n * n, -1)
    done = np.zeros(n * n, np.bool_)
    heap = [(0.0, 0)]
    heap.pop()
    order = np.empty(n * n, np.int64)
    k = 0
    for i in range(n):
        for j in (i, (n - 1) * n + i, i * n, i * n + n - 1):
            if not done[j]:
                done[j] = True
                heapq.heappush(heap, (H[j], j))
    while heap:
        c, i = heapq.heappop(heap)
        order[k] = i
        k += 1
        z, x = i // n, i % n
        for a in range(-1, 2):
            for b in range(-1, 2):
                u, v = z + a, x + b
                if (a or b) and 0 <= u < n and 0 <= v < n:
                    j = u * n + v
                    if not done[j]:
                        done[j] = True
                        H[j] = max(H[j], c + 0.002 * (1.414 if a and b else 1.0))
                        to[j] = i
                        heapq.heappush(heap, (H[j], j))
    area = np.ones(n * n)
    for q in range(n * n - 1, -1, -1):
        i = order[q]
        if to[i] >= 0:
            area[to[i]] += area[i]
    return H.reshape(n, n), to, area.reshape(n, n)


def place(i):
    return (float((i % N) * STEP - MARGIN), float((i // N) * STEP - MARGIN))


def cell(p):
    return round((p[1] + MARGIN) / STEP) * N + round((p[0] + MARGIN) / STEP)


def smooth(line, step=6.0, rounds=8):
    c = np.array(line, float)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]
    t = np.arange(0, d[-1], step)
    c = np.stack([np.interp(t, d, c[:, 0]), np.interp(t, d, c[:, 1])], 1)
    for _ in range(rounds):
        c[1:-1] = 0.25 * c[:-2] + 0.5 * c[1:-1] + 0.25 * c[2:]
    return c


def shade(h, scale=2):  # for the picture
    H = nd.zoom(h, scale, order=3)
    gz, gx = np.gradient(H, STEP / scale)
    s = 1 / np.sqrt(1 + gx**2 + gz**2)
    return np.clip((0.55 * gx - 0.55 * gz + 0.63) * s, 0, 1.2)


def outline(h, keep):
    """The end of the world: once round the middle on high ground, 2.9 to 4 km out, never a circle. The best line round is found, not drawn;
    `keep`: points that stay well inside."""
    n = 240
    radii = np.arange(2700, 3990, 15.0)
    a = np.arange(n) * 2 * np.pi / n
    M = SIZE / 2
    H = nd.gaussian_filter(h, 4)
    r, t = np.meshgrid(radii, a)
    y = nd.map_coordinates(H, [(M + r * np.sin(t) + MARGIN) / STEP, (M + r * np.cos(t) + MARGIN) / STEP], order=1)
    gain = (nd.gaussian_filter1d(y, 2, axis=0) - y.mean(1, keepdims=True)) / 32 + (radii - 3400) / 1100
    best = None
    need = np.zeros(n)
    ka = np.degrees(np.arctan2(keep[:, 1] - M, keep[:, 0] - M)) % 360 * n / 360
    kr = np.hypot(keep[:, 0] - M, keep[:, 1] - M) + 240
    for q, v in zip(ka.astype(int), kr, strict=False):
        if v < 3990:
            for s in range(-4, 5):
                need[(q + s) % n] = max(need[(q + s) % n], v)
    gain = gain - 50 * (radii[None] < need[:, None])
    for start in range(0, len(radii), 9):  # it has to end where it began
        c = np.full(len(radii), -1e9)
        c[start] = 0
        back = []
        for i in range(1, n + 1):
            opts = np.stack([np.roll(c, s) - 0.04 * abs(s) for s in range(-6, 7)])
            [opts.__setitem__((s + 6, slice(None, s) if s > 0 else slice(s, None)), -1e9) for s in range(-6, 7) if s]
            k = opts.argmax(0)
            back.append(k - 6)
            c = opts.max(0) + gain[i % n]
        if best is None or c[start] > best[0]:
            j = start
            line = []
            for i in range(n, 0, -1):
                line.append(j)
                j = j - back[i - 1][j]
            best = (c[start], line[::-1])
    assert best is not None
    q = nd.gaussian_filter1d(radii[np.array(best[1])], 2.5, mode="wrap")
    a = (np.arange(1, n + 1)) * 2 * np.pi / n
    return np.stack([M + q * np.cos(a), M + q * np.sin(a)], 1)


def inside(line):
    """Metres to the edge, positive inside."""
    from PIL import Image, ImageDraw

    im = Image.new("1", (N, N))
    ImageDraw.Draw(im).polygon([((x + MARGIN) / STEP, (z + MARGIN) / STEP) for x, z in line], fill=1)
    m = np.array(im)
    return STEP * (nd.distance_transform_edt(m) - nd.distance_transform_edt(~m))


def waters(to, area, edge, least=2200, big=26000):
    """Every water with enough land above it, from its source down to where it meets another or leaves: the river, and streams."""
    A = area.ravel()
    E = edge.ravel() > -120
    wet = np.where((least < A) & E)[0]
    feeders = {}
    for i in wet:
        if to[i] >= 0:
            feeders.setdefault(int(to[i]), []).append(int(i))
    ends = [i for i in wet if to[i] < 0 or not (E[to[i]])]
    out = []
    todo = [(int(i), None) for i in ends]
    while todo:
        i, meets = todo.pop()
        line = [] if meets is None else [meets]
        while True:
            line.append(i)
            up = feeders.get(i, [])
            if not up:
                break
            m = max(up, key=lambda j: A[j])
            todo += [(j, i) for j in up if j != m]
            i = m
        if len(line) >= 28:
            out.append((line[::-1], A[line[1]]))  # shorter than 300 m: a ditch
    out.sort(key=lambda t: -t[1])
    return [(smooth([place(i) for i in length]), a, length) for length, a in out]


@nb.njit(cache=True)
def cheapest(h, block, extra, a, b, easy, hard):
    """The easiest way over the ground: every metre costs one, climbing steeper than `easy` costs a lot, steeper than `hard` cannot be
    done."""
    n = h.shape[0]
    cost = np.full(n * n, 1e18)
    back = np.full(n * n, -1)
    cost[a] = 0
    heap = [(0.0, a)]
    while heap:
        c, i = heapq.heappop(heap)
        if i == b:
            break
        if c > cost[i]:
            continue
        z, x = i // n, i % n
        for dz in range(-3, 4):
            for dx in range(-3, 4):
                if (dz == 0 and dx == 0) or (dz % 2 == 0 and dx % 2 == 0) or (dz % 3 == 0 and dx % 3 == 0):
                    continue
                u, v = z + dz, x + dx
                if u < 1 or v < 1 or u >= n - 1 or v >= n - 1:
                    continue
                j = u * n + v
                if block[j]:
                    continue
                length = 10.0 * (dz * dz + dx * dx) ** 0.5
                g = abs(h[u, v] - h[z, x]) / length
                if g > hard:
                    continue
                e = length * (1 + extra[j] + (28 * (g - easy) if g > easy else 0.0) + 1.5 * g / easy)
                if c + e < cost[j]:
                    cost[j] = c + e
                    back[j] = i
                    heapq.heappush(heap, (c + e, j))
    out = [b]
    while out[-1] != a and back[out[-1]] >= 0:
        out.append(back[out[-1]])
    return out[::-1]


def way(h, block, extra, points, easy=0.07, hard=0.24):
    """Through the points in turn; two marked ends of a bridge are joined straight."""
    line = [points[0][:2]]
    for p, q in itertools.pairwise(points):
        if len(p) > 2 and len(q) > 2:
            line.append(q[:2])
            continue
        b = block.ravel().copy()
        for e in (p, q):
            z, x = divmod(cell(e), N)
            [b.__setitem__((z + u) * N + x + v, False) for u in range(-2, 3) for v in range(-2, 3)]
        c = cheapest(h, b, extra.ravel(), cell(p), cell(q), easy, hard)
        if len(c) < 2:
            raise SystemExit(f"no way from {p} to {q}")
        line += [place(i) for i in c[1:-1]] + [q[:2]]
    c = np.array(line, float)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]
    t = np.arange(0, d[-1], 8.0)
    c = np.stack([np.interp(t, d, c[:, 0]), np.interp(t, d, c[:, 1])], 1)
    keep = np.ones(len(c))
    for p in points:
        if len(p) > 2:
            keep = np.minimum(keep, np.clip((np.linalg.norm(c - np.array(p[:2]), axis=1) - 16) / 40, 0, 1))
    for _ in range(40):
        e = c.copy()
        e[1:-1] = 0.25 * c[:-2] + 0.5 * c[1:-1] + 0.25 * c[2:]
        c = c + (e - c) * keep[:, None]
    c[0] = points[0][:2]
    c[-1] = points[-1][:2]
    return c


def across(line, x, z, half=30.0):
    """The two ends of a bridge square over a water, where it passes nearest to (x, z): first the one on its left bank (looking down the
    water)."""
    i = int(np.argmin(np.hypot(line[:, 0] - x, line[:, 1] - z)))
    t = line[min(len(line) - 1, i + 6)] - line[max(0, i - 6)]
    t /= np.linalg.norm(t)
    n = np.array([-t[1], t[0]])
    c = line[i]
    return (*tuple(c + n * half), 1), (*tuple(c - n * half), 1)


def nearest(line, p):
    return tuple(line[int(np.argmin(np.hypot(line[:, 0] - p[0], line[:, 1] - p[1])))])


# ---- what is put on the land. Metres from the south-west corner.
TOWN, FALL, TOP = (
    (3990, 2890),
    (5520, 4830),
    (5260, 4680),
)  # the town; the stream that drops off the grass hill; the hill itself, where only the off-road track goes


def cut_the_fall(h, stream, f, tall=46.0):
    """The stream falls off the hill in one drop: the rock below its lip is worn back to a wall, with a pool at its foot. Gives lip and
    pool."""
    y = nd.map_coordinates(f, [(stream[:, 1] + MARGIN) / STEP, (stream[:, 0] + MARGIN) / STEP], order=1)
    near = np.hypot(stream[:, 0] - FALL[0], stream[:, 1] - FALL[1]) < 260
    drop = [(y[i] - y[min(len(y) - 1, i + 14)]) if near[i] else -1 for i in range(len(y))]
    i = int(np.argmax(drop))
    j = i + next(k for k in range(1, 90) if y[i] - y[i + k] > tall)
    lip = stream[i]
    far = stream[j]
    low = y[j] - 1.0
    t = (far - lip) / np.linalg.norm(far - lip)
    s = (XX - lip[0]) * t[0] + (ZZ - lip[1]) * t[1]
    side = np.abs(-(XX - lip[0]) * t[1] + (ZZ - lip[1]) * t[0])
    L = np.linalg.norm(far - lip)
    wall = 14 + 16 * np.clip(s / L, 0, 1)
    floor = (
        low
        + np.where(s < 6, 1e3, 0)
        + 1.9 * np.clip(side - wall, 0, None)
        - 0.04 * np.clip(s - L, 0, 60)
        + 3.0 * np.clip(s - L - 30, 0, None)
    )
    return np.minimum(h, np.maximum(floor, low - 3)), lip, lip + t * 15, float(y[i]), float(low), t


def roads(h, edge, W, river, streams, lip):
    g = np.hypot(*np.gradient(nd.gaussian_filter(h, 1), STEP))
    P = np.c_[XX.ravel(), ZZ.ravel()]
    dr = KDTree(river).query(P)[0].reshape(N, N)
    ds = KDTree(np.concatenate(streams)).query(P)[0].reshape(N, N)
    np.hypot(XX - TOP[0], ZZ - TOP[1])
    block = (dr < 32) | (edge < 70)
    hill = np.hypot(XX - 5380, ZZ - 4700) < 520
    extra = (
        2.0 * np.clip((60 - dr) / 30, 0, 1)
        + 1.6 * np.clip((40 - ds) / 25, 0, 1)
        + 2 * np.clip((200 - edge) / 120, 0, 1)
        + 2.5 * np.clip(g - 0.35, 0, 1)
    )
    out = {}
    shut = block | hill

    def side(p, q, to):
        return (p, q) if math.dist(p[:2], to) < math.dist(q[:2], to) else (q, p)

    ring = way(h, shut, extra, [TOWN, (2010, 4080), (3650, 5000), (4900, 5230), (6560, 5230), (5700, 4010), TOWN])
    out["ring"] = {"name": "Kunnimanikkavu Road", "ref": "SH 1", "cls": "primary", "width": 7.0, "pts": ring}
    b1 = side(*across(river, 3720, 5130), (3800, 5000))
    b2 = side(*across(river, 1720, 4330), (1500, 4400))
    p, q = nearest(ring, (3560, 4980)), nearest(ring, (1990, 4120))
    out["north"] = {
        "name": "Vadakkumala Road",
        "ref": "",
        "cls": "secondary",
        "width": 6.5,
        "pts": way(h, shut, extra + 0.4 * (dr < 200), [p, b1[0], b1[1], (3080, 6850), (2130, 6330), b2[0], b2[1], q]),
    }
    out["south"] = {
        "name": "Elathottam Road",
        "ref": "",
        "cls": "secondary",
        "width": 6.5,
        "pts": way(
            h, shut & ~(dr < 32) | (edge < 70), extra, [TOWN, (3950, 2150), (5500, 1990), (6350, 2900), nearest(ring, (6050, 4150))]
        ),
    }
    tile = (XX < 4140) | (XX > 6100) | (ZZ < 4140) | (ZZ > 6100)
    fall = np.hypot(XX - lip[0], ZZ - lip[1]) < 60
    start = min((tuple(p) for p in ring if 4180 < p[0] < 6060 and 4180 < p[1] < 6060), key=lambda p: math.dist(p, (5900, 4250)))
    out["track"] = way(h, tile | fall | (ds < 14), 0.6 * np.clip(g - 0.3, 0, 1), [start, TOP], easy=0.15, hard=0.30)
    return out


# Names of our own: Malayalam words that mean something, but no place on the map carries them (looked for on 2026-12-31).
NAMES = [
    ("Kunnimanikkavu", "കുന്നിമണിക്കാവ്", "town", TOWN),
    ("Elathottam", "ഏലത്തോട്ടം", "hamlet", (5500, 1990)),
    ("Vadakkumala", "വടക്കുമല", "hamlet", (3080, 6850)),
    ("Kattumadam", "കാറ്റുമാടം", "attraction", TOP),
]


def far_sheet(h, far_h, line):
    f = np.linspace(-AROUND, SIZE + AROUND, FAR)
    fx, fz = np.meshgrid(f, f)
    mine = nd.map_coordinates(h, [(fz + MARGIN) / STEP, (fx + MARGIN) / STEP], order=1, mode="nearest")
    out = np.maximum(np.maximum(-MARGIN - fx, fx - SIZE - MARGIN), np.maximum(-MARGIN - fz, fz - SIZE - MARGIN))
    return np.where(out < 0, mine, far_h)


def fields(h, edge, R, W, land):
    """A cardamom estate and a pepper garden: an oval of gentle ground beside a road, not far from the hamlet it belongs to, clear of
    water."""
    slope = nd.gaussian_filter(np.hypot(*np.gradient(nd.gaussian_filter(h, 1), STEP)), 4)
    P = np.c_[XX.ravel(), ZZ.ravel()]
    rd = KDTree(np.concatenate([r["pts"] for k, r in R.items() if k != "track"])).query(P)[0].reshape(N, N)
    wd = KDTree(np.concatenate([w[0] for w in W])).query(P)[0].reshape(N, N)
    out = []
    for name, kind, near, a, b in (
        ("Elathottam estate", "cardamom", (5500, 1990), 85, 55),
        ("Vadakkumala pepper garden", "pepper", (3080, 6850), 48, 34),
    ):
        off = np.hypot(XX - near[0], ZZ - near[1])
        inside_tile = (np.abs((XX % TILE) - TILE / 2) < TILE / 2 - a - 10) & (np.abs((ZZ % TILE) - TILE / 2) < TILE / 2 - a - 10)
        bad = (rd < b + 14) | (rd > b + 60) | (wd < b + 8) | (edge < 250) | (off < 60) | ~inside_tile
        i = np.unravel_index(np.argmin(slope + off / 4000 + 9 * bad), slope.shape)
        gz, gx = np.gradient(nd.gaussian_filter(h, 4), STEP)
        turn = math.degrees(math.atan2(gx[i], -gz[i])) % 180  # its rows lie along the slope
        x, z = float(XX[i]), float(ZZ[i])
        out.append({"name": name, "kind": kind, "x": x, "z": z, "halfLong": float(a), "halfWide": float(b), "turn": round(turn, 1)})
        cx, cz = np.arange(N - 1) * STEP - MARGIN + 5, np.arange(N - 1) * STEP - MARGIN + 5
        land[np.hypot(cx[None] - x, cz[:, None] - z) < b] = 40
        print("  field", name, (x, z), f"slope {100 * slope[i]:.0f}%, bad {bad[i]}")
    return out


def houses(h, edge, R, W, F, rng):
    """Houses among the trees round the town and the hamlets, back from the road: the size of each as a map would show it. The ones along
    the roads the importer finds by itself."""
    slope = np.hypot(*np.gradient(nd.gaussian_filter(h, 1), STEP))

    def at(v, p):
        return float(nd.map_coordinates(v, [[(p[1] + MARGIN) / STEP], [(p[0] + MARGIN) / STEP]], order=1)[0])

    road = KDTree(np.concatenate([r["pts"] if k != "track" else r for k, r in R.items()]))
    wet = KDTree(np.concatenate([w[0] for w in W]))
    out, had = [], []
    for (x, z), reach, many in ((TOWN, 380, 75), ((5500, 1990), 260, 26), ((3080, 6850), 240, 24)):
        made = 0
        for _ in range(6000):
            if made >= many:
                break
            r, t = reach * math.sqrt(rng.random()), rng.random() * 2 * math.pi
            p = np.array([x + r * math.cos(t), z + r * math.sin(t)])
            d = road.query(p)[0]
            if (
                d < 22
                or d > 130
                or wet.query(p)[0] < 22
                or at(slope, p) > 0.27
                or at(edge, p) < 150
                or any(np.hypot(*(p - q)) < 27 for q in had)
                or any(np.hypot(p[0] - f["x"], p[1] - f["z"]) < f["halfLong"] + 16 for f in F)
            ):
                continue
            a, b = 7.5 + 3.5 * rng.random(), 6.5 + 2 * rng.random()
            had.append(p)
            made += 1
            out.append(
                {
                    "id": int(7000 + len(out) * 37 + rng.integers(30)),
                    "name": "",
                    "kind": "house",
                    "levels": 1 if rng.random() < 0.75 else 2,
                    "pts": [
                        round(float(v), 1)
                        for v in (
                            p[0] - a / 2,
                            p[1] - b / 2,
                            p[0] + a / 2,
                            p[1] - b / 2,
                            p[0] + a / 2,
                            p[1] + b / 2,
                            p[0] - a / 2,
                            p[1] + b / 2,
                        )
                    ],
                }
            )
        print("  houses", made, "of", many)
    return out


def build(out, picture=None):
    h, land, far_h, far_c = source()
    f, to, area = drain(nd.gaussian_filter(h, 1.5))
    first = waters(to, area, np.full_like(h, 999.0))
    r0 = first[0][0]
    line = outline(h, r0[np.hypot(*(r0 - SIZE / 2).T) < 3750])
    edge = inside(line)
    W = waters(to, area, edge)
    falls = min(range(1, len(W)), key=lambda i: np.hypot(*(W[i][0] - FALL).T).min())
    h, lip, pool, y_lip, y_pool, _t = cut_the_fall(h, W[falls][0], f)
    # The river is a stream until enough other waters have joined it.
    stem, cells = W[0][0], W[0][2]
    grown = place(cells[int(np.argmax(area.ravel()[cells] > 45000))])
    g = int(np.argmin(np.hypot(*(stem - grown).T)))
    river = stem[g:]
    streams = [stem[: g + 1]] + [w[0] for w in W[1:]]
    # The stream above the fall and below it are two waters: between them it is in the air.
    s = streams[falls]
    a = int(np.argmin(np.hypot(*(s - lip).T)))
    b = int(np.argmin(np.hypot(*(s - pool).T)))
    b = max(b, a + 2)
    while np.hypot(*(s[b + 1] - (lip + (pool - lip) / 15 * 13))) < 11.5:
        b += 1  # the lower stream begins at the rim of the pool, not in its middle

    def rim(p, middle):
        return middle + (p - middle) / np.linalg.norm(p - middle) * 10.5

    above, below = np.r_[s[:a], [lip]], np.r_[[rim(s[b + 1], lip + (pool - lip) / 15 * 13)], s[b + 1 :]]
    streams[falls] = above
    streams.append(below)
    sizes = [area.ravel()[cells[max(0, g - 1)]] if g else 0] + [w[1] for w in W[1:]] + [W[falls][1]]
    R = roads(h, edge, W, river, streams, lip)
    land = land.copy()
    mx = np.arange(N - 1) * STEP - MARGIN + 5
    cx, cz = np.meshgrid(mx, mx)
    land[land == 80] = 10
    land[land == 50] = 10
    land[np.hypot((cx - TOWN[0]) / 1.6, cz - TOWN[1]) < 45] = 50
    land[(np.hypot(cx - TOP[0], cz - TOP[1]) < 130)] = 30

    # Bare grass hills: the tops of ridges here and there, as over Idukki's valleys; the land cover knows few of them.
    def mid(v):
        return v[:-1, :-1]

    tops = mid(h - nd.uniform_filter(h, 61))
    patchy = nd.gaussian_filter(np.random.default_rng(7).normal(size=(N, N)), 22)
    patchy /= patchy.std()
    land[(tops > 26) & (mid(patchy) > 0.35)] = 30
    F = fields(h, edge, R, W, land)
    homes = houses(h, edge, R, W, F, np.random.default_rng(12))
    os.makedirs(out, exist_ok=True)
    far = far_sheet(h, far_h, line)
    lo, hi = math.floor(min(h.min(), far.min()) - 8), math.ceil(max(h.max(), far.max()) + 8)
    for v, name in ((h, "heights_r16.raw"), (far, "far_r16.raw")):
        (np.clip((v - lo) / (hi - lo), 0, 1) * 65535 + 0.5).astype("<u2").tofile(f"{out}/{name}")
    land.astype(np.uint8).tofile(f"{out}/landcover_u8.raw")
    far_c = far_c.copy()
    far_c[(far_c == 80) | (far_c == 50)] = 10
    far_c.astype(np.uint8).tofile(f"{out}/far_u8.raw")

    def flat(c):
        return [round(float(v), 2) for q in c for v in q[:2]]

    ways = [
        {
            "id": i + 1,
            "name": r["name"],
            "ref": r["ref"],
            "cls": r["cls"],
            "width": r["width"],
            "bridge": False,
            "surface": "asphalt",
            "pts": flat(r["pts"]),
        }
        for i, r in enumerate(r for k, r in R.items() if k != "track")
    ]
    wet = [{"id": 100, "name": "Shankhuppuzha", "cls": "river", "width": 14.0, "pts": flat(river[::2])}]
    for i, (c, n) in enumerate(zip(streams, sizes, strict=False)):
        if len(c) > 3:
            wet.append(
                {
                    "id": 101 + i,
                    "name": "Shankhuppuzha" if i == 0 else "",
                    "cls": "stream",
                    "width": round(float(np.clip(1.6 + 0.012 * math.sqrt(n), 2.0, 5.0)), 1),
                    "pts": flat(np.r_[c[:-1:2], c[-1:]]),
                }
            )
    squares = [z * TILES + x for z in range(TILES) for x in range(TILES)]
    spots = [
        *NAMES,
        ("Mazhavilchattam", "മഴവിൽച്ചാട്ടം", "attraction", pool),
        ("Thenurava", "തേനുറവ", "attraction", stem[0]),
        ("Shankhuppuzha Bridge", "ശംഖുപ്പുഴ പാലം", "attraction", nearest(river, (3720, 5130))),
        ("Vadakkumala Bridge", "വടക്കുമല പാലം", "attraction", nearest(river, (1720, 4330))),
    ]
    meta = {
        "region": os.path.basename(os.path.abspath(out)),
        "south": 9.8,
        "west": 77.0,
        "tile": TILE,
        "tilesX": TILES,
        "tilesZ": TILES,
        "margin": MARGIN,
        "spacing": STEP,
        "nx": N,
        "nz": N,
        "coverNx": N - 1,
        "coverNz": N - 1,
        "farRes": FAR,
        "around": AROUND,
        "minHeight": lo,
        "maxHeight": hi,
        "sources": [
            "Hills and land cover: Copernicus DEM GLO-30 and ESA WorldCover, a piece mirrored so that it is nowhere",
            "Roads, waters, outline, places and names: made by Tools/geo/make_small_world.py, taken from no map",
        ],
        "start": NAMES[0][0],
        "fields": F,
        "edge": flat(line),
        "track": flat(R["track"]),
        "fall": [round(float(v), 2) for v in (*lip, y_lip - lo, *pool, y_pool - lo)],
        "roads": ways,
        "waterways": wet,
        "buildings": homes,
        "places": [
            {"id": i + 1, "name": n, "ml": m, "kind": k, "x": round(float(p[0]), 1), "z": round(float(p[1]), 1)}
            for i, (n, m, k, p) in enumerate(spots)
        ],
        "dams": [],
        "squares": squares,
    }
    Path(f"{out}/world.json").write_text(json.dumps(meta, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(
        "WORLD",
        out,
        {x: os.path.getsize(f"{out}/{x}") // 1024 for x in sorted(os.listdir(out))},
        "KB; heights",
        lo,
        hi,
        "; fall",
        meta["fall"],
        "; waters",
        len(wet),
        f"; roads {sum(len(r['pts']) for k, r in R.items() if k != 'track') * 8 / 1000:.1f} km",
    )
    if picture:
        draw(picture, h, land, edge, line, river, streams, R, spots)


def draw(path, h, land, edge, line, river, streams, R, spots, P=1500):
    from PIL import Image, ImageDraw

    def z(v, o):
        return nd.zoom(v, P / v.shape[0], order=o)[:P, :P]

    H, C, E = z(h, 3), z(land, 0), z(edge, 1)
    gz, gx = np.gradient(H, (SIZE + 2 * MARGIN) / P)
    L = np.clip((0.55 * gx - 0.55 * gz + 0.63) / np.sqrt(1 + gx**2 + gz**2), 0, 1.2)
    col = np.zeros((*H.shape, 3))
    col[:] = (128, 158, 96)
    col[C == 10] = (74, 116, 66)
    col[C == 50] = (150, 130, 110)
    col[C == 40] = (150, 160, 80)
    im = Image.fromarray((col * (0.25 + L[..., None]) * np.where(E < 0, 0.4, 1)[..., None]).clip(0, 255).astype(np.uint8)[::-1])
    d = ImageDraw.Draw(im)
    k = P / (SIZE + 2 * MARGIN)

    def q(p):
        return [((v[0] + MARGIN) * k, P - (v[1] + MARGIN) * k) for v in p]

    for s in streams:
        d.line(q(s), fill=(100, 160, 220), width=2)
    d.line(q(river), fill=(70, 140, 235), width=6)
    for n, r in R.items():
        d.line(
            q(r if n == "track" else r["pts"]),
            fill=(190, 110, 50) if n == "track" else (25, 25, 28),
            width=3 if n == "track" else 6 if n == "ring" else 4,
        )
    d.line(q(np.r_[line, line[:1]]), fill=(255, 220, 120), width=2)
    for n, _, _, p in spots:
        x, y = q([p])[0]
        d.ellipse([x - 6, y - 6, x + 6, y + 6], fill=(255, 240, 120))
        d.text((x + 9, y - 5), n, fill=(255, 255, 255))
    im.save(path)


if __name__ == "__main__":
    a = argparse.ArgumentParser(description=__doc__)
    a.add_argument("out")
    a.add_argument("--picture")
    a = a.parse_args()
    build(a.out, a.picture)
