#!/usr/bin/env python3
"""Draws the board at the start of the off-road track (Art/Signs/T_Trail_Sign.png): painted planks, Malayalam and English. Needs Pillow with raqm."""

import glob
import numpy as np
from PIL import Image, ImageDraw

W, H = 1024, 640
rng = np.random.default_rng(2)
y, x = np.mgrid[0:H, 0:W]
plank = y // 128
grain = np.zeros((H, W))
for k in range(5):
    grain += np.sin((y + 9 * np.sin(x / (170 + 40 * k) + k * 2 + plank)) / (2.2 + k * 1.7) + k * 5 + plank * 3) / (k + 2)
base = (
    np.array([92, 60, 36])
    * (1 + 0.12 * grain[..., None] + rng.normal(0, 0.07, (6, 1))[plank])
    * np.where((y % 128 < 5)[..., None], 0.35, 1)
)
im = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8))
d = ImageDraw.Draw(im)
from make_sign_atlas import font

ml, en = "NotoSansMalayalam-VF.ttf", "NotoSans-VF.ttf"


def line(text, file, size, at, fill):
    f = font(file, size, 700)
    while d.textlength(text, font=f) > W - 110:
        size -= 4
        f = font(file, size, 700)
    w = d.textlength(text, font=f)
    d.text(((W - w) / 2 + 4, at + 4), text, font=f, fill=(25, 14, 8))
    d.text(((W - w) / 2, at), text, font=f, fill=fill)


line("ഓഫ് റോഡ് ട്രാക്ക്", ml, 132, 40, (250, 226, 120))
line("OFF-ROAD TRACK", en, 96, 236, (245, 240, 225))
line("4X4 മാത്രം", ml, 70, 390, (245, 240, 225))
line("4X4 ONLY - AT YOUR OWN RISK", en, 50, 520, (236, 110, 70))
paint = np.asarray(im).astype(float)
worn = np.clip(rng.normal(1, 0.06, (H, W, 1)), 0.8, 1.1)
Image.fromarray(np.clip(paint * worn, 0, 255).astype(np.uint8)).save("Game/Assets/_Project/Art/Signs/T_Trail_Sign.png")
