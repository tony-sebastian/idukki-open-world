#!/usr/bin/env python3
"""What stands on a shop's shelves, from a few metres away: jars, tins, packets, bottles and bunches of bananas, four shelves in one
picture. No labels, no brands.

python3 Tools/assets/make_shop_goods.py        # writes Game/Assets/_Project/Art/Signs/T_Shop_Goods.png
"""

import os
import random
import subprocess

from PIL import Image, ImageDraw, ImageFilter

ROOT = subprocess.check_output(["git", "-C", os.path.dirname(os.path.abspath(__file__)), "rev-parse", "--show-toplevel"], text=True).strip()
S, W, H = 2, 1024, 512
im = Image.new("RGB", (W * S, H * S), (44, 34, 28))
d = ImageDraw.Draw(im)
rnd = random.Random(5)
row = H // 4
COL = [
    (210, 40, 40),
    (240, 170, 30),
    (40, 120, 60),
    (30, 90, 170),
    (240, 240, 225),
    (150, 50, 130),
    (240, 110, 30),
    (90, 60, 40),
    (250, 215, 70),
    (30, 150, 160),
]


def box(x0, y0, x1, y1, c, r=0):
    return d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), r * S, fill=c)


def shade(c, k):
    return tuple(min(255, int(v * k)) for v in c)


for shelf in range(4):
    base, x = (shelf + 1) * row - 4, 4
    while x < W - 30:
        kind = rnd.choice(["jar", "packet", "tin", "bottle", "packet"] if shelf else ["jar", "jar", "banana", "tin"])
        c = rnd.choice(COL)
        n = rnd.randint(2, 6)
        for _ in range(n):
            if x > W - 34:
                break
            if kind == "jar":
                w, h = 38, rnd.randint(66, 78)
                box(x, base - h, x + w, base, (196, 206, 204), 6)
                box(x + 3, base - h * 0.78, x + w - 3, base - 3, c, 5)
                box(x + 2, base - h - 7, x + w - 2, base - h + 5, (200, 40, 40), 3)
                box(x + 6, base - h * 0.75, x + 10, base - 10, shade(c, 1.4))
            elif kind == "packet":
                w, h = 30, rnd.randint(50, 88)
                box(x, base - h, x + w, base, c)
                box(x, base - h * 0.62, x + w, base - h * 0.34, rnd.choice([(250, 245, 230), shade(c, 0.5), (250, 210, 60)]))
                box(x, base - h, x + 3, base, shade(c, 1.3))
                box(x + w - 4, base - h, x + w, base, shade(c, 0.6))
            elif kind == "tin":
                w, h = 34, 48
                box(x, base - h, x + w, base, c, 3)
                box(x, base - h + 12, x + w, base - 12, (240, 236, 220))
                box(x + 9, base - h + 18, x + w - 9, base - 18, shade(c, 0.8))
                box(x, base - h, x + w, base - h + 4, (190, 192, 190), 2)
            elif kind == "bottle":
                w, h = 22, 90
                box(x, base - 60, x + w, base, c, 5)
                box(x + 7, base - h, x + w - 7, base - 54, c, 2)
                box(x + 6, base - h - 4, x + w - 6, base - h + 5, (240, 240, 235), 2)
                box(x + 1, base - 42, x + w - 1, base - 18, (245, 240, 220))
            else:
                w, h = 40, 60
                [
                    d.arc(
                        ((x + 2 + k * 4) * S, (base - 74 + k * 3) * S, (x + 34 + k * 3) * S, (base - 8) * S),
                        20,
                        150,
                        fill=(236, 196 - k * 8, 40),
                        width=8 * S,
                    )
                    for k in range(4)
                ]
            x += w + 2
        x += 5
im.resize((W, H), Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(0.4)).save(
    f"{ROOT}/Game/Assets/_Project/Art/Signs/T_Shop_Goods.png"
)
