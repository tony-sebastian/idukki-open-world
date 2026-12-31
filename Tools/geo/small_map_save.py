"""Writes the small map as the game's importer reads it."""

import json
import math
import os
from pathlib import Path

import numpy as np
from small_map import AROUND, FAR, MARGIN, NAMES, STEP, TILE, TILES, N


def nearest(line, p):
    return tuple(line[int(np.argmin(np.hypot(line[:, 0] - p[0], line[:, 1] - p[1])))])


def flat(c):
    return [round(float(v), 2) for q in c for v in q[:2]]


def tell(out, lo, hi, meta, wet, R):
    print(
        "WORLD",
        out,
        {x: os.path.getsize(f"{out}/{x}") // 1024 for x in sorted(os.listdir(out))},
        "KB; heights",
        lo,
        hi,
        "; fall",
        meta["fall"],
        "; waters",
        len(wet),
        f"; roads {sum(len(r['pts']) for k, r in R.items() if k != 'track') * 8 / 1000:.1f} km",
    )


def describe(lo, hi, F, ways, wet, homes, squares, line, out, R, spots, lip, y_lip, pool, y_pool):
    return {
        "region": os.path.basename(os.path.abspath(out)),
        "south": 9.8,
        "west": 77.0,
        "tile": TILE,
        "tilesX": TILES,
        "tilesZ": TILES,
        "margin": MARGIN,
        "spacing": STEP,
        "nx": N,
        "nz": N,
        "coverNx": N - 1,
        "coverNz": N - 1,
        "farRes": FAR,
        "around": AROUND,
        "minHeight": lo,
        "maxHeight": hi,
        "sources": [
            "Hills and land cover: Copernicus DEM GLO-30 and ESA WorldCover, a piece mirrored so that it is nowhere",
            "Roads, waters, outline, places and names: made by Tools/geo/make_small_world.py, taken from no map",
        ],
        "start": NAMES[0][0],
        "fields": F,
        "edge": flat(line),
        "track": flat(R["track"]),
        "fall": [round(float(v), 2) for v in (*lip, y_lip - lo, *pool, y_pool - lo)],
        "roads": ways,
        "waterways": wet,
        "buildings": homes,
        "places": [
            {"id": i + 1, "name": n, "ml": m, "kind": k, "x": round(float(p[0]), 1), "z": round(float(p[1]), 1)}
            for i, (n, m, k, p) in enumerate(spots)
        ],
        "dams": [],
        "squares": squares,
    }


def write_the_world(R, river, streams, sizes, pool, stem, lo, hi, F, homes, line, out, lip, y_lip, y_pool):
    ways = [
        {
            "id": i + 1,
            "name": r["name"],
            "ref": r["ref"],
            "cls": r["cls"],
            "width": r["width"],
            "bridge": False,
            "surface": "asphalt",
            "pts": flat(r["pts"]),
        }
        for i, r in enumerate(r for k, r in R.items() if k != "track")
    ]
    wet = [{"id": 100, "name": "Shankhuppuzha", "cls": "river", "width": 14.0, "pts": flat(river[::2])}]
    for i, (c, n) in enumerate(zip(streams, sizes, strict=False)):
        if len(c) > 3:
            wet.append(
                {
                    "id": 101 + i,
                    "name": "Shankhuppuzha" if i == 0 else "",
                    "cls": "stream",
                    "width": round(float(np.clip(1.6 + 0.012 * math.sqrt(n), 2.0, 5.0)), 1),
                    "pts": flat(np.r_[c[:-1:2], c[-1:]]),
                }
            )
    squares = [z * TILES + x for z in range(TILES) for x in range(TILES)]
    spots = [
        *NAMES,
        ("Mazhavilchattam", "മഴവിൽച്ചാട്ടം", "attraction", pool),
        ("Thenurava", "തേനുറവ", "attraction", stem[0]),
        ("Shankhuppuzha Bridge", "ശംഖുപ്പുഴ പാലം", "attraction", nearest(river, (3720, 5130))),
        ("Vadakkumala Bridge", "വടക്കുമല പാലം", "attraction", nearest(river, (1720, 4330))),
    ]
    meta = describe(lo, hi, F, ways, wet, homes, squares, line, out, R, spots, lip, y_lip, pool, y_pool)
    Path(f"{out}/world.json").write_text(json.dumps(meta, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    tell(out, lo, hi, meta, wet, R)
    return spots
