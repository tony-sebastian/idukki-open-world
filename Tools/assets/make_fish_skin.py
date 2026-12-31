#!/usr/bin/env python3
"""Draws the skin of the fish of the reservoirs, seen from the side: head on the left, tail on the right
(Art/Animals/Fish/T_Fish_Albedo.png, alpha cuts the fins).
Two rows: a carp (rohu, mahseer: big scales with dark edges, reddish fins) and a tilapia (small scales, upright bars). Unity gives each fish
its own tint and size.
The outline here and the mesh made in Editor/World/FishFactory use the same curves. Needs numpy and Pillow."""

import numpy as np
from PIL import Image

W, H = 1024, 512
y, x = np.mgrid[0:H, 0:W]
u = x / W
v = 1 - y / H * 2  # v: -1 belly side to 1 back side, over the height of the picture with fins
out = np.zeros((2 * H, W, 4), np.float32)
rng = np.random.default_rng(3)


def noise(n, seed):
    f = np.fft.fft2(np.random.default_rng(seed).standard_normal((H, W)))
    k = np.hypot(*np.meshgrid(np.fft.fftfreq(W) * W, np.fft.fftfreq(H) * H))
    a = np.fft.ifft2(np.where(k < n, f, 0)).real
    return (a - a.mean()) / a.std()


for row, (deep, scale, back, side, belly, fin) in enumerate(
    (
        ((0.40, 0.34), 21, (0.16, 0.17, 0.10), (0.56, 0.50, 0.34), (0.86, 0.82, 0.70), (0.55, 0.26, 0.16)),
        ((0.56, 0.42), 13, (0.13, 0.14, 0.12), (0.42, 0.42, 0.36), (0.78, 0.76, 0.66), (0.22, 0.22, 0.20)),
    )
):
    t = np.clip((u - 0.03) / 0.78, 0, 1)
    shape = np.sin(np.pi * t**0.62) ** 0.85 * (1 - 0.0 * t) + 0.20 * np.clip(t * 1.6, 0, 1) * (t < 1)
    top, low = deep[0] * shape, -deep[1] * shape
    body = (u > 0.03) & (u < 0.82) & (v < top) & (v > low)
    tail = (u >= 0.80) & (np.abs(v) < 0.10 + (u - 0.80) * 2.6) & (np.abs(v) > (u - 0.90) * 2.4) & (u < 0.995)
    dorsal = (u > 0.33) & (u < 0.66) & (v >= top - 0.02) & (v < top + 0.30 * np.sin(np.pi * np.clip((u - 0.33) / 0.33, 0, 1) ** 0.55))
    anal = (u > 0.58) & (u < 0.74) & (v <= low + 0.02) & (v > low - 0.24 * np.sin(np.pi * np.clip((u - 0.58) / 0.16, 0, 1) ** 0.6))
    pelvic = (u > 0.40) & (u < 0.50) & (v <= low + 0.02) & (v > low - 0.17 * np.sin(np.pi * np.clip((u - 0.40) / 0.10, 0, 1) ** 0.6))
    fins = (tail | dorsal | anal | pelvic) & ~body
    h = np.clip((v - low) / np.maximum(top - low, 0.01), 0, 1)[..., None]
    c = np.where(
        h > 0.5,
        np.array(side) + (np.array(back) - side) * ((h - 0.5) * 2) ** 1.3,
        np.array(belly) + (np.array(side) - belly) * (h * 2) ** 0.8,
    )
    gx, gy = u * W / scale, y / scale
    r = np.floor(gy)
    q = np.hypot(((gx + (r % 2) * 0.5) % 1) - 0.15, (gy % 1 - 0.5) * 1.05)
    edge = np.clip((q - 0.55) * 5, 0, 1)
    shine = np.clip(1 - q * 1.6, 0, 1)
    on = np.clip((u - 0.24) * 30, 0, 1)
    c = c * (1 - (0.42 * edge * on)[..., None]) + (0.13 * shine * on)[..., None]
    if row == 1:
        c *= (1 - 0.30 * np.clip(np.sin((u - 0.22) * 2 * np.pi * 11), 0, 1) * on * np.clip(h[..., 0] * 2 - 0.3, 0, 1))[..., None]
    gill = np.abs(np.hypot((u - 0.10) * 2.0, v * 0.55) - 0.235) < 0.008
    c = np.where((gill & (u > 0.15) & (np.abs(v) < 0.25))[..., None], c * 0.45, c)
    mouth = (np.abs(v + 0.02) < 0.012) & (u < 0.065)
    c = np.where(mouth[..., None], 0.10, c)
    ey = np.hypot((u - 0.105) * 2, v - 0.085)
    c = np.where((ey < 0.052)[..., None], np.array([0.80, 0.66, 0.30]), c)
    c = np.where((ey < 0.030)[..., None], 0.02, c)
    c = np.where((np.hypot((u - 0.1005) * 2, v - 0.098) < 0.009)[..., None], 1, c)
    rays = 0.72 + 0.28 * np.sin(np.where(tail, v / np.maximum(u - 0.70, 0.05) * 60, u * 420))
    c = np.where(fins[..., None], np.array(fin) * rays[..., None], c)
    c *= (1 + 0.06 * noise(60, row + 5))[..., None]
    a = np.where(body, 1, np.where(fins, 0.85, 0))
    full = np.where((body | fins)[..., None], c, np.array(side) * 0.7)
    out[row * H : (row + 1) * H] = np.dstack([full, a])
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save("Game/Assets/_Project/Art/Animals/Fish/T_Fish_Albedo.png")
