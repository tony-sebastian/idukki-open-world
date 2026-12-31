#!/usr/bin/env python3
"""Flowering trees and garden plants of Kerala as foliage card textures (RGBA), for the models of Tools/blender/make_trees.py.

  T_LeafCluster_Gulmohar / Konna / Jacaranda / TulipTree _Albedo.png    a twig of leaves with its flowers
  T_Bougainvillea_Spray_Albedo.png, T_Croton_Fan_Albedo.png, T_Banana_Leaf_Albedo.png
Leaves are the CC0 ambientCG scans of make_foliage_textures.py; flowers are drawn here, petal by petal, each petal shaded and veined.
Usage: make_flower_textures.py <LeafSet022 dir> <Foliage008 dir> <out dir>
"""

import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_foliage_textures import bleed, cut_leaves, fan, tint


def petal(w, h, base, tip, rnd, streak=None):
    """One petal, base at the bottom: narrow foot, broad ruffled end, darker towards the foot, fine veins."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    t = 1 - y / (h - 1)
    u = (x / (w - 1) - 0.5) * 2
    half = np.sin(np.pi * np.clip(t, 0, 1) ** 0.75 * 0.98) ** 0.6 * (0.55 + 0.45 * t) * (1 + 0.05 * np.sin(t * 40 + rnd.random() * 6))
    inside = np.clip((half - np.abs(u)) * w / 3, 0, 1)
    c = np.array(base, np.float32) * (1 - t[..., None]) + np.array(tip, np.float32) * t[..., None]
    c *= (0.86 + 0.14 * np.cos(u * 9 / (0.3 + t)))[..., None] * (1.05 - 0.22 * u * u)[..., None]
    if streak is not None:
        m = np.clip(1.2 - np.abs(np.sin(u * 14 + t * 9)) * 3, 0, 1) * np.clip(1.2 - t, 0, 1)
        c = c * (1 - m[..., None]) + np.array(streak, np.float32) * m[..., None]
    return Image.fromarray(np.dstack([np.clip(c, 0, 255), inside * 255]).astype(np.uint8), "RGBA")


def flower(size, petals, base, tip, rnd, width=0.5, streak=None, heart=None, open_=1.0):
    im = Image.new("RGBA", (size * 2, size * 2), (0, 0, 0, 0))
    L = int(size * 0.98)
    for k in range(petals):
        length = int(L * rnd.uniform(0.86, 1.0) * open_)
        p = petal(max(6, int(length * width)), length, base, tip, rnd, streak if k == 0 else None)
        q = Image.new("RGBA", im.size, (0, 0, 0, 0))
        q.alpha_composite(p, (size - p.width // 2, size - p.height))
        im.alpha_composite(q.rotate(-360 / petals * k + rnd.uniform(-9, 9), center=(size, size), resample=Image.Resampling.BICUBIC))
    if heart:
        d = ImageDraw.Draw(im)
        [
            d.line(
                [(size, size), (size + math.cos(a) * L * 0.42, size + math.sin(a) * L * 0.42)],
                fill=(*heart, 255),
                width=max(2, size // 22),
            )
            for a in (rnd.uniform(0, 6.3) for _ in range(7))
        ]
    return im


def cluster(
    leaves, out, stamp, flowers, leaf_colour, leaf_size=(0.09, 0.15), leaf_share=1.0, seed=3, n=1024, fill=(60, 50, 30), hang=False
):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    twigs = [((n * 0.5, n * 0.99), (n * 0.5, n * 0.16))]
    for k in range(9):
        t = 0.18 + 0.09 * k
        y = n * (0.99 - 0.85 * t)
        side = 1 if k % 2 else -1
        twigs.append(((n * 0.5, y), (n * 0.5 + side * n * rnd.uniform(0.26, 0.40), y - n * rnd.uniform(0.08, 0.18))))
    for a, b in twigs:
        d.line([a, b], fill=(64, 50, 36, 255), width=6)
    spots = [
        (
            a[0] + (b[0] - a[0]) * (s + 0.6) / 8,
            a[1] + (b[1] - a[1]) * (s + 0.6) / 8,
            math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0])) + side * rnd.uniform(35, 75),
        )
        for a, b in twigs
        for s in range(8)
        for side in (-1, 1)
    ]
    rnd.shuffle(spots)

    def put(length, cx, cy):
        im.alpha_composite(
            length, (int(max(0, min(n - length.width, cx - length.width / 2))), int(max(0, min(n - length.height, cy - length.height / 2))))
        )

    for i, (x, y, ang) in enumerate(spots[: int(len(spots) * leaf_share)]):
        leaf = rnd.choice(leaves)
        L = rnd.uniform(*leaf_size) * n
        s = L / leaf.height
        leaf_one = tint(
            leaf.resize((max(2, int(leaf.width * s)), int(L)), Image.Resampling.LANCZOS),
            np.array(leaf_colour) * (0.6 + 0.4 * i / len(spots)) * rnd.uniform(0.9, 1.1),
        ).rotate(ang - 90, expand=True, resample=Image.Resampling.BICUBIC)
        put(leaf_one, x + math.cos(math.radians(ang)) * L * 0.45, y - math.sin(math.radians(ang)) * L * 0.45)
    ends = [(b[0], b[1]) for _, b in twigs]
    for i in range(flowers):
        shade = 0.68 + 0.32 * i / flowers
        x, y = rnd.choice(ends) if rnd.random() < 0.72 else rnd.choice(spots)[:2]
        r = rnd.gauss(0, 0.075) * n, rnd.gauss(0, 0.06) * n
        if hang:
            r = (rnd.gauss(0, 0.022) * n, abs(rnd.gauss(0, 0.13)) * n)
        put(tint(stamp(rnd), np.array([shade] * 3) * rnd.uniform(0.94, 1.06)), x + r[0], y + r[1])
    bleed(im, fill).save(out)


def banana(out, w=512, h=1024):
    """One leaf, stalk at the bottom: broad, bright midrib, veins at a slant, torn by the wind."""
    rnd = random.Random(4)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    t = 1 - y / (h - 1)
    u = (x / (w - 1) - 0.5) * 2
    half = np.sin(np.pi * np.clip((t - 0.04) / 0.97, 0, 1) ** 0.8) ** 0.42 * 0.93
    inside = np.abs(u) < half
    c = np.array([92, 142, 40], np.float32) * (0.80 + 0.2 * t[..., None])
    vein = np.sin((t * 1.0 - np.abs(u) * 0.09) * 520)
    c *= (0.94 + 0.06 * vein)[..., None]
    c *= (1.06 - 0.25 * np.abs(u))[..., None]
    c[..., 0] += 22 * np.clip(np.abs(u) / np.maximum(half, 0.05) - 0.86, 0, 1) * 5
    rib = np.abs(u) < 0.035 * (1.25 - t)
    c[rib] = (178, 196, 104)
    torn = np.zeros((h, w), bool)
    for _ in range(26):
        t0 = rnd.uniform(0.12, 0.96)
        side = rnd.choice((-1, 1))
        deep = rnd.uniform(0.12, 0.8)
        torn |= (np.sign(u) == side) & (np.abs(u) > deep) & (np.abs(t - np.abs(u) * 0.09 - t0) < 0.0035 + 0.010 * (np.abs(u) - deep))
    a = np.where(inside & ~torn, 255, 0)
    a[(np.abs(u) < 0.045) & (t < 0.1)] = 255
    bleed(
        Image.fromarray(np.dstack([np.clip(c, 0, 255), a]).astype(np.uint8), "RGBA").filter(ImageFilter.GaussianBlur(0.5)), (84, 128, 38)
    ).save(out)


def croton(leaves, out, n=1024):
    """Leaves of one shrub in all its colours: green when young, then yellow veins, orange, crimson and near black."""
    rnd = random.Random(8)
    painted = []
    leaves = [leaf.rotate(90, expand=True) if leaf.width > leaf.height else leaf for leaf in leaves]
    for main, vein in (
        ((206, 34, 28), (250, 190, 40)),
        ((240, 176, 30), (60, 120, 30)),
        ((60, 122, 36), (246, 206, 60)),
        ((120, 16, 34), (236, 70, 60)),
        ((238, 104, 24), (252, 220, 90)),
    ):
        for leaf in leaves[:3]:
            a = np.asarray(leaf).astype(np.float32).copy()
            h, w = a.shape[:2]
            y, x = np.mgrid[0:h, 0:w]
            u = np.abs(x / w - 0.5) * 2
            light = a[..., :3].mean(2) / max(1.0, a[..., :3].mean(2)[a[..., 3] > 128].mean())
            m = np.clip(
                (u < 0.10) * 1.0
                + (np.sin((y / h - u * 0.10) * 90 + rnd.random() * 6) > 0.86) * 0.8
                + (np.sin(x * 0.11 + 3) * np.sin(y * 0.05) > 0.72) * 0.7,
                0,
                1,
            )[..., None]
            a[..., :3] = np.clip((np.array(main) * (1 - m) + np.array(vein) * m) * np.clip(light, 0.6, 1.35)[..., None], 0, 255)
            painted.append(Image.fromarray(a.astype(np.uint8), "RGBA"))
    fan(
        painted,
        out,
        seed=6,
        colour=(1.0, 1.0, 1.0),
        fill=(150, 70, 30),
        length=(0.55, 0.92),
        width=0.17,
        angs=(-78, -64, -50, -38, -27, -17, -8, 1, 10, 19, 30, 41, 53, 67, 80),
    )


if __name__ == "__main__":
    broad, lance, out = sys.argv[1:4]
    B = cut_leaves(broad)
    cluster(
        B,
        out + "/T_LeafCluster_Gulmohar_Albedo.png",
        lambda r: flower(
            r.randint(36, 50),
            5,
            (190, 20, 8),
            r.choice([(250, 60, 14), (244, 36, 12), (255, 92, 20)]),
            r,
            0.56,
            streak=(255, 226, 170),
            heart=(150, 10, 10),
        ),
        210,
        (0.62, 0.86, 0.40),
        (0.05, 0.09),
        0.9,
        seed=11,
        fill=(196, 44, 16),
    )
    cluster(
        B,
        out + "/T_LeafCluster_Konna_Albedo.png",
        lambda r: flower(
            r.randint(24, 34), 5, (236, 166, 0), r.choice([(255, 214, 20), (255, 226, 60), (250, 196, 10)]), r, 0.62, heart=(196, 130, 10)
        ),
        640,
        (0.70, 0.98, 0.44),
        (0.08, 0.13),
        0.55,
        seed=12,
        fill=(220, 170, 20),
        hang=True,
    )
    cluster(
        B,
        out + "/T_LeafCluster_Jacaranda_Albedo.png",
        lambda r: flower(
            r.randint(24, 34),
            5,
            (84, 56, 170),
            r.choice([(146, 112, 226), (128, 92, 214), (164, 134, 236)]),
            r,
            0.58,
            heart=(226, 214, 240),
        ),
        700,
        (0.60, 0.88, 0.46),
        (0.05, 0.09),
        0.45,
        seed=13,
        fill=(112, 84, 190),
    )
    cluster(
        B,
        out + "/T_LeafCluster_TulipTree_Albedo.png",
        lambda r: flower(r.randint(44, 60), 5, (214, 40, 6), r.choice([(255, 96, 16), (246, 70, 10)]), r, 0.70, heart=(255, 190, 60)),
        70,
        (0.44, 0.66, 0.34),
        (0.13, 0.19),
        1.0,
        seed=14,
        fill=(60, 74, 24),
    )
    cluster(
        B,
        out + "/T_Bougainvillea_Spray_Albedo.png",
        lambda r: flower(
            r.randint(30, 42), 3, (186, 10, 96), r.choice([(236, 36, 140), (226, 20, 120), (248, 76, 164)]), r, 0.86, heart=(255, 246, 214)
        ),
        600,
        (0.56, 0.82, 0.40),
        (0.07, 0.11),
        0.75,
        seed=15,
        fill=(190, 26, 108),
    )
    croton(cut_leaves(lance), out + "/T_Croton_Fan_Albedo.png")
    banana(out + "/T_Banana_Leaf_Albedo.png")
