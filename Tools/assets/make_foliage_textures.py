#!/usr/bin/env python3
"""Compose game foliage card textures (RGBA) from CC0 ambientCG leaf scans.

  T_LeafCluster_Broadleaf_Albedo.png  a twig with ~50 broad leaves   (source: ambientCG LeafSet022)
  T_Cardamom_Fan_Albedo.png           a fan of long lance leaves      (source: ambientCG Foliage008)
  T_Palm_Frond_Albedo.png             one coconut frond, drawn procedurally
  T_Grass_Strip_Albedo.png            a metre-wide strip of grass     (source: ambientCG Foliage001)
Usage: make_foliage_textures.py <LeafSet022 dir> <Foliage008 dir> <Foliage001 dir> <out dir>
"""

import glob
import math
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage


def cut_leaves(folder, min_px=4000):
    col = np.asarray(Image.open(glob.glob(folder + "/*Color.jpg")[0]).convert("RGB"))
    op = np.asarray(Image.open(glob.glob(folder + "/*Opacity.jpg")[0]).convert("L"))
    lab, _n = ndimage.label(op > 128)
    out = []
    for i, sl in enumerate(ndimage.find_objects(lab)):
        m = lab[sl] == i + 1
        if m.sum() < min_px:
            continue
        rgba = np.dstack([col[sl], (m * 255).astype(np.uint8)])
        out.append(Image.fromarray(rgba, "RGBA"))
    return out


def tint(img, mul):
    a = np.asarray(img).astype(np.float32)
    a[..., :3] = np.clip(a[..., :3] * mul, 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def bleed(img, fill):
    """Fill fully transparent pixels with a foliage colour so mip-mapping does not create dark halos."""
    a = np.asarray(img).copy()
    t = a[..., 3] == 0
    a[t, 0], a[t, 1], a[t, 2] = fill
    return Image.fromarray(a, "RGBA")


def cluster(leaves, out, seed=3, n=1024):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    twigs = [((n * 0.5, n * 0.99), (n * 0.5, n * 0.14))]
    for k in range(9):
        t = 0.18 + 0.09 * k
        y = n * (0.99 - 0.85 * t)
        side = 1 if k % 2 else -1
        twigs.append(((n * 0.5, y), (n * 0.5 + side * n * rnd.uniform(0.24, 0.40), y - n * rnd.uniform(0.10, 0.20))))
    for a, b in twigs:
        d.line([a, b], fill=(58, 44, 30, 255), width=7 if a[0] == b[0] else 4)
    spots = []
    for a, b in twigs:
        steps = 9 if a[0] == b[0] else 6
        for s in range(steps):
            t = (s + 0.6) / steps
            ang = math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0]))
            spots.extend((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, ang + side * rnd.uniform(35, 75)) for side in (-1, 1))
    rnd.shuffle(spots)
    for i, (x, y, ang) in enumerate(spots):
        leaf = rnd.choice(leaves)
        L = rnd.uniform(0.15, 0.21) * n
        s = L / leaf.height
        shade = 0.55 + 0.45 * i / len(spots)
        leaf_one = tint(
            leaf.resize((max(2, int(leaf.width * s)), int(L)), Image.Resampling.LANCZOS),
            np.array([0.62, 0.80, 0.50]) * shade * rnd.uniform(0.9, 1.1),
        )
        # leaf scans point up with the stem at the bottom: put the stem on the twig, tip pointing along `ang`
        leaf_one = leaf_one.rotate(ang - 90, expand=True, resample=Image.Resampling.BICUBIC)
        cx = x + math.cos(math.radians(ang)) * L * 0.45
        cy = y - math.sin(math.radians(ang)) * L * 0.45
        im.alpha_composite(
            leaf_one,
            (
                int(max(0, min(n - leaf_one.width, cx - leaf_one.width / 2))),
                int(max(0, min(n - leaf_one.height, cy - leaf_one.height / 2))),
            ),
        )
    bleed(im, (40, 62, 26)).save(out)


def fan(
    leaves,
    out,
    seed=5,
    n=1024,
    angs=(-62, -48, -36, -25, -15, -6, 3, 12, 22, 33, 45, 58),
    width=0.13,
    colour=(0.50, 0.78, 0.42),
    fill=(34, 66, 30),
    length=(0.70, 0.93),
):
    """Leaves or blades fanned out from one point at the bottom centre of the image."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    leaves = [leaf.rotate(90, expand=True) if leaf.width > leaf.height else leaf for leaf in leaves]
    order = sorted(range(len(angs)), key=lambda i: -abs(angs[i]))
    for j, i in enumerate(order):
        leaf = rnd.choice(leaves)
        L = n * rnd.uniform(*length) * (1 - abs(angs[i]) / 260)
        w = max(n // 26, int(L * width))
        leaf_one = tint(
            leaf.resize((w, int(L)), Image.Resampling.LANCZOS), np.array(colour) * (0.6 + 0.4 * j / len(angs)) * rnd.uniform(0.9, 1.08)
        )
        canvas = Image.new("RGBA", (n * 2, n * 2), (0, 0, 0, 0))
        canvas.alpha_composite(leaf_one, (n - w // 2, n - int(L)))  # base of the leaf at the pivot
        canvas = canvas.rotate(-angs[i] + rnd.uniform(-3, 3), center=(n, n), resample=Image.Resampling.BICUBIC)
        im.alpha_composite(canvas.crop((n // 2, int(n * 0.02), n // 2 + n, int(n * 0.02) + n)))
    bleed(im, fill).save(out)


def strip(blades, out, seed=7, w=1024, h=512, count=84):
    """Blades rooted all along the bottom edge: one card of this covers a metre of ground, so a few cards read as a lawn."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (w * 2, h * 2), (0, 0, 0, 0))
    rows = sorted(rnd.random() for _ in range(count))
    for _k, depth in enumerate(rows):  # back rows first, darker and taller
        blade = rnd.choice(blades)
        L = h * (1.0 - 0.45 * depth) * rnd.uniform(0.55, 1.0)
        bw = max(9, int(L * rnd.uniform(0.035, 0.055)))
        b = tint(
            blade.resize((bw, int(L)), Image.Resampling.LANCZOS),
            np.array([1.05, 1.30, 0.78]) * (0.62 + 0.38 * depth) * rnd.uniform(0.9, 1.1),
        )
        x = rnd.uniform(0.04, 0.96) * w
        canvas = Image.new("RGBA", (w * 2, h * 2), (0, 0, 0, 0))
        canvas.alpha_composite(b, (int(w / 2 + x - bw / 2), int(h * 1.5 - L)))
        im.alpha_composite(canvas.rotate(rnd.uniform(-20, 20), center=(w / 2 + x, h * 1.5), resample=Image.Resampling.BICUBIC))
    bleed(im.crop((w // 2, h // 2, w // 2 + w, h // 2 + h)).resize((w // 2, h // 2), Image.Resampling.LANCZOS), (70, 104, 40)).save(out)


def frond(out, w=256, h=1024):
    rnd = random.Random(9)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for i in range(46):
        t = i / 45
        y = h * (0.97 - 0.93 * t)
        L = w * 0.47 * math.sin(math.pi * (0.12 + 0.86 * t)) ** 0.7
        droop = h * 0.035
        for side in (-1, 1):
            g = rnd.randint(86, 122)
            c = (rnd.randint(38, 58), g, rnd.randint(30, 44), 255)
            d.polygon([(w / 2, y + 5), (w / 2 + side * L, y + droop + rnd.uniform(-6, 6)), (w / 2, y - 6)], fill=c)
    d.line([(w / 2, h * 0.995), (w / 2, h * 0.03)], fill=(96, 110, 52, 255), width=6)
    bleed(im.filter(ImageFilter.GaussianBlur(0.6)), (46, 96, 38)).save(out)


if __name__ == "__main__":
    broad, long_, blades, out = sys.argv[1:5]
    cluster(cut_leaves(broad), out + "/T_LeafCluster_Broadleaf_Albedo.png")
    fan(cut_leaves(long_, 2500), out + "/T_Cardamom_Fan_Albedo.png")
    frond(out + "/T_Palm_Frond_Albedo.png")
    strip([b for b in cut_leaves(blades, 1500) if b.height > 3 * b.width], out + "/T_Grass_Strip_Albedo.png")
    print("foliage textures written to", out)
