#!/usr/bin/env python3
"""Makes the small map: a place of our own with the hills of Idukki (docs/briefs/small-map.md, the owner, 2026-12-31 04:17: "Idukki type landscape, realistic, not one large
mountain; some good roads, not too many; no real names").

The hills themselves are real ones, for nothing drawn looks like them: a piece of eight by eight kilometres out of our open height and land-cover data (Copernicus, ESA), turned round as
in a mirror, so that it is nowhere. Everything else is made here: the river and the streams run where the water of these slopes would run, one of them falls over a cliff,
the outline follows the ridges some four kilometres out, and a few good roads, one town, one off-road track and the names are ours. No road, house or name is taken from any map.

Usage: make_small_world.py <out folder> [--picture file.png]
"""
import argparse, heapq, json, math, os
import numpy as np, numba as nb
from scipy import ndimage as nd
from scipy.spatial import cKDTree

HERE = os.path.dirname(os.path.abspath(__file__)); SOURCE = os.path.join(HERE, "../../WorldData/idukki"); CORNER = (10240, 14336)          # the piece, metres in the old world
TILE, TILES, MARGIN, STEP, AROUND, FAR = 2048, 4, 160, 10, 7000, 1025
SIZE = TILE * TILES; N = (SIZE + 2 * MARGIN) // STEP + 1; X = np.arange(N) * STEP - MARGIN; XX, ZZ = np.meshgrid(X, X)          # [z, x]


def source():
    w = json.load(open(SOURCE + "/world.json")); h = np.fromfile(SOURCE + "/heights_r16.raw", "<u2").reshape(w["nz"], w["nx"]) / 65535 * (w["maxHeight"] - w["minHeight"]) + w["minHeight"]
    c = np.fromfile(SOURCE + "/landcover_u8.raw", np.uint8).reshape(w["coverNz"], w["coverNx"]); at = lambda x, z: [(z + CORNER[1] + 160) / 10, (SIZE - x + CORNER[0] + 160) / 10]          # mirrored: east and west change places
    ground = nd.map_coordinates(h, at(XX, ZZ), order=1, mode="nearest"); m = np.arange(N - 1) * STEP - MARGIN + 5; cx, cz = np.meshgrid(m, m); q = [np.clip(np.floor(v).astype(int), 0, s - 1) for v, s in zip(at(cx, cz), c.shape)]
    f = np.linspace(-AROUND, SIZE + AROUND, FAR); fx, fz = np.meshgrid(f, f); q2 = [np.clip(np.floor(v).astype(int), 0, s - 1) for v, s in zip(at(fx, fz), c.shape)]; return ground, c[q[0], q[1]], nd.map_coordinates(h, at(fx, fz), order=1, mode="nearest"), c[q2[0], q2[1]]


@nb.njit(cache=True)
def drain(h):
    """Where the water of every cell goes, hollows filled as a pond fills (priority flood), and how much land lies above each cell."""
    n = h.shape[0]; H = h.copy().ravel(); to = np.full(n * n, -1); done = np.zeros(n * n, np.bool_); heap = [(0.0, 0)]; heap.pop(); order = np.empty(n * n, np.int64); k = 0
    for i in range(n):
        for j in (i, (n - 1) * n + i, i * n, i * n + n - 1):
            if not done[j]: done[j] = True; heapq.heappush(heap, (H[j], j))
    while len(heap):
        c, i = heapq.heappop(heap); order[k] = i; k += 1; z, x = i // n, i % n
        for a in range(-1, 2):
            for b in range(-1, 2):
                u, v = z + a, x + b
                if (a or b) and 0 <= u < n and 0 <= v < n:
                    j = u * n + v
                    if not done[j]: done[j] = True; H[j] = max(H[j], c + 0.002 * (1.414 if a and b else 1.0)); to[j] = i; heapq.heappush(heap, (H[j], j))
    area = np.ones(n * n)
    for q in range(n * n - 1, -1, -1):
        i = order[q]
        if to[i] >= 0: area[to[i]] += area[i]
    return H.reshape(n, n), to, area.reshape(n, n)


def place(i): return (float((i % N) * STEP - MARGIN), float((i // N) * STEP - MARGIN))
def cell(p): return int(round((p[1] + MARGIN) / STEP)) * N + int(round((p[0] + MARGIN) / STEP))


def smooth(line, step=6.0, rounds=8):
    c = np.array(line, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; t = np.arange(0, d[-1], step); c = np.stack([np.interp(t, d, c[:, 0]), np.interp(t, d, c[:, 1])], 1)
    for _ in range(rounds): c[1:-1] = 0.25 * c[:-2] + 0.5 * c[1:-1] + 0.25 * c[2:]
    return c


def shade(h, scale=2):          # for the picture
    H = nd.zoom(h, scale, order=3); gz, gx = np.gradient(H, STEP / scale); s = 1 / np.sqrt(1 + gx ** 2 + gz ** 2); return np.clip((0.55 * gx - 0.55 * gz + 0.63) * s, 0, 1.2)


def outline(h, keep):
    """The end of the world: once round the middle on high ground, 2.9 to 4 km out, never a circle. The best line round is found, not drawn; `keep`: points that stay well inside."""
    n = 240; radii = np.arange(2700, 3990, 15.0); a = np.arange(n) * 2 * np.pi / n; M = SIZE / 2; H = nd.gaussian_filter(h, 4); r, t = np.meshgrid(radii, a); y = nd.map_coordinates(H, [(M + r * np.sin(t) + MARGIN) / STEP, (M + r * np.cos(t) + MARGIN) / STEP], order=1)
    gain = (nd.gaussian_filter1d(y, 2, axis=0) - y.mean(1, keepdims=True)) / 32 + (radii - 3400) / 1100; best = None
    need = np.zeros(n); ka = np.degrees(np.arctan2(keep[:, 1] - M, keep[:, 0] - M)) % 360 * n / 360; kr = np.hypot(keep[:, 0] - M, keep[:, 1] - M) + 240
    for q, v in zip(ka.astype(int), kr):
        if v < 3990:
            for s in range(-4, 5): need[(q + s) % n] = max(need[(q + s) % n], v)
    gain = gain - 50 * (radii[None] < need[:, None])
    for start in range(0, len(radii), 9):          # it has to end where it began
        c = np.full(len(radii), -1e9); c[start] = 0; back = []
        for i in range(1, n + 1):
            opts = np.stack([np.roll(c, s) - 0.04 * abs(s) for s in range(-6, 7)]); [opts.__setitem__((s + 6, slice(None, s) if s > 0 else slice(s, None)), -1e9) for s in range(-6, 7) if s]; k = opts.argmax(0); back.append(k - 6); c = opts.max(0) + gain[i % n]
        if best is None or c[start] > best[0]:
            j = start; line = []
            for i in range(n, 0, -1): line.append(j); j = j - back[i - 1][j]
            best = (c[start], line[::-1])
    q = nd.gaussian_filter1d(radii[np.array(best[1])], 2.5, mode="wrap"); a = (np.arange(1, n + 1)) * 2 * np.pi / n; return np.stack([M + q * np.cos(a), M + q * np.sin(a)], 1)


def inside(line):
    """Metres to the edge, positive inside."""
    from PIL import Image, ImageDraw
    im = Image.new("1", (N, N)); ImageDraw.Draw(im).polygon([((x + MARGIN) / STEP, (z + MARGIN) / STEP) for x, z in line], fill=1); m = np.array(im); return STEP * (nd.distance_transform_edt(m) - nd.distance_transform_edt(~m))


def waters(to, area, edge, least=2200, big=26000):
    """Every water with enough land above it, from its source down to where it meets another or leaves: the river, and streams."""
    A = area.ravel(); E = edge.ravel() > -120; wet = np.where((A > least) & E)[0]; feeders = {}
    for i in wet:
        if to[i] >= 0: feeders.setdefault(int(to[i]), []).append(int(i))
    ends = [i for i in wet if to[i] < 0 or not (E[to[i]])]; out = []; todo = [(int(i), None) for i in ends]
    while todo:
        i, meets = todo.pop(); line = [] if meets is None else [meets]
        while True:
            line.append(i); up = feeders.get(i, [])
            if not up: break
            m = max(up, key=lambda j: A[j]); todo += [(j, i) for j in up if j != m]; i = m
        if len(line) >= 28: out.append((line[::-1], A[line[1]]))          # shorter than 300 m: a ditch
    out.sort(key=lambda t: -t[1]); return [(smooth([place(i) for i in l]), a, l) for l, a in out]


@nb.njit(cache=True)
def cheapest(h, block, extra, a, b, easy, hard):
    """The easiest way over the ground: every metre costs one, climbing steeper than `easy` costs a lot, steeper than `hard` cannot be done."""
    n = h.shape[0]; cost = np.full(n * n, 1e18); back = np.full(n * n, -1); cost[a] = 0; heap = [(0.0, a)]
    while len(heap):
        c, i = heapq.heappop(heap)
        if i == b: break
        if c > cost[i]: continue
        z, x = i // n, i % n
        for dz in range(-3, 4):
            for dx in range(-3, 4):
                if (dz == 0 and dx == 0) or (dz % 2 == 0 and dx % 2 == 0) or (dz % 3 == 0 and dx % 3 == 0): continue
                u, v = z + dz, x + dx
                if u < 1 or v < 1 or u >= n - 1 or v >= n - 1: continue
                j = u * n + v
                if block[j]: continue
                l = 10.0 * (dz * dz + dx * dx) ** 0.5; g = abs(h[u, v] - h[z, x]) / l
                if g > hard: continue
                e = l * (1 + extra[j] + (28 * (g - easy) if g > easy else 0.0) + 1.5 * g / easy)
                if c + e < cost[j]: cost[j] = c + e; back[j] = i; heapq.heappush(heap, (c + e, j))
    out = [b]
    while out[-1] != a and back[out[-1]] >= 0: out.append(back[out[-1]])
    return out[::-1]


def way(h, block, extra, points, easy=0.07, hard=0.24):
    """Through the points in turn; two marked ends of a bridge are joined straight."""
    line = [points[0][:2]]
    for p, q in zip(points, points[1:]):
        if len(p) > 2 and len(q) > 2: line.append(q[:2]); continue
        b = block.ravel().copy()
        for e in (p, q): z, x = divmod(cell(e), N); [b.__setitem__((z + u) * N + x + v, False) for u in range(-2, 3) for v in range(-2, 3)]
        c = cheapest(h, b, extra.ravel(), cell(p), cell(q), easy, hard)
        if len(c) < 2: raise SystemExit("no way from %s to %s" % (p, q))
        line += [place(i) for i in c[1:-1]] + [q[:2]]
    c = np.array(line, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; t = np.arange(0, d[-1], 8.0); c = np.stack([np.interp(t, d, c[:, 0]), np.interp(t, d, c[:, 1])], 1); keep = np.ones(len(c))
    for p in points:
        if len(p) > 2: keep = np.minimum(keep, np.clip((np.linalg.norm(c - np.array(p[:2]), axis=1) - 16) / 40, 0, 1))
    for _ in range(40): e = c.copy(); e[1:-1] = 0.25 * c[:-2] + 0.5 * c[1:-1] + 0.25 * c[2:]; c = c + (e - c) * keep[:, None]
    c[0] = points[0][:2]; c[-1] = points[-1][:2]; return c


def across(line, x, z, half=30.0):
    """The two ends of a bridge square over a water, where it passes nearest to (x, z): first the one on its left bank (looking down the water)."""
    i = int(np.argmin(np.hypot(line[:, 0] - x, line[:, 1] - z))); t = line[min(len(line) - 1, i + 6)] - line[max(0, i - 6)]; t /= np.linalg.norm(t); n = np.array([-t[1], t[0]]); c = line[i]; return tuple(c + n * half) + (1,), tuple(c - n * half) + (1,)


def nearest(line, p): return tuple(line[int(np.argmin(np.hypot(line[:, 0] - p[0], line[:, 1] - p[1])))])


# ---- what is put on the land. Metres from the south-west corner.
TOWN, FALL, TOP = (3990, 2890), (5520, 4830), (5260, 4680)          # the town; the stream that drops off the grass hill; the hill itself, where only the off-road track goes


def cut_the_fall(h, stream, f, tall=46.0):
    """The stream falls off the hill in one drop: the rock below its lip is worn back to a wall, with a pool at its foot. Gives lip and pool."""
    y = nd.map_coordinates(f, [(stream[:, 1] + MARGIN) / STEP, (stream[:, 0] + MARGIN) / STEP], order=1); near = np.hypot(stream[:, 0] - FALL[0], stream[:, 1] - FALL[1]) < 260; drop = [(y[i] - y[min(len(y) - 1, i + 14)]) if near[i] else -1 for i in range(len(y))]; i = int(np.argmax(drop)); j = i + next(k for k in range(1, 90) if y[i] - y[i + k] > tall)
    lip = stream[i]; far = stream[j]; low = y[j] - 1.0; t = (far - lip) / np.linalg.norm(far - lip); s = (XX - lip[0]) * t[0] + (ZZ - lip[1]) * t[1]; side = np.abs(-(XX - lip[0]) * t[1] + (ZZ - lip[1]) * t[0]); L = np.linalg.norm(far - lip)
    wall = 14 + 16 * np.clip(s / L, 0, 1); floor = low + np.where(s < 6, 1e3, 0) + 1.9 * np.clip(side - wall, 0, None) - 0.04 * np.clip(s - L, 0, 60) + 3.0 * np.clip(s - L - 30, 0, None); return np.minimum(h, np.maximum(floor, low - 3)), lip, lip + t * 15, float(y[i]), float(low), t


def roads(h, edge, W, river, streams, lip):
    g = np.hypot(*np.gradient(nd.gaussian_filter(h, 1), STEP)); P = np.c_[XX.ravel(), ZZ.ravel()]; dr = cKDTree(river).query(P)[0].reshape(N, N); ds = cKDTree(np.concatenate(streams)).query(P)[0].reshape(N, N); top = np.hypot(XX - TOP[0], ZZ - TOP[1])
    block = (dr < 32) | (edge < 70); hill = np.hypot(XX - 5380, ZZ - 4700) < 520; extra = 2.0 * np.clip((60 - dr) / 30, 0, 1) + 1.6 * np.clip((40 - ds) / 25, 0, 1) + 2 * np.clip((200 - edge) / 120, 0, 1) + 2.5 * np.clip(g - 0.35, 0, 1); out = {}; shut = block | hill
    side = lambda p, q, to: (p, q) if math.dist(p[:2], to) < math.dist(q[:2], to) else (q, p)
    ring = way(h, shut, extra, [TOWN, (2010, 4080), (3650, 5000), (4900, 5230), (6560, 5230), (5700, 4010), TOWN]); out["ring"] = dict(name="Kunnimanikkavu Road", ref="SH 1", cls="primary", width=7.0, pts=ring)
    b1 = side(*across(river, 3720, 5130), (3800, 5000)); b2 = side(*across(river, 1720, 4330), (1500, 4400)); p, q = nearest(ring, (3560, 4980)), nearest(ring, (1990, 4120))
    out["north"] = dict(name="Vadakkumala Road", ref="", cls="secondary", width=6.5, pts=way(h, shut, extra + 0.4 * (dr < 200), [p, b1[0], b1[1], (3080, 6850), (2130, 6330), b2[0], b2[1], q]))
    out["south"] = dict(name="Elathottam Road", ref="", cls="secondary", width=6.5, pts=way(h, shut & ~(dr < 32) | (edge < 70), extra, [TOWN, (3950, 2150), (5500, 1990), (6350, 2900), nearest(ring, (6050, 4150))]))
    tile = (XX < 4140) | (XX > 6100) | (ZZ < 4140) | (ZZ > 6100); fall = np.hypot(XX - lip[0], ZZ - lip[1]) < 60; start = min((tuple(p) for p in ring if 4180 < p[0] < 6060 and 4180 < p[1] < 6060), key=lambda p: math.dist(p, (5900, 4250))); out["track"] = way(h, tile | fall | (ds < 14), 0.6 * np.clip(g - 0.3, 0, 1), [start, TOP], easy=0.15, hard=0.30); return out


# Names of our own: Malayalam words that mean something, but no place on the map carries them (looked for on 2026-12-31).
NAMES = [("Kunnimanikkavu", "കുന്നിമണിക്കാവ്", "town", TOWN), ("Elathottam", "ഏലത്തോട്ടം", "hamlet", (5500, 1990)), ("Vadakkumala", "വടക്കുമല", "hamlet", (3080, 6850)), ("Kattumadam", "കാറ്റുമാടം", "attraction", TOP)]


def far_sheet(h, far_h, line):
    f = np.linspace(-AROUND, SIZE + AROUND, FAR); fx, fz = np.meshgrid(f, f); mine = nd.map_coordinates(h, [(fz + MARGIN) / STEP, (fx + MARGIN) / STEP], order=1, mode="nearest"); out = np.maximum(np.maximum(-MARGIN - fx, fx - SIZE - MARGIN), np.maximum(-MARGIN - fz, fz - SIZE - MARGIN)); return np.where(out < 0, mine, far_h)


def build(out, picture=None):
    h, land, far_h, far_c = source(); f, to, area = drain(nd.gaussian_filter(h, 1.5)); first = waters(to, area, np.full_like(h, 999.0)); r0 = first[0][0]; line = outline(h, r0[np.hypot(*(r0 - SIZE / 2).T) < 3750]); edge = inside(line); W = waters(to, area, edge)
    falls = min(range(1, len(W)), key=lambda i: np.hypot(*(W[i][0] - FALL).T).min()); h, lip, pool, y_lip, y_pool, t = cut_the_fall(h, W[falls][0], f)
    # The river is a stream until enough other waters have joined it.
    stem, cells = W[0][0], W[0][2]; grown = place(cells[int(np.argmax(area.ravel()[cells] > 45000))]); g = int(np.argmin(np.hypot(*(stem - grown).T))); river = stem[g:]; streams = [stem[:g + 1]] + [w[0] for w in W[1:]]
    # The stream above the fall and below it are two waters: between them it is in the air.
    s = streams[falls]; a = int(np.argmin(np.hypot(*(s - lip).T))); b = int(np.argmin(np.hypot(*(s - pool).T))); b = max(b, a + 2); above, below = np.r_[s[:a], [lip]], np.r_[[pool], s[b + 1:]]; streams[falls] = above; streams.append(below); sizes = [area.ravel()[cells[max(0, g - 1)]] if g else 0] + [w[1] for w in W[1:]] + [W[falls][1]]
    R = roads(h, edge, W, river, streams, lip); land = land.copy(); mx = np.arange(N - 1) * STEP - MARGIN + 5; cx, cz = np.meshgrid(mx, mx); land[land == 80] = 10; land[land == 50] = 10; land[np.hypot((cx - TOWN[0]) / 1.4, cz - TOWN[1]) < 150] = 50; land[(np.hypot(cx - TOP[0], cz - TOP[1]) < 130)] = 30
    os.makedirs(out, exist_ok=True); far = far_sheet(h, far_h, line); lo, hi = math.floor(min(h.min(), far.min()) - 8), math.ceil(max(h.max(), far.max()) + 8)
    for v, name in ((h, "heights_r16.raw"), (far, "far_r16.raw")): (np.clip((v - lo) / (hi - lo), 0, 1) * 65535 + 0.5).astype("<u2").tofile(f"{out}/{name}")
    land.astype(np.uint8).tofile(f"{out}/landcover_u8.raw"); far_c = far_c.copy(); far_c[(far_c == 80) | (far_c == 50)] = 10; far_c.astype(np.uint8).tofile(f"{out}/far_u8.raw"); flat = lambda c: [round(float(v), 2) for q in c for v in q[:2]]
    ways = [dict(id=i + 1, name=r["name"], ref=r["ref"], cls=r["cls"], width=r["width"], bridge=False, surface="asphalt", pts=flat(r["pts"])) for i, r in enumerate(r for k, r in R.items() if k != "track")]; wet = [dict(id=100, name="Shankhuppuzha", cls="river", width=14.0, pts=flat(river[::2]))]
    for i, (c, n) in enumerate(zip(streams, sizes)):
        if len(c) > 3: wet.append(dict(id=101 + i, name="Shankhuppuzha" if i == 0 else "", cls="stream", width=round(float(np.clip(1.6 + 0.012 * math.sqrt(n), 2.0, 5.0)), 1), pts=flat(np.r_[c[:-1:2], c[-1:]])))
    squares = [z * TILES + x for z in range(TILES) for x in range(TILES)]; spots = NAMES + [("Mazhavilchattam", "മഴവിൽച്ചാട്ടം", "attraction", pool), ("Thenurava", "തേനുറവ", "attraction", stem[0])]
    meta = dict(region=os.path.basename(os.path.abspath(out)), south=9.8, west=77.0, tile=TILE, tilesX=TILES, tilesZ=TILES, margin=MARGIN, spacing=STEP, nx=N, nz=N, coverNx=N - 1, coverNz=N - 1, farRes=FAR, around=AROUND, minHeight=lo, maxHeight=hi,
                sources=["Hills and land cover: Copernicus DEM GLO-30 and ESA WorldCover, a piece mirrored so that it is nowhere", "Roads, waters, outline, places and names: made by Tools/geo/make_small_world.py, taken from no map"], start=NAMES[0][0], edge=flat(line), track=flat(R["track"]),
                fall=[round(float(v), 2) for v in (*lip, y_lip - lo, *pool, y_pool - lo)], roads=ways, waterways=wet, buildings=[], places=[dict(id=i + 1, name=n, ml=m, kind=k, x=round(float(p[0]), 1), z=round(float(p[1]), 1)) for i, (n, m, k, p) in enumerate(spots)], dams=[], squares=squares)
    json.dump(meta, open(f"{out}/world.json", "w"), ensure_ascii=False, separators=(",", ":")); print("WORLD", out, {x: os.path.getsize(f"{out}/{x}") // 1024 for x in sorted(os.listdir(out))}, "KB; heights", lo, hi, "; fall", meta["fall"], "; waters", len(wet), "; roads %.1f km" % (sum(len(r["pts"]) for k, r in R.items() if k != "track") * 8 / 1000))
    if picture: draw(picture, h, land, edge, line, river, streams, R, spots)


def draw(path, h, land, edge, line, river, streams, R, spots, P=1500):
    from PIL import Image, ImageDraw
    z = lambda v, o: nd.zoom(v, P / v.shape[0], order=o)[:P, :P]; H, C, E = z(h, 3), z(land, 0), z(edge, 1); gz, gx = np.gradient(H, (SIZE + 2 * MARGIN) / P); L = np.clip((0.55 * gx - 0.55 * gz + 0.63) / np.sqrt(1 + gx ** 2 + gz ** 2), 0, 1.2); col = np.zeros(H.shape + (3,)); col[:] = (128, 158, 96); col[C == 10] = (74, 116, 66); col[C == 50] = (150, 130, 110)
    im = Image.fromarray((col * (0.25 + L[..., None]) * np.where(E < 0, 0.4, 1)[..., None]).clip(0, 255).astype(np.uint8)[::-1]); d = ImageDraw.Draw(im); k = P / (SIZE + 2 * MARGIN); q = lambda p: [((v[0] + MARGIN) * k, P - (v[1] + MARGIN) * k) for v in p]
    for s in streams: d.line(q(s), fill=(100, 160, 220), width=2)
    d.line(q(river), fill=(70, 140, 235), width=6)
    for n, r in R.items(): d.line(q(r if n == "track" else r["pts"]), fill=(190, 110, 50) if n == "track" else (25, 25, 28), width=3 if n == "track" else 6 if n == "ring" else 4)
    d.line(q(np.r_[line, line[:1]]), fill=(255, 220, 120), width=2)
    for n, _, _, p in spots: x, y = q([p])[0]; d.ellipse([x - 6, y - 6, x + 6, y + 6], fill=(255, 240, 120)); d.text((x + 9, y - 5), n, fill=(255, 255, 255))
    im.save(path)


if __name__ == "__main__":
    a = argparse.ArgumentParser(description=__doc__); a.add_argument("out"); a.add_argument("--picture"); a = a.parse_args(); build(a.out, a.picture)
