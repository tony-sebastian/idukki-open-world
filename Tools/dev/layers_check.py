#!/usr/bin/env python3
"""The layers test (the owner, 2026-12-31 02:38): counts and marks where a layer of his clothes is seen that should be covered.

Unity's LayersPreview.Run photographs him in flat colours, once dressed and once without the mundu (so it is known where the shirt would be
seen). Here:
  1. the mundu's first part anywhere over the shirt        - never
  2. the boxer seen anywhere                               - never
  3. small islands of the first part inside the fold       - it comes through the fold
  4. small islands of the shirt inside the fold            - the shirt comes through the fold
  5. a patch of any other layer inside another             - (the owner, 03:10: "other colours showing up in other places") the fold's
  outside in its inside,
                                                             the fold in the first part, the shirt's inside anywhere
Writes a heat map of the faults, the worst places enlarged, and one line for each moment and side. Ends with 1 when something is wrong.
Usage: layers_check.py [folder with layers_*.png] [folder for the results] [moments]"""

import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

folder, out, moments = (sys.argv + ["Game/Builds/Previews", "/tmp/layers", "14"][len(sys.argv) - 1 :])[1:4]
moments = int(moments)
VIEWS = 8
NAMES_OF = os.environ.get("LAYERS_OF", "up,down").split(",")  # LAYERS_OF=down_way,up_way: standing, walking, running (16 moments)
SIDES = ["front", "front, his right", "his right", "back, his right", "back", "back, his left", "his left", "front, his left"]
COLOURS = {
    "shirt": (60, 110, 230),
    "shirt_in": (60, 220, 230),
    "first_out": (230, 40, 40),
    "first_in": (250, 140, 200),
    "fold_out": (250, 160, 40),
    "fold_in": (250, 235, 90),
    "boxer": (0, 0, 0),
    "skin": (130, 90, 60),
    "other": (90, 160, 90),
    "air": (200, 205, 210),
}
NAMES = list(COLOURS)
TABLE = np.array([COLOURS[k] for k in NAMES], float)
IS = {k: i for i, k in enumerate(NAMES)}
FAULTS = [
    "first part over the shirt",
    "boxer seen",
    "first part through the fold",
    "shirt through the fold",
    "fold's outside in its inside (a crease that turned: look at it)",
    "fold in the first part",
    "shirt's inside seen",
]
ENOUGH = 6  # pixels: fewer is the edge of a picture point


def layers(path):
    a = np.asarray(Image.open(path).convert("RGB"))
    near = np.empty(a.shape[:2], np.uint8)  # strip by strip: all at once it took six gigabytes
    for y in range(0, len(a), 64):
        near[y : y + 64] = ((a[y : y + 64, :, None].astype(np.float32) - TABLE[None, None].astype(np.float32)) ** 2).sum(-1).argmin(-1)
    return near, a


def islands(of, inside, largest):
    """The small patches of `of` that are surrounded by `inside`."""
    marked, _n = nd.label(of)
    found = np.zeros(of.shape, bool)
    for i, found_in in enumerate(nd.find_objects(marked), 1):
        box = tuple(slice(max(0, s.start - 2), s.stop + 2) for s in found_in)
        one = marked[box] == i
        if one.sum() > largest:
            continue
        ring = nd.binary_dilation(one, iterations=2) & ~one
        if inside[box][ring].mean() > 0.70:
            found[box] |= one
    return found


worst, total = [], 0
os.makedirs(out, exist_ok=True)
for name in NAMES_OF:
    seen, picture = layers(f"{folder}/layers_{name}.png")
    under, _ = layers(f"{folder}/layers_{name}_shirt.png")
    h, w = seen.shape[0] // VIEWS, seen.shape[1] // moments
    heat = np.zeros(seen.shape)
    for v in range(VIEWS):
        for m in range(moments):
            at = np.s_[v * h : (v + 1) * h, m * w : (m + 1) * w]
            s, u = seen[at], under[at]
            first = (s == IS["first_out"]) | (s == IS["first_in"])
            fold = (s == IS["fold_out"]) | (s == IS["fold_in"])
            bad = [
                first & (u == IS["shirt"]),
                s == IS["boxer"],
                islands(first, fold, 500),
                islands(s == IS["shirt"], fold, 300),
                islands(s == IS["fold_out"], s == IS["fold_in"], 900),
                islands(fold, first, 900),
                s == IS["shirt_in"],
            ]
            cuffs = nd.binary_dilation(s == IS["skin"], iterations=14)
            bad[6] = bad[6] & ~cuffs  # down a sleeve and round an arm one sees the inside of any shirt
            bad = [
                bad[0] & nd.binary_opening(bad[0], np.ones((3, 3))),
                *bad[1:6],
                bad[6] & nd.binary_opening(bad[6], np.ones((3, 3))),
            ]  # a line one point wide is the edge of the hem in the picture
            for what, b in zip(FAULTS, bad, strict=False):
                n = int(b.sum())
                if n < ENOUGH:
                    continue
                total += 1
                heat[at] += b
                y, x = nd.center_of_mass(b)
                worst.append((n, name, m, v, what, int(y), int(x)))
    glow = nd.gaussian_filter((heat > 0).astype(float), 5) * 9
    glow = np.clip(glow, 0, 1)[..., None]
    grey = picture.mean(-1, keepdims=True) * 0.35 + picture * 0.35
    Image.fromarray((grey * (1 - glow) + np.array([255, 0, 60]) * glow).clip(0, 255).astype(np.uint8)).save(f"{out}/heat_{name}.png")
worst.sort(reverse=True)
print(f"LAYERS {total} faults in {len(NAMES_OF) * VIEWS * moments} pictures")
for f in FAULTS:
    k = [q for q in worst if q[4] == f]
    print(
        f"  {f}: {len(k)} pictures, {sum(q[0] for q in k)} points"
        + ("; worst " + ", ".join(f"{q[1]} {q[2] + 1}/{moments} {SIDES[q[3]]} ({q[0]})" for q in k[:4]) if k else "")
    )
if worst:
    cut, show = 90, worst[:12]
    sheet = Image.new("RGB", (4 * 360, ((len(show) + 3) // 4) * 380), (255, 255, 255))
    d = ImageDraw.Draw(sheet)
    for i, (n, name, m, v, what, y, x) in enumerate(show):
        pic = Image.open(f"{folder}/layers_{name}.png")
        h, w = pic.height // VIEWS, pic.width // moments
        one = pic.crop((m * w, v * h, (m + 1) * w, (v + 1) * h))
        x0, y0 = min(max(0, x - cut // 2), w - cut), min(max(0, y - cut // 2), h - cut)
        sheet.paste(one.crop((x0, y0, x0 + cut, y0 + cut)).resize((356, 356), Image.Resampling.NEAREST), (i % 4 * 360, i // 4 * 380 + 22))
        d.text((i % 4 * 360 + 4, i // 4 * 380 + 5), f"{name} {m + 1}/{moments} {SIDES[v]}: {what} ({n})", fill=(0, 0, 0))
    sheet.save(f"{out}/worst.png")
sys.exit(1 if total else 0)
