"""Kailis (lungis) for the men of the village: the same cloth as the mundu, other pictures. Made here, so they need no licence.

A check is not painted but woven: a row of coloured threads one way (warp), a row the other way (weft), and what is seen is one over the
other.
The picture is the whole cloth spread out: 1.9 m round him across, 1.0 m from the waist (top) to the hem (bottom).

    python3 Tools/blender/kaili.py OUTFOLDER        writes T_Kaili_<name>.jpg
"""

import os
import sys

import numpy as np

ACROSS, DOWN = 1.9, 1.0  # metres
SIZE = 1024


def kaili_line(h):
    return tuple(int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))


# name: (repeat of the pattern in metres, threads as (share of the repeat, colour) one way, the same the other way or None for the same,
# band at the hem)
CLOTHS = {
    "Blue_Check": (
        0.075,
        [
            (0.42, kaili_line("24457f")),
            (0.06, kaili_line("e8e4d6")),
            (0.10, kaili_line("172a52")),
            (0.06, kaili_line("e8e4d6")),
            (0.36, kaili_line("5b83b8")),
        ],
        None,
        None,
    ),
    "Maroon_Check": (
        0.050,
        [(0.40, kaili_line("6c1a22")), (0.08, kaili_line("d9b24a")), (0.44, kaili_line("3b0f16")), (0.08, kaili_line("d8cdb4"))],
        None,
        None,
    ),
    "Green_Check": (
        0.095,
        [
            (0.34, kaili_line("1f4a33")),
            (0.05, kaili_line("e2c65a")),
            (0.12, kaili_line("10271c")),
            (0.05, kaili_line("e2c65a")),
            (0.44, kaili_line("3c6b4c")),
        ],
        None,
        None,
    ),
    "White_Blue_Lines": (
        0.032,
        [(0.72, kaili_line("e9e7de")), (0.10, kaili_line("35528c")), (0.08, kaili_line("e9e7de")), (0.10, kaili_line("8a3040"))],
        None,
        None,
    ),
    "Violet_Check": (
        0.080,
        [
            (0.30, kaili_line("4a2f5e")),
            (0.10, kaili_line("b9a7c4")),
            (0.30, kaili_line("2a1c3a")),
            (0.05, kaili_line("d97b3a")),
            (0.25, kaili_line("6a4a80")),
        ],
        None,
        None,
    ),
    "Brown_Stripe": (
        0.060,
        [
            (0.45, kaili_line("5a3320")),
            (0.08, kaili_line("d59a4c")),
            (0.14, kaili_line("2e1a12")),
            (0.08, kaili_line("d59a4c")),
            (0.25, kaili_line("7b4a2c")),
        ],
        [(1.0, kaili_line("5e3a26"))],
        None,
    ),
    "Plain_Navy": (0.1, [(1.0, kaili_line("1d2740"))], None, kaili_line("9a8a4c")),
    "Plain_Kavi": (0.1, [(1.0, kaili_line("c4622a"))], None, None),
}


def threads(length, repeat, row):
    """The colour of every thread along one side of the cloth; edges between colours are a thread soft, not cut with a knife."""
    fine = 4
    at = ((np.arange(SIZE * fine) + 0.5) / (SIZE * fine) * length / repeat) % 1.0
    ends = np.cumsum([share for share, _ in row]) / sum(share for share, _ in row)
    colours = np.array([c for _, c in row])
    return colours[np.minimum(np.searchsorted(ends, at), len(row) - 1)].reshape(SIZE, fine, 3).mean(1)


def cloth(name):
    repeat, warp, weft, band = CLOTHS[name]
    rng = np.random.default_rng(sum(map(ord, name)))
    a = threads(ACROSS, repeat, warp)
    b = threads(DOWN, repeat, weft or warp)
    # no two threads take the dye alike
    a = a * (1 + rng.normal(0, 0.035, SIZE))[:, None]
    b = b * (1 + rng.normal(0, 0.035, SIZE))[:, None]
    over = 0.5 + 0.10 * np.where((np.add.outer(np.arange(SIZE), np.arange(SIZE)) // 2) % 2 == 0, 1.0, -1.0)
    px = a[None, :, :] * over[..., None] + b[:, None, :] * (1 - over)[..., None]
    if band is not None:  # two thin woven lines above the hem, all a plain kaili has
        height = (SIZE - 1 - np.arange(SIZE)) / SIZE * DOWN
        line = ((height > 0.030) & (height < 0.038)) | ((height > 0.044) & (height < 0.047))
        px[line] = 0.35 * px[line] + 0.65 * np.array(band)
    # washed often: a little paler in soft clouds
    small = rng.normal(0, 1, (9, 15))
    y, x = np.linspace(0, 7.999, SIZE), np.linspace(0, 13.999, SIZE)
    iy, ix = y.astype(int), x.astype(int)
    fy, fx = (y - iy)[:, None], (x - ix)[None, :]
    fy = fy * fy * (3 - 2 * fy)
    fx = fx * fx * (3 - 2 * fx)
    cloud = (small[iy][:, ix] * (1 - fy) + small[iy + 1][:, ix] * fy) * (1 - fx) + (
        small[iy][:, ix + 1] * (1 - fy) + small[iy + 1][:, ix + 1] * fy
    ) * fx
    fade = np.clip(0.07 + 0.035 * cloud, 0, 0.2)[..., None]
    px = px * (1 - fade) + np.array((0.70, 0.68, 0.64)) * fade
    return np.clip(px, 0, 1)


if __name__ == "__main__":
    from PIL import Image

    folder = sys.argv[1]
    os.makedirs(folder, exist_ok=True)
    for name in CLOTHS:
        Image.fromarray((cloth(name) * 255 + 0.5).astype(np.uint8)).save(os.path.join(folder, f"T_Kaili_{name}.jpg"), quality=88)
    print("KAILI", len(CLOTHS), "cloths")
