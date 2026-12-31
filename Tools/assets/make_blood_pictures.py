#!/usr/bin/env python3
"""Blood for the urumi, drawn by arithmetic: T_FX_BloodDrop.png (one drop in the air) and T_FX_BloodStain.png (where it came down; alpha is the shape).

python3 Tools/assets/make_blood_pictures.py Game/Assets/_Project/Art/Effects
"""

import sys
import numpy as np
from PIL import Image

rng = np.random.default_rng(12)
out = sys.argv[1]
n = 512
y, x = np.mgrid[0:n, 0:n] / n - 0.5
field = np.zeros((n, n))


def blob(cx, cy, r):
    global field
    field += r * r / ((x - cx) ** 2 + (y - cy) ** 2 + 1e-5)


for _ in range(16):
    a, d = rng.random() * 6.3, abs(rng.normal(0, 0.10))
    blob(np.cos(a) * d, np.sin(a) * d, rng.uniform(0.018, 0.045))
for _ in range(70):  # drops thrown out from the middle, smaller the further they went, each with its tail
    a, d = rng.random() * 6.3, rng.uniform(0.16, 0.46)
    r = rng.uniform(0.004, 0.014) * (1.25 - d * 1.6)
    for k in range(5):
        blob(np.cos(a) * (d - k * r * 0.9), np.sin(a) * (d - k * r * 0.9), r * (1 - k * 0.17))
edge = np.clip((field - 0.75) * 3, 0, 1) * np.clip((0.49 - np.maximum(abs(x), abs(y))) * 60, 0, 1)
thick = np.clip((field - 0.8) / 4, 0, 1)[..., None]
colour = np.array([92, 5, 6]) * (1 - thick) + np.array([44, 1, 2]) * thick
Image.fromarray(np.dstack([colour, edge * 255]).astype(np.uint8), "RGBA").save(out + "/T_FX_BloodStain.png")
m = 64
y, x = np.mgrid[0:m, 0:m] / (m - 1) * 2 - 1
r = np.hypot(x, y)
light = np.clip(1 - np.hypot(x + 0.35, y + 0.4) * 1.6, 0, 1)[..., None]
Image.fromarray(
    np.dstack([np.array([120, 6, 7]) * (1 - 0.45 * r[..., None].clip(0, 1)) + 120 * light**3, np.clip((0.95 - r) * 6, 0, 1) * 255])
    .clip(0, 255)
    .astype(np.uint8),
    "RGBA",
).save(out + "/T_FX_BloodDrop.png")
