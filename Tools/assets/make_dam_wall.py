#!/usr/bin/env python3
"""Draws the concrete of the dams: 12 x 12 metres that repeat, cast in lifts of 1.5 m with a joint every 6 m, washed grey, streaked dark where seventy monsoons have run
down it, white lime at the joints, moss in the damp. Writes T_DamWall_Albedo.jpg, _Normal.jpg and _Mask.png (metallic, occlusion, -, smoothness). Needs numpy and Pillow."""

import numpy as np
from PIL import Image

N = 1024
OUT = "Game/Assets/_Project/Art/Environment/DamWall/T_DamWall_"
rng = np.random.default_rng(1961)


def cloud(fx, fy, power):
    """Repeating noise; fx, fy: highest wave numbers across and up, so that a small fy gives long upright streaks."""
    f = np.fft.fftfreq(N) * N
    u, v = np.meshgrid(f, f)
    r = np.hypot(u / fx, v / fy)
    s = np.where(r <= 1, np.maximum(np.hypot(u, v), 1) ** -power, 0)
    s[0, 0] = 0
    a = np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * s).real
    a = (a - a.mean()) / a.std()
    return a


y, x = np.mgrid[0:N, 0:N] / N * 12.0  # metres; y runs down the picture
lift = np.abs((y + 0.75) % 1.5 - 0.75)
joint = np.abs((x + 3) % 6 - 3)
row = (y // 1.5).astype(int)
tone = rng.normal(0, 1, (8, 2))[row, (x // 6).astype(int)]
grain = cloud(400, 400, 0.4)
blotch = cloud(9, 9, 1.0)
streak = np.clip(cloud(90, 5, 0.7), 0, 3)
moss = np.clip(cloud(16, 7, 0.9) - 0.5, 0, 2)
below = np.exp(-(y % 1.5) / 0.5)  # stains start at a joint and fade on their way down
light = (
    0.60
    + 0.022 * tone
    + 0.014 * blotch
    + 0.007 * grain
    - 0.035 * streak * (0.55 + 0.45 * below)
    - 0.10 * np.exp(-((lift / 0.018) ** 2))
    - 0.12 * np.exp(-((joint / 0.022) ** 2))
)
lime = np.clip(cloud(60, 9, 0.8) - 1.1, 0, 2) * below * 0.16
rgb = np.stack([light * 1.0 + lime, light * 0.985 + lime, light * 0.94 + lime * 0.97], -1)
rgb = (
    rgb * (1 - 0.15 * np.clip(moss * 0.55, 0, 1)[..., None])
    + np.array([0.10, 0.13, 0.055]) * (0.15 * np.clip(moss * 0.55, 0, 1))[..., None]
)
Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).save(OUT + "Albedo.jpg", quality=92)
h = 0.0012 * grain + 0.003 * blotch - 0.03 * np.exp(-((lift / 0.02) ** 2)) - 0.03 * np.exp(-((joint / 0.025) ** 2)) + 0.012 * tone
gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * N / 24 * 0.5
gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * N / 24 * 0.5
n = np.stack([-gx, gy, np.ones_like(h)], -1)
n /= np.linalg.norm(n, axis=-1, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(OUT + "Normal.jpg", quality=95)
wet = np.clip(streak * 0.5, 0, 1)
m = np.zeros((N, N, 4), np.uint8)
m[..., 1] = np.clip(1 - 2.0 * np.exp(-((lift / 0.03) ** 2)) * 0.2 - 0.1 * wet, 0, 1) * 255
m[..., 3] = np.clip(0.14 + 0.16 * wet, 0, 1) * 255
Image.fromarray(m).save(OUT + "Mask.png")
