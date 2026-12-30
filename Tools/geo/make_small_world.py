#!/usr/bin/env python3
"""Makes the land of the small map: a place of our own, nowhere on earth (docs/briefs/small-map.md, the owner, 2026-12-31).

Its outline is a conch (shankhu): a mountain stands in the middle; near its top a spring; the stream falls over a cliff, and below the fall the river curls once round the mountain, as the
whorl of a conch, and leaves by the narrow end. Nothing here is taken from a map. The big shapes are drawn below as lines; the hills between them are worn out by running water in the
computer (stream-power erosion with the river held at its level), so that every valley leads down to the river and no water has to flow uphill.

Usage: make_small_world.py <out folder> [--picture file.png]
"""
import argparse, json, math, os
import numpy as np, numba as nb
from scipy import ndimage as nd
from scipy.interpolate import splprep, splev

TILE, TILES, MARGIN, STEP, AROUND, FAR = 2048, 3, 160, 10, 2600, 513
SIZE = TILE * TILES; N = (SIZE + 2 * MARGIN) // STEP + 1; X = np.arange(N) * STEP - MARGIN; XX, ZZ = np.meshgrid(X, X)          # [z, x]

# ---- the big lines, metres from the south-west corner (x east, z north)
OUTLINE = [(5760, 560), (5830, 860), (5520, 1230), (5050, 1720), (4660, 2320), (4480, 2950), (4560, 3600), (4520, 4350), (4150, 5000), (3450, 5480), (2600, 5690), (1750, 5560), (1000, 5120), (480, 4400), (290, 3500), (430, 2650), (900, 1900), (1600, 1400), (2450, 1180), (3300, 1130), (4050, 900), (4750, 560), (5300, 390)]
SUMMIT, SPRING = (2700, 3400), (2790, 3560)
STREAM = [SPRING, (2860, 3680), (2990, 3800), (3080, 3960), (3190, 4080), (3300, 4190)]                                        # from the spring to the lip of the fall
FALL_TOP, POOL = (3300, 4190), (3338, 4232)
RIVER = [POOL, (3360, 4330), (3290, 4480), (3080, 4640), (2760, 4790), (2380, 4850), (1960, 4760), (1600, 4520), (1330, 4170), (1190, 3760), (1180, 3320), (1300, 2880), (1560, 2520), (1930, 2290), (2360, 2120), (2820, 2060), (3270, 2090), (3700, 2010), (4080, 1800), (4420, 1530), (4790, 1270), (5180, 1030), (5520, 800), (5830, 640)]
LEVEL = dict(spring=1112.0, lip=872.0, pool=812.0, out=771.0, summit=1262.0)
TOWN = (2880, 2400)


def curve(points, step=6.0):
    p = np.array(points, float); (t, _), u = splprep(p.T, s=0, k=3), None; f = np.linspace(0, 1, 4000); c = np.array(splev(f, t)).T; d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]
    s = np.arange(0, d[-1], step); return np.stack([np.interp(s, d, c[:, 0]), np.interp(s, d, c[:, 1])], 1), s


def inside(poly):
    """How far inside the outline each point lies (negative outside), in metres."""
    from PIL import Image, ImageDraw
    im = Image.new("L", (N, N)); ImageDraw.Draw(im).polygon([((x + MARGIN) / STEP, (z + MARGIN) / STEP) for x, z in poly], fill=1); m = np.asarray(im, bool); return (nd.distance_transform_edt(m) - nd.distance_transform_edt(~m)) * STEP


def noise(rng, scale, octaves=5, gain=0.5):
    out = np.zeros((N, N)); amp = 1.0; total = 0
    for o in range(octaves):
        k = max(2, int(math.ceil(N * STEP / scale)) + 3); g = rng.normal(size=(k, k)); out += amp * nd.zoom(g, (N + 60) / (k - 3) if k > 5 else N / k + 1, order=3)[7:7 + N, 7:7 + N]; total += amp; amp *= gain; scale /= 2
    return out / total


@nb.njit(cache=True)
def wear(h, fixed, uplift, k, steps, dt, dx, m=0.45):
    """Uplift against rivers that cut (Braun and Willett's implicit stream power); `fixed` points keep their height: the main river and the rim."""
    n = h.shape[0]; size = n * n; H = h.copy().ravel(); F = fixed.ravel(); U = uplift.ravel(); K = k.ravel(); rec = np.arange(size); L = np.ones(size) * dx; area = np.zeros(size)
    for s in range(steps):
        for i in range(size):
            z, x = i // n, i % n; rec[i] = i; best = 0.0
            if F[i]: continue
            for a in range(-1, 2):
                for b in range(-1, 2):
                    if (a or b) and 0 <= z + a < n and 0 <= x + b < n:
                        j = (z + a) * n + x + b; l = dx * (1.41421356 if a and b else 1.0); g = (H[i] - H[j]) / l
                        if g > best: best = g; rec[i] = j; L[i] = l
        order = np.argsort(H); area[:] = dx * dx
        for q in range(size - 1, -1, -1):
            i = order[q]
            if rec[i] != i: area[rec[i]] += area[i]
        for i in range(size):
            if not F[i]: H[i] += U[i] * dt
        for q in range(size):          # from the lowest up
            i = order[q]; j = rec[i]
            if j != i and not F[i]:
                c = K[i] * dt * area[i] ** m / L[i]; new = (H[i] + c * H[j]) / (1 + c); H[i] = max(new, H[j] + 1e-4)
        G = H.copy()          # soil creep rounds the crests, and no slope is steeper than rock can stand
        for i in range(size):
            if F[i]: continue
            z, x = i // n, i % n
            if 0 < z < n - 1 and 0 < x < n - 1: H[i] = G[i] + 0.10 * (0.25 * (G[i - 1] + G[i + 1] + G[i - n] + G[i + n]) - G[i])
    return H.reshape(n, n), area.reshape(n, n), rec


def wandering(points, rng, most, wave):
    """A drawn line made to wander as water does: sideways by up to `most` metres, ends kept."""
    c, s = curve(points); t = np.gradient(c, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; k = np.cumsum(2 * np.pi * 6.0 / (wave * (1 + 0.45 * np.interp(s, np.linspace(0, s[-1], 24), rng.uniform(-1, 1, 24)))))
    size = np.interp(s, np.linspace(0, s[-1], 18), rng.uniform(0.35, 1.0, 18)); ends = np.clip(np.minimum(s, s[-1] - s) / 260, 0, 1); c = c + np.stack([-t[:, 1], t[:, 0]], 1) * (most * size * np.sin(k) * ends)[:, None]
    return curve(c[::12].tolist() + [points[-1]])


def land(rng):
    """Worn on a coarse grid, 30 m, where valleys are as far apart as real ones, then made fine; crests and small dells are put on it afterwards."""
    from scipy.spatial import cKDTree
    stream, ss = wandering(STREAM, rng, 16, 210); river, rs = wandering(RIVER, rng, 46, 640); edge = inside(OUTLINE)
    fall = np.interp(ss, [0, 60, ss[-1] * 0.45, ss[-1] - 40, ss[-1]], [LEVEL["spring"], LEVEL["spring"] - 9, 985, LEVEL["lip"] + 5, LEVEL["lip"]]); down = LEVEL["pool"] + (LEVEL["out"] - LEVEL["pool"]) * (rs / rs[-1]) ** 0.92
    d, i = cKDTree(river).query(np.c_[XX.ravel(), ZZ.ravel()]); d = d.reshape(N, N); base = down[i].reshape(N, N); at_town = np.exp(-(((XX - TOWN[0]) / 640) ** 2 + ((ZZ - TOWN[1]) / 330) ** 2))
    width = np.interp(rs, np.linspace(0, rs[-1], 15), rng.uniform(55, 150, 15))[i].reshape(N, N); flat = width + 150 * at_town
    mountain = np.hypot(XX - SUMMIT[0], (ZZ - SUMMIT[1]) / 1.12) * (1 + 0.16 * noise(rng, 1500, 3)); high = noise(rng, 1300, 3); some = noise(rng, 520, 4)
    out = np.maximum(0, d - flat); dome = 1.35 * np.exp(-(mountain / 760) ** 2); rim = 1.05 * np.exp(-((edge - 20) / 330) ** 2) + 0.8 * (edge < 0); rough = np.clip(out / 420, 0, 1)
    h = base + 3 + 0.028 * np.minimum(d, flat) + np.clip(out / 700, 0, 1) * (60 + 260 * dome + 170 * rim) + (30 * high + 22 * some) * rough + rng.normal(size=(N, N)) * 2.5 * rough
    m = N // 3 + 1; pick = np.minimum(np.arange(m) * 3, N - 1); c = nd.gaussian_filter(h, 1.2)[np.ix_(pick, pick)]; fixed = np.zeros((m, m), bool)
    for line, v in ((river, down), (stream, fall)):
        for (x, z), y in zip(line, v): q, r = int(round((z + MARGIN) / STEP / 3)), int(round((x + MARGIN) / STEP / 3)); fixed[q, r] = True; c[q, r] = y
    lift = ((0.18 + 2.0 * dome + 1.75 * rim) * rough * (1 + 0.25 * high))[np.ix_(pick, pick)]; cut = np.clip(0.021 * (1 + 0.35 * some), 0.011, 0.034)[np.ix_(pick, pick)]
    for part in range(6): c, area, rec = wear(c, fixed, lift, cut, 45, 1.0, 30.0); c = np.where(fixed, c, 0.55 * c + 0.45 * nd.gaussian_filter(c, 1.1))
    f = nd.zoom(c, (3 * (m - 1) + 1) / m, order=3, grid_mode=False)[:N, :N]
    # the valley floor stays as it was laid, broad by the town, and goes over into the slopes
    blend = np.clip((d - 0.75 * flat) / (0.6 * flat + 40), 0, 1); blend = blend * blend * (3 - 2 * blend); floor = base + 2.4 + 0.026 * np.minimum(d, flat) + 0.12 * np.maximum(0, d - flat); f = floor * (1 - blend) + np.maximum(f, floor * 0 + base + 3) * blend
    f = f + rough * (3.2 * noise(rng, 170, 3) + 1.6 * noise(rng, 70, 2)); return f, area, fixed, stream, fall, river, down, edge, d, flat


if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("out"); ap.add_argument("--picture"); a = ap.parse_args(); rng = np.random.default_rng(1231)
    h, area, fixed, stream, fall, river, down, edge, d, flat = land(rng); print("LAND %.0f..%.0f m, inside %.0f..%.0f, river %.1f km" % (h.min(), h.max(), h[edge > 0].min(), h[edge > 0].max(), len(river) * 6 / 1000))
    g = np.hypot(*np.gradient(h, STEP)); print("slopes inside: median %.0f%%, p90 %.0f%%; town %.1f%%" % (np.median(g[edge > 0]) * 100, np.percentile(g[edge > 0], 90) * 100, 100 * g[np.hypot(XX - TOWN[0], ZZ - TOWN[1]) < 200].mean()))
    if a.picture:
        from PIL import Image, ImageDraw
        gz, gx = np.gradient(nd.zoom(h, 2, order=3), STEP / 2); s = 1 / np.sqrt(1 + gx ** 2 + gz ** 2); light = np.clip((0.55 * gx - 0.55 * gz + 0.63) * s, 0, 1); H = nd.zoom(h, 2, order=1); t = np.clip((H - 780) / 480, 0, 1)[..., None]; col = np.array([120, 160, 90]) * (1 - t) + np.array([176, 160, 120]) * t; pic = (col * (0.35 + 0.9 * light[..., None])).clip(0, 255).astype(np.uint8); pic[nd.zoom(edge, 2, order=1) < 0] //= 2
        im = Image.fromarray(pic[::-1]); dr = ImageDraw.Draw(im); q = lambda p: [((x + MARGIN) / STEP * 2, im.height - (z + MARGIN) / STEP * 2) for x, z in p]; dr.line(q(river), fill=(60, 130, 220), width=5); dr.line(q(stream), fill=(90, 170, 240), width=2); im.save(a.picture)
