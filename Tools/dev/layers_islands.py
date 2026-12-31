#!/usr/bin/env python3
"""The layers test for one person fresh from Blender (docs/ANIMATION.md step 6b; garments.layers_pictures makes the pictures,
IDUKKI_LAYERS=1).

Every layer has a flat colour of its own. Wrong is: a small patch of any colour that another colour surrounds (skin in a blouse, a brief in
a pavada);
nothing else: the layers are named from her skin outwards, and only an inner one in an outer one is a fault. Marks the places on the
pictures and prints one line for each.
Usage: layers_islands.py <folder> [largest patch in points]     Ends with 1 when something is wrong."""

import glob
import json
import os
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd

folder = sys.argv[1]
largest = int(sys.argv[2]) if len(sys.argv) > 2 else 400
table = json.loads(Path(f"{folder}/layers.json").read_text(encoding="utf-8"))
names, colours = list(table), np.array([table[k] for k in table], np.float32)
total, sheet = 0, []
for path in sorted(glob.glob(f"{folder}/layer_*.png")):
    picture = np.asarray(Image.open(path).convert("RGB")).astype(np.float32)
    near = ((picture[:, :, None] - colours) ** 2).sum(-1).argmin(-1)
    heat, said = np.zeros(near.shape, bool), []
    for k, name in enumerate(names):
        marked, _ = nd.label(near == k, np.ones((3, 3)))
        for i, found_in in enumerate(nd.find_objects(marked), 1):
            box = tuple(slice(max(0, s.start - 2), s.stop + 2) for s in found_in)
            one = marked[box] == i
            if one.sum() > largest or one.sum() < 3:
                continue
            ring = near[box][nd.binary_dilation(one, iterations=1) & ~one]
            round_, share = np.bincount(ring).argmax(), np.bincount(ring).max() / len(ring)
            if (
                share < 0.8 or "air" in (name, names[round_]) or k > round_
            ):  # (what lies further out seen in what lies further in: a skirt between her fingers)
                continue
            heat[box] |= one
            said.append(f"{name} in {names[round_]} ({int(one.sum())} points at {box[1].start},{box[0].start})")
    if (
        "saree" in names and "pavada" in names
    ):  # not only patches: a pavada lying over the saree is one great patch (it was, on 2026-12-31, and only the eye saw it)
        under, over = int((near == names.index("pavada")).sum()), int((near == names.index("saree")).sum())
        if under > 0.12 * over:
            said.append(f"the pavada is seen as {100 * under // max(over, 1)} parts in 100 of the saree")
    total += len(said)
    if said:
        print(os.path.basename(path)[6:-4] + ": " + "; ".join(said[:6]))
        glow = nd.binary_dilation(heat, iterations=7) & ~nd.binary_dilation(heat, iterations=5)
        picture[glow] = (255, 0, 255)
        sheet.append(Image.fromarray(picture.astype(np.uint8)))
if sheet:
    wide = min(8, len(sheet))
    page = Image.new("RGB", (sheet[0].width * wide, sheet[0].height * -(-len(sheet) // wide)))
    for i, one in enumerate(sheet):
        page.paste(one, (i % wide * one.width, i // wide * one.height))
    page.save(f"{folder}/faults.png")
print(f"LAYERS {total} faults in {len(glob.glob(folder + '/layer_*.png'))} pictures")
sys.exit(1 if total else 0)
