#!/usr/bin/env python3
"""Draws the picture that every water shader reads (Art/Environment/T_Water_Patterns.png), seamless at the edges.
Red: the net of light that ripples throw on the bed. Green: foam. Blue: soft noise. Needs numpy and Pillow."""

import sys

import numpy as np
from PIL import Image

N = 512
rng = np.random.default_rng(11)


def cells(count):
    """Distances to the nearest and second nearest of `count` random points, on a tile that repeats."""
    p = rng.random((count, 2))
    y, x = np.mgrid[0:N, 0:N] / N
    near = np.full((N, N), 9.0)
    second = near.copy()
    for px, py in p:
        dx = np.abs(x - px)
        dy = np.abs(y - py)
        d = np.hypot(np.minimum(dx, 1 - dx), np.minimum(dy, 1 - dy))
        second = np.where(d < near, near, np.minimum(second, d))
        near = np.minimum(near, d)
    return near * np.sqrt(count), second * np.sqrt(count)


def cloud(low, high, power):
    """Smooth noise that repeats: random waves between two wave numbers."""
    f = np.fft.fftfreq(N) * N
    r = np.hypot(*np.meshgrid(f, f))
    s = np.where((r >= low) & (r <= high), np.maximum(r, 1) ** -power, 0)
    v = np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * s).real
    v -= v.min()
    return v / v.max()


def bent(a, by):
    """Pulls a picture about by soft noise, so that straight cell walls become the curved threads of real caustics."""
    u, v = (cloud(1, 6, 1.2) - 0.5) * by, (cloud(1, 6, 1.2) - 0.5) * by
    y, x = np.mgrid[0:N, 0:N]
    return a[(y + (v * N).astype(int)) % N, (x + (u * N).astype(int)) % N]


a, b = cells(46)
net = bent(np.exp(-(b - a) * 9.0), 0.16)
a, b = cells(130)
fine = bent(np.exp(-(b - a) * 8.0), 0.10)
light = np.clip(net**1.5 + 0.35 * fine**2, 0, 1)
light *= 0.45 + 0.8 * cloud(1, 7, 1)
a, b = cells(420)
bubbles = np.clip(1.25 - a * 1.5, 0, 1)
froth = np.clip(cloud(2, 40, 1.1) * 0.75 + bubbles * 0.30 - 0.05, 0, 1)
froth = (froth - froth.min()) / (froth.max() - froth.min())
soft = cloud(1, 24, 1.3)
out = np.dstack([light, froth, soft])
print("means", out.mean((0, 1)).round(3))
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(
    sys.argv[1] if len(sys.argv) > 1 else "Game/Assets/_Project/Art/Environment/T_Water_Patterns.png"
)
