"""The shops' picture sheet: where each field lies on it and how it is drawn there."""

import os
import random
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

ROOT = subprocess.check_output(["git", "-C", os.path.dirname(os.path.abspath(__file__)), "rev-parse", "--show-toplevel"], text=True).strip()
N = 4096
albedo = Image.new("RGB", (N, N), (120, 120, 120))
normal = Image.new("RGB", (N, N), (128, 128, 255))
mask = Image.new("RGBA", (N, N), (0, 255, 0, 90))
fields = {}
rnd = random.Random(4)
free = [(x * 512, y * 512, 512) for y in range(8) for x in range(8)]
taken = set()


def place(size):
    for y in range(0, N, size if size >= 512 else 512):
        for x in range(0, N, size if size >= 512 else 512):
            cells = [(x + i, y + j) for i in range(0, max(size, 512), 512) for j in range(0, max(size, 512), 512)]
            if x + size <= N and y + size <= N and not any(c in taken for c in cells):
                taken.update(cells)
                return x, y
    raise SystemExit("the sheet is full")


quarter = []


def field(name, size):
    if size == 256:
        if not quarter:
            x, y = place(512)
            quarter.extend([(x, y), (x + 256, y), (x, y + 256), (x + 256, y + 256)])
        x, y = quarter.pop(0)
    else:
        x, y = place(size)
    fields[name] = [x / N, 1 - (y + size) / N, size / N]
    return x, y  # left, bottom, side: as texture coordinates


# What is drawn: large fields first, so that they fit.
def font(size):
    return ImageFont.truetype("/tmp/fonts/BalooChettan2.ttf", size)


def drawn(name, size, picture, smooth, metal=0, bumps=None):
    x, y = field(name, size)
    albedo.paste(picture.convert("RGB").resize((size, size), Image.Resampling.LANCZOS), (x, y))
    a = smooth if isinstance(smooth, Image.Image) else Image.new("L", (size, size), smooth)
    m = metal if isinstance(metal, Image.Image) else Image.new("L", (size, size), metal)
    mask.paste(Image.merge("RGBA", (m, Image.new("L", (size, size), 255), Image.new("L", (size, size), 0), a)), (x, y))
    if bumps is not None:
        h = np.asarray(bumps.convert("L").resize((size, size)).filter(ImageFilter.GaussianBlur(1))).astype(np.float32) / 255
        gx, gy = np.gradient(h, axis=1) * 6, np.gradient(h, axis=0) * 6
        n = np.dstack([-gx, gy, np.ones_like(h)])
        n /= np.linalg.norm(n, axis=2, keepdims=True)
        normal.paste(Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)), (x, y))


C = [
    (200, 30, 34),
    (238, 168, 24),
    (28, 116, 62),
    (20, 82, 164),
    (240, 236, 220),
    (142, 40, 122),
    (232, 102, 26),
    (92, 56, 34),
    (250, 214, 64),
    (20, 140, 150),
    (225, 80, 130),
    (120, 170, 50),
]


def shade(c, k):
    return tuple(int(max(0, min(255, v * k))) for v in c)


def grid(cells, size, paint):
    im = Image.new("RGB", (size, size))
    s = size // cells
    for i in range(cells * cells):
        t = Image.new("RGB", (s, s))
        paint(ImageDraw.Draw(t), s, i, t)
        im.paste(t, (i % cells * s, i // cells * s))
    return im
