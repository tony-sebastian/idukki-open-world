"""Fire, smoke and explosion pictures for the game, from a small two-dimensional gas simulation (no source images, so no licence).

Run:  python3 Tools/assets/make_fire_sheets.py Game/Assets/_Project/Art/Effects
Writes T_FX_Flame.png and T_FX_Blast.png (8 x 8 moments, 128 px each, colour with alpha) and T_FX_Smoke.png (white puffs, 4 x 4 different
ones).
"""

import sys

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates

OUT = sys.argv[1]
rng = np.random.default_rng(7)
S = 192
Y, X = np.mgrid[0:S, 0:S].astype(np.float32)


def noise(blur, n=S):
    a = gaussian_filter(rng.standard_normal((n, n)).astype(np.float32), blur, mode="wrap")
    return a / a.std()


def advect(f, u, v):
    return map_coordinates(f, [Y - v, X - u], order=1, mode="constant")


def project(u, v, it=30):
    d = np.zeros((S, S), np.float32)
    p = np.zeros((S, S), np.float32)
    d[1:-1, 1:-1] = -0.5 * (u[1:-1, 2:] - u[1:-1, :-2] + v[2:, 1:-1] - v[:-2, 1:-1])
    for _ in range(it):
        p[1:-1, 1:-1] = (d[1:-1, 1:-1] + p[1:-1, 2:] + p[1:-1, :-2] + p[2:, 1:-1] + p[:-2, 1:-1]) * 0.25
    u[1:-1, 1:-1] -= 0.5 * (p[1:-1, 2:] - p[1:-1, :-2])
    v[1:-1, 1:-1] -= 0.5 * (p[2:, 1:-1] - p[:-2, 1:-1])
    return u, v


def swirl(u, v, k):
    w = np.gradient(v, axis=1) - np.gradient(u, axis=0)
    gy, gx = np.gradient(np.abs(w))
    m = np.hypot(gx, gy) + 1e-4
    return u + k * gy / m * w, v - k * gx / m * w


def ramp(t):
    """Temperature to the colours of a petrol fire: dark red, orange, yellow, near white."""
    return np.stack(
        [np.interp(t, [0, 0.15, 0.4, 0.7, 1], a) for a in ([0, 0.55, 1, 1, 1], [0, 0.06, 0.36, 0.74, 0.96], [0, 0.01, 0.04, 0.22, 0.72])],
        -1,
    )


def frame(rgb, a):
    return Image.fromarray((np.clip(np.dstack([rgb, a]), 0, 1) * 255).astype(np.uint8)).resize((128, 128), Image.Resampling.LANCZOS)


def edge():
    d = np.minimum.reduce([X, S - 1 - X, Y]) / 18.0
    return np.clip(d, 0, 1)


def flame():
    u = np.zeros((S, S), np.float32)
    v = u.copy()
    T = u.copy()
    sheet = Image.new("RGBA", (1024, 1024))
    k = 0
    for step in range(60 + 64 * 2):
        src = np.exp(-(((X - S / 2) / 34) ** 2 + ((Y - S + 20) / 11) ** 2)) * (0.75 + 0.35 * noise(9))
        T = np.clip(np.maximum(T, src), 0, 1.15)
        v -= 0.62 * T
        u += 0.10 * noise(14) * T
        u, v = swirl(u, v, 0.55)
        u, v = project(u, v)
        u, v, T = advect(u, u, v) * 0.985, advect(v, u, v) * 0.985, advect(T, u, v)
        T = np.clip(T - 0.0135 - 0.010 * T, 0, 1.2)
        if step >= 60 and step % 2 == 0:
            t = np.clip(T, 0, 1) * edge()
            sheet.paste(frame(ramp(t), np.clip(t * 2.2, 0, 1)), (k % 8 * 128, k // 8 * 128))
            k += 1
    sheet.save(OUT + "/T_FX_Flame.png")


def blast():
    u = np.zeros((S, S), np.float32)
    v = u.copy()
    r = np.hypot(X - S / 2, Y - S * 0.58)
    lump = 1 + 0.35 * noise(10)
    T = np.exp(-((r / (20 * lump)) ** 4)) * 1.2
    soot = T * 0.9
    a = np.arctan2(Y - S * 0.58, X - S / 2)
    sheet = Image.new("RGBA", (1024, 1024))
    kick = np.exp(-((r / 34) ** 2)) * (1 + 0.5 * noise(7))
    u += np.cos(a) * kick * 7.5
    v += np.sin(a) * kick * 7.5
    for k in range(64):
        v -= 0.20 * T
        u, v = swirl(u, v, 0.45)
        un, vn = (u, v) if k < 5 else project(u, v)  # it swells first, then rolls
        u, v = un, vn
        T, soot = advect(T, u, v), advect(soot, u, v)
        u, v = advect(u, u, v) * 0.93, advect(v, u, v) * 0.93
        soot = np.clip(soot + 0.03 * T, 0, 1.3) * 0.988
        T = np.clip(T - 0.012 - 0.022 * T, 0, 1.3)
        t = np.clip(T, 0, 1)
        s = np.clip(soot, 0, 1)
        shade = 0.05 + 0.10 * np.clip((np.roll(soot, 3, 0) - soot) * 4 + 0.5, 0, 1)
        rgb = shade[..., None] * (1 - np.clip(t * 2, 0, 1))[..., None] + ramp(t)
        al = np.clip(np.maximum(t * 2.4, s * 1.5), 0, 1) * edge() * np.interp(k, [0, 44, 63], [1, 1, 0])
        sheet.paste(frame(rgb, al), (k % 8 * 128, k // 8 * 128))
    sheet.save(OUT + "/T_FX_Blast.png")


def smoke():
    sheet = Image.new("RGBA", (1024, 1024))
    n = 256
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    for k in range(16):
        f = sum(noise(b, n) * w for b, w in ((34, 1.0), (15, 0.6), (7, 0.32), (3, 0.14)))
        d = np.clip(1.02 - np.hypot(x, y) * 1.12 + f * 0.16, 0, 1) ** 1.25
        gy, _gx = np.gradient(gaussian_filter(f, 2))
        light = np.clip(0.84 - gy * 2.2 - y * 0.12, 0.6, 1)
        im = Image.fromarray(
            (np.dstack([light, light, light, np.clip(d * 1.25, 0, 1) * np.clip((1 - np.hypot(x, y)) * 6, 0, 1)]) * 255).astype(np.uint8)
        )
        sheet.paste(im, (k % 4 * 256, k // 4 * 256))
    sheet.save(OUT + "/T_FX_Smoke.png")


flame()
blast()
smoke()
