"""The sheet the crocodile's skin is painted on, and the two patterns it is painted with."""

import numpy as np

W, H = 2048, 1024
v, u = np.mgrid[0:H, 0:W]
u = u / W
v = 1 - v / H


def noise(fx, fy, seed, power=1.0):
    r = np.random.default_rng(seed)
    fu, fv = np.meshgrid(np.fft.fftfreq(W) * W, np.fft.fftfreq(H) * H)
    k = np.hypot(fu / fx, fv / fy)
    s = np.where(k < 1, (np.hypot(fu, fv) + 1) ** -power, 0)
    a = np.fft.ifft2(np.fft.fft2(r.standard_normal((H, W))) * s).real
    return (a - a.mean()) / a.std()


def cells(nx, ny, seed, jitter=0.32):
    """Scales: a grid of points a little out of line; returns distance to the edge between the two nearest, 0 at the seam."""
    r = np.random.default_rng(seed)
    gx, gy = u * nx, v * ny
    ix, iy = np.floor(gx).astype(int), np.floor(gy).astype(int)
    jx, jy = r.uniform(-jitter, jitter, (ny + 3, nx + 3)), r.uniform(-jitter, jitter, (ny + 3, nx + 3))
    tone = r.normal(0, 1, (ny + 3, nx + 3))
    one = np.full(u.shape, 9.0)
    two = one.copy()
    shade = np.zeros(u.shape)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx, cy = np.clip(ix + dx, 0, nx + 2), np.clip(iy + dy, 0, ny + 2)
            d = np.hypot(gx - (cx + 0.5 + jx[cy, cx] + (cy % 2) * 0.5), gy - (cy + 0.5 + jy[cy, cx]))
            near = d < one
            two = np.where(near, one, np.minimum(two, d))
            shade = np.where(near, tone[cy, cx], shade)
            one = np.where(near, d, one)
    return np.clip((two - one) * 1.6, 0, 1), shade


def to_srgb(x):
    return np.where(x < 0.0031308, x * 12.92, 1.055 * np.clip(x, 0, 1) ** (1 / 2.4) - 0.055)
